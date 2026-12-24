using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace BridgeBuilder.Runtime;

// Short-lived, main-thread native asset transaction. Capture existing pairs before changing
// them and keep the native cache restorations independent of disk and notification failures.
internal sealed class BridgeAssetEdits
{
    private readonly Stack<Action> _restore = new();
    private readonly List<Action> _refresh = new();

    internal void OnRollback(Action restore) => _restore.Push(restore);
    internal void AfterRollback(Action refresh) => _refresh.Add(refresh);

    internal static byte[] BackupAppearance(string path, string gameRoot, string backup)
    {
        var prefix = Path.GetFullPath(BridgeFileAccess.Logical(gameRoot)).TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
        var logical = BridgeFileAccess.LogicalUnder(path, gameRoot);
        if (!logical.StartsWith(prefix, BridgeFileAccess.PathComparison))
            throw new BridgePathConflictException("Palette backup source outside game storage: " + path);
        var target = Path.Combine(backup, "Appearance", logical.Substring(prefix.Length));
        if (BridgeFileAccess.WithinAssetStorage(target, gameRoot))
            throw new BridgePathConflictException("Palette backup aliases asset storage.");
        var bytes = BridgeFileAccess.ReadBytes(path);
        Directory.CreateDirectory(BridgeFileAccess.Native(Path.GetDirectoryName(target)!));
        using var output = new FileStream(BridgeFileAccess.Native(target), FileMode.CreateNew, FileAccess.Write, FileShare.None);
        output.Write(bytes, 0, bytes.Length);
        return bytes;
    }

    internal void ProtectPair(string path)
    {
        var payload = BridgeFileAccess.ReadBytes(path);
        var cid = BridgeFileAccess.ReadBytes(path + ".cid");
        Protect(path, payload);
        Protect(path + ".cid", cid);
    }

    internal void Protect(string path, byte[] original)
    {
        OnRollback(() =>
        {
            // A native batch may have failed before reaching this asset. Do not reopen
            // an unchanged file for writing, especially after a permission error.
            if (BridgeFileAccess.Exists(path) && BridgeFileAccess.ReadBytes(path).SequenceEqual(original)) return;
            Replace(path, original);
        });
    }

    internal static void Replace(string path, byte[] bytes, bool durable = false, bool createOnly = false)
    {
        var target = BridgeFileAccess.Native(path);
        var temporary = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
        bool created = false;
        try
        {
            using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                created = true;
                output.Write(bytes, 0, bytes.Length);
                if (durable) output.Flush(true);
            }
            if (!createOnly && BridgeFileAccess.Exists(path)) File.Replace(temporary, target, null);
            else File.Move(temporary, target);
            created = false;
        }
        finally { if (created) File.Delete(temporary); }
    }

    internal void Rollback(Exception failure)
    {
        var errors = new List<Exception> { failure };
        foreach (var action in _restore.Concat(_refresh))
        {
            try { action(); }
            catch (Exception error) { errors.Add(error); }
        }
        if (errors.Count == 1) return;
        failure.Data["RollbackFailures"] = errors.Skip(1).ToArray();
        if (errors.Any(BridgeFileAccess.IsPermission))
            BridgeFileAccess.MarkPermission(failure, "restore", failure.Message);
        System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
