using BridgeBuilder.Systems;
using CS2Mods.Shared.Conversion;
using CS2Mods.Shared.Infrastructure;
using Game.Prefabs;
using Game.UI.InGame;
using Unity.Entities;

// Publication/menu regression only. No mesh generation, game launch, disk assets or real save data.
var world = new World();
var prefabs = world.GetOrCreateSystemManaged<PrefabSystem>();
var publisher = world.GetOrCreateSystemManaged<BridgePublicationSystem>();
var toolbar = world.GetOrCreateSystemManaged<ToolbarUISystem>();
var category = new UIGroupPrefab { name = "Roads" };
prefabs.AddOrUpdatePrefab(category);
prefabs.NativePass();
var original = Road("original road");
prefabs.AddOrUpdatePrefab(original);
prefabs.NativePass();
var first = Road("r-first");
var dependency = new PrefabBase { name = "bridge dependency" };
var report = new ExportReport();
var completions = 0;
var success = false;
Check(publisher.Publish(new[] { Node(first), Node(dependency, false), Node(dependency, false) }, report,
    ready => { completions++; success = ready; }), "queue first bridge");
Check(publisher.IsPending && completions == 0 && Entries() == 1, "assetInfo must not initialize or activate");
Check(prefabs.AddCalls.TakeLast(2).SequenceEqual(new[] { dependency, first }), "distinct dependencies before root");
Check(!publisher.Publish(new[] { Node(Road("overlap")) }, new ExportReport(), _ => { }), "reject overlapping publication");
prefabs.NativePass();
publisher.Update();
Check(success && completions == 1 && Entries() == 2, "complete once after native pipeline");
publisher.Update();
Check(completions == 1 && Entries() == 2, "repeated tick must not append UI entries");
Check(toolbar.AssetRefreshes == 1 && toolbar.CategoryRefreshes == 1, "refresh native cached list");

var second = Road("r-second");
Check(publisher.Publish(new[] { Node(second) }, new ExportReport(), ready => { Check(ready, "second ready"); completions++; }), "queue second");
prefabs.NativePass();
publisher.Update();
Check(Entries() == 3 && completions == 2, "one item each after consecutive creations");
Check(prefabs.Initializations[first] == 1 && prefabs.Initializations[second] == 1
    && prefabs.Initializations[original] == 1, "source road is not reinitialized");

var oldFirst = prefabs.EntityOf(first);
Check(publisher.Publish(new[] { Node(first) }, new ExportReport(), ready => { Check(ready, "updated ready"); completions++; }), "queue existing update");
publisher.Update();
Check(publisher.IsPending && completions == 2 && prefabs.EntityOf(first) == oldFirst, "wait for outer replacement pass");
prefabs.ApplyQueuedUpdates();
prefabs.NativePass();
publisher.Update();
Check(completions == 3 && Entries() == 3, "replace without duplicating menu or callback");

var updateFailedReport = new ExportReport();
var updateFailedReady = true;
publisher.Publish(new[] { Node(first) }, updateFailedReport, ready => updateFailedReady = ready);
publisher.Update();
publisher.Update(); // Simulate the outer update failing to replace the old entity.
Check(!publisher.IsPending && !updateFailedReady && updateFailedReport.Failures.Count == 0,
    "failed replacement must not block the request queue forever");
prefabs.ApplyQueuedUpdates();
prefabs.NativePass();

var broken = Road("missing network data");
var brokenReport = new ExportReport();
var brokenReady = true;
publisher.Publish(new[] { Node(broken) }, brokenReport, ready => brokenReady = ready);
// Native in-memory initialization results are trusted; do not inspect archetype completeness again.
publisher.Update();
Check(brokenReady && brokenReport.Failures.Count == 0, "trust native initialization without internal archetype validation");
prefabs.NativePass();

var duplicate = Road("duplicate menu member");
var duplicateReport = new ExportReport();
var duplicateReady = true;
publisher.Publish(new[] { Node(duplicate) }, duplicateReport, ready => duplicateReady = ready);
prefabs.NativePass();
var buffer = world.EntityManager.GetBuffer<UIGroupElement>(prefabs.EntityOf(category));
buffer.Add(new UIGroupElement { m_Prefab = prefabs.EntityOf(duplicate) });
publisher.Update();
Check(duplicateReady && duplicateReport.Failures.Count == 0, "trust native category membership without rescanning its result");

var rejected = Road("rejected assetInfo");
prefabs.Reject = rejected;
var rejectedCallback = false;
Game.SceneFlow.GameManager.instance.localizationManager = null;
var rejection = new ExportReport();
Check(publisher.Publish(new[] { Node(rejected) }, rejection, ready => {
    Check(!ready && !rejectedCallback, "unregistered bridge cannot activate");
    rejectedCallback = true;
}), "saved bridge queues metadata completion even when registration is unavailable");
publisher.Update();
Check(publisher.IsPending && !rejectedCallback, "wait for native locale service before committing");
Game.SceneFlow.GameManager.instance.localizationManager = new();
publisher.Update();
publisher.Update();
Check(rejectedCallback && !publisher.IsPending && rejection.FailedRoads == 0, "registration does not reverse persistence");

