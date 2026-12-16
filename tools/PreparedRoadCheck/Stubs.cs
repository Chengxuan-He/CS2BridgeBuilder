// Production routing/ownership test doubles. Real native serialization is checked
// separately by PreparedNativeCheck in the offline Unity editor process.
namespace Colossal.AssetPipeline
{
    internal sealed class Surface(string name, string template) : IDisposable
    { internal string name = name, Template = template; public void Dispose() { } }
}
namespace Colossal.IO.AssetDatabase
{
    internal class AssetData { }
    internal sealed class TextureAsset { internal string id = ""; internal bool isDummy; }
    internal sealed class SurfaceAsset : AssetData
    {
        internal readonly string id = Guid.NewGuid().ToString("N");
        internal string name = "Native Road";
        internal static string Fault = "";
        internal int materialTemplateHash = 17, Leases, Saves;
        internal Dictionary<string, TextureAsset> textures = new();
        internal Dictionary<string, float> floats = new();
        internal HashSet<string> keywords = new();
        internal object vectors = new(), ints = new(), colors = new();
        internal int[]? VTAtlassingInfos => null;
        internal bool isVTMaterial;
        internal int stackCount => isVTMaterial ? 1 : 0;
        internal int Reads;
        internal void PreRegisterToVT(int[] ignored) => throw new InvalidOperationException();
        internal void LoadHeader() { }
        internal void LoadProperties(bool useVT)
        {
            if (++Leases != 1) return;
            Reads++;
            if(Fault=="load" || (Fault=="second-load" && Reads==2)) throw new IOException("injected load");
        }
        internal void UnloadProperties() { Leases--; if(Fault=="unload")throw new IOException("injected unload"); }
        internal bool TryGetTexture(string property, out TextureAsset? texture) => textures.TryGetValue(property, out texture);
        internal bool TryGetFloatProperty(string property, out float value) => floats.TryGetValue(property, out value);
        internal void UpdateTextures(Dictionary<string, TextureAsset> values) => textures = values;
        internal void UpdateFloats(Dictionary<string, float> values) => floats = values;
        internal void UpdateKeywords(HashSet<string> values) => keywords = values;
        internal bool Save(int mipBias, bool force, bool saveTextures, bool vt) { Saves++; if(Fault=="save-throw")throw new IOException("injected save");return Fault!="save-false"; }
    }
    internal sealed class Database
    {
        internal static int Created;
        internal SurfaceAsset AddAsset(string path, Colossal.AssetPipeline.Surface data) { Created++; return new() { name = data.name, Leases = 1 }; }
    }
    internal static class AssetDatabase { internal static Database user = new(); internal static Global global = new(); }
    internal sealed class Global { internal Resources resources = new(); }
    internal sealed class Resources { internal Library materialLibrary = new(); }
    internal sealed class Library
    {
        internal readonly Dictionary<int, Template> Materials = new()
        { [0] = new(), [11] = new(), [16] = new(), [17] = new() };
        internal Template? GetMaterial(int id) => Materials.GetValueOrDefault(id);
        internal Description? GetMaterialDescription(int id) => GetMaterial(id)?.Description;
    }
    internal sealed class Description { internal StackProperties[]? m_Stacks = null; }
    internal sealed class StackProperties { internal string[] m_PropertyNames = new[] { "_BaseColorMap" }; }
    internal sealed class Shader { internal bool isSupported = true; }
    internal sealed class Template
    {
        internal readonly Description Description = new();
        internal Shader? shader = new();
        internal bool IsKeywordEnabled(string keyword) => false;
        internal float GetFloat(string property) => .125f;
    }
}
namespace BridgeBuilder
{
    internal static class Mod
    {
        internal static class Log
        {
            internal static readonly List<string> Warnings = new();
            internal static void Warn(string message) => Warnings.Add(message);
        }
    }
}
namespace BridgeBuilder.Runtime
{
    using Colossal.IO.AssetDatabase;
    internal static class BridgePreparedMaterials
    {
        internal readonly struct Result {
            internal readonly SurfaceAsset? Value;internal readonly string? Error;
            internal bool Success=>Error==null;
            internal Result(SurfaceAsset? value,string? error=null){Value=value;Error=error;}
            public static implicit operator Result(SurfaceAsset? value)=>new Result(value);
        }

        internal static string Style = "";
        internal static SurfaceAsset Prepared = null!;
        internal static int Reads;
        internal static Result Road(string style)
        { if (style != Style) throw new Exception("Wrong material style"); Reads++; return Prepared; }
    }
    internal static class BridgePrefabPersistence { internal static string ResourcePath(string name, string category) => category + "/" + name; }
}
namespace BridgeBuilder.Bridges
{
    using Colossal.IO.AssetDatabase;
    internal sealed class PreviewGeometry { internal Database NativeAssets = new(); internal void RetainSurfaceProperties(SurfaceAsset surface) { } }
}
