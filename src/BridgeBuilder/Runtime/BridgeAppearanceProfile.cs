using System;
using System.Collections.Generic;
using System.Linq;
using Game.Prefabs;
using Game.Rendering;

namespace BridgeBuilder.Runtime;

// Principal identities are authored construction roles, not graph ordering.
// Eligibility is evaluated once for the retained generated graph, never per frame.
internal sealed class BridgeAppearanceProfile
{
    internal readonly HashSet<RenderPrefab> Renders = new();
    internal ColorSet Principal;
    internal int Channels;

    // Source ControlMask coverage, including structural supports. Zero is an
    // observed non-consumer, while null remains outside this recorded audit.
    internal static int? AuditedChannels(string style) => style switch {
        "DIYTruss" or "GOViaduct" or "DIYParisian" => 7,
        "ArchedTruss" or "ArchedTrussHollow" or "ArchedTrussDouble" or "DIYTrussApproach" => 1,
        "Nanpu" or "Lupu" or "DIYArtDecoFourthStreet" or "DIYArtDecoOlympic" => 0,
        _ => null
    };

    // These are the same native render roles whose ColorProperties are carried
    // into the generated principal. Reading them does not build a preview or
    // require the original complete authoring object.
    internal static ColorSet? SourcePalette(IEnumerable<PrefabBase> prefabs, string style)
    {
        var name = style switch {
            "ArchedTruss" or "ArchedTrussDouble" => "PittTrussBridge Mesh",
            "ArchedTrussHollow" => "TrussBridgeHollow Mesh",
            "DIYTruss" => "VancouverTrussBridgePillar Mesh",
            "DIYTrussApproach" => "TrussBridgeLower Mesh",
            "GOViaduct" => "GO-224m-ViaductBridge Mesh",
            "DIYParisian" => "EuroArchBridgeLong Mesh",
            _ => null
        };
        if (name == null) return null;
        var render = prefabs.OfType<RenderPrefab>().FirstOrDefault(item => item.name == name);
        if (render == null) return null;
        return render.TryGet<ColorProperties>(out var colors) && colors.active
            ? BridgeAssetPalette.Read(colors) : BridgeAssetPalette.White;
    }

    internal static BridgeAppearanceProfile? Read(NetGeometryPrefab root, string style)
    {
        var principal = style switch {
            "ArchedTruss" => " ArchedTruss-LOD0",
            "ArchedTrussHollow" => " ArchedTrussHollow-LOD0",
            "ArchedTrussDouble" => " ArchedTrussDoubleArch-LOD0",
            // VancouverTrussBridgeComplete's native first mesh is the portal,
            // before its steel span. All split portal solids retain that palette.
            "DIYTruss" => " DIYTruss-1-LOD0",
            "DIYTrussApproach" => " DIYTrussApproach-0-LOD0",
            "GOViaduct" => " GOArch-0-LOD0",
            "DIYParisian" => " Parisian-0-LOD0",
            _ => null
        };
        if (principal == null) return null;
        var profile = new BridgeAppearanceProfile { Channels = AuditedChannels(style)!.Value };
        var visited = new HashSet<PrefabBase>();
        RenderPrefab? main = null;
        void Render(RenderPrefab render)
        {
            if (render == null || !visited.Add(render)) return;
            if (render.name == root.name + principal) main = render;
            if (render.name.StartsWith(root.name + " ", StringComparison.Ordinal))
                profile.Renders.Add(render);
            if (render.TryGet<LodProperties>(out var lods))
                foreach (var lod in lods.m_LodMeshes ?? Array.Empty<RenderPrefab>()) Render(lod);
            if (render.TryGet<NetPieceObjects>(out var objects))
                foreach (var entry in objects.m_PieceObjects)
                    if (entry.m_Object is ObjectGeometryPrefab obj) Object(obj);
        }
        void Object(ObjectGeometryPrefab obj)
        {
            if (obj == null || !visited.Add(obj)) return;
            foreach (var entry in obj.m_Meshes ?? Array.Empty<ObjectMeshInfo>())
                if (entry.m_Mesh is RenderPrefab render) Render(render);
            if (obj.TryGet<ObjectSubObjects>(out var children))
                foreach (var entry in children.m_SubObjects ?? Array.Empty<ObjectSubObjectInfo>())
                    if (entry.m_Object is ObjectGeometryPrefab child) Object(child);
        }
        void Section(NetSectionPrefab section)
        {
            if (section == null || !visited.Add(section)) return;
            foreach (var entry in section.m_Pieces) Render(entry.m_Piece);
            foreach (var entry in section.m_SubSections) Section(entry.m_Section);
        }
        if (root.TryGet<OverheadNetSections>(out var overhead))
            foreach (var entry in overhead.m_Sections) Section(entry.m_Section);
        if (root.TryGet<NetSubObjects>(out var subObjects))
            foreach (var entry in subObjects.m_SubObjects ?? Array.Empty<NetSubObjectInfo>())
                if (entry.m_Object is ObjectGeometryPrefab obj && obj.Has<PillarObject>()) Object(obj);
        if (main == null) return null;
        profile.Principal = main.TryGet<ColorProperties>(out var source) && source.active
            ? BridgeAssetPalette.Read(source) : BridgeAssetPalette.White;
        profile.Principal = BridgeAssetPalette.Original(root, profile.Principal);
        return profile;
    }

    internal static string Style(NetGeometryPrefab root) => root.TryGet<UIObject>(out var ui) &&
        BridgeAssetMetadata.Decode(ui.name, out var asset) ? asset.StyleId : string.Empty;
}
