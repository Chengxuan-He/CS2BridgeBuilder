using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BridgeBuilder.Runtime;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BridgeBuilder.Systems;

public partial class BridgeGenerationSystem
{
    private float _nextMaterialInspection;
    private readonly Dictionary<int, string> _placedMaterialBindings = new();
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
    private string _lastRenderCaptureRequest = "";

    private void ReadRenderCaptureRequest()
    {
        try
        {
            var path = Path.Combine(Application.persistentDataPath, "ModsData", "BridgeBuilder", "RenderDiagnostics", "request.json");
            if (!File.Exists(path)) return;
            var written = File.GetLastWriteTimeUtc(path);
            if (written == _renderCaptureRequestWrite) return;
            _renderCaptureRequestWrite = written;
            var request = JsonUtility.FromJson<RenderCaptureRequest>(File.ReadAllText(path));
            if (request == null || !Guid.TryParse(request.requestId, out var id) || request.owner == null ||
                request.owner.Length != 37 || request.owner[0] != 'b'
                || !Guid.TryParse(request.owner.Substring(1), out _) || request.captureCount < 1 || request.captureCount > 8
                || float.IsNaN(request.intervalSeconds) || request.intervalSeconds < 5f || request.intervalSeconds > 120f)
                throw new InvalidDataException("Render capture request requires UUID requestId, bUUID owner, 1..8 captures and 5..120 seconds interval.");
            request.requestId = id.ToString("D");
            if (request.requestId == _lastRenderCaptureRequest) return;
            var folder = Path.Combine(Path.GetDirectoryName(path)!, request.requestId);
            if (File.Exists(Path.Combine(folder, "complete.json")) || File.Exists(Path.Combine(folder, "failed.json"))) return;
            request.readbacks = new BridgeRenderReadbacks(folder, JsonUtility.ToJson(request, true));
            CancelRoadBufferDiagnostics();
            _lastRenderCaptureRequest = request.requestId;
            _renderCaptureRequest = request;
            _roadBufferCaptures = 0;
            Mod.Log.Info($"Render capture request accepted: {request.requestId}; owner={request.owner}; captures={request.captureCount}; interval={request.intervalSeconds}s.");
        }
        catch (Exception error) { BridgeRenderReadbacks.Warn(error, "Unable to read render capture request."); }
    }

    private void RequestRoadBuffers(ref HDAdditionalCameraData.BufferAccess access)
    {
        try
        {
            if (_roadDiagnosticCamera == null) return;
            access.RequestAccess(HDAdditionalCameraData.BufferAccessType.Normal |
                HDAdditionalCameraData.BufferAccessType.Color);
        }
        catch (Exception error) { CancelRoadBufferDiagnostics(error); }
    }

    private void CancelRoadBufferDiagnostics(Exception? error = null)
    {
        ReleaseRoadBufferDiagnostics();
        if (_renderCaptureRequest != null || error != null)
            _roadBufferCaptures = _renderCaptureRequest?.captureCount ?? 6;
        _renderCaptureRequest?.readbacks.Close(cancelled: true);
        if (error != null) BridgeRenderReadbacks.Warn(error, "Stopped road render diagnostics.");
    }

    private void AttachRoadBufferDiagnostics(HDAdditionalCameraData camera, float delay)
    {
        // Unity may already have destroyed the old camera. Its global callback
        // still needs detaching before subscribing for a replacement camera.
        ReleaseRoadBufferDiagnostics();
        _roadDiagnosticCamera = camera;
        camera.requestGraphicsBuffer += RequestRoadBuffers;
        RenderPipelineManager.endCameraRendering += CaptureRoadBuffers;
        _nextRoadBufferCapture = UnityEngine.Time.realtimeSinceStartup + delay;
    }

