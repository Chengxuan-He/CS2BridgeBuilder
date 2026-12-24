using BridgeBuilder;
using BridgeBuilder.Bridges;
using BridgeBuilder.Runtime;
using Game.Prefabs;
using Unity.Entities;

var count = 0;
void Check(bool ok, string label) { if (!ok) throw new Exception(label); count++; Console.WriteLine("PASS " + label); }
var manager = new EntityManager();
var prefabs = new PrefabSystem();
Entity Add(int id, PrefabBase p, bool locked, params UnlockRequirement[] requirements)
{
    var e = new Entity(id); prefabs.All[e] = p; manager.All[e] = new() { Locked = locked, Requirements = requirements }; return e;
}
UnlockRequirement Edge(Entity e, int flags = 1) => new() { m_Prefab = e, m_Flags = (UnlockFlags)flags };
var milestone = Add(1, new PrefabBase { name = "Milestone" }, true, Edge(new(1)));
var devA = Add(2, new PrefabBase { name = "DevA" }, true, Edge(new(2)));
var devB = Add(3, new PrefabBase { name = "DevB" }, false, Edge(new(3)));
var intermediate = Add(4, new NetGeometryPrefab { name = "OtherExternalNetwork" }, false, Edge(devA, 2), Edge(devB, 2));
var donor = new NetGeometryPrefab { name = "ExternalBridgeDonor" };
var root = Add(5, donor, false, Edge(milestone), Edge(intermediate));
Check(BridgeUnlockSnapshot.Capture(donor, prefabs, manager, out var rule), "capture original native AND/OR graph");
bool? Eval() => rule.Evaluate(id => BridgeUnlockSnapshot.IsUnlocked(id, prefabs, manager));
Check(Eval() == false, "do not copy donor's current unlocked state");
prefabs.ClearedSlots.Add(prefabs.All[milestone]);
Check(!BridgeUnlockSnapshot.Capture(donor, prefabs, manager, out _),
    "resolved native entity index with a cleared prefab slot defers snapshot capture");
Check(Eval() == null, "resolved progression identity with a cleared prefab slot defers evaluation");
prefabs.ClearedSlots.Clear();
manager.All[milestone].Locked = false;
Check(Eval() == true, "milestone and alternative development unlock");
manager.All[devB].Locked = true;
Check(Eval() == false, "both OR alternatives locked");
manager.All[devA].Locked = false;
Check(Eval() == true, "second OR alternative unlock");
prefabs.All.Remove(intermediate); prefabs.All.Remove(root);
Check(Eval() == true, "snapshot independent after deleting donor and intermediate network");
Check(!System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(Encode(rule).Substring(BridgeInspectionUnlock.Prefix.Length))).Contains("External"), "no external network identity retained");
var portable = new NetGeometryPrefab { name = "b12345678-1234-1234-1234-123456789abc" };
portable.AddComponent<ManualUnlockable>();
var lower = new NetGeometryPrefab { name = portable.name + "_Lower" };
lower.AddComponent<ManualUnlockable>();
portable.AddComponent<AuxiliaryNets>().m_AuxiliaryNets = new[] { new AuxiliaryNetInfo { m_Prefab = lower } };
var nativeGroups = new List<PrefabBase>();
var untouchedLower = lower.AddComponent<Unlockable>();
untouchedLower.m_IgnoreDependencies = true;
var isolated = new List<PrefabBase>();
Check(BridgeNativeUnlock.Apply(portable, rule, prefabs, isolated, out var isolatedError), isolatedError);
Check(ReferenceEquals(lower.GetComponent<Unlockable>(), untouchedLower), "individual migration preserves sibling unlock component");
var borrowed = new NetGeometryPrefab { name = lower.name, isBuiltin = true };
var borrowedManual = borrowed.AddComponent<ManualUnlockable>();
var borrowedGate = borrowed.AddComponent<Unlockable>();
var borrowedAll = borrowedGate.m_RequireAll = [prefabs.All[milestone]];
var borrowedComponents = borrowed.components;
var external = new NetGeometryPrefab { name = "third-party road" };
var links = portable.GetComponent<AuxiliaryNets>()!;
var originalLinks = links.m_AuxiliaryNets;
links.m_AuxiliaryNets = [new() { m_Prefab = borrowed }, new() { m_Prefab = external },
    originalLinks[0], originalLinks[0], new() { m_Prefab = portable }];
