extern alias Native;
global using CompositionFlags = Native::Game.Prefabs.CompositionFlags;
global using NetCompositionHelpers = Native::Game.Prefabs.NetCompositionHelpers;
global using NetPieceRequirements = Native::Game.Prefabs.NetPieceRequirements;
global using NetPieceLayerMask = Native::Game.Prefabs.NetPieceLayerMask;
global using NetSectionFlags = Native::Game.Prefabs.NetSectionFlags;
global using NetPieceFlags = Native::Game.Prefabs.NetPieceFlags;
global using NetGeometrySection = Native::Game.Prefabs.NetGeometrySection;
global using NetSectionPiece = Native::Game.Prefabs.NetSectionPiece;
global using NetSubSection = Native::Game.Prefabs.NetSubSection;
using BridgeBuilder.Bridges;
using Game.Prefabs;

using Bone = Game.Prefabs.ProceduralAnimationProperties.BoneInfo;

using var parameters = GenerationParameters.Begin();
var checks = 0;
ProviderOccurrenceCases.Run(Check);
void Check(bool condition)
{
    if (!condition) throw new Exception($"Graph check {checks + 1} failed");
    checks++;
}
NetSectionPrefab Section(params NetPieceLayer[] layers) => new()
{ m_Pieces = layers.Select(layer => new NetPieceInfo { m_Piece = new() { m_Layer = layer } }).ToArray() };
Lift01NetworkData.Role[] Read(params NetSectionPrefab[] sections) => Lift01SectionRoles.Resolve(
    sections.Select(section => new NetSectionInfo { m_Section = section }).ToArray(), new BridgeRoadContext());
var side = Section(NetPieceLayer.Side, NetPieceLayer.Side);
var shoulder = Section(NetPieceLayer.Surface, NetPieceLayer.Bottom, NetPieceLayer.Top);
var wrapper = new NetSectionPrefab { m_SubSections = new[] { new NetSubSectionInfo { m_Section = side } } };
var empty = Section();
var mixed = new NetSectionPrefab { m_SubSections = new[] {
    new NetSubSectionInfo { m_Section = wrapper }, new NetSubSectionInfo { m_Section = shoulder } } };
var roles = Read(side, shoulder, wrapper, empty, mixed, side);
Check(roles.SequenceEqual(new[] { Lift01NetworkData.Role.Side, Lift01NetworkData.Role.Deck,
    Lift01NetworkData.Role.Side, Lift01NetworkData.Role.Deck, Lift01NetworkData.Role.Side,
    Lift01NetworkData.Role.Side }));
Check(Read(Section(NetPieceLayer.Bottom))[0] == Lift01NetworkData.Role.Deck);
// Cyclic/missing external graphs must fail explicitly, not recurse or emit a guessed role.
foreach (var corrupt in new[] { new NetSectionPrefab(), new NetSectionPrefab() })
{
    corrupt.m_SubSections = new[] { new NetSubSectionInfo { m_Section = checks == 2 ? corrupt : null! } };
    var failed = false;
    try { Read(corrupt); } catch (InvalidOperationException) { failed = true; }
    Check(failed);
}
Check(side.m_Pieces.Length == 2 && wrapper.m_SubSections[0].m_Section == side);
// The network objects are fixtures. Native requirement decoding and matching run from Game.dll.
var filtered = Section(NetPieceLayer.Side, NetPieceLayer.Surface);
filtered.m_Pieces[1].m_RequireNone = new[] { NetPieceRequirements.Elevated };
Check(Read(filtered)[0] == Lift01NetworkData.Role.Side);
filtered.m_Pieces[1].m_RequireNone = null;
filtered.m_Pieces[1].m_RequireAny = new[] { NetPieceRequirements.Tunnel, NetPieceRequirements.Node };
Check(Read(filtered)[0] == Lift01NetworkData.Role.Side);
var nested = new NetSectionPrefab { m_SubSections = new[] {
    new NetSubSectionInfo { m_Section = side },
    new NetSubSectionInfo { m_Section = shoulder, m_RequireAll = new[] { NetPieceRequirements.Tunnel } } } };