    private void ReleaseRoadBufferDiagnostics()
    {
        var camera = _roadDiagnosticCamera;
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
        if (_roadDiagnosticCamera == null || camera != _roadDiagnosticCamera.GetComponent<Camera>() ||
            UnityEngine.Time.realtimeSinceStartup < _nextRoadBufferCapture || _roadBufferCaptures >= (_renderCaptureRequest?.captureCount ?? 6)) return;
        _nextRoadBufferCapture = UnityEngine.Time.realtimeSinceStartup + (_renderCaptureRequest?.intervalSeconds ?? 30f);
        var capture = ++_roadBufferCaptures;
        var folder = Path.Combine(Application.persistentDataPath, "ModsData", "BridgeBuilder", "RenderDiagnostics");
        var request = _renderCaptureRequest;
        var readbacks = request?.readbacks ?? new BridgeRenderReadbacks();
        if (request != null) folder = Path.Combine(folder, request.requestId);
        Directory.CreateDirectory(folder);
        if (request != null)
        {
            var record = new RenderCaptureRecord { owner = request.owner, requestId = request.requestId,
                capture = capture, utc = DateTime.UtcNow.ToString("O"), realtime = UnityEngine.Time.realtimeSinceStartup,
                position = camera.transform.position, rotation = camera.transform.rotation,
                fieldOfView = camera.fieldOfView, nearClip = camera.nearClipPlane, farClip = camera.farClipPlane };
            File.WriteAllText(Path.Combine(folder, capture + "-camera.json"), JsonUtility.ToJson(record, true));
        }
        Save("normal", _roadDiagnosticCamera.GetGraphicsBuffer(HDAdditionalCameraData.BufferAccessType.Normal)?.rt);
        Save("color", _roadDiagnosticCamera.GetGraphicsBuffer(HDAdditionalCameraData.BufferAccessType.Color)?.rt);
        // HDRP may expose these only while the deferred pass is active. Never assume
        // they exist: the retained normal/color buffers above are the public API.
        Save("albedo", Shader.GetGlobalTexture("_GBufferTexture0") as RenderTexture);
        Save("material", Shader.GetGlobalTexture("_GBufferTexture2") as RenderTexture);
        if (request != null)
        {
            Save("lighting", Shader.GetGlobalTexture("_GBufferTexture3") as RenderTexture);
            Save("occlusion", Shader.GetGlobalTexture("_ScreenSpaceOcclusionTexture") as RenderTexture);
            for (int i = 0; i < 4; i++)
                Save("decal" + i, Shader.GetGlobalTexture("_DBufferTexture" + i) as RenderTexture);
            if (request.captureNativeMeshes)
            {
                try { CaptureNativeBatches(request, folder, capture); }
                catch (Exception error)
                {
                    readbacks.Fail(error, "Unable to capture native batches.");
                    File.WriteAllText(Path.Combine(folder, capture + "-batches-error.json"),
                        JsonUtility.ToJson(new NativeReadbackRecord { status = "capture failed", error = error.Message }));
                }
            }
        }
        if (_roadBufferCaptures >= (request?.captureCount ?? 6))
        {
            ReleaseRoadBufferDiagnostics();
            if (request != null)
            {
                var submitted = BridgeRenderReadbacks.TryWriteMarker(folder, "submitted.json", JsonUtility.ToJson(request, true));
                readbacks.Close(cancelled: !submitted);
            }
        }
        if (request == null) readbacks.Close();

        void Save(string channel, RenderTexture? target)
        {
            if (target == null || !target.IsCreated())
            {
                Mod.Log.Info($"Road render diagnostic: capture={capture}; channel={channel}; unavailable.");
                if (request != null) File.WriteAllText(Path.Combine(folder, $"{capture}-{channel}.json"), "{\"status\":\"unavailable\"}");
                return;
            }
            var width = target.width; var height = target.height;
            var format = target.graphicsFormat;
            bool submitted = readbacks.Request<AsyncGPUReadbackRequest>($"{capture}-{channel}",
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
                    if (request != null) File.WriteAllBytes(Path.Combine(folder, $"{capture}-{channel}.bin"), bytes.ToArray());
                    pixels.LoadRawTextureData(bytes);
                    pixels.Apply(false, false);
                    var path = Path.Combine(folder, $"{capture}-{channel}.png");
                    File.WriteAllBytes(path, pixels.EncodeToPNG());
                    File.WriteAllText(Path.Combine(folder, $"{capture}-{channel}.json"),
                        $"{{\"status\":\"captured\",\"width\":{width},\"height\":{height},\"sourceFormat\":\"{format}\",\"utc\":\"{DateTime.UtcNow:O}\",\"publicCameraBuffer\":{(channel == "normal" || channel == "color" ? "true" : "false")}}}");
                    Mod.Log.Info($"Road render diagnostic: {path}; source={format}; {width}x{height}; raw channels, no gamma conversion.");
                }
                finally
                {
                    try { UnityEngine.Object.Destroy(pixels); }
                    catch (Exception error) { readbacks.Fail(error, "Unable to release diagnostic texture."); }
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

    // Inspect the actual native city batch, not SurfaceAsset.Load's separate material.
    // Read-only: never change shared textures, keywords or reference counts.
    private void InspectPlacedRoadMaterials()
    {
        if (UnityEngine.Time.realtimeSinceStartup < _nextMaterialInspection) return;
        _nextMaterialInspection = UnityEngine.Time.realtimeSinceStartup + 15f;
        try { InspectMaterialBindings(); }
        catch (Exception error) { CancelRoadBufferDiagnostics(error); }
    }

    private void InspectMaterialBindings()
    {
        ReadRenderCaptureRequest();
        if (_renderCaptureRequest?.resourcesOnly == true)
        {
            CaptureRequestedResources();
            return;
        }
        CaptureRequestedSourceColors();
        // An absent batch is itself useful evidence: do not require a material
        // to exist before servicing an explicit owner observation request.
        if (_renderCaptureRequest != null && _roadBufferCaptures < _renderCaptureRequest.captureCount &&
            _roadDiagnosticCamera == null && Camera.main != null &&
            Camera.main.TryGetComponent<HDAdditionalCameraData>(out var requestedCamera))
        {
            AttachRoadBufferDiagnostics(requestedCamera, 15f);
        }
        foreach (var material in Resources.FindObjectsOfTypeAll<Material>())
        {
            if (material == null || material.shader == null) continue;
            var requested = _renderCaptureRequest;
            bool ownerMaterial = requested != null && (material.name.Contains(requested.owner) ||
                (material.HasProperty("_BaseColorMap") &&
                 (material.GetTexture("_BaseColorMap")?.name.Contains("[ImportedData/" + requested.owner + "/") ?? false)));
            if (!ownerMaterial && (!material.name.StartsWith("Batch (", StringComparison.Ordinal) ||
                (!material.name.Contains(" Road Surface") && !material.HasProperty("_WorldspaceAlbedo")))) continue;
            bool selectedCapture = requested == null ? material.name.Contains(" Road Surface") :
                ownerMaterial;
            if (_roadBufferCaptures < (requested?.captureCount ?? 6) && _roadDiagnosticCamera == null && selectedCapture && Camera.main != null &&
                Camera.main.TryGetComponent<HDAdditionalCameraData>(out var cameraData))
            {
                AttachRoadBufferDiagnostics(cameraData, requested == null ? 2f : 15f);
            }
            var details = new StringBuilder();
            details.Append($"name={material.name}; shader={material.shader.name}; queue={material.renderQueue}; keywords={string.Join(",", material.shaderKeywords)};");
            foreach (var property in new[] { "_BaseColorMap", "_NormalMap", "_MaskMap", "_ControlMask",
                "_WorldspaceAlbedo", "_WorldspaceNormalMap", "_WorldspaceMaskMap" })
            {
                if (!material.HasProperty(property)) continue;
                var texture = material.GetTexture(property);
                details.Append($" {property}={texture?.name}/{texture?.width}x{texture?.height}/{texture?.graphicsFormat}/filter={texture?.filterMode}/wrap={texture?.wrapMode}/bias={texture?.mipMapBias};");
            }
            foreach (var property in new[] { "_BaseColorMap_ST", "_UV0Scale", "_UV0Offset", "_BaseColor", "_DoubleSidedConstants", "colossal_ColorMask0", "colossal_ColorMask1", "colossal_ColorMask2" })
                if (material.HasProperty(property)) details.Append($" {property}={material.GetVector(property)};");
            foreach (var property in new[] { "_Snow", "_Wetness", "_Porosity", "_Metallic", "_Smoothness", "_CoatStrength",
                "_WorldspaceUVScale", "_AlphaCutoff", "_CullMode", "_CullModeForward", "_DoubleSidedEnable" })
                if (material.HasProperty(property)) details.Append($" {property}={material.GetFloat(property)};");
            var text = details.ToString();
            var id = material.GetInstanceID();
            if (_placedMaterialBindings.TryGetValue(id, out var previous) && previous == text) continue;
            _placedMaterialBindings[id] = text;
            Mod.Log.Info("Placed composite binding: " + text);
        }
    }
}