Check(BridgeNativeUnlock.Apply(portable, rule, prefabs, nativeGroups, out var nativeError), nativeError);
Check(ReferenceEquals(lower.GetComponent<Unlockable>(), untouchedLower), "root snapshot never follows auxiliary links");
var rootSnapshot = portable.GetComponent<Unlockable>()!;
BridgeNativeUnlock.ApplyOwnedAuxiliaries(portable, new HashSet<PrefabBase> { portable, lower });
Check(ReferenceEquals(borrowed.components, borrowedComponents) && borrowedComponents.Count == 2 &&
    borrowedComponents[0] == borrowedManual && borrowedComponents[1] == borrowedGate &&
    borrowedGate.m_RequireAll == borrowedAll && borrowedAll.Single() == prefabs.All[milestone] &&
    !borrowedGate.m_IgnoreDependencies && external.components.Count == 0,
    "inherited builtin and third-party auxiliary networks retain their original components and gates");
Check(portable.GetComponent<Unlockable>() == rootSnapshot && lower.GetComponent<Unlockable>() is { } ownedGate &&
    ownedGate != untouchedLower && ownedGate != rootSnapshot && ownedGate.m_RequireAll != rootSnapshot.m_RequireAll,
    "owned deck receives an independent gate despite repeated, same-name and self links");
links.m_AuxiliaryNets = originalLinks;
bool Native(PrefabBase p)
{
    if (p.GetComponent<Unlockable>() is not { } gate)
        return prefabs.TryGetEntity(p, out var e) && !manager.All[e].Locked;
    return gate.m_RequireAll!.All(Native) && (gate.m_RequireAny!.Length == 0 || gate.m_RequireAny.Any(Native));
}
for (var bits = 0; bits < 8; bits++)
{
    manager.All[milestone].Locked = (bits & 1) != 0;
    manager.All[devA].Locked = (bits & 2) != 0;
    manager.All[devB].Locked = (bits & 4) != 0;
    Check(Native(portable) == Eval() && Native(lower) == Eval(), "native-only AND/OR truth table " + bits);
    Check(BridgeNativeUnlock.Evaluate(portable, prefabs, manager) == Eval()
        && BridgeNativeUnlock.Evaluate(lower, prefabs, manager) == Eval(),
        "immediate build evaluates persisted conditions before new group state settles " + bits);
}
Check(portable.GetComponent<ManualUnlockable>() == null && lower.GetComponent<ManualUnlockable>() == null
    && nativeGroups.All(g => g.GetType() == typeof(AssetPackPrefab) && g.name.Contains(portable.name)),
    "native gates remove manual manager dependency; private groups retain bridge UUID");
var topEntity = Add(801, portable, true);
var lowerEntity = Add(802, lower, true);
var metadata = portable.AddComponent<UIObject>();
string Identity(string owner, bool pending = false) =>
    BridgeAssetMetadata.Encode(new BridgeAssetInfo(owner, "Bridge", "Upper", "Lower", "test", "now", pending));