Check(Read(nested)[0] == Lift01NetworkData.Role.Side);
var inactiveRoot = new NetSectionInfo { m_Section = null!, m_RequireNone = new[] { NetPieceRequirements.Elevated } };
Check(Lift01SectionRoles.Resolve(new[] { inactiveRoot, new NetSectionInfo { m_Section = side } }, new BridgeRoadContext()).Length == 2);
Check(filtered.m_Pieces.Length == 2 && nested.m_SubSections.Length == 2);
void Fails(Action run)
{
    try { run(); }
    catch (InvalidOperationException) { checks++; return; }
    throw new Exception("Expected dependency resolution to fail");
}
NetSectionPrefab Wrap(NetSectionPrefab source) => new() { m_SubSections = new[] { new NetSubSectionInfo { m_Section = source } } };
NetSectionPrefab Rewrite(NetSectionPrefab source, NetPiecePrefab replacement)
    => MovableSectionGraph.Rewrite(source, new(), _ => replacement, _ => new NetSectionPrefab());
// Native selection descends into the first matching branch only. The direct
// pieces of its parent and all later alternatives no longer participate.
var prefer = Section(NetPieceLayer.Surface);
prefer.m_SubSections = [
    new() { m_Section = side, m_RequireAll = [NetPieceRequirements.Elevated] },
    new() { m_Section = shoulder }
];
Check(Read(prefer).Single() == Lift01NetworkData.Role.Side);
Check(Lift03SectionRoles.ResolveMain([new() { m_Section = prefer }], new()).Single() == Lift03NetworkData.MainRole.Side);
Array.Reverse(prefer.m_SubSections);
Check(Read(prefer).Single() == Lift01NetworkData.Role.Deck);
Array.Reverse(prefer.m_SubSections);
prefer.m_SubSections[1] = null!;
Check(Read(prefer).Single() == Lift01NetworkData.Role.Side);
Fails(() => Rewrite(prefer, new()));
prefer.m_SubSections[0].m_RequireAll = [NetPieceRequirements.Tunnel];
Fails(() => Read(prefer));
prefer.m_SubSections = [prefer.m_SubSections[0]];
Check(Read(prefer).Single() == Lift01NetworkData.Role.Deck);
Fails(() => Lift01SectionRoles.Resolve(null!, new()));
Fails(() => Lift01SectionRoles.Resolve([null!], new()));
Fails(() => Lift03SectionRoles.ResolveAuxiliary([null!], new()));
Fails(() => Lift03SectionRoles.ResolveMain([new()], new()));
Check(Read(new NetSectionPrefab { m_Pieces = null, m_SubSections = null }).Single() == Lift01NetworkData.Role.Deck);
foreach (var missing in new NetPieceInfo[] { null!, new() })
{
    var bad = new NetSectionPrefab { m_Pieces = [missing] };
    Fails(() => Read(bad));
    Fails(() => Rewrite(bad, new()));
}
Check(Read(Section(NetPieceLayer.Surface, NetPieceLayer.Side)).Single() == Lift01NetworkData.Role.Deck);
var conditional = Wrap(side);
conditional.m_Pieces = shoulder.m_Pieces;
conditional.m_SubSections[0].m_RequireAll = [NetPieceRequirements.Median];
var repeated = Enumerable.Range(0, 3).Select(_ => new NetSectionInfo { m_Section = conditional }).ToArray();
Check(Lift01SectionRoles.Resolve(repeated, new()).SequenceEqual(
    new[] { Lift01NetworkData.Role.Deck, Lift01NetworkData.Role.Side, Lift01NetworkData.Role.Deck }));
repeated[0].m_Median = repeated[2].m_Median = true;
Check(Lift01SectionRoles.Resolve(repeated, new()).All(x => x == Lift01NetworkData.Role.Side));
Check(Lift03SectionRoles.ResolveAuxiliary(repeated, new()).SequenceEqual(
    new[] { Lift03NetworkData.AuxiliaryRole.Median, Lift03NetworkData.AuxiliaryRole.Side, Lift03NetworkData.AuxiliaryRole.Median }));
conditional.m_SubSections[0].m_RequireAll = [NetPieceRequirements.BusStop];
repeated[1].m_Invert = true;
var stopped = new BridgeRoadContext();
stopped.Flags.m_Right |= CompositionFlags.Side.PrimaryStop;
Check(Lift01SectionRoles.Resolve(repeated, stopped).SequenceEqual(
    new[] { Lift01NetworkData.Role.Side, Lift01NetworkData.Role.Deck, Lift01NetworkData.Role.Side }));
stopped.Flags.m_General |= CompositionFlags.General.Invert;
Check(Lift01SectionRoles.Resolve(repeated, stopped).SequenceEqual(
    new[] { Lift01NetworkData.Role.Deck, Lift01NetworkData.Role.Side, Lift01NetworkData.Role.Deck }));
