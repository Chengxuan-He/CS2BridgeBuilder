using Game.Prefabs;
using CS2Mods.Shared.Infrastructure;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Text.RegularExpressions;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CS2Mods.Shared.Conversion;

internal sealed class PrefabGraphCloner
{
    private readonly PrefabSystem? _prefabSystem;
    private PrefabSystem Registry => _prefabSystem ??
        throw new InvalidOperationException("An edit must not resolve a new prefab.");
    private readonly ExportSettings _settings;
    private readonly ExportReport _report;
    private readonly bool _overwriteExisting;
    private readonly string? _dependencyOwner;
    private readonly bool _borrowRegisteredLanes;
    private readonly bool _editing;
    private readonly bool _branch;
    private Func<NetGeometryPrefab, NetGeometryPrefab?>? _selectedRoot;
    private DeckRole? _role;
    internal bool PersistentDeck => _editing || (!_borrowRegisteredLanes && !string.IsNullOrEmpty(_dependencyOwner));
    private readonly Dictionary<object, object> _records = new(ReferenceEqualityComparer<object>.Instance);
    private Dictionary<ComponentBase, ComponentBase>? _components;
    private readonly HashSet<string> _privateNames = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<PrefabBase, PrefabBase> _clones =
        new(ReferenceEqualityComparer<PrefabBase>.Instance);
    private readonly List<PrefabCloneNode> _nodes = new();
    private readonly HashSet<string> _reportedExternalDependencies = new(StringComparer.Ordinal);

    internal PrefabGraphCloner(
        PrefabSystem prefabSystem,
        ExportSettings settings,
        ExportReport report,
        bool overwriteExisting,
        string? dependencyOwner = null,
        bool borrowRegisteredLanes = false)
    {
        _prefabSystem = prefabSystem;
        _settings = settings;
        _report = report;
        _overwriteExisting = overwriteExisting;
        _dependencyOwner = dependencyOwner;
        _borrowRegisteredLanes = borrowRegisteredLanes;
    }

    internal IReadOnlyList<PrefabCloneNode> Nodes => _nodes;

    private PrefabGraphCloner(bool branch)
    {
        _editing = true;
        _branch = branch;
        _settings = new ExportSettings();
        _report = new ExportReport();
    }

    // Native Clone uses Unity JSON. Retain it for native prefabs, but avoid
    // projecting provider components and section records through that format.
    // The caller binds the existing asset only after receiving a private copy.
    internal static PrefabBase? CopyProviderForEdit(PrefabBase source) =>
        CopyProvider(source, source.name, false);

    // The composed graph already owns its dependencies. A new moving branch
    // can reuse those nodes, including ones awaiting registration in this save.
    internal static PrefabBase? CopyProviderForBranch(PrefabBase source, string name) =>
        CopyProvider(source, name, true);

    private static PrefabBase? CopyProvider(PrefabBase source, string name, bool branch)
    {
        var native = typeof(PrefabBase).Assembly;
        if (source.GetType().Assembly == native &&
            !source.components.Any(c => c != null && c.GetType().Assembly != native) &&
            !(source is NetGeometryPrefab net &&
              net.m_Sections?.Any(s => s != null && s.GetType().Assembly != native) == true)) return null;
        if (!branch && source.asset == null) throw new InvalidOperationException("Editing requires an existing prefab asset.");
        var target = (PrefabBase)ScriptableObject.CreateInstance(source.GetType());
        if (target == null || target == source || target.asset != null || ReferenceEquals(target.components, source.components))
            throw new InvalidOperationException("Could not isolate the provider prefab for editing.");
        var cloner = new PrefabGraphCloner(branch);
        cloner._clones.Add(source, target);
        try
        {
            cloner.CopyPrefab(source, target, name, true);
            return target;
        }
        catch
        {
            foreach (var component in target.components) Object.DestroyImmediate(component);
            target.components.Clear();
            Object.DestroyImmediate(target);
            throw;
        }
    }

    internal RoadPrefab CloneRoad(RoadPrefab source, string exportName, string registeredIcon)
    {
        var target = (RoadPrefab)CloneRuntimePrefab(source, exportName, true);
        if (ReferenceEquals(target, source)) return target;
        var uiObject = target.components.OfType<UIObject>().FirstOrDefault();
        if (uiObject != null) uiObject.m_Icon = registeredIcon;
        return target;
    }


