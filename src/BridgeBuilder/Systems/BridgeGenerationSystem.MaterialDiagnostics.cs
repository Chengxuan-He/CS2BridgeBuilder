#if DEBUG
using System;
using System.Collections.Generic;
using System.IO;
using BridgeBuilder.Runtime;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BridgeBuilder.Systems;

public partial class BridgeGenerationSystem
{
    private float _nextRoadCameraLookup;
    private readonly HashSet<Guid> _acceptedRenderRequests = new();
    private HDAdditionalCameraData? _roadDiagnosticCamera;
    private float _nextRoadBufferCapture;
    private int _roadBufferCaptures;
    [Serializable]
    private sealed class RenderCaptureRequest
    {
        public string requestId = "";
        public string owner = "";
        public int captureCount = 4;
        public float intervalSeconds = 15f;
        public bool captureNativeMeshes = false;
        public bool resourcesOnly = false;
        [NonSerialized] public BridgeRenderReadbacks readbacks = null!;
    }
    private RenderCaptureRequest? _renderCaptureRequest;
    private DateTime _renderCaptureRequestWrite;

    private void ReadRenderCaptureRequest()
    {
        try
        {
            var path = Path.Combine(Application.persistentDataPath, "ModsData", "BridgeBuilder", "RenderDiagnostics", "request.json");
            if (!File.Exists(path))
            {
                _renderCaptureRequestWrite = default;
                if (_renderCaptureRequest != null) CancelRoadBufferDiagnostics();
                return;
            }
            var written = File.GetLastWriteTimeUtc(path);
            if (written == _renderCaptureRequestWrite) return;
            _renderCaptureRequestWrite = written;
            var request = JsonUtility.FromJson<RenderCaptureRequest>(File.ReadAllText(path));
            if (request == null || !Guid.TryParse(request.requestId, out var id) ||
                !BridgeAssetInfo.IsPrefabName(request.owner) || request.captureCount < 1 || request.captureCount > 8
                || float.IsNaN(request.intervalSeconds) || request.intervalSeconds < 5f || request.intervalSeconds > 120f)
                throw new InvalidDataException("Render capture request requires UUID requestId, bUUID owner, 1..8 captures and 5..120 seconds interval.");
            request.requestId = id.ToString("D");
            if (_renderCaptureRequest is { } current && request.requestId == current.requestId &&
                request.owner == current.owner && request.resourcesOnly == current.resourcesOnly &&
                request.captureNativeMeshes == current.captureNativeMeshes &&
                request.captureCount == current.captureCount && request.intervalSeconds == current.intervalSeconds) return;
            CancelRoadBufferDiagnostics();
            var folder = Path.Combine(Path.GetDirectoryName(path)!, request.requestId);
            // Submitted work may still own GPU resources. Never reuse a request
            // ID even when its callbacks have not published the terminal marker.
            if (_acceptedRenderRequests.Contains(id) || File.Exists(Path.Combine(folder, "submitted.json")) ||
                File.Exists(Path.Combine(folder, "complete.json")) || File.Exists(Path.Combine(folder, "failed.json"))) return;
            Directory.CreateDirectory(folder);
            request.readbacks = new BridgeRenderReadbacks(folder, JsonUtility.ToJson(request, true));
            _acceptedRenderRequests.Add(id);
            _renderCaptureRequest = request;
            _roadBufferCaptures = 0;
            _nextRoadCameraLookup = _nextRoadBufferCapture = 0f;
        }
        catch (Exception error)
        {
            CancelRoadBufferDiagnostics();
            BridgeRenderReadbacks.Warn(error, "Unable to read render capture request.");
        }
    }

    private void RequestRoadBuffers(ref HDAdditionalCameraData.BufferAccess access)
    {
        try
        {
            if (_renderCaptureRequest is not { resourcesOnly: false } || _roadDiagnosticCamera == null) return;
            access.RequestAccess(HDAdditionalCameraData.BufferAccessType.Normal |
                HDAdditionalCameraData.BufferAccessType.Color);
        }
        catch (Exception error) { CancelRoadBufferDiagnostics(error); }
    }

    private void CancelRoadBufferDiagnostics(Exception? error = null)
    {
        // A world stop discards an observation that has not started. A new
        // world's startup notification can claim it again if it still exists.
        if (_sourceColorRequest != null)
        {
            _sourceColorRequest = null;
            _sourceColorRequestWrite = default;
        }
        var request = _renderCaptureRequest;
        if (request != null) CloseRenderCapture(request, cancelled: true);
        if (error != null) BridgeRenderReadbacks.Warn(error,
            $"Stopped render capture request={request?.requestId}; owner={request?.owner}; capture={_roadBufferCaptures}.");
    }