var setting = new TestSetting();
Mod.Setting = setting;
bool? CanBuild(bool bypass, EntityManager city)
{
    setting.RemoveDevelopmentRestrictions = bypass;
    return BridgeUnlockPolicy.TryPrepareBuild(portable, prefabs, city, out var locked) ? !locked : null;
}
Check(CanBuild(true, manager) == null, "UUID-shaped network without bridge metadata cannot bypass progression");
metadata.name = Identity(BridgeAssetInfo.NewPrefabName());
Check(CanBuild(true, manager) == null, "another bridge's metadata cannot make this network eligible");
metadata.name = Identity(portable.name, pending: true);
Check(CanBuild(true, manager) == null, "pending publication is not eligible");
metadata.name = Identity(portable.name);
var carriedAbove = new NetGeometryPrefab { name = portable.name + "_Upper" };
var ordinaryRoad = new NetGeometryPrefab { name = "ordinary road" };
BridgeDeferredRemoval.Hidden.UnionWith(new[] { portable, lower, carriedAbove });
foreach (var deleted in BridgeDeferredRemoval.Hidden.Cast<NetGeometryPrefab>())
{
    Check(BridgeUnlockPolicy.PlacementBlocked(deleted), "management and create-and-build refuse a retained deleted registration");
    foreach (var bypass in new[]{false, true})
    foreach (var originalLock in new[]{false, true})
    {
        setting.RemoveDevelopmentRestrictions = bypass;
        Check(BridgeUnlockPolicy.ToolbarLocked(deleted, prefabs, manager, originalLock, true),
            "deletion wins over both native lock states and either placement setting");
    }
}
var beforeRead = BridgeDeferredRemoval.Reads;
Check(!BridgeUnlockPolicy.ToolbarLocked(ordinaryRoad, prefabs, manager, false, true)
    && !BridgeUnlockPolicy.ToolbarLocked(borrowed, prefabs, manager, false, true)
    && BridgeDeferredRemoval.Reads == beforeRead, "ordinary and builtin roads skip the deletion lookup");
var watch = new BridgePlacementWatch();
var toolbar = new Game.UI.InGame.ToolbarUISystem();
var tools = new Game.Tools.ToolSystem { activePrefab = portable };
watch.Attach(tools);
watch.Attach(tools);
watch.Check(toolbar);
Check(tools.activePrefab == null && toolbar.Clears == 1, "preselected hidden bridge released on attachment");
tools.ActivatePrefabTool(lower);
tools.ActivatePrefabTool(ordinaryRoad);
watch.Check(toolbar);
Check(tools.activePrefab == ordinaryRoad && toolbar.Clears == 1, "late callback preserves a newer ordinary road selection");
beforeRead = BridgeDeferredRemoval.Reads;
for (int i = 0; i < 30; i++) watch.Check(toolbar);
Check(BridgeDeferredRemoval.Reads == beforeRead, "idle toolbar performs no deletion reads");
tools.ActivatePrefabTool(carriedAbove);
Check(tools.activePrefab == carriedAbove, "selection callback does not re-enter the native setter");
watch.Check(null);
Check(tools.activePrefab == null, "stale editor selection cleared without an in-game toolbar");
toolbar.Fail = true;
tools.ActivatePrefabTool(portable);
try { watch.Check(toolbar); throw new Exception("expected toolbar failure"); }
catch (InvalidOperationException) { }
Check(tools.activePrefab == null, "toolbar failure cannot keep a hidden bridge active");
watch.Attach(null);
Check(tools.EventToolChanged == null && tools.EventPrefabChanged == null && !watch.Dirty,
    "world transition detaches both callbacks without duplicates");
BridgeDeferredRemoval.Hidden.Clear();
Check(!BridgeUnlockPolicy.PlacementBlocked(portable)
    && !BridgeUnlockPolicy.ToolbarLocked(portable, prefabs, manager, false, false),
    "refused deletion immediately restores native availability");
setting.RemoveDevelopmentRestrictions = false;
Check(BridgeUnlockPolicy.ToolbarLocked(portable, prefabs, manager, true, true)
    && !BridgeUnlockPolicy.ToolbarLocked(portable, prefabs, manager, false, true),
    "visible bridges retain exact native toolbar locks with the option off");
setting.RemoveDevelopmentRestrictions = true;
Check(!BridgeUnlockPolicy.ToolbarLocked(portable, prefabs, manager, true, true)
    && BridgeUnlockPolicy.ToolbarLocked(portable, prefabs, manager, true, false),
    "visible bridges honor the placement override only when available");
