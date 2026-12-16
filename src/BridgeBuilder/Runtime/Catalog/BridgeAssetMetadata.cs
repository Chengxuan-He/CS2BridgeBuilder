using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace BridgeBuilder.Runtime;

/// <summary>Reads and edits scalar metadata in the existing prefab, preserving its Odin graph verbatim.</summary>
internal static class BridgeAssetMetadata
{
    internal const string NativeType = "Game.Prefabs.UIObject, Game";
    internal const string Prefix = "BridgeBuilder.Data.v2:";
    internal static string Encode(BridgeAssetInfo e) => Prefix + Convert.ToBase64String(Encoding.UTF8.GetBytes(
        string.Join("\n", new[] { e.PrefabName, e.DisplayName, e.UpperDeckId, e.LowerDeckId ?? "", e.StyleId, e.CreatedUtc,
            e.Pending ? "1" : "0" }.Select(v => Convert.ToBase64String(Encoding.UTF8.GetBytes(v))))));
    internal static bool Decode(string value, out BridgeAssetInfo entry)
    {
        entry = null!;
        if (!value.StartsWith(Prefix, StringComparison.Ordinal)) return false;
        try
        {
            var v = Encoding.UTF8.GetString(Convert.FromBase64String(value.Substring(Prefix.Length))).Split('\n')
                .Select(x => Encoding.UTF8.GetString(Convert.FromBase64String(x))).ToArray();
            if (v.Length != 7 || !BridgeAssetInfo.IsPrefabName(v[0])) return false;
            entry = new BridgeAssetInfo(v[0], string.IsNullOrWhiteSpace(v[1]) ? v[0] : v[1],
                v[2], v[3], v[4], v[5], v[6] == "1"); return true;
        }
        catch (Exception) { return false; }
    }
    private static readonly UTF8Encoding Utf8 = new(false, true);

    internal static bool TryRead(string text, out BridgeAssetInfo entry)
    {
        entry = null!;
        if (!BridgeSerializedReferences.TryRead(text, out var document)) return false;
        var native = document.Component(NativeType);
        return native != null && native.Fields.TryGetValue("name", out var encoded)
            && Decode(encoded.Text, out entry) && entry.PrefabName == document.Name;
    }

    internal static bool Rewrite(string text, BridgeAssetInfo entry, out string updated, BridgeAssetInfo? expected = null)
    {
        updated = text;
        if (!BridgeSerializedReferences.TryRead(text, out var document) || document.Name != entry.PrefabName) return false;
        var native = document.Component(NativeType);
        if (native != null && native.Fields.TryGetValue("name", out var encoded) && Decode(encoded.Text, out var current) && current.PrefabName == entry.PrefabName)
        {
            if (expected != null && (!current.Pending || Encode(current) != Encode(expected))) return false;
            updated = text.Remove(encoded.Start, encoded.End - encoded.Start).Insert(encoded.Start, Quote(Encode(entry)));
            return true;
        }
        return false;
    }

    // Hold read sharing through the final replace or retirement decision. A different identity
    // is a conflict, while a missing or locked file retains its actual filesystem exception.
    internal static FileStream PinRootCid(string path, string expectedCid)
    {
        var stream = BridgeFileAccess.OpenRead(path + ".cid");
        try
        {
            using var reader = new StreamReader(stream, Utf8, true, 128, leaveOpen: true);
            if (stream.Length > 128 || !string.Equals(reader.ReadToEnd().Trim(), expectedCid, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("The saved bridge root identity changed before publication.");
            return stream;
        }
        catch { stream.Dispose(); throw; }
    }

    internal static bool Write(string path, BridgeAssetInfo entry, bool propagate = false,
        BridgeAssetInfo? expected = null, BridgeSavedDeck? saved = null)
    {
        string? temporary = null;
        try
        {
            if (!BridgeAssetInfo.MatchesOwner(path, entry.PrefabName)) return false;
            // Compare the saved file inside the commit callback, after native locale notifications.
            var original = saved == null ? BridgeFileAccess.ReadText(path) : saved.ReadText();
            if (!Rewrite(original, entry, out var updated, expected)) return false;
            if (updated == original) return true;
            temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllText(BridgeFileAccess.Native(temporary), updated, Utf8);
            if (BridgeFileAccess.ReadText(path) != original) return false;
            // Replace only this prefab. The CID sidecar, dependencies and native identity never change.
            File.Replace(BridgeFileAccess.Native(temporary), BridgeFileAccess.Native(path), null);
            temporary = null;
            return true;
        }
        catch (Exception exception) when (!propagate && exception is not UnauthorizedAccessException)
        {
            Mod.Log.Warn(exception, "Could not save bridge asset metadata: " + path);
            return false;
        }
        finally
        {
            if (temporary != null)
                try { File.Delete(BridgeFileAccess.Native(temporary)); }
                catch (Exception exception) when (exception is not UnauthorizedAccessException)
                { Mod.Log.Warn(exception, "Could not remove metadata temporary file"); }
        }
    }

    private static string Quote(string value)
    {
        var result = new StringBuilder("\"");
        foreach (var c in value)
            if (c == '"' || c == '\\') result.Append('\\').Append(c);
            else if (c < ' ') result.Append("\\u").Append(((int)c).ToString("x4"));
            else result.Append(c);
        return result.Append('"').ToString();
    }
}

// Remember the exact saved bytes until the pending root is committed or retired.
internal sealed class BridgeSavedDeck
{
    private readonly string _path;
    private readonly string _cid;
    private byte[]? _digest;

    internal BridgeSavedDeck(string path, string cid)
    {
        _path = path;
        _cid = cid;
    }

    internal void Capture()
    {
        using var payload = BridgeFileAccess.OpenRead(_path);
        if (payload.Length == 0) throw new InvalidDataException("Empty bridge deck.");
        using var hash = System.Security.Cryptography.SHA256.Create();
        _digest = hash.ComputeHash(payload);
    }

    internal FileStream PinCid() => BridgeAssetMetadata.PinRootCid(_path, _cid);

    internal string ReadText()
    {
        using var payload = PinPayload();
        using var reader = new StreamReader(payload);
        return reader.ReadToEnd();
    }

    internal FileStream PinPayload()
    {
        var payload = BridgeFileAccess.OpenRead(_path);
        try
        {
            using var hash = System.Security.Cryptography.SHA256.Create();
            if (_digest == null || !_digest.SequenceEqual(hash.ComputeHash(payload)))
                throw new InvalidDataException("The saved bridge deck changed before publication.");
            payload.Position = 0;
            return payload;
        }
        catch { payload.Dispose(); throw; }
    }
}