conditional.m_SubSections[0].m_RequireAll = [NetPieceRequirements.HalfLength, NetPieceRequirements.Hidden, NetPieceRequirements.Flipped];
repeated[1].m_Flip = repeated[1].m_HalfLength = true;
repeated[1].m_HiddenLayers = NetPieceLayerMask.Surface | NetPieceLayerMask.Bottom | NetPieceLayerMask.Top | NetPieceLayerMask.Side;
Check(Lift01SectionRoles.Resolve(repeated, new()).SequenceEqual(
    new[] { Lift01NetworkData.Role.Deck, Lift01NetworkData.Role.Side, Lift01NetworkData.Role.Deck }));
var nodeOnly = new NetSectionInfo { m_Section = side, m_RequireAll = [NetPieceRequirements.Node] };
Check(Lift01SectionRoles.Resolve([nodeOnly], new()).Single() == Lift01NetworkData.Role.Deck);
var nodeFlags = new BridgeRoadContext();
nodeFlags.Flags.m_General = CompositionFlags.General.Node | CompositionFlags.General.Elevated;
Check(Lift01SectionRoles.Resolve([nodeOnly], nodeFlags).Single() == Lift01NetworkData.Role.Side);
var transition = Section(NetPieceLayer.Side);
transition.m_Pieces[0].m_RequireNone = [NetPieceRequirements.Elevated];
Check(Read(transition).Single() == Lift01NetworkData.Role.Deck);
nodeFlags.Flags.m_General |= CompositionFlags.General.Roundabout;
nodeFlags.Flags.m_Right |= CompositionFlags.Side.HighTransition;
Check(Lift01SectionRoles.Resolve([new() { m_Section = transition }], nodeFlags).Single() == Lift01NetworkData.Role.Side);
var first = Section(NetPieceLayer.Side);
var second = Wrap(first);
first.m_SubSections = new[] { new NetSubSectionInfo { m_Section = second } };
Fails(() => Read(first));
Fails(() => Lift03SectionRoles.ResolveMain(new[] { new NetSectionInfo { m_Section = first } }, new()));
var changedPiece = new NetPiecePrefab { m_Layer = NetPieceLayer.Top };
Fails(() => Rewrite(first, changedPiece));
first.m_SubSections[0].m_RequireAll = new[] { NetPieceRequirements.Tunnel };
Check(Read(first).Single() == Lift01NetworkData.Role.Side);
Fails(() => Rewrite(first, changedPiece)); // Rewriters retain all conditional occurrences.

var shared = Wrap(side);
var sharedParent = new NetSectionPrefab { m_SubSections = new[] {
    new NetSubSectionInfo { m_Section = shared },
    new NetSubSectionInfo { m_Section = shared, m_RequireAny = new[] { NetPieceRequirements.Node } } } };
var rewritten = Rewrite(sharedParent, changedPiece);
Check(rewritten != sharedParent && rewritten.m_SubSections[0].m_Section != shared);
Check(rewritten.m_SubSections[0].m_Section == rewritten.m_SubSections[1].m_Section);
Check(rewritten.m_SubSections[1].m_RequireAny == sharedParent.m_SubSections[1].m_RequireAny);
Check(rewritten.m_SubSections[0].m_Section.m_SubSections[0].m_Section.m_Pieces[0].m_Piece == changedPiece);
Check(side.m_Pieces[0].m_Piece.m_Layer == NetPieceLayer.Side);
Check(MovableSectionGraph.Rewrite(sharedParent, new(), p => p, _ => throw new Exception()) == sharedParent);
var deep = side;
const int depth = 50000;
for (int i = 0; i < depth; i++) deep = Wrap(deep);
Check(Read(deep).Single() == Lift01NetworkData.Role.Side);
var lift03 = new[] { new NetSectionInfo { m_Section = deep }, new NetSectionInfo { m_Section = deep, m_Median = true } };
Check(Lift03SectionRoles.ResolveMain(lift03, new()).All(x => x == Lift03NetworkData.MainRole.Side));
Check(Lift03SectionRoles.ResolveAuxiliary(lift03, new()).SequenceEqual(new[] {
    Lift03NetworkData.AuxiliaryRole.Side, Lift03NetworkData.AuxiliaryRole.Median }));
var output = Rewrite(deep, changedPiece);
for (int i = 0; i < depth; i++) output = output.m_SubSections.Single().m_Section;
Check(output.m_Pieces.All(x => x.m_Piece == changedPiece));

