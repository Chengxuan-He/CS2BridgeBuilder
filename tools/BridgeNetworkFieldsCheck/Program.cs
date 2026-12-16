using BridgeBuilder.Bridges;
using CS2Mods.Shared.Conversion;
using Game.Prefabs;

int checks = 0, rejected = 0;
void Check(bool condition, string reason)
{
    if (!condition) throw new Exception(reason);
    ++checks;
}
void Reject(Action action, string field)
{
    try { action(); }
    catch (BridgeNetworkFields.MissingRequiredException ex)
    {
        Check(ex.Message.Contains(field, StringComparison.Ordinal), ex.Message);
        rejected++;
        return;
    }
    throw new Exception($"Missing {field} reached native hand-off.");
}

static RoadPrefab Road() => new() { name = "live", m_Sections = [new() { m_Section = new() }] };
foreach (var preview in new[] { false, true })
{
    // Source-linked production cloning, fixed placement, double-deck and Lift01 assembly.
    RoadPrefab Clone(RoadPrefab road)
    {
        var cloner = new BridgeDeckCloner(new PrefabGraphCloner(new(), new(), new(), false, "uuid", preview));
        var clone = (RoadPrefab)cloner.CloneDecks(new Deck(road), null, "private", null, new()).Main;
        Check(!ReferenceEquals(clone, road) && cloner.Nodes.Single(n => n.IsRoot).NeedsSave,
            "Expected a private clone");
        return clone;
    }
    foreach (var field in new[] { "m_EdgeStates", "m_NodeStates", "m_Sections" })
    {
        var road = Road();
        if (field == "m_EdgeStates") road.m_EdgeStates = [null!];
        if (field == "m_NodeStates") road.m_NodeStates = [null!];
        if (field == "m_Sections") road.m_Sections = [null!];
        var clone = Clone(road);
        Reject(() => BridgeNetworkFields.Require(clone), field);
    }

    var fixedRoad = Clone(Road());
    new FixedBridge().Assemble(fixedRoad, [new() { m_Object = new MarkerObjectPrefab() }]);
    Check(!fixedRoad.Has<NetSubObjects>(), "Empty donor created a component with an unassigned array");
    BridgeNetworkFields.Require(fixedRoad);
    new FixedBridge().Assemble(fixedRoad, [new() { m_Object = new() }]);
    Check(fixedRoad.GetComponent<NetSubObjects>()!.m_SubObjects.Length == 1, "Valid placement lost");
    BridgeNetworkFields.Require(fixedRoad);

    var auxiliarySource = Road();
    auxiliarySource.m_ZoneBlock = new();
    var auxiliary = Clone(auxiliarySource);
    var pillar = new ObjectPrefab();
    pillar.AddOrGetComponent<PillarObject>();
    var connection = new NetSubObjectInfo { m_Object = new MarkerObjectPrefab() };
    auxiliary.AddOrGetComponent<NetSubObjects>().m_SubObjects = [new() { m_Object = pillar }, connection];
    var prototype = new RoadPrefab { m_NodeStates = [null!], m_EdgeStates = [new()], m_AggregateType = new() };
    prototype.AddOrGetComponent<Bridge>().m_FixedSegments = [new()];
    fixedRoad.AddOrGetComponent<Bridge>().m_FixedSegments = [new(), new()];
    var (removed, copied) = DoubleDeckComposer.PrepareDeck(auxiliary, fixedRoad, prototype);
    Check(removed == 1 && auxiliary.GetComponent<NetSubObjects>()!.m_SubObjects.SequenceEqual([connection]),
        "Carry only non-pillar placements");
    Check(copied && auxiliary.m_NodeStates != prototype.m_NodeStates &&
        auxiliary.m_EdgeStates != prototype.m_EdgeStates && auxiliary.m_EdgeStates!.Length == 1 &&
        auxiliary.m_AggregateType == prototype.m_AggregateType, "Compatible seam was not copied");
    Check(auxiliary.GetComponent<Bridge>()!.m_FixedSegments!.Length == 1 &&
        auxiliary.GetComponent<Bridge>() != prototype.GetComponent<Bridge>(), "Auxiliary did not inherit the prototype bridge");
    foreach (var other in new NetGeometryPrefab?[] { null, new TrackPrefab() })
    {
        var fallback = Clone(auxiliarySource);
        var ownSeam = fallback.m_EdgeStates = [new()];
        var result = DoubleDeckComposer.PrepareDeck(fallback, fixedRoad, other);
        Check(!result.CopiedSeam && result.RemovedPillars == 0 && fallback.m_EdgeStates == ownSeam &&
            fallback.GetComponent<Bridge>()!.m_FixedSegments!.Length == 2,
            "Preserve selected seam and use the carrier bridge without a compatible auxiliary");
    }
    try
    {
        DoubleDeckComposer.PrepareDeck(Clone(auxiliarySource), Road(), null);
        throw new Exception("Missing carrier and prototype bridge sources accepted");
    }
    catch (InvalidOperationException ex) when (ex.Message.Contains("bridge behaviour source"))
    { Check(true, "Missing auxiliary behaviour source"); }
    DoubleDeckComposer.Apply(fixedRoad, auxiliary, new(), true, false);
    Reject(() => BridgeNetworkFields.Require(fixedRoad), "m_NodeStates");
    Check(auxiliarySource.m_NodeStates == null && auxiliarySource.m_ZoneBlock != null,
        "Double-deck assembly changed the source");
    auxiliary.m_NodeStates = null;
    BridgeNetworkFields.Require(fixedRoad);
    foreach (var broken in new[] { false, true })
    {
        var road = Road();
        var outside = new NetSubObjectInfo { m_Object = new() { isBuiltin = true }, m_RequireOutsideConnection = true };
        var original = road.AddOrGetComponent<NetSubObjects>().m_SubObjects =
            broken ? [null!, outside] : [outside];
        var lift = Clone(road);
        Lift01NetworkAssembly.Apply(lift, new(), [], new(), new());
        if (broken) Reject(() => BridgeNetworkFields.Require(lift), "NetSubObjects.m_SubObjects");
        else
        {
            BridgeNetworkFields.Require(lift);
            Check(lift.GetComponent<NetSubObjects>()!.m_SubObjects.Length == 3, "Lift01 placement lost");
        }
        Check(road.GetComponent<NetSubObjects>()!.m_SubObjects == original && original[^1] == outside &&
            original.Length == (broken ? 2 : 1) && !road.Has<Bridge>(), "Lift01 changed the source");
    }
}

