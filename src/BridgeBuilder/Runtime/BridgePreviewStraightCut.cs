using Colossal.Mathematics;
using Unity.Mathematics;

namespace BridgeBuilder.Runtime;

internal static class BridgePreviewStraightCut
{
    internal static float Parameter(Bezier4x3 start, Bezier4x3 end, float3 target)
    {
        var direction = start.d.xz - start.a.xz;
        var t = math.dot(target.xz - start.a.xz, direction) / math.lengthsq(direction);
        if (t <= 1f) return t;
        direction = end.d.xz - end.a.xz;
        return 1f + math.dot(target.xz - end.a.xz, direction) / math.lengthsq(direction);
    }
}
