using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Colossal.AssetPipeline;
using Colossal.AssetPipeline.Importers;
using Game.Prefabs;
using UnityEngine;

namespace BridgeBuilder.Bridges;

internal sealed partial class TowerFactory
{
    // Merging a movable road object consumes its complete source graph. Check every
    // distinct level without spending a call frame per nested source reference.
    internal static bool CanMergeRender(RenderPrefab render, HashSet<RenderPrefab> visited)
    {
        var pending = new Stack<RenderPrefab>();
        pending.Push(render);
        while (pending.Count != 0)
        {
            var level = pending.Pop();
            if (level == null) return false;
            if (!visited.Add(level)) continue;
            var animation = level.GetComponent<ProceduralAnimationProperties>();
            if (animation != null && ((animation.m_Animations?.Length ?? 0) != 0 ||
                (animation.m_Bones ?? Array.Empty<ProceduralAnimationProperties.BoneInfo>()).Any(b =>
                    b.m_Type != (BoneType)0))) return false;
            if (level.Has<BaseProperties>() || level.Has<ColorProperties>() ||
                level.Has<EmissiveProperties>()) return false;
            var lods = level.GetComponent<LodProperties>()?.m_LodMeshes;
            if (lods == null) continue;
            for (int i = lods.Length - 1; i >= 0; --i) pending.Push(lods[i]);
        }
        return true;
    }

    // Match AssetImportPipeline.CreateRenderPrefab on the final model buffers. Filtering
    // triangles changes the index count without necessarily removing any vertices.
    private static Geometry BuildLevelGeometry(
        RenderPrefab source, RenderPrefab target, List<ModelImporter.Model> models)
    {
        var geometry = new Geometry(models.ToArray());
        target.surfaceArea = geometry.CalcSurfaceArea();
        target.indexCount = geometry.CalcTotalIndices();
        target.vertexCount = geometry.CalcTotalVertices();
        target.meshCount = geometry.models.Length;
        target.indexCountLODOverride = source.indexCountLODOverride;
        target.isImpostor = source.isImpostor;
        target.manualVTRequired = source.manualVTRequired;
        return geometry;
    }

    private void CopyLevelComponents(
        RenderPrefab original, RenderPrefab widened, string name, float extra,
        TowerWidening.Profile? profile, bool railings, bool preserveGeometry, bool isLod)
    {
        // The root owns the ordered list. A child can itself be a source root, even
        // one that links back to us. Only its non-LOD components belong to this copy.
        foreach (var component in original.components)
        {
            if (component != null && !(isLod && component is LodProperties))
                widened.AddComponentFrom(component);
        }
        if (!isLod) DeriveLods(widened, name, extra, profile, railings, preserveGeometry);
    }

    private void DeriveLods(
        PrefabBase widened, string name, float extra, TowerWidening.Profile? profile,
        bool railings = false, bool preserveGeometry = false)
    {
        var lods = widened.GetComponent<LodProperties>();
        var meshes = lods?.m_LodMeshes;
        if (lods == null || meshes == null || meshes.Length == 0) return;

        var derived = new List<RenderPrefab>(meshes.Length);
        for (var index = 0; index < meshes.Length; index++)
        {
            var source = meshes[index];
            if (source == null) continue;

            // Each slot inherits this root's displacement and railing plan. Two
            // roots sharing a source mesh still require separate owned products.
            var levelName = string.Format(CultureInfo.InvariantCulture, "{0} LOD{1}", name, index + 1);
            var copy = Widen(source, ScriptableObject.CreateInstance<RenderPrefab>(),
                levelName, extra, profile, railings, preserveGeometry, isLod: true);
            if (copy == null)
                throw new InvalidOperationException("Could not derive LOD geometry for " + levelName);
            derived.Add(copy);
        }
        lods.m_LodMeshes = derived.ToArray();
    }
}