    /// <summary>
    /// A clone of any net, under a name of its own.
    ///
    /// For nets that are not roads and are not the export's subject - a track hung under a bridge as
    /// its lower deck. It is cloned rather than referenced because the copy has to be changed, and the
    /// original is a registered prefab shared with everything else built from it: taking the pillars
    /// off a lower deck must not take them off every other track in the world.
    /// </summary>
    internal NetPrefab CloneNet(NetPrefab source, string exportName,
        Func<NetGeometryPrefab, NetGeometryPrefab?>? selectedRoot = null,
        NetGeometryPrefab? repeatedDeck = null)
    {
        _selectedRoot = selectedRoot;
        try
        {
            if (repeatedDeck != null) _role = new DeckRole(repeatedDeck);
            var result = (NetPrefab)CloneRuntimePrefab(source, exportName, true);
            _role?.Detach(_clones);
            return result;
        }
        finally { _selectedRoot = null; _role = null; }
    }

    // A second use of the same road usually shares its private child prefabs.
    // Track reverse links while copying the first role, including links inside
    // records and containers. Only paths back to a deck-local object need new
    // children for the second role. A visited set also handles cyclic paths.
    private sealed class DeckRole
    {
        private readonly Dictionary<object, List<object>> _parents = new(ReferenceEqualityComparer<object>.Instance);
        private readonly HashSet<object> _local = new(ReferenceEqualityComparer<object>.Instance);
        private object _parent = new(); // The working root is distinct from a bound external source.

        internal DeckRole(NetGeometryPrefab source)
        {
            if (!source.isBuiltin && source.asset == null) _local.Add(source);
            _local.Add(source.components);
            if (source.m_Sections == null) return;
            _local.Add(source.m_Sections);
            foreach (var occurrence in source.m_Sections)
                if (occurrence != null) _local.Add(occurrence);
        }

        internal object? Copy(PrefabGraphCloner graph, object? value)
        {
            if (value == null || value is string || value.GetType().IsValueType) return graph.CloneField(value);
            var parent = _parent;
            if (!_parents.TryGetValue(value, out var list)) _parents.Add(value, list = new List<object>());
            list.Add(parent);
            _parent = value;
            try { return graph.CloneField(value); }
            finally { _parent = parent; }
        }

        internal void Detach(Dictionary<PrefabBase, PrefabBase> clones)
        {
            var pending = new Stack<object>(_local);
            while (pending.Count != 0)
            {
                var item = pending.Pop();
                if (item is PrefabBase prefab) clones.Remove(prefab);
                if (_parents.TryGetValue(item, out var parents))
                    foreach (var parent in parents)
                        if (_local.Add(parent)) pending.Push(parent);
            }
        }
    }

    private PrefabBase CloneRuntimePrefab(PrefabBase source, string? forcedName = null, bool isRoot = false)
    {
        // A transient graph consumes initialized native lane data by exact identity.
        // Keep registered third-party lanes just as we keep built-in lanes; callers
        // that alter a lane must derive their own copy before changing its components.
        // Persistent exports still clone and own these external dependencies.
        if (!isRoot && _borrowRegisteredLanes && source is NetLanePrefab
            && Registry.TryGetEntity(source, out _)) return source;
        if (!isRoot && (source.isBuiltin || source.asset != null)) return source;
        // An unbound provider may store a serialized back-reference to the
        // selected road. A working deck has a shorter lifetime than that link.
        if (!isRoot && source is NetGeometryPrefab net && _selectedRoot?.Invoke(net) is { } final)
            return final;

        // Roots deliberately skip the reuse lookup. A root is always asked for by name, so handing back
        // a root that was built under a different name would silently produce one asset where two were
        // requested - which is exactly what the bridge exporter needs when it clones a road a second
        // time to serve as the lower deck of a double deck bridge. Dependencies are still shared, so
        // the second root costs no duplicate assets.
        if (!isRoot && _clones.TryGetValue(source, out var known)) return known;

        // Road Builder also supplies TrackBuilderPrefab (TrackPrefab) and path
        // networks. Returning one of these roots as an external dependency lets
        // bridge composition mutate the city's source network. Project every RB
        // network onto its native base type, without loading/referencing the mod.
        var targetType = source.GetType();
        if (source is NetGeometryPrefab && IsRoadBuilderNetwork(source))
            while (targetType.Assembly != typeof(PrefabBase).Assembly && targetType.BaseType != null)
                targetType = targetType.BaseType;
        // CanReference may register any unbound prefab, including a provider's
        // render mesh nested below a lane. Networks have their own root checks.
        bool privateChild = PersistentDeck && !isRoot && source is not NetGeometryPrefab;
        if (!privateChild && targetType.Assembly != typeof(PrefabBase).Assembly)
        {
            ReportExternalDependency(source);
            return source;
        }

        var targetName = forcedName ?? NameSanitizer.CreateDependencyName(
            _settings.NamePrefix,
            targetType.Name,
            source.name ?? "Unnamed");
        // Path ownership comes from the first b{UUID}. Escape owner tokens in
        // provider names and prefixes, retaining the section label and stable hash.
        if (forcedName == null && !string.IsNullOrEmpty(_dependencyOwner))
            targetName = Regex.Replace(targetName, @"b(?=[0-9a-fA-F]{8}(?:-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12})",
                "b_") + "-" + _dependencyOwner;
        // Names are not identities. Two providers can supply different children with one name.
        if (privateChild)
        {
            string stem = targetName;
            for (int i = 2; !_privateNames.Add(targetName); i++) targetName = stem + " " + i;
        }
        var existing = privateChild ? null : FindExisting(targetType, targetName);
        var needsSave = existing == null || _overwriteExisting;
        var replacementAsset = needsSave ? existing?.asset : null;
        var target = needsSave
            ? (PrefabBase)ScriptableObject.CreateInstance(targetType)
            : existing!;

        // Kept as the cycle guard for the subgraph, but never overwritten: if this source was already
        // cloned as an earlier root, that entry stays the one dependencies resolve to.
        if (!_clones.ContainsKey(source)) _clones[source] = target;
        _nodes.Add(new PrefabCloneNode(source, target, isRoot, needsSave, replacementAsset));
        if (!needsSave) return target;

        if (privateChild && (target == null || target == source || target.asset != null ||
            ReferenceEquals(target.components, source.components)))
            throw new InvalidOperationException("Could not isolate road child " + targetName);
        CopyPrefab(source, target, targetName, isRoot);
        return target;
    }