Check(CanBuild(false, manager) == false && CanBuild(true, manager) == true,
    "temporary placement permission works for a normally locked bridge");
Check(manager.All[topEntity].Locked && manager.All[lowerEntity].Locked && manager.All[milestone].Locked
    && manager.All[devA].Locked && manager.All[devB].Locked && Native(portable) == false,
    "saving while enabled sees original root, deck, native rule and development states");
Check(CanBuild(false, manager) == false && CanBuild(true, manager) == true && CanBuild(false, manager) == false,
    "repeatedly disabling the option restores the current lock without waiting for a simulation tick");
var nextCity = new EntityManager();
foreach (var item in manager.All)
    nextCity.All[item.Key] = new State { Locked = item.Value.Locked, Requirements = item.Value.Requirements };
manager.All[topEntity].Locked = manager.All[lowerEntity].Locked = false;
Check(CanBuild(true, manager) == true && CanBuild(false, manager) == true
    && !manager.All[topEntity].Locked && !manager.All[lowerEntity].Locked,
    "previously unlocked networks keep their native progress even with unsatisfied original conditions");
var freeAux = new NetGeometryPrefab { name = "shared native auxiliary", isBuiltin = true };
var freeEntity = Add(803, freeAux, false);
var freeState = manager.All[freeEntity];
links.m_AuxiliaryNets = [originalLinks[0], new() { m_Prefab = freeAux }];
Check(CanBuild(true, manager) == null, "missing shared gate cannot bypass native lock data");
freeState.Requirements = [Edge(milestone)];
freeState.Locked = true;
Check(CanBuild(false, manager) == false && CanBuild(true, manager) == true && freeState.Locked,
    "implicit service dependency respects progression and read-only local bypass");
freeState.Requirements = [Edge(Add(804, new PrefabBase { name = "Transport" }, false))];
Check(CanBuild(false, manager) == true, "available transport service permits auxiliary waterway");
freeState.Requirements = [Edge(new(999999))];
Check(CanBuild(true, manager) == null, "missing implicit service entity defers activation");
freeState.Locked = false;
freeState.Requirements = [Edge(milestone)];
Check(CanBuild(false, manager) == true, "native unlocked waterway stays available");
freeState.HasLocked = false;
Check(CanBuild(true, manager) == null, "an orphaned native requirements buffer still prevents placement");
freeState.Requirements = null;
Check(CanBuild(false, manager) == true && freeAux.components.Count == 0,
    "initialized builtin network without a gate stays available without adding components");
freeState.Created = true;
Check(CanBuild(true, manager) == null, "uninitialized shared network cannot qualify as gate-free");
freeState.Created = false;
prefabs.ClearedSlots.Add(freeAux);
Check(CanBuild(true, manager) == null, "cleared shared network slot cannot qualify as gate-free");
prefabs.ClearedSlots.Clear();
freeAux.isBuiltin = false;
Check(CanBuild(true, manager) == null, "unproven ownership does not permit a missing unlock snapshot");
freeAux.asset = new() { path = "other-provider/road.prefab" };
Check(CanBuild(false, manager) == true, "registered external asset with no gate stays available");
freeAux.asset.path = "ImportedData/old-layout/" + portable.name + "_Upper.Prefab";
Check(CanBuild(true, manager) == null, "historical owner path still requires an independent unlock gate");
freeAux.asset.path = "other-provider/road.prefab";
freeAux.name = portable.name + "_Lower";
Check(CanBuild(true, manager) == null, "owned auxiliary name still requires an independent unlock gate");
links.m_AuxiliaryNets = originalLinks;
Check(CanBuild(false, nextCity) == false && CanBuild(true, nextCity) == true,
    "another city reusing the same entity indices reads only its own progression");
nextCity.All[milestone].Locked = nextCity.All[devB].Locked = false;
Check(CanBuild(false, nextCity) == true && nextCity.All[topEntity].Locked && nextCity.All[lowerEntity].Locked,
    "progress while enabled permits placement and leaves permanent unlocking to the native system");
