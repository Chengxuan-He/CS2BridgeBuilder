using System;
using System.IO;
using System.Reflection;
using System.Text;
using BridgeBuilder.Runtime;
using Colossal.IO.AssetDatabase;
using CS2Mods.Shared.Infrastructure;
using Game.Prefabs;
using Game.Rendering;
using UnityEngine;

namespace BridgeBuilder.Systems;

public partial class BridgeGenerationSystem
{
    // Exact inspected native fields: observe the existing instance/fallback without
    // SurfaceAsset.Load or kDefaultMaterial (whose getter creates the fallback).
    private static readonly FieldInfo? ResourceInstance = typeof(SurfaceAsset).GetField("m_Instance", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo? ResourceFallback = typeof(SurfaceAsset).GetField("s_DefaultMaterial", BindingFlags.Static | BindingFlags.NonPublic);

    private void CaptureRequestedResources()
    {
        var request = _renderCaptureRequest!;
        if (_roadBufferCaptures >= request.captureCount || UnityEngine.Time.realtimeSinceStartup < _nextRoadBufferCapture) return;
        _nextRoadBufferCapture = UnityEngine.Time.realtimeSinceStartup + request.intervalSeconds;
        int capture = ++_roadBufferCaptures;
        var folder = Path.Combine(Application.persistentDataPath, "ModsData", "BridgeBuilder", "RenderDiagnostics", request.requestId);
        try
        {
            var text = new StringBuilder();
            text.AppendLine($"owner={request.owner}; utc={DateTime.UtcNow:O}; frame={UnityEngine.Time.frameCount}; realtime={UnityEngine.Time.realtimeSinceStartup}; capture={capture}");
            text.AppendLine("resourcesOnly: no material properties, pixels, Load/Unload, registration, retry or asset/save writes.");
            var fallback = ResourceFallback?.GetValue(null) as Material;
            text.AppendLine($"nativeFieldsAvailable={ResourceInstance != null && ResourceFallback != null}; existingFallback={Identity(fallback)}");
            int renders = 0, slots = 0;
            foreach (var prefab in PrefabCatalog.GetAll(_prefabSystem))
            {
                if (prefab is not RenderPrefab render || !BridgeAssetInfo.MatchesOwner(render.name, request.owner)) continue;
                if (++renders > 256) { text.AppendLine("renderLimit=256"); break; }
                text.AppendLine($"RENDER name={render.name}; asset={render.asset?.id}; slots={render.materialCount}");
                for (int slot = 0; slot < render.materialCount; slot++)
                {
                    if (++slots > 1024) { text.AppendLine("surfaceSlotLimit=1024"); break; }
                    text.AppendLine($"SLOT index={slot}; reference={render.GetSurfaceAssetGuid(slot)}");
                    try
                    {
                        var surface = render.GetSurfaceAsset(slot);
                        if (surface == null) { text.AppendLine("resolution=null"); continue; }
                        var instance = ResourceInstance?.GetValue(surface) as Material;
                        bool loaded = surface.isDataLoaded;
                        var template = loaded ? surface.GetTemplateMaterial() : null;
                        text.AppendLine($"resolved={surface.id}; path={surface.GetMeta().path}; builtin={surface.isBuiltin}; dataLoaded={loaded}; objectLoaded={surface.isObjectLoaded}");
                        text.AppendLine($"templateObserved={loaded}; templateId={surface.materialTemplateHash}; template={Identity(template)}; instance={Identity(instance)}; instanceIsExistingFallback={fallback != null && ReferenceEquals(instance, fallback)}");
                        text.AppendLine($"vtRegisteredStacks={surface.VTAtlassingInfos?.Length ?? 0}; vtReservedStacks={surface.PreReservedAtlassingInfos?.Length ?? 0}");
                        if (surface.VTAtlassingInfos is { } atlases)
                            for (int i = 0; i < atlases.Length; i++)
                                text.AppendLine($"VT stack={i}; global={atlases[i].stackGlobalIndex}; index={atlases[i].indexInStack}");
                    }
                    catch (Exception error) { text.AppendLine($"resolutionError={error}"); }
                }
                if (slots > 1024) break;
            }
            var manager = World.GetExistingSystemManaged<BatchManagerSystem>();
            int selected = 0;
            if (manager != null)
            {
                var batches = manager.GetManagedBatches();
                for (int i = 0; i < batches.BatchCount; i++)
                {
                    if (batches.GetBatch(i) is not CustomBatch batch ||
                        !_prefabSystem.TryGetPrefab<PrefabBase>(batch.sourceMeshEntity, out var source) ||
                        source == null || !BridgeAssetInfo.MatchesOwner(source.name, request.owner)) continue;
                    if (++selected > 512) { text.AppendLine("batchLimit=512"); break; }
                    text.AppendLine($"BATCH index={i}; source={source.name}; entity={batch.sourceMeshEntity}; slot={batch.sourceSubMeshIndex}; mesh={batch.mesh?.name}; material={Identity(batch.material)}; isExistingFallback={fallback != null && ReferenceEquals(batch.material, fallback)}");
                }
            }
            text.AppendLine($"observedRenders={Math.Min(renders, 256)}; observedSlots={Math.Min(slots, 1024)}; batchSystemPresent={manager != null}; observedBatches={Math.Min(selected, 512)}");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, capture + "-resources.txt"), text.ToString());
            if (capture == request.captureCount)
                File.WriteAllText(Path.Combine(folder, "complete.json"), JsonUtility.ToJson(request));
            Mod.Log.Info($"Resource-only observation written: request={request.requestId}; capture={capture}; folder={folder}");
        }
        catch (Exception error) { Mod.Log.Warn(error, "Unable to write requested resource observation."); }

        static string Identity(Material? material) => material == null ? "null" :
            $"{material.name}#{material.GetInstanceID()} shader={material.shader?.name}";
    }
}
