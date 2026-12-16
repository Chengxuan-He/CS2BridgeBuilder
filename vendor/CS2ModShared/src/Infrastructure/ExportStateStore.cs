using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace CS2Mods.Shared.Infrastructure;

/// <summary>
/// Remembers what has been exported, keyed by the exported asset's name. Road Builder's registration
/// id is deliberately absent: the record has to stay meaningful after Road Builder is removed, and a
/// road that comes back under a new id must still be recognised as already exported.
/// </summary>
internal sealed class ExportStateStore
{
    private const string Header = "exportName\tfingerprint\tlastExportUtc";
    private static readonly UTF8Encoding Utf8 = new(false, true);
    private static readonly object WriteGate = new();
    private readonly Dictionary<string, ExportState> _states = new(StringComparer.Ordinal);
    private byte[]? _original;
    private bool _changed;

    private bool _untracked;
    internal static ExportStateStore Untracked() => new() { _untracked = true };

    internal static ExportStateStore Load()
    {
        ExportPaths.EnsureDataDirectory();
        var store = new ExportStateStore();
        try { store._original = File.ReadAllBytes(ExportPaths.StateFile); }
        catch (FileNotFoundException) { return store; }

        // An empty file or a malformed row is not an empty catalogue. Never
        // persist a partial parse over an existing export history.
        using var reader = new StreamReader(new MemoryStream(store._original), Utf8);
        if (reader.ReadLine() != Header)
            throw new InvalidDataException("Unsupported export state format: " + ExportPaths.StateFile);
        int row = 1;
        while (reader.ReadLine() is { } line)
        {
            row++;
            var fields = line.Split('\t');
            if (fields.Length != 3 || fields[0].Length == 0 || fields[1].Length == 0 ||
                !DateTime.TryParseExact(fields[2], "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out _) ||
                !store._states.TryAdd(fields[0], new ExportState(fields[1], fields[2])))
                throw new InvalidDataException($"Invalid export state at row {row}: {ExportPaths.StateFile}");
        }

        return store;
    }

    /// <summary>True when this exact road content has already been exported under this name.</summary>
    internal bool IsUnchanged(string exportName, string fingerprint)
    {
        return _states.TryGetValue(exportName, out var state)
            && string.Equals(state.Fingerprint, fingerprint, StringComparison.Ordinal);
    }

    internal bool Contains(string exportName) => _states.ContainsKey(exportName);

    internal IReadOnlyList<string> ExportNames() => _states.Keys.ToList();

    internal void Record(string exportName, string fingerprint)
    {
        _states[exportName] = new ExportState(fingerprint, DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture));
        _changed = true;
    }

    internal void Remove(string exportName) => _changed |= _states.Remove(exportName);

    internal void Save()
    {
        if (_untracked) return;
        if (!_changed) return;
        var lines = new List<string> { Header };
        lines.AddRange(_states.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair =>
            Sanitize(pair.Key) + "\t"
            + Sanitize(pair.Value.Fingerprint) + "\t"
            + Sanitize(pair.Value.LastExportUtc)));
        var bytes = Utf8.GetBytes(string.Join(Environment.NewLine, lines) + Environment.NewLine);
        var destination = ExportPaths.StateFile;
        var temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        lock (WriteGate)
        {
            try
            {
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }
                // Creation may span many frames. A different writer's snapshot
                // must survive even if it arrived after this request was queued.
                if (_original == null) File.Move(temporary, destination);
                else
                {
                    if (!_original.SequenceEqual(File.ReadAllBytes(destination)))
                        throw new InvalidOperationException("Export state changed during the operation: " + destination);
                    File.Replace(temporary, destination, null);
                }
                _original = bytes;
                _changed = false;
            }
            finally { File.Delete(temporary); }
        }
    }

    private static string Sanitize(string value) => value.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');

    private sealed class ExportState
    {
        internal ExportState(string fingerprint, string lastExportUtc)
        {
            Fingerprint = fingerprint;
            LastExportUtc = lastExportUtc;
        }

        internal string Fingerprint { get; }
        internal string LastExportUtc { get; }
    }
}