nextCity.All[devB].Locked = true;
nextCity.All.Remove(lowerEntity);
Check(CanBuild(true, nextCity) == null && nextCity.All[topEntity].Locked,
    "missing auxiliary network remains unavailable during a temporary override");
manager.All[topEntity].Locked = manager.All[lowerEntity].Locked = true;
var lowerGate = lower.GetComponent<Unlockable>()!;
var previousRules = lowerGate.m_RequireAll;
lowerGate.m_RequireAll = new PrefabBase[] { null! };
Check(BridgeNativeUnlock.Evaluate(lower, prefabs, manager) == null && CanBuild(true, manager) == null,
    "missing auxiliary requirement cannot be bypassed");
lowerGate.m_RequireAll = previousRules;
prefabs.All.Remove(milestone);
Check(CanBuild(true, manager) == null && manager.All[topEntity].Locked && manager.All[lowerEntity].Locked,
    "unavailable progression leaf cannot be bypassed or written back as unlocked");
Mod.Setting = null;
Check(Eval() == null, "missing progression leaf defers, not unlocks");
Check(BridgeNativeUnlock.Evaluate(portable, prefabs, manager) == null, "missing native leaf is not reported as locked");
var duplicateEmpty = new BridgeUnlockExpression { Kind = 0,
    Flags = new byte[] {1,1}, Children = new[] { new BridgeUnlockExpression(), new BridgeUnlockExpression() } };
var compactRoot = new NetGeometryPrefab { name = "Compact" };
var compactGroups = new List<PrefabBase>();
Check(BridgeNativeUnlock.Apply(compactRoot, duplicateEmpty, prefabs, compactGroups, out var compactError), compactError);
Check(compactGroups.Count == 1 && compactRoot.GetComponent<Unlockable>()!.m_RequireAll!.Length == 1,
    "identical nested groups share one node and outer group is stored directly on network");
Check(BridgeNativeUnlock.Evaluate(compactRoot,prefabs,manager) == true, "compaction preserves empty-group truth");
var leafRoot = new NetGeometryPrefab { name = "LeafRoot" };
var leafGroups = new List<PrefabBase>();
Check(BridgeUnlockSnapshot.Capture(prefabs.All[devA], prefabs, manager, out var leafRule)
    && BridgeNativeUnlock.Apply(leafRoot, leafRule, prefabs, leafGroups, out _)
    && leafGroups.Count == 0 && leafRoot.GetComponent<Unlockable>()!.m_RequireAll!.Single() == prefabs.All[devA],
    "a single native progression leaf stays a reference and never becomes a private generated group");
