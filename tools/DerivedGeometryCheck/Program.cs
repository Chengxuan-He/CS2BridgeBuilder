using Game.Prefabs;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Mathematics;
using UnityEngine.Rendering;
using Model = Colossal.AssetPipeline.Importers.ModelImporter.Model;

namespace BridgeBuilder.Bridges;

internal sealed partial class TowerFactory
{
    private static void Check(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException(description);
    }

    // NativeArray views borrow the stack buffers for the duration of each check.
    // Both models retain all four positions, even when one triangle was filtered.
    private static unsafe void CheckGeometry(bool filtered, float width)
    {
        float3* points = stackalloc float3[4]
        {
            new(0, 0, 0), new(width, 0, 0), new(0, 4, 0), new(width, 4, 0)
        };
        int* corners = stackalloc int[6] { 0, 1, 2, 1, 3, 2 };
        var positions = NativeArrayUnsafeUtility.ConvertExistingDataToNativeArray<byte>(
            points, 4 * sizeof(float3), Allocator.None);
        var attributes = new[] { new Model.VertexData(VertexAttribute.Position,
            VertexAttributeFormat.Float32, 3, positions, false) };
        Model Part(int count) => new("Piece", default, 4,
            NativeArrayUnsafeUtility.ConvertExistingDataToNativeArray<int>(corners, count, Allocator.None),
            attributes, new[] { new SubMeshDescriptor(0, count) }, -1, Array.Empty<Model.BoneInfo>());
        var source = new RenderPrefab
        {
            indexCount = 12, vertexCount = 7, surfaceArea = 24, meshCount = 1,
            indexCountLODOverride = filtered ? 0 : 42, manualVTRequired = true, isImpostor = true
        };
        var target = new RenderPrefab();
        var geometry = BuildLevelGeometry(source, target, new() { Part(filtered ? 3 : 6), Part(6) });
        Check(target.indexCount == (filtered ? 9 : 12), "Incorrect filtered index count");
        Check(target.indexCount == geometry.models.Sum(model => model.indices.Length), "Discarded model data");
        Check(target.meshCount == 2 && target.vertexCount == 8, "Incorrect model or vertex count");
        Check(target.surfaceArea == (filtered ? 6 : 8) * width, "Area ignored width or retained faces");
        Check(target.indexCountLODOverride == source.indexCountLODOverride &&
            target.manualVTRequired && target.isImpostor, "Authored render settings changed");
        Check(source.surfaceArea == 24 && source.indexCount == 12, "Source metadata mutated");
    }

    private void CheckLevels()
    {
        var first = new RenderPrefab();
        var second = new RenderPrefab();
        var shared = new RenderPrefab();
        var marker = new object();
        shared.components.Add(marker);
        var authored = new LodProperties(1.25f, -0.5f) { m_LodMeshes = new[] { first, second, shared } };
        first.components.Add(authored);
        second.components.Add(new LodProperties(0, 0) { m_LodMeshes = new[] { first, shared } });
        var a = new RenderPrefab();
        var b = new RenderPrefab();
        CopyLevelComponents(first, a, "a", 3, _profile, true, false, BridgeLodSources.Declared(first));
        CopyLevelComponents(second, b, "b", 8, _profile, true, false, BridgeLodSources.Declared(second));
        var root = a.GetComponent<LodProperties>()!;
        var levels = root.m_LodMeshes;
        var other = b.GetComponent<LodProperties>()!.m_LodMeshes;
        Check(_calls.SequenceEqual(new[] { (first, "a LOD1", 3f), (second, "a LOD2", 3f),
            (shared, "a LOD3", 3f), (first, "b LOD1", 8f), (shared, "b LOD2", 8f) }),
            "A self-reference, mutual reference or shared level changed the root slot sequence");
        Check(root.Bias == 1.25f && root.ShadowBias == -0.5f, "Lost native LOD bias");
        var all = levels.Concat(other).ToArray();
        Check(all.Distinct().Count() == 5 && all.All(p => p.GetComponent<LodProperties>() == null),
            "Derived levels must be independent leaves");
        Check(levels[2].components.Contains(marker) && other[1].components.Contains(marker),
            "Lost a shared source's non-LOD component");
        Check(authored.m_LodMeshes.SequenceEqual(new[] { first, second, shared }) &&
            !all.Intersect(authored.m_LodMeshes).Any(), "Source LOD references changed or escaped");
    }

