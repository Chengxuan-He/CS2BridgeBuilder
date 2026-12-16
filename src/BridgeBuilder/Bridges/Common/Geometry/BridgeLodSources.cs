using System;
using System.Collections.Generic;
using Game.Prefabs;

namespace BridgeBuilder.Bridges;

// A recorded assembly names specific lower slots. Native roads can instead
// omit the entire list or reuse their last authored level at longer distance.
internal readonly struct BridgeLodSources
{
    private readonly RenderPrefab _root;
    internal LodProperties Profile { get; }

    internal BridgeLodSources(RenderPrefab root)
    {
        _root = RequireRoot(root);
        var profile = _root.GetComponent<LodProperties>();
        if (profile == null)
            throw new InvalidOperationException($"Render '{_root.name}' requires LodProperties.");
        Profile = profile;
    }

    internal RenderPrefab this[int index]
    {
        get
        {
            var slots = Profile.m_LodMeshes;
            return Child(_root, slots != null && (uint)index < (uint)slots.Length ? slots[index] : null, index);
        }
    }

    // A widened object or section consumes the entire authored list. Check
    // every declared slot before creating any derived level for this root.
    internal static LodProperties? Declared(PrefabBase source)
    {
        var profile = source.GetComponent<LodProperties>();
        if (profile == null) return null;
        var children = profile.m_LodMeshes;
        if (children != null)
            for (int i = 0; i < children.Length; i++) Child(source, children[i], i);
        return profile;
    }

    internal static LodProperties PrivateProfile(PrefabBase target, LodProperties authored)
    {
        var profile = target.GetComponent<LodProperties>();
        if (profile == null || ReferenceEquals(authored, profile))
            throw new InvalidOperationException($"'{target.name}' requires an independent copy of LodProperties.");
        return profile;
    }

    // Preserve every supplied level and its order, including references shared
    // by separate roots. Never pull a child's own LODs into this root's list.
    internal static RenderPrefab[] Levels(RenderPrefab root, int requiredChildren = 0)
    {
        var profile = requiredChildren > 0 ? new BridgeLodSources(root).Profile :
            RequireRoot(root).GetComponent<LodProperties>();
        var children = profile == null ? null : profile.m_LodMeshes;
        int count = children?.Length ?? 0;
        if (count < requiredChildren)
            throw new InvalidOperationException($"Render '{root.name}' requires LOD{requiredChildren}, " +
                $"but only {count} lower levels are available.");
        var levels = new RenderPrefab[count + 1];
        levels[0] = root;
        for (int i = 0; i < count; i++) levels[i + 1] = Child(root, children![i], i);
        return levels;
    }

    internal static RenderPrefab SelectNative(RenderPrefab root, int lod)
    {
        RequireRoot(root);
        if (lod <= 0) return root;
        var profile = root.GetComponent<LodProperties>();
        var children = profile == null ? null : profile.m_LodMeshes;
        if (children == null || children.Length == 0) return root;
        int index = Math.Min(lod - 1, children.Length - 1);
        return Child(root, children[index], index);
    }

    // Sampling owns a private metadata graph. Allocate each copy once before
    // following references, retaining aliases without recursive descent.
    internal static RenderPrefab CopyGraph(RenderPrefab root, Dictionary<RenderPrefab, RenderPrefab> copies,
        Func<RenderPrefab, RenderPrefab> copyLevel, int firstChild = 0)
    {
        var pending = new Stack<(RenderPrefab Source, RenderPrefab Copy)>();
        RenderPrefab Reserve(RenderPrefab source)
        {
            if (copies.TryGetValue(source, out var existing)) return existing;
            var copy = copyLevel(source);
            if (copy == null || ReferenceEquals(source, copy))
                throw new InvalidOperationException($"Render '{source.name}' requires a private sampling copy.");
            copies.Add(source, copy);
            pending.Push((source, copy));
            return copy;
        }
        var result = Reserve(RequireRoot(root));
        while (pending.Count != 0)
        {
            var (source, copy) = pending.Pop();
            var authored = source.GetComponent<LodProperties>();
            if (authored == null) continue;
            var profile = PrivateProfile(copy, authored);
            var original = authored.m_LodMeshes;
            if (original == null) continue;
            var children = new RenderPrefab[original.Length];
            for (int i = firstChild; i < children.Length; i++)
                children[i] = Reserve(Child(source, original[i], i));
            profile.m_LodMeshes = children;
        }
        return result;
    }

    // Bind an owned render group atomically. A source slot outside the group's
    // recorded input set must never escape into the published bridge.
    internal static void BindOwned(RenderPrefab target, IReadOnlyDictionary<RenderPrefab, int> indices,
        IReadOnlyList<RenderPrefab> owned, int offset)
    {
        if (indices.ContainsKey(target))
            throw new InvalidOperationException($"Render '{target.name}' cannot bind levels onto the source.");
        var profile = target.GetComponent<LodProperties>();
        if (profile == null || profile.m_LodMeshes == null) return;
        var children = new RenderPrefab[profile.m_LodMeshes.Length];
        for (int i = 0; i < children.Length; i++)
        {
            var original = Child(target, profile.m_LodMeshes[i], i);
            var copy = indices.TryGetValue(original, out var index) ? owned[offset + index] : null;
            if (copy == null || indices.ContainsKey(copy))
                throw new InvalidOperationException($"Render '{target.name}' has no owned LOD{i + 1} for '{original.name}'.");
            children[i] = copy;
        }
        profile.m_LodMeshes = children;
    }

    private static RenderPrefab Child(PrefabBase root, RenderPrefab? child, int index)
    {
        if (child == null)
            throw new InvalidOperationException($"Render '{root.name}' is missing LOD{index + 1} " +
                $"(LodProperties.m_LodMeshes[{index}]).");
        return child;
    }

    internal static RenderPrefab RequireRoot(RenderPrefab root)
    {
        // Unity overloads equality for destroyed native objects.
        if (root == null) throw new InvalidOperationException("The native render root for LOD selection is unavailable.");
        return root;
    }
}