var root = Road();
void Invalid(string field) => Reject(() => BridgeNetworkFields.Require(root), field);
var roots = root.m_Sections;
root.m_Sections = null!;
Invalid("m_Sections");
root.m_Sections = [new()];
Invalid("m_Sections");
root.m_Sections = roots;
root.m_EdgeStates = [new()];
root.m_NodeStates = [new()];
var above = root.AddOrGetComponent<OverheadNetSections>();
Invalid("OverheadNetSections");
above.active = false;
Invalid("OverheadNetSections");
above.active = true;
above.m_Sections = [new() { m_Section = new() }];
var below = root.AddOrGetComponent<UndergroundNetSections>();
below.m_Sections = [null!];
Invalid("UndergroundNetSections");
below.m_Sections = [];
var bridge = root.AddOrGetComponent<Bridge>();
bridge.m_FixedSegments = [null!];
Invalid("m_FixedSegments");
bridge.m_FixedSegments = null;
var section = above.m_Sections[0].m_Section;
section.m_SubSections = [new()];
Invalid("m_SubSections");
section.m_SubSections = [new() { m_Section = roots[0].m_Section }];
section.m_Pieces = [null!];
Invalid("m_Pieces");
section.m_Pieces = [new()];
Invalid("m_Pieces");
var piece = section.m_Pieces[0].m_Piece = new NetPiecePrefab();
var lanes = piece.AddOrGetComponent<NetPieceLanes>();
BridgeNetworkFields.Require(root);
lanes.m_Lanes = [new()];
Invalid("m_Lanes");
var lane = new NetLaneGeometryPrefab();
lanes.m_Lanes[0].m_Lane = lane;
var crossing = piece.AddOrGetComponent<NetPieceCrosswalk>();
Invalid("NetPieceCrosswalk.m_Lane");
crossing.active = false;
BridgeNetworkFields.Require(root);
crossing.active = true;
crossing.m_Lane = lane;
lane.m_Meshes = [new()];
Invalid("m_Meshes");
lane.m_Meshes = null;
var secondary = lane.AddOrGetComponent<SecondaryLane>();
secondary.m_LeftLanes = [null!];
Invalid("m_LeftLanes");
secondary.m_LeftLanes = [new() { m_Lane = lane }];
var links = lane.AddOrGetComponent<AuxiliaryLanes>();
Invalid("m_AuxiliaryLanes");
links.m_AuxiliaryLanes = [];
var objects = piece.AddOrGetComponent<NetPieceObjects>();
Invalid("m_PieceObjects");
objects.m_PieceObjects = [new()];
Invalid("m_PieceObjects");
var parent = new StaticObjectPrefab();
objects.m_PieceObjects[0].m_Object = parent;
parent.m_Meshes = [null!];
Invalid("m_Meshes");
parent.m_Meshes = [new() { m_Mesh = null }];
var children = parent.AddOrGetComponent<ObjectSubObjects>();
Invalid("ObjectSubObjects.m_SubObjects");
children.m_SubObjects = [null!];
Invalid("ObjectSubObjects.m_SubObjects");
children.m_SubObjects = [new() { m_Object = null }];
var carried = root.AddOrGetComponent<AuxiliaryNets>();
carried.m_AuxiliaryNets = [new()];
Invalid("m_AuxiliaryNets");
carried.m_AuxiliaryNets = [new() { m_Prefab = new TrackPrefab() }];
var placements = carried.m_AuxiliaryNets[0].m_Prefab.AddOrGetComponent<NetSubObjects>();
Invalid("NetSubObjects.m_SubObjects");
placements.m_SubObjects = [new()];
Invalid("NetSubObjects.m_SubObjects");
placements.m_SubObjects = [];
BridgeNetworkFields.Require(root);
var separate = new NetSectionPrefab { m_Pieces = [null!] };
var boundary = new BridgeNetworkFields();
boundary.RequirePrefab(root);
Reject(() => boundary.RequirePrefab(separate), "m_Pieces");
Reject(() => BridgeNetworkFields.Require(new RoadPrefab { components = null! }), "components");
Check(children.m_SubObjects[0].m_Object == null && bridge.m_FixedSegments == null &&
    secondary.m_RightLanes == null && lane.m_Meshes == null, "Optional data changed");