var chain = Enumerable.Range(0, depth).Select(i => new Bone { parentId = i + 1 }).ToArray();
chain[^1].parentId = -1;
var remaining = depth;
MovableBones.Evaluate(chain, false, (index, _) => { if (--remaining != index) throw new Exception("Wrong parent order"); });
Check(remaining == 0);
chain[^1].parentId = 0;
Fails(() => MovableBones.Evaluate(chain, false, (_, _) => { }));
var rig = new[] { new Bone { parentId = 1, m_Type = BoneType.ScaledMovement, m_SourceID = 50 },
    new Bone { parentId = 2 }, new Bone { m_ConnectionID = 50 }, new Bone { m_ConnectionID = 50 } };
var order = new List<(int, int)>();
MovableBones.Evaluate(rig, true, (index, driver) => order.Add((index, driver)));
Check(order.SequenceEqual(new[] { (2, -1), (1, -1), (0, 2), (3, -1) }));
rig[2].m_Type = BoneType.ScaledRotation;
rig[2].m_SourceID = 77;
Fails(() => MovableBones.Evaluate(rig, true, (_, _) => { }));
rig[0].m_ConnectionID = 77;
Fails(() => MovableBones.Evaluate(rig, true, (_, _) => { }));
rig[2].m_SourceID = 50;
Fails(() => MovableBones.Evaluate(rig, true, (_, _) => { }));
Check(MovableBones.BindIndex(0, 3) == 0 && MovableBones.BindIndex(1, 3) == 1 && MovableBones.BindIndex(255, 3) == 2);
var producers = new MovableSectionObjects("sample", new());
Fails(() => producers.WithoutMovingObjects(first));
var barrier = new ObjectPrefab();
var created = Array.Empty<PrefabBase>();
NetSectionInfo Crossing(NetSectionPrefab source) => new()
{
    m_Section = source,
    m_RequireAll = new[] { NetPieceRequirements.Node, NetPieceRequirements.FixedNodeSize }
};
Fails(() => MovableBarrierRules.Apply("sample", new[] { Crossing(first) }, ref created, barrier));
Fails(() => MovableBarrierRules.Apply("sample", [null!], ref created, barrier));
Fails(() => MovableBarrierRules.Apply("sample", null!, ref created, barrier));
foreach (var invalid in new NetPieceObjectInfo[] { null!, new() })
{
    var bad = Section(NetPieceLayer.Surface);
    bad.m_Pieces[0].m_Piece.Set(new NetPieceObjects { m_PieceObjects = [invalid] });
    Fails(() => producers.WithoutMovingObjects(bad));
    Fails(() => MovableBarrierRules.Apply("sample", [Crossing(bad)], ref created, barrier));
}
foreach (var invalid in new NetLaneInfo[] { null!, new() })
{
    var bad = Section(NetPieceLayer.Surface);
    bad.m_Pieces[0].m_Piece.Set(new NetPieceLanes { m_Lanes = [invalid] });
    Fails(() => producers.WithoutMovingObjects(bad));
}
var noAttachments = Section(NetPieceLayer.Surface);
noAttachments.m_Pieces[0].m_Piece.Set(new NetPieceObjects { m_PieceObjects = null! });
Fails(() => producers.WithoutMovingObjects(noAttachments));
Fails(() => MovableBarrierRules.Apply("sample", [Crossing(noAttachments)], ref created, barrier));
noAttachments.m_Pieces[0].m_Piece.Set(new NetPieceObjects { m_PieceObjects = [] });
noAttachments.m_Pieces[0].m_Piece.Set(new NetPieceLanes { m_Lanes = null! });
Check(producers.WithoutMovingObjects(noAttachments) == noAttachments);
MovableBarrierRules.Apply("sample", [Crossing(noAttachments)], ref created, barrier);
Check(created.Length == 0);
var sign = new ObjectPrefab { name = "Traffic Sign Placeholder" };
sign.Set(new TrafficLightObject());
var rules = new NetPieceObjects
{
    m_PieceObjects = new[] { new NetPieceObjectInfo { m_Object = sign }, new NetPieceObjectInfo { m_Object = new() } }
};
side.m_Pieces[0].m_Piece.Set(rules);
var prepared = producers.WithoutMovingObjects(sharedParent);
NetPieceObjects FirstObjects(NetSectionPrefab section) =>
    section.m_SubSections[0].m_Section.m_SubSections[0].m_Section.m_Pieces[0].m_Piece.GetComponent<NetPieceObjects>();
Check(FirstObjects(prepared).m_PieceObjects.Single().m_Object == sign);
Check(FirstObjects(sharedParent).m_PieceObjects.Length == 2);
var moving = new MovableSectionConversion.Branch(
    [NetPieceRequirements.Node, NetPieceRequirements.FixedNodeSize], [], [], (NetPieceLayerMask)(-1), false);
