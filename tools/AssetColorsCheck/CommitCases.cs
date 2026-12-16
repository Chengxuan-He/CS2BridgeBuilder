using BridgeBuilder.Runtime;
using BridgeBuilder.Systems;
using Colossal.IO.AssetDatabase;
using CS2Mods.Shared.Conversion;
using Game.Prefabs;
using Game.Rendering;
using UnityEngine;

internal static class CommitCases
{
    internal static void Run(ColorSet original, ColorSet selected, byte[] payload, Action<bool, string> check)
    {
        var storage = Directory.CreateTempSubdirectory("BridgePalette-");
        try
        {
            Application.persistentDataPath = Path.Combine(storage.FullName, "Game");
            string id = "b" + Guid.NewGuid();
            string owner = Path.Combine(Application.persistentDataPath, "ImportedData", id);
            Directory.CreateDirectory(owner);
            string FilePair(string name, byte[] bytes)
            {
                var path = Path.Combine(owner, name);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllBytes(path, bytes);
                File.WriteAllText(path + ".cid", Guid.NewGuid().ToString("N"));
                return path;
            }
            var root = new NetGeometryPrefab { name = id, asset = new() { path = FilePair("Bridge.Prefab", [42]) } };
            root.AddOrGetComponent<UIObject>().name = "GOViaduct";
            var main = new RenderPrefab { name = id + " GOArch-0-LOD0", asset = new() { path = FilePair("Arch.Prefab", [23]) } };
            var section = new NetSectionPrefab { m_SubSections = [], m_Pieces = [new() { m_Piece = main }] };
            root.AddOrGetComponent<OverheadNetSections>().m_Sections = [new() { m_Section = section }];
            var rootColors = BridgeAssetPalette.Set(root, original, original);
            BridgeAssetPalette.Set(main, original);
            var generated = new List<PrefabCloneNode>
            {
                new(new NetGeometryPrefab(), root, true, true, null),
                new(main, main, false, true, null)
            };
            var system = new BridgeGenerationSystem();
            system._prefabSystem.Items = [root];
            BridgeRuntimeRequest Queue()
            {
                BridgeRuntimeRequests.Pending = null;
                BridgeAppearanceState.Initialize(id, 1, id, 7, original, original);
                JsonUtility.Input = new BridgeAppearanceState.Edit { key = id, selection = 1, sequence = 1,
                    commit = true, reset = false, colors = BridgeAppearanceState.To(selected) };
                BridgeAppearanceState.Apply("fixture");
                return BridgeRuntimeRequests.Pending ?? throw new Exception("commit lost");
            }

            var request = Queue();
            BridgeAppearanceState.Clear();
            BridgeAppearanceState.Initialize(id, 1, id, 7, original, original);
            check(BridgeAppearanceState.Palette!.Value.Equals(selected),
                "reselection uses the pending edit before its native commit");
            section.m_SubSections = null!;
            system.Run(request);
            check(BridgeRuntimeRequests.Status == "" && BridgePrefabPersistence.Writes == 2 &&
                BridgeAssetPalette.Read(root, original).Equals(selected), "optional subsection array can disappear after selection");
            BridgeAssetPalette.Set(root, original, original);
            BridgeAssetPalette.Set(main, original);
            int count = BridgePrefabPersistence.Writes;
            request = Queue();
            BridgeAppearanceState.Clear();
            BridgeAppearanceState.Initialize(id, 1, id, 7, original, original);
            BridgeAppearanceState.RestoreFailedCommit(request.AppearanceRevision, original);
            check(BridgeAppearanceState.Palette!.Value.Equals(original),
                "rollback follows a reselected pending edit");
            request = Queue();
            BridgeAppearanceState.Clear();
            BridgeAppearanceState.Initialize(id, 1, id, 7, original, original);
            var newer = BridgeAppearanceState.To(BridgeAppearanceState.Palette!.Value);
            newer[1] = original.m_Channel1;
            JsonUtility.Input = new BridgeAppearanceState.Edit { key = id, selection = 1, sequence = 1,
                colors = newer, commit = false };
            BridgeAppearanceState.Apply("fixture");
            BridgeAppearanceState.RestoreFailedCommit(request.AppearanceRevision, original);
            check(BridgeAppearanceState.Palette!.Value.m_Channel0.Equals(selected.m_Channel0)
                && BridgeAppearanceState.Palette!.Value.m_Channel1.Equals(original.m_Channel1),
                "a newer secondary edit preserves the pending primary through a delayed failure");
            request = Queue();
            BridgeAppearanceState.Clear();
            BridgeAppearanceState.Initialize(id, 1, id, 7, original, original);
            rootColors.m_ColorVariations[1].m_Colors = [Color.white];
            system.Run(request);
            check(BridgeRuntimeRequests.Status == "AppearanceFailed" && BridgeAppearanceState.Channels == 0 &&
                BridgePrefabPersistence.Writes == count, "incomplete original cannot escape commit or write files");
            BridgeAssetPalette.Set(root, original, original);
            request = Queue();
            rootColors.m_ChannelsBinding[0].m_ChannelId = 3;
            BridgeAppearanceState.Initialize("next", 1, "", 7, original, original);
            system.Run(request);
            check(BridgeRuntimeRequests.Status == "AppearanceFailed" && BridgeAppearanceState.Palette!.Value.Equals(original)
                && BridgePrefabPersistence.Writes == count, "bad live channel leaves a newer selection intact");
            BridgeAssetPalette.Set(root, original, original);
            request = Queue();
            system._prefabSystem.Items = [];
            system.Run(request);
            check(BridgeRuntimeRequests.Status == "AppearanceFailed" && BridgePrefabPersistence.Writes == count,
                "owner disappeared after selection");
            system._prefabSystem.Items = [root];
            BridgeRuntimeRequests.Pending = null;
            section.m_SubSections = [new() { m_Section = null! }];
            system.Run(Queue());
            check(BridgeRuntimeRequests.Status == "AppearanceFailed" && BridgePrefabPersistence.Writes == count,
                "missing explicit child blocks a partial graph update");
            section.m_SubSections = null!;
            BridgeRuntimeRequests.Pending = null;
            BridgeAppearanceState.Initialize(id, 1, id, 7, original, original);
            foreach (var colors in new Color[][] { null!, [], [Color.white, Color.white, new(float.NaN, 0, 0)] })
            {
                JsonUtility.Input = new BridgeAppearanceState.Edit { key = id, selection = 1, sequence = 1, commit = true, colors = colors };
                BridgeAppearanceState.Apply("fixture");
                check(BridgeRuntimeRequests.Pending == null && BridgeAppearanceState.Palette!.Value.Equals(original),
                    "missing, short and non-finite picker data leave the draft unchanged");
            }

            SurfaceAsset Surface(string name)
            {
                var result = new SurfaceAsset { path = FilePair(name, payload) };
                for (int i = 0; i < 3; i++) result.vectors["_BridgeBuilderPalette" + i] = original[i];
                return result;
            }
            var first = Surface("First.Surface");
            var last = Surface("Last.Surface");
            void Prepare() => BridgeAssetAppearance.Prepare(root, "GOViaduct", selected, generated,
                surface => ReferenceEquals(surface, first) || ReferenceEquals(surface, last));
            main.surfaceAssets = [first, last];
            File.WriteAllBytes(last.path, payload[..^1]);
            try { Prepare(); throw new Exception("truncated tail accepted"); }
            catch (InvalidDataException) { }
            check(File.ReadAllBytes(first.path).SequenceEqual(payload) && BridgeAssetPalette.Read(root, selected).Equals(original),
                "all descriptors read before prepare mutates any slot");
            File.WriteAllBytes(last.path, payload);
            last.FailOnce = true;
            try { Prepare(); throw new Exception("failure lost"); }
            catch (IOException) { }
            check(File.ReadAllBytes(first.path).SequenceEqual(payload) && File.ReadAllBytes(last.path).SequenceEqual(payload)
                && BridgeAssetPalette.Read(root, selected).Equals(original) && first.vectors["_BridgeBuilderPalette0"].x == original[0].r,
                "preparation rollback restores generated surfaces and clones");
            last.vectors.Remove("_BridgeBuilderPalette1");
            system.Run(Queue());
            check(BridgeRuntimeRequests.Status == "AppearanceFailed" && BridgePrefabPersistence.Writes == count &&
                BridgeAppearanceState.Palette!.Value.Equals(original), "missing live vector blocks native save");
            last.vectors["_BridgeBuilderPalette1"] = original[1];
            last.FailOnce = true;
            byte[] prior = File.ReadAllBytes(root.asset.path);
            system.Run(Queue());
            check(BridgeRuntimeRequests.Status == "AppearanceFailed" && BridgePrefabPersistence.Writes == count + 2
                && File.ReadAllBytes(root.asset.path).SequenceEqual(prior) && File.ReadAllBytes(first.path).SequenceEqual(payload)
                && File.ReadAllBytes(last.path).SequenceEqual(payload) && BridgeAssetPalette.Read(root, selected).Equals(original)
                && first.vectors["_BridgeBuilderPalette0"].x == original[0].r, "late refresh failure restores files and native colors");
            count = BridgePrefabPersistence.Writes;
            var outside = Path.Combine(Application.persistentDataPath, "ImportedData", "b" + Guid.NewGuid(), id + ".Surface");
            Directory.CreateDirectory(Path.GetDirectoryName(outside)!);
            File.WriteAllBytes(outside, payload);
            File.WriteAllText(outside + ".cid", Guid.NewGuid().ToString("N"));
            last.path = outside;
            system.Run(Queue());
            check(BridgeRuntimeRequests.Status == "AppearanceFailed" && BridgePrefabPersistence.Writes == count &&
                File.ReadAllBytes(outside).SequenceEqual(payload), "another owner's matching filename cannot authorize a write");

            var dependency = Surface(Path.Combine("Dependencies", "shared.Surface"));
            main.surfaceAssets = [dependency];
            system.Run(Queue());
            check(BridgeRuntimeRequests.Status == "AppearanceFailed" && BridgePrefabPersistence.Writes == count &&
                File.ReadAllBytes(dependency.path).SequenceEqual(payload),
                "a dependency copy inside the bridge directory remains read-only");
            var originalPath = main.asset.path;
            main.asset.path = FilePair(Path.Combine("Dependencies", "shared.Prefab"), [3]);
            main.surfaceAssets = [];
            system.Run(Queue());
            check(BridgeRuntimeRequests.Status == "AppearanceFailed" && BridgePrefabPersistence.Writes == count &&
                File.ReadAllBytes(main.asset.path).SequenceEqual(new byte[] { 3 }),
                "a dependency prefab inside the bridge directory remains read-only");
            main.asset.path = originalPath;

            var ownColors = main.GetComponent<ColorProperties>();
            var sharedColors = BridgeAssetPalette.Set(new RenderPrefab(), original);
            var originalVariations = sharedColors.m_ColorVariations;
            main.BorrowColors(sharedColors);
            try { Prepare(); throw new Exception("borrowed colors accepted"); }
            catch (InvalidDataException) { }
            check(ReferenceEquals(sharedColors.m_ColorVariations, originalVariations) &&
                BridgeAssetPalette.Read(root, selected).Equals(original),
                "a generated render cannot update another prefab's ColorProperties");
            system.Run(Queue());
            check(BridgeRuntimeRequests.Status == "AppearanceFailed" && BridgePrefabPersistence.Writes == count &&
                ReferenceEquals(sharedColors.m_ColorVariations, originalVariations),
                "a live refresh cannot update another prefab's ColorProperties");
            main.BorrowColors(ownColors);

            // Both renders pass the old name test. Only the identity in the private
            // node set is eligible, including across LOD links.
            var borrowed = new RenderPrefab { name = main.name, surfaceAssets = [last] };
            var existing = new RenderPrefab { name = id + " GOArch-LOD1" };
            var privateLod = new RenderPrefab { name = id + " GOArch-LOD2" };
            generated.Add(new(existing, existing, false, false, null));
            generated.Add(new(privateLod, privateLod, false, true, null));
            borrowed.AddOrGetComponent<LodProperties>().m_LodMeshes = [existing, privateLod];
            section.m_Pieces = [new() { m_Piece = borrowed }];
            Prepare();
            check(!borrowed.Has<ColorProperties>() && !existing.Has<ColorProperties>() &&
                !privateLod.Has<ColorProperties>() && BridgeAssetPalette.Read(root, selected).Equals(original),
                "a borrowed same-name principal does not authorize any edits");
            section.m_Pieces = [new() { m_Piece = main }, new() { m_Piece = borrowed }];
            var shared = Surface("Shared.Surface");
            main.surfaceAssets = [first, dependency, shared];
            Prepare();
            check(BridgeAssetAppearance.Matches(main, selected) && privateLod.Has<ColorProperties>() &&
                !borrowed.Has<ColorProperties>() && !existing.Has<ColorProperties>(),
                "only scheduled renders receive the owner palette");
            check(File.ReadAllBytes(shared.path).SequenceEqual(payload) &&
                File.ReadAllBytes(dependency.path).SequenceEqual(payload) &&
                File.ReadAllBytes(outside).SequenceEqual(payload) &&
                shared.vectors["_BridgeBuilderPalette0"].x == original[0].r &&
                !File.ReadAllBytes(first.path).SequenceEqual(payload),
                "mixed slots patch only the surface created for this run");
            generated.RemoveAt(0);
            try { Prepare(); throw new Exception("borrowed root accepted"); }
            catch (InvalidOperationException) { check(true, "an unrelated root cannot be edited"); }

            var head = section;
            for (int depth = 0; depth < 50000; depth++)
                head = new NetSectionPrefab { m_SubSections = [new() { m_Section = head }] };
            section.m_SubSections = [new() { m_Section = head }];
            root.GetComponent<OverheadNetSections>().m_Sections = [new() { m_Section = head }];
            privateLod.AddOrGetComponent<LodProperties>().m_LodMeshes = [borrowed];
            var deep = BridgeAppearanceProfile.Read(root, "GOViaduct");
            check(deep != null && deep.Renders.SetEquals([main, borrowed, existing, privateLod]),
                "deep section chain and shared LOD cycles visit each render once");
        }
        finally { storage.Delete(true); }
    }
}