    private void CheckDeclaredSlots()
    {
        var root = new RenderPrefab { name = "Authored tower" };
        var first = new RenderPrefab();
        var last = new RenderPrefab();
        var profile = new LodProperties(0.5f, -0.25f);
        var declared = new[] { first, root, last };
        RenderPrefab Copy(bool share = false)
        {
            var target = new RenderPrefab { ShareProfile = share };
            int reads = root.ProfileReads;
            var levels = BridgeLodSources.Declared(root);
            CopyLevelComponents(root, target, "tower", 3f, _profile, true, false, levels);
            Check(root.ProfileReads == reads + 1, "Source LOD declaration scanned more than once");
            return target;
        }

        Check(!Copy().Has<LodProperties>(), "Root-only mesh acquired a synthetic descriptor");
        root.components.Add(profile);
        foreach (var optional in new[] { null, Array.Empty<RenderPrefab>() })
        {
            profile.m_LodMeshes = optional!;
            var copy = Copy().GetComponent<LodProperties>()!;
            Check(!ReferenceEquals(copy, profile) && copy.Bias == profile.Bias &&
                copy.ShadowBias == profile.ShadowBias && (copy.m_LodMeshes?.Length ?? 0) == 0,
                "Optional empty source lost its private metadata");
        }
        int rejected = 0;
        foreach (var broken in new[] { null, new RenderPrefab { Destroyed = true } })
        for (int i = 0; i < declared.Length; i++)
        {
            var slots = profile.m_LodMeshes = declared.ToArray();
            slots[i] = broken!;
            try { Copy(); }
            catch (InvalidOperationException error) when (error.Message.Contains(root.name) &&
                error.Message.Contains($"LOD{i + 1}") && error.Message.Contains($"m_LodMeshes[{i}]"))
            { rejected++; }
            Check(ReferenceEquals(slots, profile.m_LodMeshes) && ReferenceEquals(slots[i], broken)
                && _calls.Count == 0, "A failed slot changed the prototype or started a partial chain");
        }
        Check(rejected == 6, "Missing or destroyed slot silently dropped");

        profile.m_LodMeshes = declared;
        try { Copy(share: true); }
        catch (InvalidOperationException error) when (error.Message.Contains("LodProperties"))
        { rejected++; }
        Check(rejected == 7 && _calls.Count == 0 && ReferenceEquals(profile.m_LodMeshes, declared),
            "An aliased descriptor could write into the prototype");

        var failure = new IOException("Synthetic child write failure");
        last.Failure = failure;
        var failed = new RenderPrefab();
        try { CopyLevelComponents(root, failed, "tower", 3f, _profile, true, false, BridgeLodSources.Declared(root)); }
        catch (IOException error) when (ReferenceEquals(error, failure)) { rejected++; }
        Check(rejected == 8 && ReferenceEquals(failed.GetComponent<LodProperties>()!.m_LodMeshes, declared)
            && declared.SequenceEqual(new[] { first, root, last }), "A child failure lost its cause or bound a partial chain");
        last.Failure = null;
        // The child's own list is irrelevant to its role in this chain.
        first.components.Add(new LodProperties(0, 0) { m_LodMeshes = new RenderPrefab[] { null! } });
        var retry = Copy().GetComponent<LodProperties>()!;
        Check(retry.m_LodMeshes.Length == 3 && !retry.m_LodMeshes.Intersect(declared).Any()
            && retry.m_LodMeshes.All(x => !x.Has<LodProperties>()), "A private retry traversed a child root");
        Console.WriteLine("PASS single source scan, whole-chain slot validation, isolated descriptors, optional roots, failure and retry");
    }

    private static void Main()
    {
        CheckGeometry(false, 3);
        CheckGeometry(false, 5);
        CheckGeometry(true, 5);
        new TowerFactory().CheckLevels();
        new TowerFactory().CheckDeclaredSlots();
        CheckSourceLevels();
        CheckMergeLevels();
        Console.WriteLine("PASS native model statistics and managed LOD ownership fixtures");
    }

