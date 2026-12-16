#if DEBUG
using System;
using System.IO;
using System.Text;
using BridgeBuilder.Runtime;
using Game.Common;
using Game.Prefabs;
using Game.Rendering;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace BridgeBuilder.Systems;

public partial class BridgeGenerationSystem
{
    [Serializable]
    private sealed class SourceColorRequest
    {
        public string requestId = "";
        public string prefab = "";
    }
    private DateTime _sourceColorRequestWrite;
    private SourceColorRequest? _sourceColorRequest;

    // A request notification can produce a single artifact without camera access.
    private void ReadSourceColorRequest()
    {
        try
        {
            var folder = Path.Combine(Application.persistentDataPath, "ModsData", "BridgeBuilder", "RenderDiagnostics");
            var path = Path.Combine(folder, "source-colors.json");
            if (!File.Exists(path))
            {
                _sourceColorRequest = null;
                _sourceColorRequestWrite = default;
                return;
            }
            var written = File.GetLastWriteTimeUtc(path);
            if (written == _sourceColorRequestWrite) return;
            _sourceColorRequestWrite = written;
            var request = JsonUtility.FromJson<SourceColorRequest>(File.ReadAllText(path));
            if (request == null || !Guid.TryParse(request.requestId, out var id) || string.IsNullOrWhiteSpace(request.prefab) || request.prefab.Length > 200)
                throw new InvalidDataException("Source color capture requires a UUID requestId and exact prefab name (1..200 characters).");
            request.requestId = id.ToString("D");
            _sourceColorRequest = request;
        }
        catch (Exception error)
        {
            _sourceColorRequest = null;
            BridgeRenderReadbacks.Warn(error, "Unable to read source color request.");
        }
    }

    private void CaptureRequestedSourceColors()
    {
        if (_sourceColorRequest is not { } request) return;
        _sourceColorRequest = null;
        try
        {
            var folder = Path.Combine(Application.persistentDataPath, "ModsData", "BridgeBuilder", "RenderDiagnostics");
            var output = Path.Combine(folder, request.requestId + "-source-colors.txt");
            if (File.Exists(output)) return;
            var text = new StringBuilder();
            text.AppendLine("UTC=" + DateTime.UtcNow.ToString("O") + "; exact source=" + request.prefab);
            using var query = EntityManager.CreateEntityQuery(ComponentType.ReadOnly<Game.Objects.Object>(), ComponentType.ReadOnly<PrefabRef>());
            using var entities = query.ToEntityArray(Allocator.Temp);
            int count = 0;
            foreach (var entity in entities)
            {
                var prefab = EntityManager.GetComponentData<PrefabRef>(entity).m_Prefab;
                if (!_prefabSystem.TryGetPrefab<PrefabBase>(prefab, out var source) || source == null || source.name != request.prefab) continue;
                text.AppendLine("INSTANCE " + entity + "; BB owner=" + BridgeAssetInfo.TryFileOwner(source.name, out _));
                EntityColors(entity);
                PrefabColors(prefab);
                var parent = entity;
                for (int depth = 0; depth < 8 && EntityManager.HasComponent<Owner>(parent); depth++)
                {
                    parent = EntityManager.GetComponentData<Owner>(parent).m_Owner;
                    text.AppendLine("OWNER[" + depth + "] " + parent);
                    EntityColors(parent);
                }
                if (++count == 16) { text.AppendLine("Capture limit: 16 matching objects."); break; }
            }
            text.AppendLine("Matching captured objects=" + count + "; no color or asset writes performed.");
            Directory.CreateDirectory(folder);
            File.WriteAllText(output, text.ToString());

            void EntityColors(Entity entity)
            {
                if (EntityManager.HasComponent<PrefabRef>(entity))
                {
                    var pref = EntityManager.GetComponentData<PrefabRef>(entity).m_Prefab;
                    if (_prefabSystem.TryGetPrefab<PrefabBase>(pref, out var value) && value != null) text.AppendLine("Prefab=" + value.name + "; CID=" + value.asset?.id);
                }
                if (EntityManager.HasBuffer<MeshColor>(entity))
                {
                    var colors = EntityManager.GetBuffer<MeshColor>(entity, true);
                    text.AppendLine("MeshColor count=" + colors.Length);
                    for (int i = 0; i < colors.Length && i < 32; i++) Palette("Mesh[" + i + "]", colors[i].m_ColorSet);
                }
            }
            void PrefabColors(Entity prefab)
            {
                if (!EntityManager.HasBuffer<SubMesh>(prefab)) return;
                var meshes = EntityManager.GetBuffer<SubMesh>(prefab, true);
                for (int i = 0; i < meshes.Length && i < 32; i++)
                {
                    var renderEntity = meshes[i].m_SubMesh;
                    if (!_prefabSystem.TryGetPrefab<RenderPrefab>(renderEntity, out var render) || render == null) continue;
                    text.AppendLine("SubMesh[" + i + "]=" + render.name + "; entity=" + renderEntity + "; CID=" + render.asset?.id);
                    if (render.TryGet<ColorProperties>(out var source))
                    {
                        text.AppendLine("ColorProperties name=" + source.name + "; active=" + source.active + "; variation=" + source.m_VariationRanges + "; alpha=" + source.m_AlphaRanges + "; externalSource=" + source.m_ExternalColorSource);
                        for (int v = 0; v < source.m_ColorVariations.Count && v < 16; v++)
                            Palette("Authored[" + v + "]", new ColorSet { m_Channel0 = source.GetColor(v, 0), m_Channel1 = source.GetColor(v, 1), m_Channel2 = source.GetColor(v, 2) });
                        for (int channel = 0; channel < 3; channel++)
                            text.AppendLine("Binding[" + channel + "]=" + source.m_ChannelsBinding[channel].m_ChannelId + "; external=" + source.CanBeModifiedByExternal((sbyte)channel));
                    }
                    if (EntityManager.HasBuffer<ColorVariation>(renderEntity))
                    {
                        var variations = EntityManager.GetBuffer<ColorVariation>(renderEntity, true);
                        for (int v = 0; v < variations.Length && v < 16; v++) Palette("NativeVariation[" + v + "]", variations[v].m_ColorSet);
                    }
                }
            }
            void Palette(string label, ColorSet colors)
            {
                text.Append(label);
                for (int channel = 0; channel < 3; channel++)
                {
                    var color = colors[channel];
                    text.AppendFormat(System.Globalization.CultureInfo.InvariantCulture, " c{0}=({1:R},{2:R},{3:R},{4:R})", channel, color.r, color.g, color.b, color.a);
                }
                text.AppendLine();
            }
        }
        catch (Exception error)
        {
            BridgeRenderReadbacks.Warn(error, $"Unable to capture source colors request={request.requestId}; prefab={request.prefab}.");
        }
    }
}
#endif