    private void CopyPrefab(PrefabBase source, PrefabBase target, string targetName, bool isRoot)
    {
        if (isRoot) _records.Clear();
        var parent = _components;
        try
        {
            // Components are inline objects in their owner's Odin stream. Bind
            // every slot before following forward, self or sibling references.
            _components = AllocateComponents(source, target, isRoot);
            if (PersistentDeck) _records[source.components] = target.components;
            CopySerializedFields(source, target);
            target.prefab = target;
            target.name = targetName;
            target.isDirty = true;
            foreach (var entry in _components)
            {
                var clone = entry.Value;
                CopySerializedFields(entry.Key, clone);
                clone.prefab = target;
                clone.name = _editing ? entry.Key.name : entry.Key.GetType().Name;
                if (!isRoot && clone is UIObject dependencyUi) ClearRoadBuilderIcon(dependencyUi);
            }
        }
        finally { _components = parent; }
    }

    private PrefabBase? FindExisting(Type targetType, string name)
    {
        return PrefabCatalog.GetAll(Registry).FirstOrDefault(prefab =>
            prefab != null
            && prefab.GetType() == targetType
            && string.Equals(prefab.name, name, StringComparison.Ordinal)
            && prefab.asset != null
            && !prefab.isReadOnly);
    }

    private void CopySerializedFields(object source, object target)
    {
        foreach (var field in SerializedFields.Of(source.GetType()))
        {
            if ((field.DeclaringType == typeof(PrefabBase) &&
                (field.Name == nameof(PrefabBase.components) || field.Name == nameof(PrefabBase.isDirty)))
                || !field.DeclaringType!.IsAssignableFrom(target.GetType()))
            {
                continue;
            }

            try
            {
                field.SetValue(target, CloneValue(field.GetValue(source)));
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException(
                    $"Unable to copy serialized field {field.DeclaringType?.FullName}.{field.Name}",
                    exception);
            }
        }
    }

    private int _depth;
    private object? CloneValue(object? value)
    {
        if (_depth >= 256) throw new InvalidOperationException("Road dependency graph exceeds safe clone depth.");
        _depth++;
        try { return _role == null ? CloneField(value) : _role.Copy(this, value); }
        finally { _depth--; }
    }

    private object? CloneField(object? value)
    {
        if (value == null) return null;
        if (value is PrefabBase prefab)
        {
            if (!_editing) return CloneRuntimePrefab(prefab);
            if (_clones.TryGetValue(prefab, out var self)) return self;
            if (prefab != null && (_branch || prefab.isBuiltin || prefab.asset != null)) return prefab;
            throw new InvalidOperationException("An edit cannot register a new prefab dependency.");
        }
        if (value is ComponentBase component)
        {
            if (_components != null && _components.TryGetValue(component, out var copy)) return copy;
            if (PersistentDeck) throw new InvalidOperationException("A serialized component has no private owner.");
        }
        if (value is Object) return value;

        var runtimeType = value.GetType();
        if (runtimeType.IsPrimitive || runtimeType.IsEnum || runtimeType == typeof(string)
            || runtimeType == typeof(decimal) || runtimeType == typeof(DateTime)
            || runtimeType == typeof(Guid) || value is Type or TimeSpan or DateTimeOffset) return value;

