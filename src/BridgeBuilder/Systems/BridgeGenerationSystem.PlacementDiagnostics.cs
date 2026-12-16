#if DEBUG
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

    private PlacementCaptureRequest? _placementRequest;
    private DateTime? _placementRequestWrite;
    private float _placementCaptureSince = -1f;
    private float _nextPlacementInspection;

    private void CancelPlacementDiagnostics()
    {
        _placementRequest = null;
        _placementRequestWrite = null;
        _placementCaptureSince = -1f;
        _nextPlacementInspection = 0f;
    }

    private void ReadPlacementRequest()
    {
        var folder = Path.Combine(Application.persistentDataPath, "ModsData", "BridgeBuilder", "PlacementDiagnostics");
        var path = Path.Combine(folder, "request.json");
        if (!File.Exists(path)) { CancelPlacementDiagnostics(); return; }
        var written = File.GetLastWriteTimeUtc(path);
        if (_placementRequestWrite == written) return;
        _placementRequestWrite = written;
        var previous = _placementRequest;
        _placementRequest = null;
        var request = JsonUtility.FromJson<PlacementCaptureRequest>(File.ReadAllText(path));
        if (request == null || !Guid.TryParse(request.requestId, out var id) ||
            !BridgeAssetInfo.IsPrefabName(request.owner) || !BridgeAssetInfo.IsPrefabName(request.otherOwner) ||
            string.Equals(request.owner, request.otherOwner, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Placement capture requires a request UUID and two distinct bUUID owners.");
        request.requestId = id.ToString("D");
        if (previous != null && previous.requestId == request.requestId &&
            previous.owner == request.owner && previous.otherOwner == request.otherOwner)
        {
            _placementRequest = previous;
            return;
        }
        _placementCaptureSince = -1f;
        _nextPlacementInspection = 0f;
        _placementRequest = File.Exists(Path.Combine(folder, request.requestId, "complete.json")) ? null : request;
    }

    // Only an explicit request may wait for the requested pair to remain
    // connected for five seconds. Never complete unrelated world jobs.
    private void CaptureRequestedPlacement(bool requested)
    {
        if (!requested && _placementRequest == null) return;
        try
        {
            if (requested) ReadPlacementRequest();
            if (_placementRequest is not { } request) return;
            var now = UnityEngine.Time.realtimeSinceStartup;
            if (now < _nextPlacementInspection) return;
            _nextPlacementInspection = now + 1f;
            using var query = EntityManager.CreateEntityQuery(ComponentType.ReadOnly<Temp>(),
                ComponentType.ReadOnly<Edge>(), ComponentType.ReadOnly<PrefabRef>());
            if (query.IsEmptyIgnoreFilter) { _placementCaptureSince = -1f; return; }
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
            if (matches.Count == 0) { _placementCaptureSince = -1f; return; }
            if (_placementCaptureSince < 0f) { _placementCaptureSince = now; return; }
            if (now - _placementCaptureSince < 5f) return;
            var text = new StringBuilder("utc=" + DateTime.UtcNow.ToString("O") + "; request=" + request.requestId + ";\n");
            foreach (var entity in matches)
            {
                text.Append("TEMP_PLACEMENT ");
                CaptureCollisionEntity(text, entity, new HashSet<Entity>(), 0);
                text.AppendLine();
            }
            var output = Path.Combine(Application.persistentDataPath, "ModsData", "BridgeBuilder", "PlacementDiagnostics", request.requestId);
            Directory.CreateDirectory(output);
            File.WriteAllText(Path.Combine(output, "placement.txt"), text.ToString());
            BridgeRenderReadbacks.TryWriteMarker(output, "complete.json", JsonUtility.ToJson(request, true));
            _placementRequest = null;
        }
        catch (Exception error)
        {
            var request = _placementRequest;
            _placementRequest = null;
            BridgeRenderReadbacks.Warn(error, request == null ? "Unable to read native placement request." :
                $"Unable to capture placement request={request.requestId}; owners={request.owner},{request.otherOwner}.");
        }
    }
}
#endif