    private void CloseRenderCapture(RenderCaptureRequest request, bool cancelled = false)
    {
        if (!ReferenceEquals(request, _renderCaptureRequest)) return;
        ReleaseRoadBufferDiagnostics();
        _renderCaptureRequest = null;
        // Outstanding callbacks keep their own request's readback group alive.
        request.readbacks.Close(cancelled);
    }

    private void AttachRoadBufferDiagnostics(HDAdditionalCameraData camera)
    {
        // Unity may already have destroyed the old camera. Its global callback
        // still needs detaching before subscribing for a replacement camera.
        ReleaseRoadBufferDiagnostics();
        _roadDiagnosticCamera = camera;
        camera.requestGraphicsBuffer += RequestRoadBuffers;
        RenderPipelineManager.endCameraRendering += CaptureRoadBuffers;
        _nextRoadBufferCapture = UnityEngine.Time.realtimeSinceStartup + 15f;
    }

    private void ReleaseRoadBufferDiagnostics()
    {
        var camera = _roadDiagnosticCamera;
        if (ReferenceEquals(camera, null)) return;
        _roadDiagnosticCamera = null;
        try { RenderPipelineManager.endCameraRendering -= CaptureRoadBuffers; }
        catch (Exception error) { Report(error, "Unable to detach diagnostic render callback."); }
        try
        {
            if (camera != null) camera.requestGraphicsBuffer -= RequestRoadBuffers;
        }
        catch (Exception error) { Report(error, "Unable to detach diagnostic buffer request."); }

        void Report(Exception error, string message)
        {
            if (_renderCaptureRequest != null) _renderCaptureRequest.readbacks.Fail(error, message);
            else BridgeRenderReadbacks.Warn(error, message);
        }
    }

    // Read the native camera outputs without changing materials or generating objects.
    // Binding logs alone cannot distinguish an albedo error from incorrect lighting.
    private void CaptureRoadBuffers(ScriptableRenderContext context, Camera camera)
    {
        try { CaptureCameraBuffers(camera); }
        catch (Exception error) { CancelRoadBufferDiagnostics(error); }
    }

