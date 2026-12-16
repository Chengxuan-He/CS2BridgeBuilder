using System;
using UnityEngine;

namespace BridgeBuilder.Runtime;

/// <summary>Owns an offscreen, orthographic true-isometric camera and its target.</summary>
internal sealed class BridgePreviewCamera : IDisposable
{
    private readonly GameObject _object;
    internal Camera Camera { get; }
    internal RenderTexture Target { get; }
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
            // tonemapping have run. The final PNG target remains ordinary SDR.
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

    internal static Quaternion ViewRotation => Quaternion.Euler(
        Mathf.Atan(1f / Mathf.Sqrt(2f)) * Mathf.Rad2Deg, 45f, 0f);

    internal void Frame(Bounds bounds, Vector3 origin)
    {
        // Bounds are already measured in the fixed camera basis.
        var rotation = ViewRotation;
        Camera.transform.rotation = rotation;
        var viewExtent = bounds.extents;
        Camera.orthographicSize = Mathf.Max(0.01f,
            Mathf.Max(viewExtent.y, viewExtent.x / Camera.aspect) * 1.1f);
        var distance = Mathf.Max(1f, viewExtent.z * 2f + 1f);
        Camera.transform.position = origin + rotation * bounds.center - Camera.transform.forward * distance;
        Camera.nearClipPlane = 0.01f;
        Camera.farClipPlane = distance + viewExtent.z + 1f;
    }

    internal void SetSampleOffset(float x, float y)
    {
        // Offsets are in render-target pixels, not world units. Reset before each
        // sample so offsets never accumulate or change the bridge framing.
        Camera.ResetProjectionMatrix();
        var projection = Camera.projectionMatrix;
        projection.m03 += 2f * x / Target.width;
        projection.m13 += 2f * y / Target.height;
        Camera.projectionMatrix = projection;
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