var nativeCycle = new NetGeometryPrefab();
var cycleGate = nativeCycle.AddComponent<Unlockable>();
cycleGate.m_IgnoreDependencies = true;
cycleGate.m_RequireAll = new[] { nativeCycle };
Check(BridgeNativeUnlock.Evaluate(nativeCycle, prefabs, manager) == null, "cyclic native gates defer safely");
var emptyGate = new NetGeometryPrefab();
emptyGate.AddComponent<Unlockable>().m_IgnoreDependencies = true;
Check(BridgeNativeUnlock.Evaluate(emptyGate, prefabs, manager) == true, "empty native gate needs no unlock tick");
var cyclic = new NetGeometryPrefab { name = "Cycle" };
Add(6, cyclic, true, Edge(new(7))); Add(7, new PrefabBase { name = "Cycle2" }, true, Edge(new(6)));
Check(!BridgeUnlockSnapshot.Capture(cyclic, prefabs, manager, out _), "cycles fail closed");
var manual = new NetGeometryPrefab { name = "ManualNetwork" };
Add(8, manual, true, Edge(new(8)));
Check(!BridgeUnlockSnapshot.Capture(manual, prefabs, manager, out _), "unsupported manually unlocked network not retained as a leaf");
var early = new NetGeometryPrefab { name = "NotInitialized" };
var e9 = Add(9, early, true); manager.All[e9].Created = true;
Check(!BridgeUnlockSnapshot.Capture(early, prefabs, manager, out _), "wait for native initialization");
manager.All[e9].Created = false; manager.All[e9].Requirements = null;
Check(!BridgeUnlockSnapshot.Capture(early, prefabs, manager, out _), "missing native buffer fails closed");
manager.All[e9].HasLocked = false;
Check(BridgeUnlockSnapshot.Capture(early, prefabs, manager, out var free) && free.Evaluate(_ => null) == true, "native non-unlockable dependency");
var loaded = new NetGeometryPrefab { name = "Legacy" };
loaded.AddComponent<ManualUnlockable>().name = Encode(new BridgeUnlockExpression { Kind = 2, Identity = "CID:" + new string('a', 32) });
Check(!BridgeInspectionUnlock.Read(loaded, prefabs, manager, out _), "unavailable deferred prototype is not eagerly loaded");
BridgeStartupRecovery.Retired.Add("b7dff25d3-cf93-4466-9c26-d5aa3be39f3e");
BridgeStartupRecovery.Stop();
Check(BridgeStartupRecovery.Retired.Count == 0, "mod disposal clears only session retirement identities");
var explicitLeaf = new PrefabBase { name = "RecordedExplicitLeaf" };
var implicitLeaf = new PrefabBase { name = "RecordedImplicitLeaf" };
var alternateLeaf = new PrefabBase { name = "RecordedAlternateLeaf" };
var eExplicit = Add(901, explicitLeaf, false, Edge(new(901)));
var eImplicit = Add(902, implicitLeaf, true, Edge(new(902)));
var eAlternate = Add(903, alternateLeaf, false, Edge(new(903)));
var nonUnlockable = new PrefabBase { name = "NativeGeometryResource" };
prefabs.NotUnlockable.Add(nonUnlockable);
Check(BridgeUnlockSnapshot.CaptureRequirements(new[] { implicitLeaf, nonUnlockable },
    new[] { explicitLeaf }, new[] { alternateLeaf }, false, prefabs, manager, out var recordedRule),
    "capture recorded requirements without an original network Prefab");
Check(recordedRule.Flags.SequenceEqual(new byte[] { 1, 1, 2 }),
    "retain implicit AND, explicit AND and explicit OR flags; skip non-unlockable resources");
Check(recordedRule.Evaluate(id => BridgeUnlockSnapshot.IsUnlocked(id, prefabs, manager)) == false,
    "implicit native dependency remains locked even when explicit requirements are unlocked");
manager.All[eImplicit].Locked = false;
Check(recordedRule.Evaluate(id => BridgeUnlockSnapshot.IsUnlocked(id, prefabs, manager)) == true,
    "recorded snapshot follows native progression instead of creation-time state");
manager.All[eImplicit].Locked = true;
Check(BridgeUnlockSnapshot.CaptureRequirements(new[] { implicitLeaf }, new[] { explicitLeaf },
    new[] { alternateLeaf }, true, prefabs, manager, out var ignoredRule) &&
    ignoredRule.Evaluate(id => BridgeUnlockSnapshot.IsUnlocked(id, prefabs, manager)) == true,
    "native ignore-dependencies flag omits only implicit requirements");
manager.All[eAlternate].Locked = true;
Check(ignoredRule.Evaluate(id => BridgeUnlockSnapshot.IsUnlocked(id, prefabs, manager)) == false,
    "ignore-dependencies does not discard the explicit OR gate");
Check(!BridgeUnlockSnapshot.CaptureRequirements(Array.Empty<PrefabBase>(),
    new[] { new PrefabBase { name = "MissingProgression" } }, Array.Empty<PrefabBase>(),
    false, prefabs, manager, out _), "unavailable recorded unlock requirement fails capture");
Check(recordedRule.Children.Length == 3 && ignoredRule.Children.Length == 2,
    "separate reconstructed bridges retain independent rule arrays");