    private void CaptureCameraBuffers(Camera camera)
    {
        if (_renderCaptureRequest is not { resourcesOnly: false } request ||
            _roadDiagnosticCamera == null || camera != _roadDiagnosticCamera.GetComponent<Camera>() ||
            UnityEngine.Time.realtimeSinceStartup < _nextRoadBufferCapture || _roadBufferCaptures >= request.captureCount) return;
        _nextRoadBufferCapture = UnityEngine.Time.realtimeSinceStartup + request.intervalSeconds;
        var capture = ++_roadBufferCaptures;
        var folder = Path.Combine(Application.persistentDataPath, "ModsData", "BridgeBuilder", "RenderDiagnostics", request.requestId);
        var readbacks = request.readbacks;
        var record = new RenderCaptureRecord { owner = request.owner, requestId = request.requestId,
            capture = capture, utc = DateTime.UtcNow.ToString("O"), realtime = UnityEngine.Time.realtimeSinceStartup,
            position = camera.transform.position, rotation = camera.transform.rotation,
            fieldOfView = camera.fieldOfView, nearClip = camera.nearClipPlane, farClip = camera.farClipPlane };
        File.WriteAllText(Path.Combine(folder, capture + "-camera.json"), JsonUtility.ToJson(record, true));
        Save("normal", _roadDiagnosticCamera.GetGraphicsBuffer(HDAdditionalCameraData.BufferAccessType.Normal)?.rt);
        Save("color", _roadDiagnosticCamera.GetGraphicsBuffer(HDAdditionalCameraData.BufferAccessType.Color)?.rt);
        // HDRP may expose these only while the deferred pass is active. Never assume
        // they exist: the retained normal/color buffers above are the public API.
        Save("albedo", Shader.GetGlobalTexture("_GBufferTexture0") as RenderTexture);
        Save("material", Shader.GetGlobalTexture("_GBufferTexture2") as RenderTexture);
        Save("lighting", Shader.GetGlobalTexture("_GBufferTexture3") as RenderTexture);
        Save("occlusion", Shader.GetGlobalTexture("_ScreenSpaceOcclusionTexture") as RenderTexture);
        for (int i = 0; i < 4; i++)
            Save("decal" + i, Shader.GetGlobalTexture("_DBufferTexture" + i) as RenderTexture);
        if (request.captureNativeMeshes)
        {
            try { CaptureNativeBatches(request, folder, capture); }
            catch (Exception error)
            {
                readbacks.Fail(error, $"Unable to capture native batches request={request.requestId}; owner={request.owner}; capture={capture}.");
                File.WriteAllText(Path.Combine(folder, capture + "-batches-error.json"),
                    JsonUtility.ToJson(new NativeReadbackRecord { status = "capture failed", error = error.Message }));
            }
        }
        if (capture == request.captureCount)
        {
            var submitted = BridgeRenderReadbacks.TryWriteMarker(folder, "submitted.json", JsonUtility.ToJson(request, true));
            CloseRenderCapture(request, cancelled: !submitted);
        }

        void Save(string channel, RenderTexture? target)
        {
            if (target == null || !target.IsCreated())
            {
                File.WriteAllText(Path.Combine(folder, $"{capture}-{channel}.json"), "{\"status\":\"unavailable\"}");
                return;
            }
            var width = target.width; var height = target.height;
            var format = target.graphicsFormat;
            bool submitted = readbacks.Request<AsyncGPUReadbackRequest>($"{request.requestId}/{capture}-{channel}",
                callback => AsyncGPUReadback.Request(target, 0, TextureFormat.RGBA32, callback), readback =>
            {
                if (readback.hasError)
                {
                    File.WriteAllText(Path.Combine(folder, $"{capture}-{channel}.json"), "{\"status\":\"readback failed\"}");
                    throw new InvalidOperationException("GPU reported a road buffer readback failure.");
                }
                var pixels = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
                try
                {
                    var bytes = readback.GetData<byte>();
                    File.WriteAllBytes(Path.Combine(folder, $"{capture}-{channel}.bin"), bytes.ToArray());
                    pixels.LoadRawTextureData(bytes);
                    pixels.Apply(false, false);
                    var path = Path.Combine(folder, $"{capture}-{channel}.png");
                    File.WriteAllBytes(path, pixels.EncodeToPNG());
                    File.WriteAllText(Path.Combine(folder, $"{capture}-{channel}.json"),
                        $"{{\"status\":\"captured\",\"width\":{width},\"height\":{height},\"sourceFormat\":\"{format}\",\"utc\":\"{DateTime.UtcNow:O}\",\"publicCameraBuffer\":{(channel == "normal" || channel == "color" ? "true" : "false")}}}");
                }
                finally
                {
                    try { UnityEngine.Object.Destroy(pixels); }
                    catch (Exception error) { readbacks.Fail(error, $"Unable to release diagnostic texture {request.requestId}/{capture}-{channel}."); }
                }
            });
            if (!submitted)
                File.WriteAllText(Path.Combine(folder, $"{capture}-{channel}.json"), "{\"status\":\"readback request failed\"}");
        }
    }

    [Serializable]
    private sealed class RenderCaptureRecord
    {
        public string owner = "", requestId = "", utc = "";
        public int capture;
        public float realtime, fieldOfView, nearClip, farClip;
        public Vector3 position;
        public Quaternion rotation;
    }

    // Only a request notification may start an observation. Active captures
    // advance without polling the filesystem or enumerating Unity materials.
    private void InspectPlacedRoadMaterials(bool requested)
    {
        if (!requested && _renderCaptureRequest == null && _sourceColorRequest == null) return;
        try
        {
            if (requested)
            {
                ReadRenderCaptureRequest();
                ReadSourceColorRequest();
            }
            if (_renderCaptureRequest is { resourcesOnly: true } resources)
            {
                CaptureRequestedResources(resources);
                return;
            }

            // An independent color observation waits for resource-only work to
            // close. Consume the saved request without polling its input again.
            CaptureRequestedSourceColors();
            if (_renderCaptureRequest is not { resourcesOnly: false } || _roadDiagnosticCamera != null) return;
            var now = UnityEngine.Time.realtimeSinceStartup;
            if (now < _nextRoadCameraLookup) return;
            _nextRoadCameraLookup = now + 1f;
            var camera = Camera.main;
            if (camera != null && camera.TryGetComponent<HDAdditionalCameraData>(out var requestedCamera))
                AttachRoadBufferDiagnostics(requestedCamera);
        }
        catch (Exception error) { CancelRoadBufferDiagnostics(error); }
    }
}
#endif