var originalRoot = new NetSectionInfo { m_Section = sharedParent, m_RequireAny = [NetPieceRequirements.Elevated] };
foreach (var invalid in new NetSectionInfo[] { null!, new(), new() { m_Section = first } })
{
    Check(!MovableSectionConversion.TryConvert("sample", [originalRoot, invalid], [[moving], [moving]],
        out var rejected, out var clones, out var trace, out var reason));
    Check(rejected.Length == 0 && clones.Length == 0 && trace.Length == 0 && !string.IsNullOrWhiteSpace(reason));
}
Check(MovableSectionConversion.TryConvert("sample", [originalRoot], [[moving]], out var converted,
    out var privateCopies, out var occurrences, out var conversionError));
Check(converted.Length == 1 && occurrences.Length == 1 && privateCopies.Length > 0 && conversionError == null);
Check(converted[0].m_RequireAny!.SequenceEqual(originalRoot.m_RequireAny) &&
    FirstObjects(converted[0].m_Section).m_PieceObjects.Single().m_Object == sign);
Check(FirstObjects(originalRoot.m_Section).m_PieceObjects.Length == 2 && originalRoot.m_RequireAll == null);
var crossing = Crossing(prepared);
MovableBarrierRules.Apply("sample", new[] { crossing }, ref created, barrier);
var transformed = FirstObjects(crossing.m_Section).m_PieceObjects;
Check(transformed.Length == 2 && transformed[0].m_Object == sign && transformed[1].m_Object == barrier);
Check(transformed[0].m_RequireNone!.Contains(NetPieceRequirements.LevelCrossing));
Check(transformed[1].m_RequireAll!.Contains(NetPieceRequirements.LevelCrossing));
Check(FirstObjects(prepared).m_PieceObjects.Length == 1);
Check(crossing.m_Section.m_SubSections[0].m_Section == crossing.m_Section.m_SubSections[1].m_Section);
NestedCases.Run(depth, Check, Fails);
Console.WriteLine($"PASS {checks} movable section, attachment and bone checks, depth {depth}.");

namespace BridgeBuilder.Bridges
{
    internal static class Mod { public static class Log { public static void Warn(string message) { } public static void Info(string message) { } } }
    internal static class Lift03NetworkData
    {
        internal enum MainRole { Side, Deck }
        internal enum AuxiliaryRole { Median, Side, TrackOrShoulder }
    }
    internal static class Lift01NetworkData { internal enum Role { Side, Deck } }
}
namespace Game.Prefabs
{
    public enum BoneType { None, RotationXFromMovementY, ScaledMovement, ScaledRotation }
    public class ProceduralAnimationProperties
    {
        public class BoneInfo
        {
            public int parentId = -1, m_SourceID, m_ConnectionID;
            public BoneType m_Type;
        }
    }
    public class Requirements { public NetPieceRequirements[]? m_RequireAll, m_RequireAny, m_RequireNone; }
    public enum NetPieceLayer { Surface, Bottom, Top, Side }
    public class NetPiecePrefab : PrefabBase { public NetPieceLayer m_Layer; }
    public class NetPieceInfo : Requirements { public float m_Offset; public NetPiecePrefab m_Piece = null!; }
    public class NetSubSectionInfo : Requirements { public NetSectionPrefab m_Section = null!; }
    public class NetSectionInfo : Requirements
    {
        public bool m_Median, m_Invert, m_Flip, m_HalfLength;
        public float m_Offset;
        public NetPieceLayerMask m_HiddenLayers;
        public NetSectionPrefab m_Section = null!;
    }
    public class NetSectionPrefab : PrefabBase
    {
        [System.Diagnostics.CodeAnalysis.AllowNull] public NetPieceInfo[] m_Pieces = Array.Empty<NetPieceInfo>();
        [System.Diagnostics.CodeAnalysis.AllowNull] public NetSubSectionInfo[] m_SubSections = Array.Empty<NetSubSectionInfo>();
    }
}

namespace UnityEngine
{
    public static class ScriptableObject { public static T CreateInstance<T>() where T : new() => new(); }
}

namespace BridgeBuilder.Bridges
{
    internal sealed class BridgeRoadContext
    {
        internal CompositionFlags Flags;
        internal BridgeRoadContext()
        {
            NetCompositionHelpers.GetRequirementFlags(new[] { NetPieceRequirements.Edge, NetPieceRequirements.Elevated },
                out Flags, out _);
        }
    }
}
