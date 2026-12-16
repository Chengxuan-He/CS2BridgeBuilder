using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace CS2Mods.Shared.Infrastructure;

// Odin stores collection entries, not the private implementation fields.
// Keep the supported shapes and the pre-registration walk in one place.
internal static class SerializedContainers
{
    private enum Shape { Record, List, Map, Set, Queue, Stack, LinkedList, Unsupported }

    private static Shape Identify(IEnumerable value)
    {
        if (value is IList) return Shape.List;
        if (value is IDictionary) return Shape.Map;
        var type = value.GetType();
        var kind = type.IsGenericType ? type.GetGenericTypeDefinition() : type;
        if (kind == typeof(Queue<>) || kind == typeof(Queue)) return Shape.Queue;
        if (kind == typeof(Stack<>) || kind == typeof(Stack)) return Shape.Stack;
        if (kind == typeof(HashSet<>) || kind == typeof(SortedSet<>)) return Shape.Set;
        if (kind == typeof(LinkedList<>)) return Shape.LinkedList;
        // Other provider records can implement IEnumerable for convenience.
        // Do not run arbitrary iterators or lose a collection's private storage.
        if (value is ICollection || type.GetInterfaces().Any(i => i.IsGenericType &&
            i.GetGenericTypeDefinition() == typeof(ICollection<>))) return Shape.Unsupported;
        return Shape.Record;
    }

    private static PropertyInfo? Comparer(Type type)
    {
        for (var current = type; current != null; current = current.BaseType)
        {
            if (!current.IsGenericType) continue;
            var kind = current.GetGenericTypeDefinition();
            if (kind == typeof(Dictionary<,>) || kind == typeof(SortedDictionary<,>) ||
                kind == typeof(SortedList<,>) || kind == typeof(HashSet<>) || kind == typeof(SortedSet<>))
                return current.GetProperty("Comparer");
        }
        return null;
    }

    // Odin reloads sets with the native default comparer. Keep the first
    // occurrence of each equal value in the same order as native insertion.
    private static IEnumerable? CollapsedSet(IEnumerable source, PropertyInfo? property)
    {
        if (property == null) return null;
        var type = source.GetType();
        var restored = (IEnumerable)Activator.CreateInstance(type)!;
        if (ReferenceEquals(property.GetValue(source), property.GetValue(restored))) return null;
        var add = type.GetMethod("Add", type.GetGenericArguments()) ?? throw Unsupported(source);
        var merged = false;
        foreach (var value in source)
            if (add.Invoke(restored, new[] { value }) is false) merged = true;
        return merged ? restored : null;
    }

    internal static bool TryVisit(IEnumerable source, Action<object?> visit)
    {
        var shape = Identify(source);
        if (shape == Shape.Record) return false;
        if (shape == Shape.Unsupported) throw Unsupported(source);
        if (shape is Shape.Map or Shape.Set)
        {
            var property = Comparer(source.GetType());
            visit(property?.GetValue(source));
            // The write gate never changes existing or provider-owned data.
            if (shape == Shape.Set && CollapsedSet(source, property) != null) throw Unsupported(source);
        }
        if (source is IDictionary map)
        {
            foreach (DictionaryEntry pair in map) { visit(pair.Key); visit(pair.Value); }
        }
        else foreach (var value in source) visit(value);
        return true;
    }

    internal static bool TryCopy(IEnumerable source, Func<object?, object?> clone,
        Dictionary<object, object>? records, out object result, Action<string>? creationWarning = null)
    {
        result = source;
        if (source is Array array)
        {
            result = CopyArray(array, clone, records);
            return true;
        }
        var shape = Identify(source);
        if (shape == Shape.Record) return false;
        if (shape == Shape.Unsupported)
        {
            if (records != null) throw Unsupported(source);
            return true;
        }
        var type = source.GetType();
        var comparer = shape is Shape.Set or Shape.Map ? Comparer(type) : null;
        // Choose the destination before cloning entries. Swapping the finished
        // set would leave aliases and back-references pointing at the old set.
        var normalized = shape == Shape.Set && records != null && creationWarning != null
            ? CollapsedSet(source, comparer) : null;
        if (normalized != null)
        {
            result = Activator.CreateInstance(type)!;
            creationWarning!($"Using native default equality for private {type.Name} entries that would merge on reload.");
        }
        else if (comparer != null)
        {
            var original = comparer.GetValue(source);
            var copy = clone(original);
            var constructor = type.GetConstructor(new[] { comparer.PropertyType });
            if (constructor != null) result = constructor.Invoke(new[] { copy });
            else
            {
                result = Activator.CreateInstance(type)!;
                if (!ReferenceEquals(copy, comparer.GetValue(result))) throw Unsupported(source);
            }
        }
        else
        {
            try { result = Activator.CreateInstance(type)!; }
            catch when (records == null) { return true; }
        }
        // Cyclic collections can refer back to themselves through their elements.
        if (records != null) records[source] = result;
        if (source is IDictionary map)
        {
            var target = (IDictionary)result;
            foreach (DictionaryEntry pair in map)
                target.Add(clone(pair.Key) ?? throw Unsupported(source), clone(pair.Value));
        }
        else if (result is IList list)
        {
            foreach (var value in source) list.Add(clone(value));
        }
        else
        {
            var method = shape switch
            {
                Shape.Queue => "Enqueue", Shape.Stack => "Push", Shape.LinkedList => "AddLast", _ => "Add"
            };
            var element = type.IsGenericType ? type.GetGenericArguments()[0] : typeof(object);
            var add = type.GetMethod(method, new[] { element }) ?? throw Unsupported(source);
            // Stack enumerates from the top. Push the bottom element first.
            var items = (normalized ?? source).Cast<object?>();
            foreach (var value in shape == Shape.Stack ? items.Reverse() : items)
                if (add.Invoke(result, new[] { clone(value) }) is false) throw Unsupported(source);
        }
        return true;
    }

    private static Array CopyArray(Array source, Func<object?, object?> clone, Dictionary<object, object>? records)
    {
        // Array.Clone retains rank, element type and all lower bounds.
        var target = (Array)source.Clone();
        if (records != null) records[source] = target;
        if (source.Rank == 1 && source.GetLowerBound(0) == 0)
        {
            for (var i = 0; i < source.Length; ++i) target.SetValue(clone(source.GetValue(i)), i);
            return target;
        }
        var indices = new int[source.Rank];
        void Copy(int dimension)
        {
            for (var i = source.GetLowerBound(dimension); i <= source.GetUpperBound(dimension); i++)
            {
                indices[dimension] = i;
                if (dimension + 1 < source.Rank) Copy(dimension + 1);
                else target.SetValue(clone(source.GetValue(indices)), indices);
            }
        }
        Copy(0);
        return target;
    }

    private static InvalidOperationException Unsupported(object value) =>
        new("Cannot preserve serialized collection " + value.GetType());
}