var commitFailure = new ExportReport();
var refreshes = toolbar.AssetRefreshes;
Check(publisher.Publish(new[] { Node(Road("uncommitted")) }, commitFailure, ready =>
{
    Check(ready, "native registration completed before commit failure");
    commitFailure.Failed("metadata", new IOException("busy"));
}), "queue commit failure");
prefabs.NativePass();
publisher.Update();
Check(commitFailure.FailedRoads == 1 && !publisher.IsPending && toolbar.AssetRefreshes == refreshes,
    "failed metadata commit must not refresh the success menu");

var staleCallbacks = 0;
var oldWorld = Road("publication pending at preload");
Check(publisher.Publish(new[] { Node(oldWorld) }, new ExportReport(), _ => staleCallbacks++), "queue before preload");
publisher.Preload();
prefabs.NativePass();
publisher.Update();
Check(!publisher.IsPending && staleCallbacks == 0, "old callback survived preload");
var newWorldReady = false;
Check(publisher.Publish(new[] { Node(Road("new world")) }, new ExportReport(), ready => newWorldReady = ready),
    "publication blocked after preload");
prefabs.NativePass();
publisher.Update();
Check(newWorldReady && staleCallbacks == 0, "new world publication escaped its lifecycle");

var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../.."));
var modSource = File.ReadAllText(Path.Combine(root, "src/BridgeBuilder/Mod.cs"));
var generationSource = string.Join("\n", Directory.GetFiles(Path.Combine(root, "src/BridgeBuilder/Systems"),
    "BridgeGenerationSystem*.cs").OrderBy(p => p).Select(File.ReadAllText));
Check(modSource.Contains("UpdateBefore<BridgeGenerationSystem>(SystemUpdatePhase.PrefabUpdate)")
    && modSource.Contains("UpdateAfter<BridgePublicationSystem, Game.Prefabs.UnlockSystem>(SystemUpdatePhase.MainLoop)"), "native scheduler completes initialization and unlock propagation before publication");
Check(!generationSource.Contains("WorldRegistration.Publish("), "do not re-enter synchronous shared publisher");
var composition = File.ReadAllText(Path.Combine(root, "src/BridgeBuilder/Systems/BridgeGenerationSystem.Composition.cs"));
Check(!composition.Contains("BridgeNativePresentation.Validate("), "normal creation must not repeat dependency validation");
var dependencySave = composition.IndexOf("if (!BridgeDependencyPersistence.Save(", StringComparison.Ordinal);
var publication = composition.IndexOf("return World.GetOrCreateSystemManaged<BridgePublicationSystem>().Publish(", StringComparison.Ordinal);
Check(dependencySave >= 0 && publication > dependencySave, "persistence completes before publication");
var saveGate = composition.Substring(dependencySave, publication - dependencySave);
Check(saveGate.Contains("throwOnFileError: true") && saveGate.Contains("report.Failed(exportName, new InvalidOperationException(") && saveGate.Contains("return false;"),
    "failed dependency save cannot reach publication");
Check(composition.IndexOf("preview.SetResult(", StringComparison.Ordinal) < dependencySave &&
    composition.Substring(composition.IndexOf("preview.SetResult(", StringComparison.Ordinal),
        dependencySave-composition.IndexOf("preview.SetResult(", StringComparison.Ordinal)).Contains("return true;"),
    "private preview returns before permanent persistence");
var migration = File.ReadAllText(Path.Combine(root, "src/BridgeBuilder/Runtime/Inspection/BridgePortableMigration.cs"));
Check(migration.Split("BridgeNativePresentation.Validate(").Length == 3,
    "both existing-asset migration validation paths remain independent");
Console.WriteLine("PASS creation source boundaries: save failure returns before publish, success has no second dependency traversal, preview remains private, both migration checks retained. Runtime publication tests use source-linked native API stand-ins.");
Console.WriteLine("PASS: publication ordering, one-time menu membership, consecutive creates, deferred updates and failure gating.");

NetPrefab Road(string name) => new()
{
    name = name,
    m_Sections = new object[] { new() },
    components = new() { new UIObject { m_Group = category } }
};
PrefabCloneNode Node(PrefabBase target, bool root = true) => new(target, root, true);
int Entries() => world.EntityManager.GetBuffer<UIGroupElement>(prefabs.EntityOf(category)).Length;
static void Check(bool condition, string message)
{
    if (!condition) throw new Exception("FAIL: " + message);
}
