using BridgeBuilder.Settings;

namespace BridgeBuilder.Runtime;

/// <summary>Latest selection only; unlike creation, preview changes are not a queue.</summary>
internal static class BridgePreviewState
{
    private static (int Width, int Height) _mainSize = (768, 384);
    private static (int Width, int Height) _detailSize;
    internal static bool AwaitingDetailSize => InDetail && _detailSize == default;
    internal static (int Width, int Height) Viewport => InDetail ? _detailSize : _mainSize;

    internal static void SetViewport(string token, string physicalSize, int maxTextureSize)
    {
        // Main measurements remain independent while the detail panel is open.
        if (token.Length != 0 && token != DetailToken) return;
        var axes = physicalSize.Split('x');
        if (axes.Length != 2 || !int.TryParse(axes[0], out int width) ||
            !int.TryParse(axes[1], out int height) || width <= 0 || height <= 0) return;
        var (unitWidth, unitHeight) = token.Length == 0 ? (2, 1) : (16, 9);
        if (maxTextureSize < unitWidth) return;
        int units = System.Math.Min(maxTextureSize / unitWidth, System.Math.Max(1,
            (int)System.Math.Round(System.Math.Min((double)width / unitWidth, (double)height / unitHeight))));
        width = units * unitWidth;
        height = units * unitHeight;
        if (token.Length == 0) _mainSize = (width, height);
        else _detailSize = (width, height);
    }

    internal static int Revision { get; private set; }
    internal static int ResultRevision { get; private set; }
    internal static BridgeRuntimeRequest? Selection { get; private set; }
    internal static string Key { get; private set; } = string.Empty;
    internal static string Image { get; private set; } = string.Empty;
    internal static string ReadyToken { get; private set; } = string.Empty;
    internal static string DetailToken { get; private set; } = string.Empty;
    internal static string DetailImage { get; private set; } = string.Empty;
    internal static bool InDetail => DetailToken.Length != 0;
    internal static bool HasCameraInput { get; private set; }
    internal static void SetCameraInput(string token, bool active)
    {
        if (InDetail && token == DetailToken) HasCameraInput = active;
    }

    private static int _visit;

    internal static void Enter(string key, string token)
    {
        if (InDetail || Selection == null || key != Key || token.Length == 0 || token != ReadyToken) return;
        _detailSize = default;
        DetailToken = token + "/" + (++_visit);
        DetailImage = string.Empty;
        ResultRevision++;
    }

    internal static void Exit(string token)
    {
        if (!InDetail || token != DetailToken) return;
        HasCameraInput = false;
        DetailToken = DetailImage = string.Empty;
        ResultRevision++;
    }

    internal static void Retire(int revision)
    {
        if (revision != Revision) return;
        Exit(DetailToken);
        ReadyToken = string.Empty;
        ResultRevision++;
    }

    internal static void PublishDetail(string token, string image)
    {
        // The native image manager refreshes the existing GPU texture in place.
        if (!InDetail || AwaitingDetailSize || token != DetailToken || image == DetailImage) return;
        DetailImage = image;
        ResultRevision++;
    }

    private static string _statusKey = string.Empty;
    internal static string Status => RuntimeUiText.Get(_statusKey);
    internal static bool Loading => Selection != null &&
        (_statusKey == "PreviewBuilding" || _statusKey == "PreviewDisplaying");

    // UI bindings and the owning GameSystem both run on Unity's main thread.
    internal static void Select(string upper, string lower, string style, bool opposite = true)
    {
        Selection = new BridgeRuntimeRequest { UpperDeckId = upper, LowerDeckId = lower, StyleId = style,
            LowerDeckOpposite = opposite };
        Key = upper + "\n" + lower + "\n" + style + "\n" + (opposite ? "opposite" : "same");
        BeginSelection();
    }

    internal static void SelectExisting(string prefabName)
    {
        Selection = new BridgeRuntimeRequest { PrefabName = prefabName };
        // Keep existing asset identity separate from a new-bridge recipe, even
        // when both have exactly the same style and selected road networks.
        Key = "existing\n" + prefabName;
        BeginSelection("PreviewDisplaying");
    }

    private static void BeginSelection(string statusKey = "PreviewBuilding")
    {
        Retire(Revision);
        BridgeAppearanceState.Clear();
        Revision++;
        Image = string.Empty;
        _statusKey = statusKey;
        ResultRevision++;
    }

    internal static void Clear()
    {
        BridgeAppearanceState.Clear();
        Retire(Revision);
        Selection = null;
        Key = Image = _statusKey = string.Empty;
        Revision++;
        ResultRevision++;
    }

    // Deletion may finish several UI selections after confirmation.
    internal static bool ClearExisting(string owner)
    {
        if (string.IsNullOrEmpty(owner) || Selection?.PrefabName != owner) return false;
        Clear();
        return true;
    }

    internal static void ClearMissingSource(System.Func<string, bool> available)
    {
        var recipe = Selection;
        if (recipe == null || !string.IsNullOrEmpty(recipe.PrefabName)) return;
        if (!available(recipe.UpperDeckId) || (!string.IsNullOrEmpty(recipe.LowerDeckId) && !available(recipe.LowerDeckId)))
            Clear();
    }

    internal static void ImageFailed(string key, string image)
    {
        // Browser image callbacks can arrive after another selection has replaced the preview.
        if (Selection == null || Key != key || Image != image || image.Length == 0) return;
        Publish(Revision, string.Empty, "PreviewImageFailed");
    }

    internal static void Publish(int revision, string image, string statusKey)
    {
        if (revision != Revision || Selection == null) return;
        // Build and renderer failures are already reported with their original cause.
        var warn = (statusKey is "PreviewInvalid" or "PreviewImageFailed") && statusKey != _statusKey;
        if (image.Length == 0 || statusKey != "PreviewReady") Retire(revision);
        else ReadyToken = revision.ToString(System.Globalization.CultureInfo.InvariantCulture);
        Image = image;
        _statusKey = statusKey;
        ResultRevision++;
        if (warn)
        {
            try { Mod.Log.Warn($"Bridge preview: stage={statusKey}; revision={revision}; selection={Key.Replace('\n', '/')}. {RuntimeUiText.Get(statusKey)}"); }
            catch (System.Exception) { /* Diagnostics must not prevent UI status publication. */ }
        }
    }
}