// Exercise a true provider assembly. Sharing is per source instance, never per name.
var provider = System.Reflection.Emit.AssemblyBuilder.DefineDynamicAssembly(
    new System.Reflection.AssemblyName("RoadProvider"), System.Reflection.Emit.AssemblyBuilderAccess.Run)
    .DefineDynamicModule("Types");
T Dynamic<T>() where T : PrefabBase => (T)Activator.CreateInstance(provider.DefineType(
    typeof(T).Name, System.Reflection.TypeAttributes.Public, typeof(T)).CreateType()!)!;
var dynamicSection = Dynamic<NetSectionPrefab>();
var dynamicPiece = Dynamic<NetPiecePrefab>();
var dynamicLane = Dynamic<NetLanePrefab>();
var laneSet = new NetPieceLanes { prefab = dynamicPiece, m_Lanes = [new() { m_Lane = dynamicLane }] };
dynamicPiece.components.Add(laneSet);
dynamicSection.m_Pieces = [new() { m_Piece = dynamicPiece }, new() { m_Piece = dynamicPiece }];
var donor = Road();
donor.m_Sections[0].m_Section = dynamicSection;
var graph = new PrefabGraphCloner(new(), new(), new(), false, "private");
var saved = (RoadPrefab)graph.CloneNet(donor, "root");
var privateSection = saved.m_Sections[0].m_Section;
var privatePiece = privateSection.m_Pieces![0].m_Piece;
var privateLanes = privatePiece.GetComponent<NetPieceLanes>()!;
var privateLane = privateLanes.m_Lanes![0].m_Lane;
Check(graph.Nodes.Count == 4 && graph.Nodes.All(n => n.NeedsSave && n.Target != n.Source &&
    n.Target.GetType() == n.Source.GetType()) && privatePiece == privateSection.m_Pieces[1].m_Piece &&
    privateLanes.prefab == privatePiece && privateLane != dynamicLane, "provider graph was not isolated");
foreach (var node in graph.Nodes) node.Target.asset = new();
Check(dynamicSection.asset == null && dynamicPiece.asset == null && dynamicLane.asset == null &&
    laneSet.prefab == dynamicPiece && laneSet.m_Lanes[0].m_Lane == dynamicLane, "source registration leaked");
dynamicLane.asset = new();
var next = new PrefabGraphCloner(new(), new(), new(), false, "second");
next.CloneNet(donor, "root");
Check(next.Nodes.Count == 3 && next.Nodes.Single(n => n.Source == dynamicPiece).Target
    .GetComponent<NetPieceLanes>()!.m_Lanes![0].m_Lane == dynamicLane, "bound child must retain its identity");

const int depth = 50000;
var current = roots[0].m_Section;
for (int i = 0; i < depth; i++)
{
    current.m_SubSections = [new() { m_Section = new() }];
    current = current.m_SubSections[0].m_Section;
}
current.m_Pieces = [null!];
Invalid("m_Pieces");
current.m_Pieces = null;
BridgeNetworkFields.Require(root);
Console.WriteLine($"PASS {checks} checks, {rejected} required-field failures, depth {depth}.");