// GO retains the selected network's ordinary native gate (ignoreDependencies=false).
// At the old PrefabUpdate callback its initialized entity still carried Created; taking a
// portable snapshot incorrectly returned null. Availability must use the native buffer.
var carried = new NetGeometryPrefab { name = "CarriedNativeGate" };
carried.AddComponent<Unlockable>();
var carriedEntity = Add(910, carried, true, Edge(eExplicit), Edge(eImplicit, 2), Edge(eAlternate, 2));
manager.All[carriedEntity].Created = true;
Check(!BridgeUnlockSnapshot.Capture(carried, prefabs, manager, out _),
    "persistence still refuses a newly created source snapshot");
for (var bits = 0; bits < 8; bits++)
{
    manager.All[eExplicit].Locked = (bits & 1) != 0;
    manager.All[eImplicit].Locked = (bits & 2) != 0;
    manager.All[eAlternate].Locked = (bits & 4) != 0;
    var expected = (bits & 1) == 0 && ((bits & 2) == 0 || (bits & 4) == 0);
    Check(BridgeNativeUnlock.Evaluate(carried, prefabs, manager) == expected,
        "initialized carried gate follows native AND/OR state despite Created marker " + bits);
}
manager.All[carriedEntity].Requirements = new[] { Edge(carriedEntity) };
Check(BridgeNativeUnlock.Evaluate(carried, prefabs, manager) == false,
    "native locked self requirement is locked, not unavailable or forcibly unlocked");
manager.All[carriedEntity].Requirements = new[] { Edge(new Entity(6)) };
Check(BridgeNativeUnlock.Evaluate(carried, prefabs, manager) == false,
    "native cyclic dependency remains locked without recursively snapshotting the cycle");
manager.All[carriedEntity].Requirements = new[] { Edge(new Entity(99999)) };
Check(BridgeNativeUnlock.Evaluate(carried, prefabs, manager) == null,
    "missing native requirement entity remains a readiness failure");
manager.All[carriedEntity].Requirements = null;
Check(BridgeNativeUnlock.Evaluate(carried, prefabs, manager) == null,
    "absent initialized native buffer remains a readiness failure");
manager.All[carriedEntity].Requirements = Array.Empty<UnlockRequirement>();
Check(BridgeNativeUnlock.Evaluate(carried, prefabs, manager) == true,
    "initialized empty native requirement buffer matches native unlocked result");
var historicalGate = new NetGeometryPrefab { name = "PublishedManualFixture" };
historicalGate.AddComponent<ManualUnlockable>().name=Encode(recordedRule);
Check(BridgeInspectionUnlock.Read(historicalGate,prefabs,manager,out var inspectionRule),"self-check decodes historical complete unlock expression");
Check(BridgeNativeUnlock.Apply(historicalGate,inspectionRule,prefabs,new List<PrefabBase>(),out var inspectionError),"self-check converts decoded rule into native gate: "+inspectionError);
Check(historicalGate.GetComponent<ManualUnlockable>()==null && historicalGate.GetComponent<Unlockable>()!=null
 && BridgeNativeUnlock.Evaluate(historicalGate,prefabs,manager)==recordedRule.Evaluate(id=>BridgeUnlockSnapshot.IsUnlocked(id,prefabs,manager)),
 "migrated native gate preserves the historical expression's current semantics");
// Capture the selected initialized road rather than the unregistered generated clone.
World.DefaultGameObjectInjectionWorld = new World { EntityManager = manager, Prefabs = prefabs };
var selectedRoad = new NetGeometryPrefab { name = "SelectedRoad" };
var sourceGate = selectedRoad.AddComponent<Unlockable>();
sourceGate.m_IgnoreDependencies = false;
var selectedEntity = Add(701, selectedRoad, false, Edge(devA), Edge(devB, 2));
var generated = new NetGeometryPrefab { name = "GeneratedGO" };
var createdGroups = new List<PrefabBase>();
var generationReport = new CS2Mods.Shared.Infrastructure.ExportReport();
Check(BridgeBuilder.Bridges.BridgeUnlockPolicy.Apply(generated, selectedRoad, generationReport, createdGroups),
    "selected-road policy captures initialized original before new clone registration");
