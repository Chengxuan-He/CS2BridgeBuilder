using BridgeBuilder.Runtime;
using System.Security.Cryptography;
using Source = BridgeBuilder.Runtime.BridgeDependencyCopies.Source;

var root = Path.GetFullPath(args[0]);
var styles = new[] { "Draw01", "Draw02", "Draw03", "Lift01", "Lift02", "Lift03", "Lift04", "Lift05", "PedestrianDraw01", "PedestrianDraw02" };
var digest = new Dictionary<string, string>();
const string color = "bc2e09a359ba8e1f4b41c417b5f631af";
const string normal = "d9d33ecb2b319859d2d356059bc00b22";
const string mask = "9a7a7da8813bd92cf48a0f9a4052e651";
const string control = NativeNeutralControl.Cid;
if (args.Length > 1) NativeNeutralControl.Verify(args[1]);
int surfaces = 0, lanes = 0, caches = 0;
var road = new[] { "b00176216b0ce36579bce6fc675cfb77", "9f446790360787756b0e5909db12e200", "375b871b66aaf675dacef141eb2a9810", control };
var paint = new[] { color, normal, mask };
foreach (var style in styles)
{
    Check(style, "Paint/SkinnedPaint.Surface", new[] { control }, paint);
    Check(style, "Cable/SkinnedCable.Surface", new[] { control }, Array.Empty<string>());
    foreach (var file in Directory.GetFiles(Path.Combine(root, style, "Lanes"), "*.Surface", SearchOption.AllDirectories))
        Check(style, Path.GetRelativePath(Path.Combine(root, style), file), null, Array.Empty<string>());
}
foreach (var style in styles.Concat(new[] { "ClarkStreet", "SwingBridge" }))
    Check(style, "Road/NativeAsphalt.Surface", road, Array.Empty<string>());
Require(lanes == 26 * styles.Length && caches == 21 * styles.Length, $"lane/cache coverage {lanes}/{caches}");
Require(!Directory.EnumerateDirectories(root, "*", SearchOption.AllDirectories).Any(d => !Directory.EnumerateFileSystemEntries(d).Any()), "empty material directory");
Console.WriteLine($"PASS {surfaces} prepared surfaces including {lanes} lanes and {caches} MidMips edges, {digest.Count} distinct packaged identities, full paint mips and two independent owner snapshots per variant.");