        if (PersistentDeck && _records.TryGetValue(value, out var prior)) return prior;
        if (value is IEnumerable sequence && SerializedContainers.TryCopy(sequence, CloneValue,
            PersistentDeck ? _records : null, out var collection,
            PersistentDeck && !_editing ? _report.Warning : null)) return collection;

        if (value is not NetSectionInfo && !ShouldDeepClone(runtimeType) && (!PersistentDeck ||
            (runtimeType.Assembly == typeof(object).Assembly && !SerializedFields.IsTuple(runtimeType)))) return value;

        object clone;
        try
        {
            clone = runtimeType.IsValueType
                ? Activator.CreateInstance(runtimeType)!
                : FormatterServices.GetUninitializedObject(runtimeType);
        }
        // Preview may borrow read-only records. Section occurrences are edited
        // during composition, so their allocation failure must also propagate.
        catch when (!PersistentDeck && value is not NetSectionInfo)
        {
            return value;
        }

        if (PersistentDeck && !runtimeType.IsValueType) _records[value] = clone;
        foreach (var field in SerializedFields.Of(runtimeType))
        {
            var fieldValue = field.GetValue(value);
            field.SetValue(clone, CloneValue(fieldValue));
        }
        return clone;
    }

    private static bool ShouldDeepClone(Type type)
    {
        if (type.IsValueType) return true;
        var ns = type.Namespace ?? string.Empty;
        return ns.StartsWith("Game.", StringComparison.Ordinal)
            || ns.StartsWith("Unity.", StringComparison.Ordinal)
            || ns.StartsWith("UnityEngine.", StringComparison.Ordinal);
    }

    private Dictionary<ComponentBase, ComponentBase> AllocateComponents(PrefabBase source, PrefabBase target, bool isRoot)
    {
        var copies = new Dictionary<ComponentBase, ComponentBase>(ReferenceEqualityComparer<ComponentBase>.Instance);
        foreach (var component in source.components)
        {
            if (component == null || (!_editing && ShouldStripComponent(component, isRoot))) continue;
            if (copies.TryGetValue(component, out var existing))
            {
                target.components.Add(existing);
                continue;
            }

            ComponentBase clone;
            try
            {
                clone = (ComponentBase)ScriptableObject.CreateInstance(component.GetType());
            }
            catch (Exception exception)
            {
                if (PersistentDeck) throw;
                _report.Warning($"Skipped component {component.GetType().FullName}: {exception.Message}");
                continue;
            }

            if (clone == null || clone == component)
                throw new InvalidOperationException("Could not isolate a road component.");
            clone.prefab = target;
            copies.Add(component, clone);
            target.components.Add(clone);
        }
        return copies;
    }

    /// <summary>
    /// Dependency thumbnails point at a UI host that Road Builder registers. Keeping the URI would
    /// leave the exported asset with a link that resolves to nothing once Road Builder is gone.
    /// The road's own icon is not touched here; the caller replaces it with a preserved copy.
    /// </summary>
    private static void ClearRoadBuilderIcon(UIObject uiObject)
    {
        var icon = uiObject.m_Icon;
        if (string.IsNullOrEmpty(icon)) return;
        if (icon.IndexOf("//roadbuilder", StringComparison.OrdinalIgnoreCase) >= 0) uiObject.m_Icon = string.Empty;
    }

    internal static bool ShouldStripComponent(ComponentBase component, bool isRoot)
    {
        var type = component.GetType();
        if (string.Equals(type.Assembly.GetName().Name, "RoadBuilder", StringComparison.OrdinalIgnoreCase)
            || (type.Namespace?.StartsWith("RoadBuilder.", StringComparison.Ordinal) ?? false)) return true;
        if (isRoot && component is AssetPackItem) return true;
        if (component is not AssetPackItem packItem || packItem.m_Packs == null) return false;
        return packItem.m_Packs.Any(pack => pack != null
            && ((pack.name ?? string.Empty).Replace(" ", string.Empty)
                .IndexOf("RoadBuilder", StringComparison.OrdinalIgnoreCase) >= 0));
    }

    private void ReportExternalDependency(PrefabBase source)
    {
        var key = source.GetType().FullName + ":" + source.name;
        if (!_reportedExternalDependencies.Add(key)) return;
        _report.Warning(
            $"Kept external runtime dependency {key}. The providing lane/asset mod remains required.");
    }

    private static bool IsRoadBuilderNetwork(PrefabBase source)
    {
        for (var type = source.GetType(); type != null; type = type.BaseType)
            if (string.Equals(type.Assembly.GetName().Name, "RoadBuilder", StringComparison.OrdinalIgnoreCase)
                || (type.Namespace?.StartsWith("RoadBuilder.", StringComparison.Ordinal) ?? false)) return true;
        return false;
    }
}
