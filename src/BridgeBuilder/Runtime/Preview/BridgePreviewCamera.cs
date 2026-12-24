using System;
using UnityEngine;

namespace BridgeBuilder.Runtime;

/// <summary>Owns the offscreen main and detail camera and its target.</summary>
internal sealed class BridgePreviewCamera : IDisposable
{
    private readonly GameObject _object;
    internal static int CurrentFov => Mathf.Clamp(Mod.Setting?.PreviewFov ?? 72, 30, 120);
    private readonly BridgePreviewFov _fov = new();
    internal bool FovChanged => _fov.NeedsFrame(CurrentFov);
    internal Camera Camera { get; }
    internal RenderTexture Target { get; private set; } = null!;
    private bool _disposed;

    internal BridgePreviewCamera(string prefix, int width, int height)
    {
        _object = new GameObject(prefix + "_camera");
        try
        {
            _object.hideFlags = HideFlags.HideAndDontSave;
            Camera = _object.AddComponent<Camera>();
            // Rendering must be requested explicitly. Cull this isolated preview
            // after the ordinary city/UI cameras.
            Camera.enabled = false;
            Camera.depth = float.MaxValue;
            Camera.orthographic = true;
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.backgroundColor = Color.clear;
            // Keep scene radiance in HDR until the preview's own exposure and
            // tonemapping have run. The live UI texture contains premultiplied SDR.
            Camera.allowHDR = true;
            Camera.allowMSAA = false;
            Camera.useOcclusionCulling = false;
            Camera.aspect = (float)width / height;
            Target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            Target.name = prefix + "_color";
            Target.hideFlags = HideFlags.HideAndDontSave;
            Target.antiAliasing = 1;
            Target.Create();
            Camera.targetTexture = Target;
        }
        catch
        {
            // The renderer cannot own a constructor that never returned.
            Dispose();
            throw;
        }
    }

    internal void Resize(int width, int height)
    {
        Camera.targetTexture = null;
        Target.Release();
        Target.width = width;
        Target.height = height;
        Camera.aspect = (float)width / height;
        Target.Create();
        Camera.targetTexture = Target;
    }

    internal static Quaternion ViewRotation => Quaternion.Euler(
        Mathf.Atan(1f / Mathf.Sqrt(2f)) * Mathf.Rad2Deg, 45f, 0f);

    internal void Frame(Bounds bounds, Vector3 origin)
    {
        FrameDetail(bounds, origin, ViewRotation, Vector3.zero, 1f, 0d);
    }

    internal void FrameDetail(Bounds bounds, Vector3 origin, Quaternion rotation, Vector3 pan, float zoom, double strength)
    {
        var extent = bounds.extents;
        float radius = Mathf.Max(extent.y, extent.x / Camera.aspect);
        var offset = pan * Mathf.Max(0.01f, radius * 1.1f);
        var pivot = origin + ViewRotation * bounds.center + offset;
        float reach = extent.magnitude + offset.magnitude + 1f;
        float orthoDistance = Mathf.Max(1f, extent.z * 2f + 1f);
        if (rotation != ViewRotation || pan != Vector3.zero)
            orthoDistance = Mathf.Max(orthoDistance, reach);

        double fov = _fov.Sample(CurrentFov, strength, Time.realtimeSinceStartupAsDouble);
        var lens = BridgePreviewProjection.Lens(strength, radius, extent.z, zoom, orthoDistance, fov, Camera.aspect, reach);
        float distance = (float)lens.Distance;
        Camera.transform.rotation = rotation;
        Camera.transform.position = pivot - Camera.transform.forward * distance;
        Camera.orthographic = strength == 0d;
        Camera.orthographicSize = (float)lens.Height;
        Camera.fieldOfView = lens.VerticalFov;
        Camera.nearClipPlane = strength > 0d && strength < 1d ? Mathf.Max(0.01f, distance - reach) : 0.01f;
        Camera.farClipPlane = distance + reach;
        Camera.ResetCullingMatrix();
        Camera.ResetProjectionMatrix();
        if (strength == 0d || strength == 1d) return;

        // Unity camera space faces -Z. Encode the virtual eye in clip W so
        // orthographic framing needs neither an enormous translation nor a zero FOV.
        var depth = BridgePreviewProjection.Depth(lens.K, lens.Distance, Camera.nearClipPlane, Camera.farClipPlane);
        var projection = new Matrix4x4
        {
            m00 = (float)(1d / (Camera.aspect * lens.Height)),
            m11 = (float)(1d / lens.Height),
            m22 = (float)-depth.A,
            m23 = (float)depth.B,
            m32 = (float)-lens.K,
            m33 = (float)depth.W
        };
        Camera.projectionMatrix = projection;
        Camera.cullingMatrix = projection * Camera.worldToCameraMatrix;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        BridgePreviewCleanup.Run(() =>
        {
            if (Camera != null) Camera.targetTexture = null;
        }, "Could not detach the preview target.");
        BridgePreviewCleanup.Release(Target);
        BridgePreviewCleanup.Destroy(_object);
    }
}