void Check(string style, string relative, string[]? builtin, string[] packaged)
{
    string folder = Path.Combine(root, style), file = Path.Combine(folder, relative);
    bool lane = builtin == null;
    string seed = File.ReadAllText(file + ".cid").Trim();
    string? cache = lane ? BridgePreparedMaterialFiles.CacheFor(seed) : null;
    // Only the native stack properties are omitted. The external archive check independently
    // verifies lane VT references. Paint, road and cable must match the exact reviewed set.
    string[] Read(byte[] bytes) => BridgeSurfaceReferences.TryRead(bytes, (_, key) =>
        lane && key is "_BaseColorMap" or "_NormalMap" or "_MaskMap" or "_ControlMask" or "_EmissiveColorMap",
        out var refs, out var error) ? refs : throw new InvalidDataException(error);
    var references = Read(File.ReadAllBytes(file));
    builtin ??= references;
    Require(references.ToHashSet().SetEquals(builtin.Concat(packaged)), "wrong texture references: " + file);
    Require(BridgePreparedMaterialFiles.TryRead(folder, Path.GetDirectoryName(relative)!, Path.GetFileName(file),
        out var inputs, out var preflight, Read, id => Require(builtin.Contains(id), "unreviewed dependency: " + id),
        _ => cache != null ? 3 : 0), preflight ?? "preflight: " + file);
    var graph = new Dictionary<string, Source>();
    foreach (var input in inputs)
    {
        var bytes = File.ReadAllBytes(input.Path);
        string id = input.Cid, extension = Path.GetExtension(input.Path);
        var hash = Convert.ToHexString(SHA256.HashData(bytes));
        if (digest.TryGetValue(id, out var previous)) Require(hash == previous, "CID collision: " + id);
        digest[id] = hash;
        if (extension == ".Texture") Texture(id, bytes);
        graph.Add(id, new Source
        {
            Extension = extension, NativeFileName = Path.GetFileName(input.Path), Bytes = bytes,
            SerializedReferences = id != seed ? null : cache == null ? references : references.Append(cache).ToArray()
        });
    }
    Require(graph.Keys.ToHashSet().SetEquals(packaged.Append(seed).Concat(cache == null ? Array.Empty<string>() : new[] { cache })), "wrong snapshot graph: " + file);
    string test = Path.Combine(Path.GetTempPath(), "PreparedMaterialCheck-" + Guid.NewGuid());
    string first = "b" + Guid.NewGuid(), second = "b" + Guid.NewGuid();
    try
    {
        foreach (var owner in new[] { first, second })
        {
            Require(BridgeDependencyCopies.Save(test, owner, new[] { seed },
                id => graph.GetValueOrDefault(id) ?? (builtin.Contains(id) ? new Source { Builtin = true } : null),
                out var count, out var error, out _), error);
            Require(count == graph.Count, "exact snapshot dependency count");
            VerifyOwner(owner);
        }
        Directory.Delete(BridgeDependencyCopies.Folder(test, first), true);
        VerifyOwner(second);
        foreach (var input in inputs)
            Require(File.ReadAllBytes(input.Path).SequenceEqual(graph[input.Cid].Bytes), "prepared source was altered");
    }
    finally { if (Directory.Exists(test)) Directory.Delete(test, true); }
    surfaces++;
    if (lane) lanes++;
    if (cache != null) caches++;

    void VerifyOwner(string owner)
    {
        foreach (var pair in graph)
        {
            string snapshot = Path.Combine(BridgeDependencyCopies.Folder(test, owner), pair.Value.Extension == ".MidMips"
                ? Path.Combine(pair.Key, "TS512_MB3.MidMips") : pair.Key + pair.Value.Extension);
            Require(File.ReadAllBytes(snapshot).SequenceEqual(pair.Value.Bytes), "wrong owner payload: " + snapshot);
            Require(File.ReadAllText(snapshot + ".cid").Trim() == pair.Key, "wrong owner CID: " + snapshot);
        }
    }
}

static void Texture(string id, byte[] bytes)
{
    using var hash = new BinaryReader(new MemoryStream(SHA256.HashData(bytes)));
    Require(BridgeSurfaceReferences.ReadHash(hash) == id, "paint texture differs from reviewed bytes");
    using var stream = new MemoryStream(bytes);
    using var r = new BinaryReader(stream);
    Require(r.ReadUInt16() == 5, "native Texture v5");
    int w = r.ReadUInt16(), h = r.ReadUInt16(), depth = r.ReadUInt16(), mips = r.ReadByte(), format = r.ReadByte(), dimension = r.ReadByte();
    int filter = r.ReadByte(), wrap = r.ReadByte(), aniso = r.ReadByte(), compressed = r.ReadInt32();
    Require(depth == 1 && dimension == 2 && filter == 2 && wrap == 1, "trilinear clamped 2D texture");
    if (id == color)
    {
        Require(w == 2048 && h == w && mips == 12 && format == 108 && aniso == 16, "original BC7 color mip chain");
        Require(compressed == stream.Length - stream.Position && r.ReadUInt32() == 0xfd2fb528, "native ZSTD color payload");
    }
    else
    {
        Require(w == 1 && h == 1 && mips == 1 && format == 48 && aniso == 1 && compressed == -1, "raw RGBAHalf PBR channel");
        Require(stream.Length - stream.Position == 8 && Convert.ToHexString(r.ReadBytes(8)) ==
            (id == normal ? "003C0038003C0038" : "003C003C003C003C"), "flat normal or white mask");
    }
}
static void Require(bool value, string reason) { if (!value) throw new Exception(reason); }

namespace BridgeBuilder.Runtime
{
    internal static class BridgeAssetInfo
    {
        internal static bool IsPrefabName(string n) => System.Text.RegularExpressions.Regex.IsMatch(n, @"\Ab[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}\z");
    }
}
