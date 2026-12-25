using Game.Prefabs;
using BridgeBuilder.Bridges;

namespace Game.Prefabs
{
    class PrefabSystem
    {
        public PrefabSystem World => this;
        public T GetOrCreateSystemManaged<T>() where T : new() => new();
    }
    class NetGeometryPrefab(string id)
    {
        public string name = id;
        public object asset = new();
        public List<object> components = new();
        public T? GetComponent<T>() where T : class => components.OfType<T>().SingleOrDefault();
    }
    class RoadPrefab(string id) : NetGeometryPrefab(id);
    class CustomRoad(string id) : RoadPrefab(id);
    class TrackPrefab(string id) : NetGeometryPrefab(id);
    record UIObject(string m_Icon);
    class AuxiliaryNets
    {
        public AuxiliaryNetInfo[] m_AuxiliaryNets = [];
    }
    enum NetInvertMode { Never, Always, Conditional }
    record AuxiliaryNetInfo(NetGeometryPrefab m_Prefab, Position m_Position, NetInvertMode m_InvertWhen);
    record Position(float y);
}

namespace BridgeBuilder.Runtime
{
    static class BridgeFileAccess
    {
        public static string LogicalUnder(string path, string root) => throw new NotImplementedException();
    }
    static class BridgeInspectionAssets
    {
        public record Entry(string Owner, string Path, NetGeometryPrefab Prefab, object Asset);
    }
}

namespace BridgeBuilder.Bridges
{
    record Deck(NetGeometryPrefab Prefab, float Width)
    {
        public bool IsRoad => Prefab is RoadPrefab;
    }
    static class DeckCatalog
    {
        public static int Scans;
        public static bool Scanned => Scans > 0;
        public static void Rebuild(PrefabSystem system, object roads) => Scans++;
        public static Deck? Find(string? id) => id switch
        {
            "road" => new Deck(new CustomRoad(id), 19),
            "rail" => new Deck(new TrackPrefab(id), 7),
            _ => null
        };
    }
    static class RoadBuilderCompatibility
    {
        public static object FindRoads(PrefabSystem system) => new();
    }
    static class BridgeGeneratorBase
    {
        public static float WidthOf(NetGeometryPrefab prefab, float fallback) => fallback;
    }
    record BridgeStyleVariant(string Name, string? RecordedIcon, NetGeometryPrefab Donor,
        AuxiliaryNetInfo? LowerDeck = null, bool IsAvailable = true)
    {
        public bool IsDoubleDeck => LowerDeck != null;
    }
    record BridgeStyle(string Id, params BridgeStyleVariant[] Variants)
    {
        public List<(float Width, bool Road)> Measured = [];
        public record Selection(BridgeStyleVariant? Variant);
        public Selection Select(float width, bool road, bool doubleDeck)
        {
            Measured.Add((width, road));
            return new(Variants.FirstOrDefault(v => v.IsDoubleDeck == doubleDeck && v.IsAvailable));
        }
    }
    static class BridgeStyleCatalog
    {
        public static int Scans;
        public static bool Scanned => Scans > 0;
        public static BridgeStyle? Current;
        public static void Rebuild(PrefabSystem system, string[] owners)
        {
            if (!owners.SequenceEqual(["owner", "other"])) throw new Exception("Incomplete owner snapshot");
            Scans++;
        }
        public static BridgeStyle? Find(string id) => Current?.Id == id ? Current : null;
    }
    static class BridgeStyleDefinitions
    {
        public static bool SupportsDeckMode(string style, bool doubleDeck) => style != "Unsupported";
    }
    static class BridgeIconSource
    {
        public static Exception? Failure;
        public static int Reads;
        public static byte[] Read(string style, string uri)
        {
            Reads++;
            if (Failure != null) throw Failure;
            return [1];
        }
    }
    static class BridgeSvgFactory
    {
        public static string PermanentDataUri(string style, string uri, Func<string, string, byte[]> read,
            Func<string, byte[], Task<string>> generate) =>
            "data:" + generate(uri, read(style, uri)).GetAwaiter().GetResult();
    }
}

namespace BridgeBuilder.Systems
{
    class BridgeRoadWidthSystem
    {
        public Task<string> BridgeSvg(string style, string uri, byte[] bytes,
            NetGeometryPrefab upper, NetGeometryPrefab? lower, BridgeStyleVariant variant,
            NetGeometryPrefab root, NetGeometryPrefab? carried)
        {
            var link = root.GetComponent<AuxiliaryNets>()?.m_AuxiliaryNets.Single(l => l.m_Prefab == carried);
            return Task.FromResult($"{uri}|{upper.name}|{lower?.name}|{carried?.name}|{link?.m_InvertWhen}");
        }
    }
}