    private static void CheckSourceLevels()
    {
        var root = new RenderPrefab { name = "Recorded column" };
        var first = new RenderPrefab();
        var second = new RenderPrefab();
        int rejected = 0;
        void Missing(Action read, string detail)
        {
            try { read(); }
            catch (InvalidOperationException error) when (error.Message.Contains(root.name) && error.Message.Contains(detail))
            { rejected++; return; }
            throw new InvalidOperationException("Expected a specific missing LOD diagnostic for " + detail);
        }
        Check(BridgeLodSources.SelectNative(root, 2) == root &&
            BridgeLodSources.Levels(root).SequenceEqual(new[] { root }), "Optional root-only level changed");
        Missing(() => _ = new BridgeLodSources(root), "LodProperties");
        Missing(() => BridgeLodSources.Levels(root, 2), "LodProperties");
        var profile = new LodProperties(1.25f, -0.5f) { m_LodMeshes = null! };
        root.components.Add(profile);
        var recorded = new BridgeLodSources(root);
        Check(ReferenceEquals(recorded.Profile, profile), "Authored metadata changed");
        Check(BridgeLodSources.SelectNative(root, 2) == root, "Native null list should reuse root");
        Missing(() => _ = recorded[0], "LOD1");
        profile.m_LodMeshes = Array.Empty<RenderPrefab>();
        Missing(() => BridgeLodSources.Levels(root, 1), "LOD1");
        Check(BridgeLodSources.SelectNative(root, 1) == root, "Native empty list should reuse root");
        profile.m_LodMeshes = new[] { first };
        Check(BridgeLodSources.Levels(root, 1).SequenceEqual(new[] { root, first }) &&
            BridgeLodSources.SelectNative(root, 2) == first, "A single native lower mesh was rejected");
        Missing(() => _ = recorded[1], "LOD2");
        Missing(() => BridgeLodSources.Levels(root, 2), "LOD2");
        profile.m_LodMeshes = new[] { first, null! };
        Missing(() => _ = recorded[1], "LOD2");
        Missing(() => BridgeLodSources.SelectNative(root, 2), "LOD2");
        Missing(() => BridgeLodSources.Levels(root, 2), "LOD2");
        Check(BridgeLodSources.SelectNative(root, 1) == first, "Unselected native slot changed the requested level");
        second.Destroyed = true;
        profile.m_LodMeshes[1] = second;
        Missing(() => _ = recorded[1], "LOD2");
        second.Destroyed = false;
        profile.m_LodMeshes = new[] { first, second, first };
        Check(recorded[0] == first && recorded[1] == second &&
            BridgeLodSources.Levels(root, 2).SequenceEqual(new[] { root, first, second, first }),
            "Lost an authored level, alias or order");
        var output = new[] { new RenderPrefab(), new RenderPrefab(), new RenderPrefab(), Clone(root),
            new RenderPrefab(), new RenderPrefab() };
        output[3].name = root.name;
        var mapping = new Dictionary<RenderPrefab, int> { [root] = 0, [first] = 1 };
        Missing(() => BridgeLodSources.BindOwned(root, mapping, output, 3), "source");
        Missing(() => BridgeLodSources.BindOwned(output[3], mapping, output, 3), "LOD2");
        Check(new BridgeLodSources(output[3])[0] == first, "Failed binding published part of the graph");
        mapping[second] = 2;
        output[5].Destroyed = true;
        Missing(() => BridgeLodSources.BindOwned(output[3], mapping, output, 3), "LOD2");
        output[5].Destroyed = false;
        var savedLevel = output[5];
        output[5] = second;
        Missing(() => BridgeLodSources.BindOwned(output[3], mapping, output, 3), "LOD2");
        output[5] = first;
        Missing(() => BridgeLodSources.BindOwned(output[3], mapping, output, 3), "LOD2");
        output[5] = savedLevel;
        Check(new BridgeLodSources(output[3])[0] == first, "Rejected private levels changed an earlier slot");
        BridgeLodSources.BindOwned(output[3], mapping, output, 3);
        Check(BridgeLodSources.Levels(output[3]).SequenceEqual(new[] { output[3], output[4], output[5], output[4] })
            && recorded[1] == second, "Owned groups or source references crossed");
        var copies = new Dictionary<RenderPrefab, RenderPrefab>();
        Missing(() => BridgeLodSources.CopyGraph(root, new(), source => source), "private sampling");
        Missing(() => BridgeLodSources.CopyGraph(root, new(), source =>
        {
            var copy = new RenderPrefab { ShareProfile = true, name = source.name };
            foreach (var item in source.components) copy.AddComponentFrom(item);
            return copy;
        }), "LodProperties");
        Check(recorded[0] == first && recorded[1] == second, "Sampling wrote into the authored LOD list");
        static RenderPrefab Clone(RenderPrefab source)
        {
            var copy = new RenderPrefab();
            foreach (var item in source.components) copy.AddComponentFrom(item);
            return copy;
        }
        var tail = second;
        for (int i = 0; i < 50000; i++)
        {
            var child = new RenderPrefab();
            tail.components.Add(new LodProperties(0, 0) { m_LodMeshes = new[] { child } });
            tail = child;
        }
        tail.components.Add(new LodProperties(0, 0) { m_LodMeshes = new[] { root } });
        var privateRoot = BridgeLodSources.CopyGraph(root, copies, Clone);
        Check(copies.Count == 50003 && new BridgeLodSources(copies[tail])[0] == privateRoot &&
            new BridgeLodSources(privateRoot)[2] == copies[first] && profile.m_LodMeshes[2] == first,
            "Sampling changed an alias, the source or a deep back-reference");
        profile.m_LodMeshes[1] = null!;
        Missing(() => BridgeLodSources.CopyGraph(root, new(), Clone), "LOD2");
        Console.WriteLine($"PASS {rejected} missing LOD cases, optional native levels, authored ordering and 50,000-level sampling graph");
    }

    private static void CheckMergeLevels()
    {
        var root = new RenderPrefab();
        var current = root;
        for (int i = 0; i < 50000; i++)
        {
            var child = new RenderPrefab();
            current.components.Add(new LodProperties(0, 0) { m_LodMeshes = new[] { child } });
            current = child;
        }
        var leaf = new RenderPrefab();
        current.components.Add(new LodProperties(0, 0) { m_LodMeshes = new[] { root, leaf, leaf } });
        var visited = new HashSet<RenderPrefab>();
        Check(CanMergeRender(root, visited) && visited.Count == 50002, "Deep or shared LOD traversal");
        leaf.components.Add(new EmissiveProperties());
        Check(!CanMergeRender(root, new()), "Missed non-mergeable sibling after a back edge");
        leaf.components.Clear();
        leaf.components.Add(new ProceduralAnimationProperties
        {
            m_Bones = new[] { new ProceduralAnimationProperties.BoneInfo(BoneType.Moving) }
        });
        Check(!CanMergeRender(root, new()), "Lost native motion requirement");
    }
}
