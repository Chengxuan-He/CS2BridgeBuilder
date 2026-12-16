using System;
using Game.Rendering;
using UnityEngine;

namespace BridgeBuilder.Runtime;

// A UI draft belongs to one preview selection. Native picker changes never write
// a Prefab or touch the city; an explicit native edit completion queues a commit.
internal static class BridgeAppearanceState
{
    [Serializable]
    internal sealed class Snapshot
    {
        public string key = string.Empty;
        public int selection;
        public int sequence;
        public int channels;
        public Color[] colors = Array.Empty<Color>();
        public Color[] principal = Array.Empty<Color>();
        public bool overridden;
    }

    [Serializable]
    internal sealed class Edit
    {
        public string key = string.Empty;
        public int selection;
        public int sequence;
        public Color[] colors = Array.Empty<Color>();
        public bool commit;
        public bool reset;
    }

    internal static int Revision { get; private set; }
    internal static string Json => JsonUtility.ToJson(_snapshot);
    internal static ColorSet? Palette => _snapshot.channels == 0 ? null : From(_snapshot.colors);
    internal static int Channels => _snapshot.channels;
    private static Snapshot _snapshot = new();
    private static ColorSet _principal;
    private static string _owner = string.Empty;
    private static int _sequence;
    private static int? _pendingRevision;

    internal static void Clear()
    {
        _snapshot = new Snapshot(); _owner = string.Empty; _sequence = 0; _pendingRevision = null; Revision++;
    }

    internal static void Initialize(string key, int selection, string owner, int channels,
        ColorSet principal, ColorSet current)
    {
        _principal = principal; _owner = owner; _sequence = 0;
        // A user can reselect this owner before the prior edit reaches disk.
        // Adopt the most recent submitted palette and its rollback identity.
        var pending = owner.Length == 0 ? null : BridgeRuntimeRequests.PendingAppearance(owner);
        _pendingRevision = pending?.AppearanceRevision;
        current = pending?.Palette ?? current;
        _snapshot = new Snapshot { key = key, selection = selection,
            channels = channels, colors = To(current), principal = To(principal), overridden = !Same(principal, current) };
        Revision++;
    }

    internal static void Apply(string json)
    {
        var edit = JsonUtility.FromJson<Edit>(json);
        if (edit == null || _snapshot.channels == 0 || edit.key != _snapshot.key ||
            edit.selection != _snapshot.selection || edit.selection != BridgePreviewState.Revision ||
            edit.sequence <= _sequence || !Complete(edit.colors)) return;
        _sequence = edit.sequence;
        _pendingRevision = null;
        _snapshot.sequence = edit.sequence;
        var colors = edit.reset ? To(_principal) : edit.colors;
        var originals = To(_principal);
        for (var channel = 0; channel < 3; channel++)
        {
            // The native field edits RGB. Each rendered part retains its own
            // authored alpha; the root palette keeps the principal alpha too.
            colors[channel].a = originals[channel].a;
        }
        _snapshot.colors = colors;
        _snapshot.overridden = !Same(_principal, From(colors));
        Revision++;
        if (edit.commit && _owner.Length != 0)
            BridgeRuntimeRequests.Enqueue(new BridgeRuntimeRequest {
                Action = BridgeRuntimeAction.Appearance, PrefabName = _owner,
                Palette = From(colors), AppearanceRevision = Revision }, string.Empty);
    }

    internal static void RestoreFailedCommit(int revision, ColorSet? committed)
    {
        if (revision != Revision && revision != _pendingRevision) return;
        _pendingRevision = null;
        if (committed == null) { Clear(); return; }
        _snapshot.colors = To(committed.Value);
        _snapshot.overridden = !Same(_principal, committed.Value);
        Revision++;
    }

    internal static bool Complete(Color[]? colors) => colors is { Length: 3 }
        && Finite(colors[0]) && Finite(colors[1]) && Finite(colors[2]);
    internal static bool Finite(Color color) =>
        Valid(color.r) && Valid(color.g) && Valid(color.b) && Valid(color.a);
    private static bool Valid(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

    internal static Color[] To(ColorSet value) => new[] { value.m_Channel0, value.m_Channel1, value.m_Channel2 };
    internal static ColorSet From(Color[] value) => new() {
        m_Channel0 = value[0], m_Channel1 = value[1], m_Channel2 = value[2] };
    private static bool Same(ColorSet left, ColorSet right) =>
        left.m_Channel0 == right.m_Channel0 && left.m_Channel1 == right.m_Channel1 && left.m_Channel2 == right.m_Channel2;
}
