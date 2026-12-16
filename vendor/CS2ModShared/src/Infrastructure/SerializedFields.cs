using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CS2Mods.Shared.Infrastructure;

/// <summary>
/// The cloner and the publication check must see the same Unity and Odin links.
/// Read storage directly, without executing provider property accessors.
/// </summary>
internal static class SerializedFields
{
    private const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Public |
        BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
    private static readonly ConditionalWeakTable<Type, FieldInfo[]> Cache = new();

    internal static IEnumerable<FieldInfo> Of(Type type) => Cache.GetValue(type, Inspect);

    // Split one occurrence into another branch. Only the new record is edited.
    // Other fields (including provider data) retain the graph's existing aliases.
    internal static T CopyOccurrence<T>(T source, object before, object after) where T : class
    {
        var type = source.GetType();
        var result = (T)FormatterServices.GetUninitializedObject(type);
        foreach (var field in Of(type))
        {
            var value = field.GetValue(source);
            field.SetValue(result, ReferenceEquals(value, source) ? result :
                ReferenceEquals(value, before) ? after : value);
        }
        return result;
    }

    // Odin uses a dedicated formatter for KeyValuePair and also reads Tuple's
    // private slots. A public-fields-only copy would produce default(T) values.
    internal static bool IsTuple(Type type) => type.Assembly == typeof(object).Assembly &&
        type.IsGenericType && type.Namespace == "System" && type.Name.StartsWith("Tuple`", StringComparison.Ordinal);

    private static FieldInfo[] Inspect(Type type)
    {
        var fields = new List<FieldInfo>();
        for (var current = type; current != null && current != typeof(Object); current = current.BaseType)
        {
            bool slots = IsTuple(current) || (current.IsGenericType &&
                current.GetGenericTypeDefinition() == typeof(KeyValuePair<,>));
            foreach (var field in current.GetFields(Declared))
            {
                // Odin's Unity policy lets explicit OdinSerialize override NonSerialized.
                if ((!field.IsNotSerialized && (slots || field.IsPublic || field.IsDefined(typeof(SerializeField), false)
                    || field.IsDefined(typeof(SerializeReference), false))) || Odin(field))
                    fields.Add(field);
            }
            foreach (var property in current.GetProperties(Declared))
            {
                if (!property.CanRead || !property.CanWrite || !Odin(property)) continue;
                var backing = current.GetField("<" + property.Name + ">k__BackingField", Declared);
                if (backing == null || !backing.IsDefined(typeof(CompilerGeneratedAttribute), false))
                    throw new InvalidOperationException($"Cannot safely copy serialized property {current}.{property.Name}.");
                if (!fields.Contains(backing)) fields.Add(backing);
            }
        }
        return fields.ToArray();
    }

    // Shared source also builds without a game installation. Inspect metadata only.
    private static bool Odin(MemberInfo member)
    {
        foreach (var attribute in member.CustomAttributes)
            if (attribute.AttributeType.FullName == "Colossal.OdinSerializer.OdinSerializeAttribute") return true;
        return false;
    }
}
