using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace BridgeBuilder.Runtime;

// The persisted root is the commit point. Record only labels that an explicit rename
// will replace. A restart must not turn an unrelated translation into a repair target.
internal sealed class BridgeRenameJournal
{
    private const string Format = "BridgeBuilder.Rename.1";
    private readonly Dictionary<(string Locale, string Key), string> _originals = new();
    private readonly string _path;
    private readonly string _target;

    private BridgeRenameJournal(string path, string target)
    {
        _path = path;
        _target = target;
    }

    private static string FileName(string owner) => Path.Combine(Application.persistentDataPath,
        "ModsData", "BridgeBuilder", "RenamePending", owner + ".bin");

    internal static bool Pending(string owner) => BridgeFileAccess.Exists(FileName(owner));

    private static string RootCid(string owner) => BridgeFileAccess.ReadText(Path.Combine(
        Application.persistentDataPath, "ImportedData", owner, "Prefabs", "Bridge.Prefab.cid")).Trim();

    internal static BridgeRenameJournal? ForWrite(BridgeAssetInfo entry, string? previous)
        => previous == null || entry.DisplayName == previous ? null :
            new BridgeRenameJournal(FileName(entry.PrefabName), entry.DisplayName);

    internal void Record(string locale, string key, string? label, string previous)
    {
        if (label != _target)
            _originals[(locale, key)] = string.IsNullOrWhiteSpace(label) ? previous : label!;
    }

    internal string Restore(string locale, string key, string label)
        => label == _target && _originals.TryGetValue((locale, key), out var old) ? old : label;

    private static void RequireJournalPath(string path)
    {
        var root = Application.persistentDataPath;
        BridgeFileAccess.RequireLedgerLocation(root, Path.GetDirectoryName(path)!);
        if (BridgeFileAccess.Exists(path) &&
            (File.GetAttributes(BridgeFileAccess.Native(path)) & FileAttributes.ReparsePoint) != 0)
            throw new BridgePathConflictException("Unsafe bridge rename journal path.");
    }

    internal void Publish(BridgeAssetInfo entry, string previous)
    {
        RequireJournalPath(_path);
        using var output = new MemoryStream();
        using (var writer = new BinaryWriter(output, Encoding.UTF8, true))
        {
            writer.Write(Format);
            writer.Write(entry.PrefabName);
            writer.Write(entry.CreatedUtc);
            writer.Write(RootCid(entry.PrefabName));
            writer.Write(previous);
            writer.Write(_target);
            foreach (var pair in _originals)
            {
                writer.Write(pair.Key.Locale);
                writer.Write(pair.Key.Key);
                writer.Write(pair.Value);
            }
        }
        Directory.CreateDirectory(BridgeFileAccess.Native(Path.GetDirectoryName(_path)!));
        BridgeAssetEdits.Replace(_path, output.ToArray(), durable: true);
    }

    internal static BridgeRenameJournal? Read(BridgeAssetInfo entry)
    {
        string path = FileName(entry.PrefabName);
        if (!BridgeFileAccess.Exists(path)) return null;
        RequireJournalPath(path);
        using var stream = BridgeFileAccess.OpenRead(path);
        using var reader = new BinaryReader(stream);
        if (reader.ReadString() != Format || reader.ReadString() != entry.PrefabName)
            throw new InvalidDataException("Invalid bridge rename journal.");
        string created = reader.ReadString(), cid = reader.ReadString(), old = reader.ReadString();
        var recovery = new BridgeRenameJournal(path, reader.ReadString());
        // A committed rename or reinstalled bridge needs no label rollback.
        if (created == entry.CreatedUtc && old == entry.DisplayName && cid == RootCid(entry.PrefabName))
            while (stream.Position < stream.Length)
                recovery._originals.Add((reader.ReadString(), reader.ReadString()), reader.ReadString());
        return recovery;
    }

    internal void Finish()
    {
        // Failed cleanup after commit must never roll back the successful native writes.
        // A retained record is harmless on the next pass because the root has changed.
        try { File.Delete(BridgeFileAccess.Native(_path)); }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        { Mod.Log.Warn(e, "Could not clear completed bridge rename journal."); }
    }
}
