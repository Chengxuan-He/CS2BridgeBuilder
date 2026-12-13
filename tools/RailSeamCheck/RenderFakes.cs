// Bounds fixtures use the vertical interval only. Actual curve arithmetic is
// covered by Test-BridgeRenderBounds.ps1 with the installed native assemblies.
using Colossal.Mathematics;
using Unity.Entities;

namespace Unity.Entities
{
    public class EntityQuery(params Entity[] entities)
    {
        public bool IsEmptyIgnoreFilter => entities.Length == 0;
        public Unity.Collections.NativeArray<Entity> ToEntityArray(Unity.Collections.Allocator allocator)
        {
            var array = new Unity.Collections.NativeArray<Entity>();
            array.AddRange(entities);
            return array;
        }
    }
}
namespace Colossal.Mathematics
{
    public struct Bounds1 { public float min, max; }
    public struct Point { public float y; }
    public struct Bounds3
    {
        public Point min, max;
        public static Bounds3 operator |(Bounds3 a, Bounds3 b)
            => new() { min = new() { y = Math.Min(a.min.y,b.min.y) }, max = new() { y = Math.Max(a.max.y,b.max.y) } };
    }
    public static class MathUtils { public static Bounds3 TightBounds(int curve) => default; }
}
namespace Unity.Mathematics
{
#pragma warning disable CS8981
    public static class math
    {
        public static float min(float a, float b) => Math.Min(a,b);
        public static float max(float a, float b) => Math.Max(a,b);
    }
#pragma warning restore CS8981
}
namespace Game.Net
{
    public class SearchSystem : GameSystemBase { }
    public struct Segment { public int m_Left, m_Right; }
    public struct NodeGeometry { public Bounds3 m_Bounds; public Segment m_Left, m_Right; public int m_Middle; }
}
namespace Game.Prefabs
{
    public struct NetCompositionMeshRef { public Entity m_Mesh; }
    public struct NetCompositionPiece { public Entity m_Piece; public Point m_Offset; }
    public struct MeshData { public Bounds3 m_Bounds; }
    public struct LodMesh { public Entity m_LodMesh; }
}
