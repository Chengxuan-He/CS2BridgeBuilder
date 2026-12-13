using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BridgeBuilder.Runtime;
using Game.Net;
using Game.Prefabs;
using Game.Tools;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace BridgeBuilder.Systems;

public partial class BridgeGenerationSystem
{
    [Serializable]
    private sealed class PlacementCaptureRequest
    {
        public string requestId = "";
        public string owner = "";
        public string otherOwner = "";
    }

    private string _placementCaptureId = "";
    private float _placementCaptureSince;

    // Explicit one-shot evidence request. No validation job interception, native
    // validation execution or world mutation. The existing observation serializer
    // retains actual ECS geometry rather than reconstructing a guessed donor.
    private void CaptureRequestedPlacement()
    {
        try
        {
            var folder = Path.Combine(Application.persistentDataPath, "ModsData", "BridgeBuilder", "PlacementDiagnostics");
            var path = Path.Combine(folder, "request.json");
            if (!File.Exists(path)) return;
            var request = JsonUtility.FromJson<PlacementCaptureRequest>(File.ReadAllText(path));
            bool OwnerId(string value) => value != null && value.Length == 37 && value[0] == 'b' && Guid.TryParse(value.Substring(1), out _);
            if (request == null || !Guid.TryParse(request.requestId, out var id) ||
                !OwnerId(request.owner) || !OwnerId(request.otherOwner) || request.owner == request.otherOwner)
                throw new InvalidDataException("Placement capture requires a request UUID and two distinct bUUID owners.");
            var output = Path.Combine(folder, id.ToString("D"));
            if (File.Exists(Path.Combine(output, "complete.json"))) return;
            if (_placementCaptureId != request.requestId)
            {
                _placementCaptureId = request.requestId;
                _placementCaptureSince = 0f;
                Mod.Log.Info("Placement capture armed: " + request.requestId);
            }
            using var query = EntityManager.CreateEntityQuery(ComponentType.ReadOnly<Temp>(),
                ComponentType.ReadOnly<Edge>(), ComponentType.ReadOnly<PrefabRef>());
            if (query.IsEmptyIgnoreFilter) { _placementCaptureSince = 0f; return; }
            EntityManager.CompleteAllTrackedJobs();
            using var entities = query.ToEntityArray(Allocator.Temp);
            string Name(Entity entity) => EntityManager.HasComponent<PrefabRef>(entity) &&
                _prefabSystem.TryGetPrefab<PrefabBase>(EntityManager.GetComponentData<PrefabRef>(entity), out var prefab)
                && prefab != null ? prefab.name : "";
            bool Connects(Entity node, string other)
            {
                if (!EntityManager.HasBuffer<ConnectedEdge>(node)) return false;
                foreach (var edge in EntityManager.GetBuffer<ConnectedEdge>(node, true))
                    if (Name(edge.m_Edge) == other) return true;
                if (EntityManager.HasComponent<Temp>(node))
                {
                    var original = EntityManager.GetComponentData<Temp>(node).m_Original;
                    if (EntityManager.HasBuffer<ConnectedEdge>(original))
                        foreach (var edge in EntityManager.GetBuffer<ConnectedEdge>(original, true))
                            if (Name(edge.m_Edge) == other) return true;
                }
                return false;
            }
            var matches = new List<Entity>();
            foreach (var entity in entities)
            {
                var name = Name(entity);
                if (name != request.owner && name != request.otherOwner) continue;
                var other = name == request.owner ? request.otherOwner : request.owner;
                var edge = EntityManager.GetComponentData<Edge>(entity);
                if (Connects(edge.m_Start, other) || Connects(edge.m_End, other)) matches.Add(entity);
            }
            if (matches.Count == 0) { _placementCaptureSince = 0f; return; }
            if (_placementCaptureSince == 0f) { _placementCaptureSince = UnityEngine.Time.realtimeSinceStartup; return; }
            if (UnityEngine.Time.realtimeSinceStartup - _placementCaptureSince < 5f) return;
            var text = new StringBuilder("utc=" + DateTime.UtcNow.ToString("O") + "; request=" + request.requestId + ";\n");
            foreach (var entity in matches)
            {
                text.Append("TEMP_PLACEMENT ");
                CaptureCollisionEntity(text, entity, new HashSet<Entity>(), 0);
                text.AppendLine();
            }
            Directory.CreateDirectory(output);
            File.WriteAllText(Path.Combine(output, "placement.txt"), text.ToString());
            if (BridgeRenderReadbacks.TryWriteMarker(output, "complete.json", JsonUtility.ToJson(request, true)))
                Mod.Log.Info("Placement capture completed: " + output);
        }
        catch (Exception error) { BridgeRenderReadbacks.Warn(error, "Unable to capture requested native placement."); }
    }
}
