using BridgeBuilder.Settings;

namespace BridgeBuilder.Runtime;

/// <summary>Latest selection only; unlike creation, preview changes are not a queue.</summary>
internal static class BridgePreviewState
{
    internal static int ViewportWidth { get; private set; } = 768;
    internal static void SetViewportWidth(string physicalWidth)
    {
        if (!int.TryParse(physicalWidth, out var width) || width <= 0) return;
        width = System.Math.Max(64, System.Math.Min(2048, width));
        ViewportWidth = width + (width & 1);
    }

    internal static int Revision { get; private set; }
    internal static int ResultRevision { get; private set; }
    internal static BridgeRuntimeRequest? Selection { get; private set; }
    internal static string Key { get; private set; } = string.Empty;
    internal static string Image { get; private set; } = string.Empty;
    private static string _statusKey = string.Empty;
    internal static string Status => RuntimeUiText.Get(_statusKey);
    internal static bool Loading => Selection != null &&
        (_statusKey == "PreviewBuilding" || _statusKey == "PreviewDisplaying");

    // UI bindings and the owning GameSystem both run on Unity's main thread.
    internal static void Select(string upper, string lower, string style, bool opposite = true, string variantName = "")
    {
        Selection = new BridgeRuntimeRequest { UpperDeckId = upper, LowerDeckId = lower, StyleId = style, VariantName = variantName,
            LowerDeckOpposite = opposite };
        Key = upper + "\n" + lower + "\n" + style + (variantName.Length == 0 ? "" : "\n" + variantName) + "\n" + (opposite ? "opposite" : "same");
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
        BridgeAppearanceState.Clear();
        Revision++;
        Image = string.Empty;
        _statusKey = statusKey;
        ResultRevision++;
    }

    internal static void Clear()
    {
        BridgeAppearanceState.Clear();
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
