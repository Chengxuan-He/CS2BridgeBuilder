using Game.Prefabs;
using BridgeBuilder.Settings;
using System;
using System.Linq;
using Colossal.IO.AssetDatabase;
using Game.Modding;
using Game.SceneFlow;

namespace BridgeBuilder.Bridges;

/// <summary>
/// The content that owns a bridge archetype and the game's own answer to whether that content is
/// currently available. This is read from prefab metadata; names, bridge families and filesystem
/// locations are never used to guess whether a DLC or mod is installed.
/// </summary>
internal sealed class BridgePrototypeSource
{
    private const string BxpUpdatedId = "172705";
    private const string BxpPortsUpdatedId = "172706";
    private const string BxpBaseId = "92245";
    private const string BxpPortsId = "124160";
    private readonly PrefabBase? _prefab;
    private readonly ContentPrefab? _prerequisite;
    private readonly AssetPackPrefab[] _packs;
    private readonly bool _metadataReadable;
    private readonly string? _modId;

    private BridgePrototypeSource(
        string label, ContentPrefab? prerequisite, AssetPackPrefab[] packs, bool metadataReadable = true, string? modId = null,
        PrefabBase? prefab = null)
    {
        Label = label;
        _prerequisite = prerequisite;
        _packs = packs;
        _metadataReadable = metadataReadable;
        _modId = modId;
        _prefab = prefab;
    }

    internal string Label { get; }

    internal static BridgePrototypeSource RecordedBaseGame { get; } =
        new("Base game", null, Array.Empty<AssetPackPrefab>());

    internal static BridgePrototypeSource RecordedPorts { get; private set; } =
        new("content:BridgesAndPorts", null, Array.Empty<AssetPackPrefab>(), metadataReadable: false);

    internal static void BindPorts(PrefabBase[] resources) =>
        RecordedPorts = Required("content:BridgesAndPorts", resources);

    internal static BridgePrototypeSource RecordedContent(ContentPrefab content)
    {
        if (!content.isBuiltin)
            throw new ArgumentException("Recorded movable content must resolve to the original built-in prerequisite.");
        // Gate on the real DLC resource, not on an optional original network Prefab.
        return new BridgePrototypeSource("DLC: " + content.name, content,
            Array.Empty<AssetPackPrefab>(), prefab: content);
    }

    internal bool IsBaseGame => _metadataReadable && _prerequisite == null && _packs.Length == 0
        && Label == "Base game";

    // Stable ownership identity; localized display names must not decide which donor is selected.
    internal string Key => _modId != null ? "mod:" + _modId : _prerequisite != null ? "content:" + _prerequisite.name
        : _packs.Length > 0 ? "pack:" + string.Join("|", _packs.Select(pack => pack.name).Distinct().OrderBy(name => name, StringComparer.Ordinal))
        : IsBaseGame ? "base" : _prefab != null ? "Mod: " + AssetSource(_prefab) : Label;

    internal static BridgePrototypeSource Required(string key, PrefabBase[] resources)
    {
        if (key.StartsWith("mod:", StringComparison.Ordinal))
            return new BridgePrototypeSource(key, null, Array.Empty<AssetPackPrefab>(), modId: key.Substring(4));
        var content = resources.OfType<ContentPrefab>().FirstOrDefault(value =>
            value.isBuiltin && "content:" + value.name == key);
        return content != null ? RecordedContent(content) :
            new BridgePrototypeSource(key, null, Array.Empty<AssetPackPrefab>(), metadataReadable: false);
    }

    // Ownership/availability stays metadata-driven. This property only translates
    // the UI presentation, and re-reads content names after a language change.
    internal string LocalizedLabel
    {
        get
        {
            if (!_metadataReadable) return RuntimeUiText.Get("SourceUnreadable");
            if (_modId != null)
            {
                var label = RuntimeUiText.Get("SourceMod", ModDisplayName(_modId, _prefab));
                return _prerequisite?.GetComponent<DlcRequirement>() != null
                    ? label + " + " + RuntimeUiText.Get("SourceDlc", DeckCatalog.DisplayNameOf(_prerequisite))
                    : label;
            }
            if (_prerequisite != null)
            {
                if (_prerequisite.GetComponent<DlcRequirement>() != null)
                    return RuntimeUiText.Get("SourceDlc", DeckCatalog.DisplayNameOf(_prerequisite));
                var mod = _prerequisite.GetComponent<ModRequirement>();
                if (mod != null && !string.IsNullOrWhiteSpace(mod.m_ModId))
                    return RuntimeUiText.Get("SourceMod", ModDisplayName(mod.m_ModId, _prerequisite));
                return RuntimeUiText.Get("SourceContent", DeckCatalog.DisplayNameOf(_prerequisite));
            }
            if (_packs.Length > 0)
                return string.Join(", ", _packs.Select(pack => RuntimeUiText.Get(
                    pack.isBuiltin ? "SourcePack" : "SourceMod", PackDisplayName(pack))).Distinct());
            // Label is constructed internally by Inspect, never supplied by the player.
            return Label == "Base game" ? RuntimeUiText.Get("BaseGame") :
                RuntimeUiText.Get("SourceMod", ModDisplayName(null, _prefab));
        }
    }