Check(!sourceGate.m_IgnoreDependencies && generated.GetComponent<Unlockable>()!.m_IgnoreDependencies,
    "selected road unchanged while generated root already has current independent gate");
for (var bits = 0; bits < 4; bits++)
{
    manager.All[devA].Locked = (bits & 1) != 0;
    manager.All[devB].Locked = (bits & 2) != 0;
    Check(BridgeNativeUnlock.Evaluate(generated, prefabs, manager) == BridgeNativeUnlock.Evaluate(selectedRoad, prefabs, manager),
        "selected-road generation preserves native AND/OR semantics " + bits);
}
prefabs.All.Remove(selectedEntity);
Check(BridgeNativeUnlock.Evaluate(generated, prefabs, manager).HasValue,
    "generated gate retains no selected road dependency");
RecordedPrerequisites.Run(Check);
// A pair of links per level would duplicate an entire subtree on each recursive descent.
var deepLeaf = new PrefabBase { name = "deep-leaf" };
var deepEntity = Add(10000, deepLeaf, true, Edge(new(10000)));
var last = deepEntity;
const int depth = 2048;
var deepRoot = new NetGeometryPrefab { name = "deep-root" };
for (int i = 1; i <= depth; i++)
    last = Add(10000 + i, i == depth ? deepRoot : new PrefabBase(), true, Edge(last, 1), Edge(last, 2));
Check(BridgeUnlockSnapshot.Capture(deepRoot, prefabs, manager, out var deepRule) &&
    ReferenceEquals(deepRule.Children[0], deepRule.Children[1]) && deepRule.Flags.SequenceEqual(new byte[] {1,2}),
    "deep shared snapshot retains edge order and uses one expression per entity");
var reads = 0;
Check(deepRule.Evaluate(_ => { reads++; return false; }) == false && reads == 1,
    "deep shared snapshot observes each progression leaf once per evaluation");
var deepTarget = new NetGeometryPrefab { name = "deep-product" };
var deepGroups = new List<PrefabBase>();
Check(BridgeNativeUnlock.Apply(deepTarget, deepRule, prefabs, deepGroups, out var deepError)
    && deepGroups.Count == depth-1 && BridgeNativeUnlock.Evaluate(deepTarget, prefabs, manager) == false,
    "deep shared snapshot writes independent native groups and preserves locked state " + deepError);
manager.All[deepEntity].Locked = false;
Check(BridgeNativeUnlock.Evaluate(deepTarget, prefabs, manager) == true,
    "deep graph refresh reads live state without cross-call caching");
manager.All[deepEntity].Requirements = [Edge(last)];
Check(!BridgeUnlockSnapshot.Capture(deepRoot, prefabs, manager, out _),
    "deep cyclic snapshot fails without revisiting the entire graph");
deepRule.Children[1] = deepRule;
Check(deepRule.Evaluate(_ => true) == null &&
    !BridgeNativeUnlock.Apply(deepTarget, deepRule, prefabs, new List<PrefabBase>(), out _) &&
    BridgeNativeUnlock.Evaluate(deepTarget, prefabs, manager) == true,
    "cyclic expression does not replace a valid snapshot");
Console.WriteLine($"{count} snapshot/recovery checks passed using fake native buffers; game startup acceptance still required.");

// Fixture authoring only: production never writes the historical ManualUnlockable payload.
static string Encode(BridgeUnlockExpression value)
{
 using var bytes = new MemoryStream();
 using var writer = new BinaryWriter(bytes, System.Text.Encoding.UTF8, true);
 void Write(BridgeUnlockExpression node) { writer.Write(node.Kind);writer.Write(node.Identity);writer.Write(node.Children.Length);for(int i=0;i<node.Children.Length;i++){writer.Write(node.Flags[i]);Write(node.Children[i]);} }
 Write(value);writer.Flush();return BridgeInspectionUnlock.Prefix+Convert.ToBase64String(bytes.ToArray());
}
