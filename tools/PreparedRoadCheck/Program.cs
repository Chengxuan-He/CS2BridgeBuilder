using BridgeBuilder.Bridges;
using BridgeBuilder.Runtime;
using Colossal.IO.AssetDatabase;

int cases = 0;
foreach (var folder in Directory.GetDirectories(Path.GetFullPath(args[0])))
{
    string style = Path.GetFileName(folder);
    var surfacePath = Path.Combine(folder, "Road/NativeAsphalt.Surface");
    if (!File.Exists(surfacePath)) continue;
    var prepared = Read(surfacePath);
    BridgePreparedMaterials.Style = style; BridgePreparedMaterials.Prepared = prepared;
    var templates = AssetDatabase.global.resources.materialLibrary.Materials;
    templates[9001] = new Template { shader = null };
    templates[9002] = new Template { shader = new Shader { isSupported = false } };
    templates[9003] = new Template { shader = templates[0].shader };
    templates[9004] = new Template();
    templates[9005] = new Template();
    templates[9005].Description.m_Stacks = new[] { new StackProperties() };
    foreach (int template in new[] { 9000, 9001, 9002, 9003, 9004, 9005, 17 })
    {
        var custom = new SurfaceAsset { materialTemplateHash = template, isVTMaterial = template is 9004 or 9005 };
        var texture = new TextureAsset { id = Guid.NewGuid().ToString("N") };
        custom.textures["_CustomChannel"] = texture;
        bool fallback = template is 9000 or 9001 or 9002 or 9004;
        using var diagnostics = new BridgeBuilder.BridgeCreationDiagnostics(e => e as IOException);
        var warnings = BridgeBuilder.Mod.Log.Warnings;
        int priorWarnings = warnings.Count, reads = BridgePreparedMaterials.Reads;
        Require(MovableSurfaceAssets.TryReadSource(custom, out var resolved, out var issue, style) &&
            ReferenceEquals(resolved, fallback ? prepared : custom), "Road shader resolution: " + issue);
        Require(custom.materialTemplateHash == template && custom.textures.Single().Value == texture &&
            custom.Leases == 0 && prepared.Leases == 0 && custom.Saves == 0 && prepared.Saves == 0,
            "Road fallback must preserve the source, prepared descriptor and leases");
        Require(diagnostics.FileError == null && warnings.Count == priorWarnings + (fallback ? 1 : 0) &&
            BridgePreparedMaterials.Reads == reads + (fallback ? 1 : 0), "Only unsupported templates may borrow a road and warn");
        if (!fallback) continue;
        Require(!MovableSurfaceAssets.TryReadSource(custom, out _, out _) &&
            BridgePreparedMaterials.Reads == reads + 1, "Non-road requests remain strict");
        var damaged = new SurfaceAsset { materialTemplateHash = 0 };
        BridgePreparedMaterials.Prepared = damaged;
        try
        {
            Require(!MovableSurfaceAssets.TryReadSource(custom, out resolved, out issue, style) &&
                resolved == null && issue != null && damaged.Leases == 0, "Missing fallback textures are a failure");
        }
        finally { BridgePreparedMaterials.Prepared = prepared; }
        SurfaceAsset.Fault = "load";
        try
        {
            Require(!MovableSurfaceAssets.TryReadSource(custom, out resolved, out issue, style) &&
                resolved == null && issue != null && issue.Contains("IOException") && custom.Leases == 0 &&
                diagnostics.FileError is IOException,
                "Actual read failures must not become a road substitution");
        }
        finally { SurfaceAsset.Fault = ""; }
    }
    foreach (bool preview in new[] { false, true })
    foreach (float? scale in new float?[] { null, 0f, -1f, .03125f, .125f, .5f })
    {
        SurfaceAsset Source()
        {
            var source = new SurfaceAsset();
            foreach (var p in new[] { ("_WorldspaceAlbedo", "_BaseColorMap"), ("_WorldspaceNormalMap", "_NormalMap"), ("_WorldspaceMaskMap", "_MaskMap") })
                source.textures[p.Item1] = new TextureAsset { id = prepared.textures[p.Item2].id };
            if (scale.HasValue) source.floats["_WorldspaceUVScale"] = scale.Value;
            return source;
        }
        var capture = preview ? new PreviewGeometry() : null;
        var source = Source(); var owned = new List<AssetData>(); int before = Database.Created;
        Require(MovableRoadSurface.TryCreate("test-owner", style, source, capture, owned, out var result, out var uv, out var asphalt, out var error), "Source road result: " + error);
        Require(ReferenceEquals(result, source) && owned.Count == 0 && Database.Created == before, "Road binding preserves the native source and does not create a material or texture");
        Require(uv.Equals(scale ?? .125f) && ReferenceEquals(asphalt, source.textures["_WorldspaceAlbedo"]), "Original density and source texture preserved");
        Require(source.Leases == 0 && prepared.Leases == 0, "Balanced source lease; catalogue lease untouched");
        foreach (var property in new[] { "_WorldspaceAlbedo", "_WorldspaceNormalMap", "_WorldspaceMaskMap" })
        {
            var changed = Source(); changed.textures[property] = new TextureAsset { id = Guid.NewGuid().ToString("N") };
            var privateAssets = new List<AssetData>();
            Require(MovableRoadSurface.TryCreate("test-owner", style, changed, capture, privateAssets, out var different, out _, out _, out error), "Changed road result: " + error);
            Require(privateAssets.Count == 0 && ReferenceEquals(changed, different) && different.Saves == 0, "Changed source retains its original native descriptor");
            Require(!different.textures.ContainsKey("_ControlMask"), "No synthetic control mask on a borrowed descriptor");
            Require(different.textures.Values.Any(t => t.id == changed.textures[property].id) && changed.Leases == 0, "Changed texture reference retained");
        }
        foreach (int otherTemplate in new[] { 0, 11 })
        {
            var invalid = Source(); invalid.materialTemplateHash = otherTemplate; int reads = BridgePreparedMaterials.Reads;
            Require(!MovableRoadSurface.TryCreate("test-owner", style, invalid, capture, new(), out var rejected, out _, out _, out error) && rejected == null && error != null && error.Contains("owner=test-owner") && error.Contains("style="+style), "Missing worldspace protocol must fail");
            Require(invalid.Leases == 0 && BridgePreparedMaterials.Reads == reads, "Release unsupported source before catalogue access");
        }
        foreach (bool missing in new[] { false, true })
        {
            var invalid = Source(); int reads = BridgePreparedMaterials.Reads;
            if (missing) invalid.textures.Remove("_WorldspaceNormalMap");
            else invalid.textures["_WorldspaceNormalMap"].isDummy = true;
            Require(!MovableRoadSurface.TryCreate("test-owner", style, invalid, capture, new(), out var rejected, out _, out _, out error) && rejected == null && error != null && error.Contains("owner=test-owner") && error.Contains("style="+style), "Diagnosed result: Missing texture accepted");
            Require(invalid.Leases == 0 && BridgePreparedMaterials.Reads == reads, "Missing/dummy texture fails before binding and releases lease");
        }
        foreach(var fault in new[]{"load","second-load","unload"}) {
            var invalid=Source(); invalid.textures["_WorldspaceAlbedo"]=new TextureAsset {id=Guid.NewGuid().ToString("N")};
            var partial=new List<AssetData>(); SurfaceAsset.Fault=fault;
            using var diagnostics = new BridgeBuilder.BridgeCreationDiagnostics(e => e as IOException);
            try {
                Require(!MovableRoadSurface.TryCreate("test-owner",style,invalid,capture,partial,out var failed,out var failedScale,out var failedTexture,out error)
                    && failed==null && failedTexture==null && failedScale==0 && error!=null,"Native fault must not expose partial success: "+fault);
                Require(invalid.Leases==0 && partial.Cast<SurfaceAsset>().All(x=>x.Leases==0),"Native fault must balance source/result leases: "+fault);
                Require(diagnostics.FileError is IOException, "Native road I/O cause lost: " + fault);
            } finally {SurfaceAsset.Fault="";}
            int previous = invalid.Reads;
            using var retry = new BridgeBuilder.BridgeCreationDiagnostics(e => e as IOException);
            Require(MovableRoadSurface.TryCreate("test-owner",style,invalid,capture,partial,out var recovered,out _,out _,out error)
                && ReferenceEquals(invalid,recovered) && invalid.Reads==previous+2 && invalid.Leases==0 && retry.FileError==null,
                "Retry must reopen the source with no leaked references: "+fault);
        }
        cases++;
    }
}
Require(cases > 0, "No prepared roads inspected");
Console.WriteLine($"PASS production road binding: {cases} style/preview/density cases with original texture identity, missing dependencies, shader defaults, injected lease failures and retries.");
static SurfaceAsset Read(string path)
{
    using var r = new BinaryReader(File.OpenRead(path));
    Require(r.ReadUInt16() == 1 && r.ReadInt32() == 0 && !r.ReadBoolean(), "native non-VT road descriptor");
    var result = new SurfaceAsset { materialTemplateHash = 0 };
    int Count() { Require(r.ReadByte() == 255, "native property map"); return r.ReadInt32(); }
    for (int n = Count(); n > 0; n--) result.floats.Add(r.ReadString(), r.ReadSingle());
    Require(Count() == 0 && Count() == 0 && Count() == 0, "native empty maps");
    for (int n = Count(); n > 0; n--)
    {
        var property = r.ReadString(); Require(r.ReadByte() == 255, "native reference");
        var id = string.Concat(r.ReadBytes(16).Select(b => (b & 15).ToString("x") + (b >> 4).ToString("x")));
        result.textures.Add(property, new TextureAsset { id = id });
    }
    for (int n = Count(); n > 0; n--) result.keywords.Add(r.ReadString());
    Require(r.BaseStream.Position == r.BaseStream.Length, "native file consumed"); return result;
}
static void Require(bool ok, string reason) { if (!ok) throw new Exception(reason); }