    /// <summary>
    /// Uses the same prerequisite object as the game UI. A registered prefab is not sufficient:
    /// prefabs belonging to disabled DLC and unsubscribed asset packs may remain in the database.
    /// </summary>
    internal bool IsAvailable
    {
        get
        {
            try
            {
                if (!_metadataReadable) return false;
                if (ReferenceEquals(this, RecordedBaseGame)) return true;
                if (_prefab == null) return _modId != null
                    && AssetDatabase<ParadoxMods>.instance.dataSource is ParadoxModsDataSource source
                    && source.ContainsActiveMod(_modId);
                if (!_prefab.active) return false;
                if (_prerequisite != null && !ContentAvailable(_prerequisite)) return false;
                // Inspect binds one direct provider; a mod owns its transitive prerequisites.
                if (_packs.Length > 0 && !_packs.All(PackAvailable)) return false;
                if (_prefab.isSubscribedMod) return OwnerAvailable(_prefab);
                if (_prefab.isBuiltin) return true;
                return _packs.Length > 0 || OwnerAvailable(_prefab);
            }
            catch (Exception)
            {
                // An unreadable prerequisite is not permission to publish a dangling dependency.
                return false;
            }
        }
    }

    // ContentPrefab delegates to each native requirement, including the DLC-specific
    // m_BaseGameRequiresDatabase policy. San Francisco Set is shipped in base resources;
    // requiring an additional same-named database would reject valid native content.
    internal static bool ContentAvailable(ContentPrefab? content) =>
        content != null && content.active && content.IsAvailable();

    private static bool PackAvailable(AssetPackPrefab pack)
    {
        if (pack == null || !pack.active) return false;
        if (pack.isSubscribedMod) return OwnerAvailable(pack);
        var requirement = pack.GetComponent<ContentPrerequisite>();
        if (requirement != null && (requirement.m_ContentPrerequisite == null
            || !ContentAvailable(requirement.m_ContentPrerequisite))) return false;
        return pack.isBuiltin || OwnerAvailable(pack);
    }

    private static bool OwnerAvailable(PrefabBase prefab)
    {
        if (prefab.isSubscribedMod)
        {
            var id = prefab.asset?.GetMeta().platformID;
            return !string.IsNullOrWhiteSpace(id)
                && AssetDatabase<ParadoxMods>.instance.dataSource is ParadoxModsDataSource source
                && source.ContainsActiveMod(id!);
        }
        // Runtime prefabs can be supplied by a loaded code mod without a PDX asset.
        var assembly = prefab.GetType().Assembly;
        return assembly != typeof(PrefabBase).Assembly && GameManager.instance?.modManager != null
            && GameManager.instance.modManager.Any(mod => mod.state == ModManager.ModInfo.State.Loaded
                && mod.asset?.assembly == assembly);
    }

    internal static BridgePrototypeSource Inspect(PrefabBase prefab, bool bxpGoldenGate = false)
    {
        try
        {
            var requirement = prefab.GetComponent<ContentPrerequisite>();
            var prerequisite = requirement?.m_ContentPrerequisite;
            var modId = prefab.isSubscribedMod ? prefab.asset?.GetMeta().platformID : null;
            // An active source mod is responsible for its own DLC/mod prerequisites.
            // Its inherited content/category metadata is not another bridge dependency.
            if (!string.IsNullOrWhiteSpace(modId) && (!bxpGoldenGate || IsBxp(modId)))
                return new BridgePrototypeSource("Mod: " + ModDisplayName(modId, prefab), null,
                    Array.Empty<AssetPackPrefab>(), modId: modId, prefab: prefab);
            if (!prefab.isBuiltin && !prefab.isSubscribedMod && !bxpGoldenGate
                && prefab.GetType().Assembly != typeof(PrefabBase).Assembly)
                return new BridgePrototypeSource("Mod: " + ModDisplayName(null, prefab), null,
                    Array.Empty<AssetPackPrefab>(), prefab: prefab);
            var packs = prefab.GetComponent<AssetPackItem>()?.m_Packs;
            if ((requirement != null && prerequisite == null)
                || (packs != null && packs.Any(pack => pack == null))
                || (prefab.isSubscribedMod && string.IsNullOrWhiteSpace(modId))
                || (bxpGoldenGate && !IsBxp(modId)))
            {
                return new BridgePrototypeSource("Unreadable content prerequisite", prerequisite,
                    Array.Empty<AssetPackPrefab>(), metadataReadable: false, prefab: prefab);
            }
            packs ??= Array.Empty<AssetPackPrefab>();
            // Ownership comes from the actual donor, never from the shared category name or DLC.
            // In particular, a B&P bridge must not be admitted just because base BXP is enabled.
            if (prerequisite != null)
                return new BridgePrototypeSource(RequirementLabel(prerequisite), prerequisite, packs, prefab: prefab);
            if (packs.Length > 0)
            {
                var labels = packs
                    .Select(PackLabel)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(label => label, StringComparer.OrdinalIgnoreCase);
                return new BridgePrototypeSource(string.Join(", ", labels), null, packs, prefab: prefab);
            }

            if (prefab.isBuiltin)
                return new BridgePrototypeSource("Base game", null, Array.Empty<AssetPackPrefab>(), prefab: prefab);

            return new BridgePrototypeSource("Mod: " + ModDisplayName(null, prefab), null, Array.Empty<AssetPackPrefab>(), prefab: prefab);
        }
        catch (Exception)
        {
            // Unknown ownership cannot prove that a prerequisite is installed. Fail closed so a
            // malformed ContentPrerequisite never becomes a generated dangling reference.
            return new BridgePrototypeSource(
                "Unreadable content prerequisite", null, Array.Empty<AssetPackPrefab>(), metadataReadable: false);
        }
    }

