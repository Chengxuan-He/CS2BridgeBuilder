using BridgeBuilder.Runtime;
using Colossal.IO.AssetDatabase;
using CS2Mods.Shared.Conversion;
using Game.Prefabs;
using Game.Rendering;
using UnityEngine;

namespace CS2Mods.Shared.Conversion
{
    // These fixtures contain native palette targets only. Provider edit
    // isolation is exercised against the real cloner in OptionalRoadBuilderCheck.
    internal static class PrefabGraphCloner
    {
        internal static PrefabBase? CopyProviderForEdit(PrefabBase source) => null;
    }
}

namespace UnityEngine
{
    public static class Application { public static string persistentDataPath = ""; }
    public static class JsonUtility
    {
        public static object? Input;
        public static T? FromJson<T>(string _) where T : class => Input as T;
        public static string ToJson(object _) => "";
    }
    public struct Vector4
    {
        public float x, y, z, w;
        public static implicit operator Vector4(Color c) => new() { x = c.r, y = c.g, z = c.b, w = c.a };
    }
    public class Material { public void SetVector(string key, Vector4 vector) { } }
}

namespace Colossal.IO.AssetDatabase
{
    public class PrefabAsset
    {
        public string path = "";
        private void SetUninitializedInstance(PrefabBase prefab) { }
    }
    public class SurfaceAsset
    {
        public string path = "", name = "";
        public int materialTemplateHash;
        public bool isObjectLoaded, FailOnce;
        public Dictionary<string, Vector4> vectors = new();
        public SurfaceAsset GetMeta() => this;
        public void UpdateVectors(Dictionary<string, Vector4> data)
        {
            vectors = data;
            if (FailOnce) { FailOnce = false; throw new IOException("injected refresh failure"); }
        }
    }
}

namespace Game.Prefabs
{
    public partial class PrefabBase
    {
        public string name = "";
        public PrefabAsset asset = null!;
        public T GetComponent<T>() => TryGet<T>(out var value) ? value : throw new InvalidOperationException();
        public bool Has<T>() => TryGet<T>(out _);
        public PrefabBase Clone(string label)
        {
            var clone = new PrefabBase { name = label };
            if (TryGet<UIObject>(out var ui)) clone.AddOrGetComponent<UIObject>().name = ui.name;
            return clone;
        }
    }
    public class UIObject { public string name = ""; }
    public class RenderPrefab : PrefabBase { public SurfaceAsset[] surfaceAssets = []; }
    public class LodProperties { public RenderPrefab[] m_LodMeshes = []; }
    public class NetPieceObjects { public NetPieceObjectInfo[] m_PieceObjects = []; }
    public class NetPieceObjectInfo { public PrefabBase m_Object = null!; }
    public class ObjectGeometryPrefab : PrefabBase { public ObjectMeshInfo[] m_Meshes = []; }
    public class ObjectMeshInfo { public PrefabBase m_Mesh = null!; }
    public class ObjectSubObjects { public ObjectSubObjectInfo[] m_SubObjects = []; }
    public class ObjectSubObjectInfo : NetPieceObjectInfo { }
    public class NetSectionPrefab : PrefabBase { public NetPieceInfo[] m_Pieces = null!; public NetSubSectionInfo[] m_SubSections = null!; }
    public class NetPieceInfo { public RenderPrefab m_Piece = null!; }
    public class NetSectionInfo { public NetSectionPrefab m_Section = null!; }
    public class NetSubSectionInfo : NetSectionInfo { }
    public class OverheadNetSections { public NetSectionInfo[] m_Sections = []; }
    public class NetSubObjects { public NetSubObjectInfo[] m_SubObjects = []; }
    public class NetSubObjectInfo : NetPieceObjectInfo { }
    public class PillarObject { }
    public class PrefabSystem
    {
        public PrefabBase[] Items = [];
        public void UpdatePrefab(PrefabBase item) { }
    }
}
namespace CS2Mods.Shared.Infrastructure
{
    internal static class PrefabCatalog
    {
        internal static IEnumerable<PrefabBase> GetAll(PrefabSystem system) => system.Items;
    }
}
namespace BridgeBuilder
{
    internal static class Mod
    {
        internal static class Log { internal static void Error(Exception e, string operation) => Last = e; internal static Exception? Last; }
    }
}
namespace BridgeBuilder.Settings { internal class Fixture { } }
namespace BridgeBuilder.Systems
{
    public partial class BridgeGenerationSystem
    {
        internal readonly PrefabSystem _prefabSystem = new();
        internal void Run(BridgeRuntimeRequest request) => CommitAppearance(request);
    }
}
namespace BridgeBuilder.Runtime
{
    internal static class BridgeRecoveryLocation { internal static string Path => System.IO.Path.Combine(Application.persistentDataPath, "..", "Backup"); }
    internal static class BridgeAssetCatalog { internal static object Find(string name) => name; }
    internal enum BridgeRuntimeAction { Appearance }
    internal sealed class BridgeRuntimeRequest
    {
        internal string PrefabName = "";
        internal ColorSet? Palette;
        internal int AppearanceRevision;
        internal BridgeRuntimeAction Action;
    }
    internal static class BridgeRuntimeRequests
    {
        internal static string Status = "";
        internal static BridgeRuntimeRequest? Pending;
        internal static BridgeRuntimeRequest? PendingAppearance(string owner) =>
            Pending?.PrefabName == owner ? Pending : null;
        internal static void Enqueue(BridgeRuntimeRequest request, string status) { Pending = request; Status = status; }
        internal static void Complete(string status) => Status = status;
        internal static void CompleteReportedFailure(string status) => Status = status;
    }
    internal static class BridgePreviewState { internal static int Revision => 1; }
    internal static class BridgeAssetMetadata
    {
        internal record Asset(string StyleId);
        internal static bool Decode(string input, out Asset asset) { asset = new(input); return true; }
    }
    internal static class BridgeNativeMaterialProgram
    {
        internal const int NetworkPalette = 0;
        internal static int DefaultQueue(int program) => 0;
        internal static bool TryIdentify(int hash, int queue, out int family) { family = hash; return true; }
    }
    internal static class BridgeZipExport { internal static void Invalidate(string owner) { } }
    internal static class BridgePrefabPersistence
    {
        internal static int Writes;
        internal static void Save(IReadOnlyList<PrefabCloneNode> nodes)
        {
            foreach (var node in nodes)
            {
                File.WriteAllText(node.ReplacementAsset!.path, "changed");
                Writes++;
            }
        }
    }
    internal readonly struct BridgeSurfaceLease : IDisposable
    {
        internal BridgeSurfaceLease(SurfaceAsset value) { }
        public void Dispose() { }
    }
    internal static class BridgePreviewSurfaceLease
    {
        internal static Material AcquireMaterial(SurfaceAsset surface) => new();
        internal static void ReleaseMaterial(SurfaceAsset surface) { }
    }
}
