using BridgeBuilder.Bridges;
using Colossal.IO.AssetDatabase;
using UnityEngine;

internal static class CompatibilityCases
{
    internal static void Run()
    {
        foreach (bool decoded in new[] { false, true })
        {
            void Check(string[] declared, string[] authored, string[] targets, bool planar = false, bool fallback = false)
            {
                var source = new SurfaceAsset();
                source.floats["_WorldspaceUVScale"] = 3;
                foreach (var name in authored)
                    if (decoded) source.Layers[name] = new Texture2D(name);
                    else source.textures[name] = new TextureAsset { Pixels = new Texture2D(name) };
                AssetDatabase.global.Declare(declared);
                var owned = new List<AssetData>();
                if (!MovableMaterialCompatibility.TryCreate(source, "test", "Lift01", decoded ? null : new(), owned,
                    "custom shader", out var output, out var mapping, out var error))
                    throw new Exception(error);
                if (output.IsDefault != fallback || mapping.Planar != planar || (planar && mapping.Scale != 3) ||
                    source.Reads > 1 || source.Reads != source.Disposals || source.Leases != 0 ||
                    (fallback && owned.Count != 0) || output.textures.Count != targets.Length)
                    throw new Exception("Unexpected route or lifetime for " + string.Join(", ", declared));
                for (int i = 0; i < targets.Length; i++)
                    if (output.textures[targets[i]].Pixels?.Name != authored[i])
                        throw new Exception("Lost texture " + authored[i]);
            }

            Check(["_BaseColorMap", "_WorldspaceAlbedo", "_WorldspaceNormalMap", "_WorldspaceMaskMap"],
                ["_WorldspaceAlbedo", "_WorldspaceNormalMap", "_WorldspaceMaskMap"],
                ["_BaseColorMap", "_NormalMap", "_MaskMap"], planar: true);
            Check(["_BaseColorMap", "_BaseMap", "_NormalMap", "_BumpMap"], ["_BaseMap", "_BumpMap"],
                ["_BaseColorMap", "_NormalMap"]);
            Check(["_MaskMap", "_MetallicGlossMap", "_EmissiveColorMap", "_EmissionMap"],
                ["_MetallicGlossMap", "_EmissionMap"], ["_MaskMap", "_EmissiveColorMap"]);
            Check(["_CustomAlbedoA", "_CustomAlbedoB"], ["_CustomAlbedoB"], ["_BaseColorMap"]);
            Check(["_BaseColorMap", "_WorldspaceAlbedo"], ["_BaseColorMap", "_WorldspaceAlbedo"], ["_BaseColorMap"]);
            Check(["_UserPaving", "_BaseColorMap"], ["_UserPaving"], [], fallback: true);
        }

        // A real VT read failure must not be mistaken for an unbound layer.
        AssetDatabase.global.Declare(["_BaseColorMap", "_BaseMap"]);
        var broken = new SurfaceAsset { FailRead = true };
        broken.textures["_BaseMap"] = new TextureAsset();
        var assets = new List<AssetData>();
        if (MovableMaterialCompatibility.TryCreate(broken, "test", "Lift01", new(), assets,
            "custom shader", out _, out _, out var failure) || failure != "VT read failed" ||
            assets.Count != 0 || broken.Reads != 1 || broken.Leases != 0)
            throw new Exception("Missing or downgraded VT read failure.");

        var ordinary = new SurfaceAsset { isVTMaterial = false };
        ordinary.textures["_BaseColorMap"] = null!;
        ordinary.textures["_MainTex"] = new TextureAsset { Pixels = new Texture2D("paving") };
        if (!MovableMaterialCompatibility.TryCreate(ordinary, "test", "Lift01", null, new(),
            "custom shader", out var converted, out _, out _) || ordinary.Reads != 0 ||
            converted.textures["_BaseColorMap"] != ordinary.textures["_MainTex"])
            throw new Exception("Non-VT aliases must retain their native texture.");
        ordinary.textures["_BaseColorMap"] = new TextureAsset { isDummy = true };
        if (MovableMaterialCompatibility.TryCreate(ordinary, "test", "Lift01", null, new(),
            "custom shader", out _, out _, out _) || ordinary.Reads != 0 || ordinary.Leases != 0)
            throw new Exception("Unresolved non-VT texture accepted as optional.");

        // Neither an authored colour nor a projected decal should become a generic road.
        AssetDatabase.global.Declare(["_BaseColorMap"]);
        foreach (bool projected in new[] { false, true })
        {
            var source = new SurfaceAsset();
            if (!projected) source.colors["_Color"] = new Color(5);
            if (!MovableMaterialCompatibility.TryCreate(source, "test", "Lift01", new(), new(),
                "custom shader", out var output, out _, out _, projected) || output.IsDefault ||
                (projected ? !output.keywords.Contains("_ALPHATEST_ON") : output.colors["_BaseColor"] != new Color(5)))
                throw new Exception("Lost authored colour or decal protocol.");
        }
        Console.WriteLine("PASS optional VT layers, texture aliases, projection, native fallback, colour, decals and read failure");
    }
}
