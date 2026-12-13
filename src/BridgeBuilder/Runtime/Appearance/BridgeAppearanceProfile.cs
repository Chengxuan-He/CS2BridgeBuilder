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

    internal static BridgeAppearanceProfile? Read(NetGeometryPrefab root, string style,
        ISet<PrefabBase>? generated = null)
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
        var pending = new Stack<PrefabBase>();
        RenderPrefab? main = null;

        // Reverse each push to retain the authored depth-first order. Branches
        // can be shared, cyclic or deeper than the managed call stack.
        void Push<T>(T[]? records, Func<T, PrefabBase?> child, PrefabBase? requiredBy = null)
        {
            if (records == null) return;
            for (int i = records.Length - 1; i >= 0; --i)
            {
                var next = child(records[i]);
                if (next != null) pending.Push(next);
                else if (requiredBy != null)
                    throw new InvalidOperationException($"Missing appearance record {typeof(T).Name}[{i}] on {requiredBy.name}.");
            }
        }

        if (root.TryGet<NetSubObjects>(out var subObjects))
            Push(subObjects.m_SubObjects, e => e?.m_Object is ObjectGeometryPrefab obj && obj != null &&
                obj.Has<PillarObject>() ? obj : null);
        if (root.TryGet<OverheadNetSections>(out var overhead))
            Push(overhead.m_Sections, e => e?.m_Section, root);
        while (pending.Count != 0)
        {
            var current = pending.Pop();
            if (!visited.Add(current)) continue;
            switch (current)
            {
                case NetSectionPrefab section:
                    // Both arrays are optional. Each supplied record needs its target.
                    Push(section.m_SubSections, e => e?.m_Section, section);
                    Push(section.m_Pieces, e => e?.m_Piece, section);
                    break;
                case ObjectGeometryPrefab obj:
                    if (obj.TryGet<ObjectSubObjects>(out var children))
                        Push(children.m_SubObjects, e => e?.m_Object as ObjectGeometryPrefab);
                    Push(obj.m_Meshes, e => e?.m_Mesh as RenderPrefab);
                    break;
                case RenderPrefab render:
                    // Borrowed branches may still lead to private descendants.
                    if ((generated == null || generated.Contains(render)) &&
                        render.name.StartsWith(root.name + " ", StringComparison.Ordinal))
                    {
                        if (render.name == root.name + principal) main = render;
                        profile.Renders.Add(render);
                    }
                    if (render.TryGet<NetPieceObjects>(out var objects))
                        Push(objects.m_PieceObjects, e => e?.m_Object as ObjectGeometryPrefab);
                    if (render.TryGet<LodProperties>(out var lods))
                        Push(lods.m_LodMeshes, lod => lod);
                    break;
            }
        }
        if (main == null) return null;
        profile.Principal = main.TryGet<ColorProperties>(out var source) && source.active
            ? BridgeAssetPalette.Read(source) : BridgeAssetPalette.White;
        profile.Principal = BridgeAssetPalette.Original(root, profile.Principal);
        return profile;
    }

    internal static string Style(NetGeometryPrefab root) => root.TryGet<UIObject>(out var ui) &&
        BridgeAssetMetadata.Decode(ui.name, out var asset) ? asset.StyleId : string.Empty;
}
