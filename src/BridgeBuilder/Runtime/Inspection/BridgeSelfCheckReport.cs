using System;
using System.Collections.Generic;
using BridgeBuilder.Settings;

namespace BridgeBuilder.Runtime;

/// <summary>Final owner outcomes for one inspection, separate from session stale-reference guards.</summary>
internal sealed class BridgeSelfCheckReport
{
    internal enum Outcome { Migrated, RemovedBackedUp, RemovedWithoutBackup, Unfinished }
    private readonly Dictionary<string, Outcome> _owners = new(StringComparer.Ordinal);
    private readonly int[] _counts = new int[(int)Outcome.Unfinished + 1];
    internal int Total => _owners.Count;
    private bool _changed;
    internal void Changed() => _changed = true;
    internal bool RequiresRestart { get; private set; }
    internal void RequireRestart() => RequiresRestart = true;
    internal bool HasNotice => _changed || Total != Count(Outcome.Unfinished);

    internal void Set(string owner, Outcome outcome)
    {
        if (_owners.TryGetValue(owner, out var previous)) _counts[(int)previous]--;
        _owners[owner] = outcome;
        _counts[(int)outcome]++;
    }

    internal void Healthy(string owner)
    {
        if (_owners.Remove(owner, out var previous)) _counts[(int)previous]--;
    }

    internal int Count(Outcome outcome) => _counts[(int)outcome];

    internal string Message()
    {
        var lines = new List<string>();
        Add(Outcome.Migrated, "BridgeSelfCheckMigrated");
        Add(Outcome.RemovedBackedUp, "BridgeSelfCheckRemoved");
        Add(Outcome.RemovedWithoutBackup, "BridgeSelfCheckRemovedWithoutBackup");
        Add(Outcome.Unfinished, "BridgeSelfCheckIncomplete");
        if (lines.Count != 0 && RequiresRestart)
        {
            var restart = RuntimeUiText.Get("BridgeSelfCheckRestart");
            if (Count(Outcome.Unfinished) > 0)
                restart += " " + RuntimeUiText.Get("BridgeSelfCheckUnfinishedWarning");
            lines.Add(restart);
        }
        return string.Join("\n\n", lines);

        void Add(Outcome outcome, string key)
        {
            var count = Count(outcome);
            if (count != 0) lines.Add(RuntimeUiText.Get(key, count));
        }
    }
}
