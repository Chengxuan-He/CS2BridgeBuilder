using Colossal.AssetPipeline;
using Colossal.IO.AssetDatabase;
using UnityEngine;

// External shader, database and VT decoding boundaries only. The production converter
// chooses each channel, writes the descriptor and owns the source/reader lifetimes.
namespace UnityEngine
{
    internal record struct Color(int Value) { public static Color white => new(1); public static Color black => new(0); }
    internal record struct Vector4(float x, float y, float z, float w);
    internal record Texture2D(string Name);
    internal class Material(Dictionary<string, Texture2D> layers)
    {
        public object shader => this;
        public string[] shaderKeywords => [];
        public int renderQueue => 2000;
        public bool HasProperty(string name) => layers.ContainsKey(name);
        public float GetFloat(string name) => throw new NotSupportedException();
        public Color GetColor(string name) => throw new NotSupportedException();
        public object GetTexture(string name) => layers[name];
    }
}

namespace Colossal.AssetPipeline
{
    internal class Surface(string label, string template) : IDisposable
    {
        public string name => label + template;
        public void Dispose() { }
    }
}

namespace Colossal.IO.AssetDatabase
{
    internal class AssetData { }
    internal class TextureAsset : AssetData
    {
        public Texture2D? Pixels;
        public bool isDummy { get; init; }
        public void SetData(Texture2D pixels) => Pixels = pixels;
        public void Save(bool compress) { }
        public void Unload() { }
    }
    internal class SurfaceAsset : AssetData
    {
        public int id => 5;
        public int materialTemplateHash => 1001;
        public bool isVTMaterial { get; init; } = true;
        public bool IsDefault, FailRead;
        public int Reads, Disposals, Leases;
        public readonly Dictionary<string, Texture2D> Layers = new();
        public Dictionary<string, float> floats = new();
        public Dictionary<string, Color> colors = new();
        public Dictionary<string, TextureAsset> textures = new();
        public HashSet<string> keywords = new();
        public void UpdateTextures(Dictionary<string, TextureAsset> value) => textures = value;
        public void UpdateColors(Dictionary<string, Color> value) => colors = value;
        public void UpdateFloats(Dictionary<string, float> value) => floats = value;
        public void UpdateKeywords(HashSet<string> value) => keywords = value;
        public bool Save(int mipBias, bool force, bool saveTextures, bool vt) => true;
    }
    internal class AssetDatabase
    {
        public static readonly AssetDatabase global = new(), user = new();
        public AssetDatabase resources => this;
        public AssetDatabase materialLibrary => this;
        public record Stack(string[] m_PropertyNames);
        public Stack[] m_Stacks = [];
        public void Declare(string[] names) => m_Stacks = [new(names)];
        public AssetDatabase GetMaterialDescription(int hash) => this;
        public Material GetMaterial(int hash) => new(new());
        public SurfaceAsset AddAsset(string path, Surface data) => new() { Leases = 1 };
        public T AddAsset<T>(string path) where T : new() => new();
    }
}

namespace BridgeBuilder.Runtime
{
    internal class PreviewGeometry
    {
        public readonly AssetDatabase NativeAssets = new();
        public void RetainSurfaceProperties(SurfaceAsset surface) { }
    }
    internal static class BridgeSurfaceLease
    {
        public static void AcquireProperties(SurfaceAsset source) => source.Leases++;
        public static void ReleaseProperties(SurfaceAsset source) => source.Leases--;
    }
    internal static class BridgeCreationDiagnostics { public static void Capture(Exception exception) => throw exception; }
    internal static class BridgePreparedMaterials
    {
        public static (bool Success, SurfaceAsset Value, string? Error) Road(string style) => (true, new(), null);
    }
    internal static class BridgePrefabPersistence { public static string ResourcePath(string key, string kind, string extension) => key; }
}

namespace BridgeBuilder.Bridges
{
    internal static class MovableRoadGeometry
    {
        public record struct Vertex(Vector4 Position, Vector4 Normal, Vector4 Tangent, Vector4 UV, Color Color);
    }
    internal static class Mod { public static class Log { public static void Warn(string text) { } } }
    internal static class MovableSurfaceAssets
    {
        internal static bool TryDefaultRoad(SurfaceAsset source, string style, string reason,
            out SurfaceAsset output, out string? error)
        { output = new() { IsDefault = true }; error = null; return true; }
    }
    internal class MovableSurfaceReader(SurfaceAsset source)
    {
        public static bool TryRead(SurfaceAsset input, out MovableSurfaceReader reader, out string? error)
        {
            input.Reads++;
            reader = input.FailRead ? null! : new(input);
            error = input.FailRead ? "VT read failed" : null;
            return !input.FailRead;
        }
        public bool HasAuthoredTexture(string property) => source.Layers.ContainsKey(property);
        public Material Material => new(source.Layers);
        public bool TryDispose(out string? error) { source.Disposals++; error = null; return true; }
    }
}
