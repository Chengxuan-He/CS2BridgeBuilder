namespace Colossal.IO.AssetDatabase
{
    internal sealed class SurfaceAsset
    {
        internal readonly (string guid, int type) id = (Guid.NewGuid().ToString("N"), 0);
        internal bool isBuiltin => false;
        internal int Reads;
        internal bool FailRead;
        internal bool TryGetTexture(string property, out SurfaceAsset? texture)
        { texture = null; return false; }
    }
}
namespace BridgeBuilder.Runtime
{
    internal readonly struct BridgeSurfaceLease : IDisposable
    {
        internal BridgeSurfaceLease(Colossal.IO.AssetDatabase.SurfaceAsset surface)
        {
            surface.Reads++;
            if (surface.FailRead) throw new IOException("Selected surface read failed.");
        }
        public void Dispose() { }
    }
}
namespace BridgeBuilder.Bridges
{
    // Receiver coverage uses no decal regions.
    internal static class MovableNativeDecals
    {
        internal sealed class Region
        {
            internal UnityEngine.Vector3 Center => throw new NotSupportedException();
            internal UnityEngine.Vector3 Half => throw new NotSupportedException();
            internal UnityEngine.Vector3 Right => throw new NotSupportedException();
            internal UnityEngine.Vector3 Forward => throw new NotSupportedException();
            internal bool Overlaps(MovableRoadGeometry.Triangle triangle) => throw new NotSupportedException();
        }
    }
}
namespace BridgeBuilder
{
    internal static class Mod
    {
        internal static readonly Logger Log = new();
        internal sealed class Logger { internal void Info(string value) { } }
    }
}
