using System;
using BridgeBuilder.Runtime;
using Colossal.IO.AssetDatabase;
using UnityEngine;
using Patch = BridgeBuilder.Bridges.MovableExistingRoadSurface.Patch;
using Partition = BridgeBuilder.Bridges.MovableRoadGeometry.Partition;
using Type = BridgeBuilder.Bridges.MovableRoadAppearance.Type;

namespace BridgeBuilder.Bridges;
internal static class ClarkStreetAppearance
{
    internal static MovableRoadAppearance.Level Create(int lod, SurfaceAsset native, float delta, Pose pose, MovableSelectedRoadLayout layout)
    {
        var data = HardcodedNumbers.Load("Types_ClarkStreet_Appearance");
        var header = lod * (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[0]);
        var count = data.I32[header];
        var integers = data.I32[header + (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[1])];
        var cursor = data.I32[header + (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[2])];
        var patches = new Patch[count + (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[3])];
        var support = new Type[count + (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[4])];
        patches[(Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[5])] = new Patch(Vector2.zero, Vector2.one);
        var car = new Partition((Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[6]));
        var walk = car;
        var transform = Matrix4x4.TRS(pose.position, pose.rotation, Vector3.one);
        var projection = transform.transpose;
        for (var domain = (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[7]); domain < count; domain++)
        {
            var kind = data.I32[integers++];
            var side = data.I32[integers++];
            var scaled = data.I32[integers++] != (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[8]);
            var planeCount = data.I32[integers++];
            var min = new Vector2(data.F32[cursor], data.F32[cursor + (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[9])]);
            var max = new Vector2(data.F32[cursor + (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[10])], data.F32[cursor + (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[11])]);
            cursor += (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[12]);
            var half = data.F32[data.F32.Length - (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[13])];
            var scale = scaled ? half / (half + delta) : (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.F32[0]);
            // Carriageway replacement follows the actual selected surface envelope;
            // sidewalks are independently classified by their source occurrences.
            if (kind == Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[14])
                scale = side < Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[15] ? -half / layout.SurfaceSpan.x : half / layout.SurfaceSpan.y;
            var shift = scaled ? (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.F32[1]) : side * delta;
            var u = new Vector4(data.F32[cursor] * scale, (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.F32[2]), data.F32[cursor + (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[16])], data.F32[cursor + (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[17])] - data.F32[cursor] * shift);
            var v = new Vector4(data.F32[cursor + (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[18])] * scale, (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.F32[3]), data.F32[cursor + (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[19])], data.F32[cursor + (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[20])] - data.F32[cursor + (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[21])] * shift);
            cursor += (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[22]);
            var index = domain + (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[23]);
            support[index] = kind == (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[24]) || kind == (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[25]) ? Type.Asphalt : kind == (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[26]) ? Type.Curb : Type.Sidewalk;
            if (kind == Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[27])
            {
                // The moving grating's source axes are +X/+Z on both leaves.
                // The stationary abutments retain their distinct asphalt appearance.
                // The moving partition expands; its texture metric does not.
                var grating = HardcodedNumbers.Load("Types_ClarkStreet_Grating");
                u = new Vector4(grating.F32[Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[28]], Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.F32[4], Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.F32[5], Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.F32[6]);
                v = new Vector4(Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.F32[7], Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.F32[8], grating.F32[Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[29]], Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.F32[9]);
                patches[index] = new Patch(Vector2.zero, Vector2.one, projection * u, projection * v, BridgePreparedMaterials.RepeatUnit("ClarkStreet", lod == Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[30] ? "0f4bc29ca7d5368ddb0b4e830cbbde7d92ffa18a0d4dc31840b0cad4452b74cc" : "75a3a2e1f254663b3d86672b8131af3bd992f59df350f0a9b7f9bf0378b2c09c"), preparedUnit: true, repeatU: true, repeatV: true, projectTangent: true);
            }
            else if (kind == Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[31])
            {
                // Fixed running caps keep their asphalt category and physical bounds.
                // The authored pure asphalt repeat retains the source's two-dimensional
                // grain density independently of the selected road's width.
                u = new Vector4(Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.F32[10], Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.F32[11], Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.F32[12], Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.F32[13]);
                v = new Vector4(Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.F32[14], Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.F32[15], Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.F32[16], Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.F32[17]);
                patches[index] = new Patch(Vector2.zero, Vector2.one, projection * u, projection * v, BridgePreparedMaterials.RepeatUnit("ClarkStreet", lod == Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[32] ? "1a63dbb239ca3da43c118dc2c5f620b140fc709802a1d42ce743d3e2079c1725" : "9b7750638acf826259f9e69fd7487ed433934a7f12a750d1f2d778c4de81290f"), preparedUnit: true, repeatU: true, repeatV: true, projectTangent: true);
            }
            else if (kind <= (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[33]))
            {
                var unitMin = new Vector2((Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.F32[18]), kind == (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[34]) ? (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.F32[19]) : (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.F32[20]));
                var unitMax = new Vector2((Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.F32[21]), kind == (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[35]) ? (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.F32[22]) : (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.F32[23]));
                var sx = (unitMax.x - unitMin.x) / (max.x - min.x);
                var sy = (unitMax.y - unitMin.y) / (max.y - min.y);
                u *= sx;
                u.w += unitMin.x - min.x * sx;
                v *= sy;
                v.w += unitMin.y - min.y * sy;
                patches[index] = new Patch(unitMin, unitMax, projection * u, projection * v, BridgePreparedMaterials.RepeatUnit("ClarkStreet", Unit(lod, kind)), preparedUnit: true, repeatU: false, repeatV: kind != (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[36]), projectTangent: true).WithFiniteSampling(Vector2.zero, Vector2.one);
            }
            else
                patches[index] = new Patch(min, max, projection * u, projection * v, surface: native, sourceUv: true, projectTangent: true);
            var isCar = kind == (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[37]) || kind == (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[38]);
            var outside = isCar ? car : walk;
            var inside = new Partition(index);
            for (var edge = (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[39]); edge < planeCount; edge++)
            {
                var x = data.F32[cursor++];
                var z = data.F32[cursor++];
                var offset = data.F32[cursor++];
                var frame = Matrix4x4.identity;
                frame.m00 = z;
                frame.m02 = -x * scale;
                frame.m20 = x * scale;
                frame.m22 = z;
                frame.m23 = offset - x * shift;
                inside = new Partition(frame * transform, outside, inside);
            }

            if (isCar)
                car = inside;
            else
                walk = inside;
        }

        return new MovableRoadAppearance.Level(native, patches, support, car, walk);
    }

    private static string Unit(int lod, int kind) => (lod == (Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs.Values.I32[40]), kind) switch
    {
        (false, 0) => "12300ce128702a18ae0014059f90482bef18cfb511c72e2698c0f9a769e9f57e",
        (false, 1) => "5cbff9f7e8d6bed251f972d59351cd55e411d924e94bd193e2ce836e75a1e78c",
        (false, 2) => "79b023c8f5518295cd67f3dd9005038ed5f3b9182f9fe974d6a9f575af901032",
        (true, 0) => "f90c2c3d362839cd253b8212d2516550dd5ef5545925ab5485b729ca49fba560",
        (true, 1) => "eab4f45dfb51cf4523ab94808c5d6e35c3d1d572745ba6e838a35a9ff7794dce",
        (true, 2) => "d920395eacc238415bf5901fb41749079aa13c18c73e14e1ab2034e965b1858f",
        _ => throw new ArgumentOutOfRangeException(nameof(kind))};
}

// Embedded numerical arrays: Types_ClarkStreet_ClarkStreetAppearance_cs
internal static class Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs
{
    static Numeric_Types_ClarkStreet_ClarkStreetAppearance_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_ClarkStreet_ClarkStreetAppearance_cs");
}
