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

    internal RenderPrefab this[int index] => Child(_root, Profile.m_LodMeshes, index);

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
        for (int i = 0; i < count; i++) levels[i + 1] = Child(root, children, i);
        return levels;
    }

    internal static RenderPrefab SelectNative(RenderPrefab root, int lod)
    {
        RequireRoot(root);
        if (lod <= 0) return root;
        var profile = root.GetComponent<LodProperties>();
        var children = profile == null ? null : profile.m_LodMeshes;
        return children == null || children.Length == 0 ? root :
            Child(root, children, Math.Min(lod - 1, children.Length - 1));
    }

    // Sampling owns a private metadata graph. Allocate each copy once before
    // following references, retaining aliases without recursive descent.
    internal static RenderPrefab CopyGraph(RenderPrefab root, Dictionary<RenderPrefab, RenderPrefab> copies,
        Func<RenderPrefab, RenderPrefab> copyLevel, int firstChild = 0)
    {
        var pending = new Stack<(RenderPrefab Source, RenderPrefab Copy)>();
        RenderPrefab Reserve(RenderPrefab source)
        {
            RequireRoot(source);
            if (copies.TryGetValue(source, out var existing)) return existing;
            var copy = copyLevel(source);
            copies.Add(source, copy);
            pending.Push((source, copy));
            return copy;
        }
        var result = Reserve(root);
        while (pending.Count != 0)
        {
            var (source, copy) = pending.Pop();
            var profile = copy.GetComponent<LodProperties>();
            if (profile == null || profile.m_LodMeshes == null) continue;
            var original = profile.m_LodMeshes;
            var children = new RenderPrefab[original.Length];
            for (int i = firstChild; i < children.Length; i++)
                children[i] = Reserve(Child(source, original, i));
            profile.m_LodMeshes = children;
        }
        return result;
    }

    // Bind an owned render group atomically. A source slot outside the group's
    // recorded input set must never escape into the published bridge.
    internal static void BindOwned(RenderPrefab target, IReadOnlyDictionary<RenderPrefab, int> indices,
        IReadOnlyList<RenderPrefab> owned, int offset)
    {
        var profile = target.GetComponent<LodProperties>();
        if (profile == null || profile.m_LodMeshes == null) return;
        var children = new RenderPrefab[profile.m_LodMeshes.Length];
        for (int i = 0; i < children.Length; i++)
        {
            var original = Child(target, profile.m_LodMeshes, i);
            if (!indices.TryGetValue(original, out var index))
                throw new InvalidOperationException($"Render '{target.name}' has no owned LOD{i + 1} for '{original.name}'.");
            children[i] = owned[offset + index];
        }
        profile.m_LodMeshes = children;
    }

    private static RenderPrefab Child(RenderPrefab root, RenderPrefab[]? children, int index)
    {
        if (children == null || (uint)index >= (uint)children.Length || children[index] == null)
            throw new InvalidOperationException($"Render '{root.name}' is missing LOD{index + 1} " +
                $"(LodProperties.m_LodMeshes[{index}]).");
        return children[index];
    }

    internal static RenderPrefab RequireRoot(RenderPrefab root)
    {
        // Unity overloads equality for destroyed native objects.
        if (root == null) throw new InvalidOperationException("The native render root for LOD selection is unavailable.");
        return root;
    }
}