    private static string RequirementLabel(ContentPrefab prerequisite)
    {
        var dlc = prerequisite.GetComponent<DlcRequirement>();
        if (dlc != null) return "DLC: " + DeckCatalog.DisplayNameOf(prerequisite);

        var mod = prerequisite.GetComponent<ModRequirement>();
        if (mod != null && !string.IsNullOrWhiteSpace(mod.m_ModId)) return "Mod: " + ModDisplayName(mod.m_ModId, prerequisite);

        return "Content: " + DeckCatalog.DisplayNameOf(prerequisite);
    }

    private static string PackLabel(AssetPackPrefab pack)
    {
        var name = PackDisplayName(pack);
        return pack.isBuiltin ? "DLC/asset pack: " + name : "Mod: " + name;
    }

    private static bool IsBxp(string? id) => id == BxpUpdatedId || id == BxpPortsUpdatedId || id == BxpBaseId || id == BxpPortsId;

    // Titles are presentation only. Official-page evidence for recorded fallbacks is in
    // docs/archive/audits/source-mod-titles.md; author-published titles remain intact.
    private static string ModDisplayName(string? id, PrefabBase? prefab = null)
    {
        var meta = prefab?.asset?.GetMeta();
        if (string.IsNullOrWhiteSpace(id)) id = meta?.platformID;
        if (!string.IsNullOrWhiteSpace(id))
        {
            if (AssetDatabase<ParadoxMods>.instance.dataSource is ParadoxModsDataSource source)
            {
                var title = source.GetActiveMods().FirstOrDefault(mod => mod.id == id).displayName;
                if (IsPublishedTitle(title, id!)) return title;
            }
            // Native ParadoxModsDataSource.GetMeta maps displayName from the owning Mod.
            if (meta?.platformID == id && meta?.displayName is string assetTitle
                && IsPublishedTitle(assetTitle, id!)) return assetTitle;
            switch (id)
            {
                case BxpUpdatedId: return "Bridge Expansion Pack Updated";
                case BxpPortsUpdatedId: return "Bridge Expansion Pack: B&P Updated";
                case BxpBaseId: return "Bridge Expansion Pack";
                case BxpPortsId: return "Bridge Expansion Pack: B&P";
                case "166012": return "GO 224m Viaduct Bridge";
                case "162995": return "上海南浦大桥";
                case "151335": return "卢浦大桥";
                case "136168": return "DIY Artdeco Bridge Kit / LA River Bridges";
                case "135754": return "DIY Parisian / European Arch Bridge Kit";
                case "136135": return "DIY Truss Bridge Kit";
                case "142603": return "Generic Arched Truss Bridge";
                case "155250": return "Clark Street Bascule Draw Bridge Chicago";
                case "153832": return "Functioning Swing Draw Bridge";
            }
        }
        return RuntimeUiText.Get("SourceModNameUnavailable");
    }

    private static bool IsPublishedTitle(string? title, string id) =>
        !string.IsNullOrWhiteSpace(title) && title != id && !title!.All(char.IsDigit);

    private static string PackDisplayName(AssetPackPrefab pack) => pack.isBuiltin
        ? DeckCatalog.DisplayNameOf(pack)
        : ModDisplayName(pack.GetComponent<ContentPrerequisite>()?.m_ContentPrerequisite?
            .GetComponent<ModRequirement>()?.m_ModId, pack);

    private static string AssetSource(PrefabBase prefab)
    {
        var path = prefab.asset?.path;
        if (string.IsNullOrWhiteSpace(path)) return prefab.name ?? "Unknown";

        var parts = path!.Replace('\\', '/').Split('/');
        return parts.Length >= 2 ? parts[parts.Length - 2] : path;
    }
}
