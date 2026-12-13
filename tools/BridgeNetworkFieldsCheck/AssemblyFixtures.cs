using Game.Prefabs;
using Unity.Mathematics;

namespace CS2Mods.Shared.Infrastructure
{
    internal static class PrefabCatalog
    {
        internal static IEnumerable<PrefabBase> GetAll(PrefabSystem system) => system.Items;
    }
    internal sealed class ExportSettings { public string NamePrefix = "bridge"; }
    internal sealed class ExportReport
    {
        public void Warning(string message) { }
        public void Note(string message) { }
    }
}

namespace Unity.Mathematics
{
    public struct float3(float x, float y, float z)
    {
        public float x = x, y = y, z = z;
    }
}

namespace Game.Prefabs
{
    public enum NetObjectPlacement
    {
        Node, NodeBeforeFixedSegment, NodeBetweenFixedSegment, NodeAfterFixedSegment,
        EdgeMiddleFixedSegment, EdgeEndsFixedSegment, EdgeStartFixedSegment, EdgeEndFixedSegment,
        EdgeEndsOrNodeFixedSegment, EdgeStartOrNodeFixedSegment, EdgeEndOrNodeFixedSegment
    }
    public enum NetInvertMode { Always, Never }
    public enum NetPieceRequirements { Node }
    public class PillarObject : ComponentBase { }
    public class MarkerObjectPrefab : ObjectPrefab { }
    public partial class RoadPrefab { public PrefabBase? m_ZoneBlock; }
    public partial class TrackPrefab { public int m_TrackType; }
    public partial class NetGeometryPrefab { public PrefabBase? m_AggregateType; }
    public partial class AuxiliaryNets { public bool m_LinkEndOffsets; }
    public partial class AuxiliaryNetInfo { public float3 m_Position; public NetInvertMode m_InvertWhen; }
    public partial class NetSectionInfo
    {
        public NetPieceRequirements[]? m_RequireAll, m_RequireAny, m_RequireNone;
        public float3 m_Offset;
        public bool m_Invert, m_Flip, m_HalfLength;
        public int m_HiddenLayers;
    }
    public partial class NetSubObjectInfo
    {
        public float3 m_Position;
        public int m_Rotation, m_FixedIndex, m_Spacing;
        public bool m_AnchorTop, m_AnchorCenter, m_RequireDeadEnd, m_RequireOrphan;
        public NetObjectPlacement m_Placement;
    }
}

namespace BridgeBuilder.Bridges
{
    internal sealed record Deck(NetGeometryPrefab Prefab, object? Road = null);
    internal static class RoadBuilderCompatibility { public static bool OwnsPrefab(PrefabBase prefab) => false; }
    internal static class SpeedLimitFix
    {
        public static void Apply(RoadPrefab road, object source, CS2Mods.Shared.Infrastructure.ExportReport report) =>
            throw new NotSupportedException();
    }
    internal sealed class BridgeStyleVariant
    {
        public OverheadNetSections? Overhead { get; init; }
        public NetSubObjects? SubObjects { get; init; }
    }
    internal static class BridgeStyleDefinitions
    {
        public static bool PreservesOverheadGeometry(string style, string section) => false;
    }
    internal static class BridgeTowers { public static bool BringsItsOwnRailings(string style) => false; }
    internal static class TowerWidening { public static float Spread(float x, float extra) => x; }
    internal abstract partial class BridgeGeneratorBase
    {
        private readonly CS2Mods.Shared.Infrastructure.ExportReport _report = new();
        private TowerFactory? _towers => null;
    }
    internal sealed class FixedBridge : BridgeGeneratorBase
    {
        internal void Assemble(NetGeometryPrefab network, NetSubObjectInfo[] items) =>
            CopySubObjects(network, new() { SubObjects = new() { m_SubObjects = items } }, 0);
    }
    internal sealed class TowerFactory
    {
        public string StyleId => "fixture";
        public NetSectionPrefab WidenSection(NetSectionPrefab s, string owner, float extra, bool preserve) => s;
        public T ResolveOriginal<T>(string name) where T : new() => new();
        public void AdoptMovableSections(PrefabBase[] items) { }
    }
    internal static class Lift01NetworkData
    {
        public enum Role { Deck, Side }
        public static NetSectionInfo[] ConvertSections(string owner, NetSectionInfo[] sections,
            IReadOnlyList<Role> roles, out PrefabBase[] created) { created = []; return sections; }
        public static void ApplyBridge(Bridge bridge) { }
        public static NetSubObjectInfo[] StructurePlacements(StaticObjectPrefab pier, StaticObjectPrefab mechanism) =>
            [new() { m_Object = pier }, new() { m_Object = mechanism }];
    }
    internal static class MovableBarrierRules
    {
        public static void Apply(string owner, NetSectionInfo[] sections, ref PrefabBase[] created, ObjectPrefab barrier) { }
    }
}
