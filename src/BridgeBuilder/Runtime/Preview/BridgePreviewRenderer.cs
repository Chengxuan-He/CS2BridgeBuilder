using BridgeBuilder.Bridges;
using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.Rendering.RendererUtils;

namespace BridgeBuilder.Runtime;

/// <summary>Bounded HDRP render of an explicit, city-independent draw list.</summary>
internal sealed class BridgePreviewRenderer : IDisposable
{
    private BridgePreviewCamera _camera = null!;
    private BridgePreviewStage _stage = null!;
    private GameObject _volumeObject = null!;
    private VolumeProfile _lightingProfile = null!;
    private RenderTexture _capture = null!;
    private RenderTexture _shadedCapture = null!;
    private RTHandle _shadedHandle = null!;
    private PreviewPass _pass = null!;
    private Action<string, string>? _completion;
    private bool _disposed;
    private string _diagnosticId = string.Empty;
    private string _selectionKey = string.Empty;
    private int _startedFrame;
    private int _renderedFrame = -1;
    private int _sampleIndex;
    private Color[]? _accumulated;
    private Texture2D? _readbackPixels;
    private Texture2D? _readbackCoverage;
#if DEBUG
    private BridgePreviewMaterialCapture? _materialCapture;
#endif
    private const int TextureWarmupFrames = 8;
    private const int PreviewVolumeLayer = BridgePreviewStage.Layer;
    private const float StudioEV100 = 11f;
    // A static transparent capture has no useful TAA history and our custom
    // target bypasses HDRP's post-process AA. Rasterize at 2x in each dimension,
    // then combine four quarter-pixel projection offsets. This gives a 4x4 grid
    // (16 samples per output pixel) without allocating a 6144x3072 HDR target.
    // Both native colour and the transparent coverage pass use the same projection.
    private readonly int ImageWidth;
    private readonly int ImageHeight;
    private const int SampleScale = 2;
    private const int SubpixelSamples = 4;

    internal bool Rendering => _completion != null;
    internal void RefreshProperties(BridgePreviewDrawList draws) => _stage.RefreshProperties(draws);
    internal int OutputWidth => ImageWidth;
    internal BridgePreviewRenderer(int width = 768)
    {
        width = Math.Max(64, Math.Min(2048, width));
        ImageWidth = width + (width & 1);
        ImageHeight = ImageWidth / 2;
    }

    internal void Initialize(string prefix, BridgePreviewDrawList draws) =>
        GenerationWork.Synchronous(async () => { await InitializeAsync(prefix, draws); return true; });

    internal async System.Threading.Tasks.Task InitializeAsync(string prefix, BridgePreviewDrawList draws)
    {
        _camera = new BridgePreviewCamera(prefix, ImageWidth * SampleScale, ImageHeight * SampleScale);
        _diagnosticId = prefix;
        _selectionKey = BridgePreviewState.Key;
        _stage = new BridgePreviewStage();
        await _stage.InitializeAsync(prefix, _camera.Camera, draws);
        await GenerationWork.Next("preview camera configuration");
        var additional = _camera.Camera.gameObject.AddComponent<HDAdditionalCameraData>();
        additional.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color;
        additional.backgroundColorHDR = Color.clear;
        additional.clearDepth = true;
        additional.xrRendering = false;
        additional.volumeLayerMask = 1 << PreviewVolumeLayer;
        additional.volumeAnchorOverride = _camera.Camera.transform;
        additional.probeLayerMask = 0;
        additional.customRenderingSettings = true;
        ConfigureFrame(additional, FrameSettingsField.CustomPass, true);
        ConfigureFrame(additional, FrameSettingsField.ExposureControl, false);
        ConfigureFrame(additional, FrameSettingsField.Postprocess, false);
        ConfigureFrame(additional, FrameSettingsField.ColorGrading, false);
        ConfigureFrame(additional, FrameSettingsField.Tonemapping, false);
        ConfigureFrame(additional, FrameSettingsField.Antialiasing, false);
        ConfigureFrame(additional, FrameSettingsField.MotionBlur, false);
        ConfigureFrame(additional, FrameSettingsField.DepthOfField, false);
        ConfigureFrame(additional, FrameSettingsField.Bloom, false);
        ConfigureFrame(additional, FrameSettingsField.AtmosphericScattering, false);
        ConfigureFrame(additional, FrameSettingsField.VolumetricClouds, false);
        ConfigureFrame(additional, FrameSettingsField.Volumetrics, false);
        // Never sample the city's time-dependent sky, GI or reflection probes.
        // Diffuse environment fill comes from the stage's fixed directional rig.
        ConfigureFrame(additional, FrameSettingsField.SkyReflection, false);
        ConfigureFrame(additional, FrameSettingsField.ReflectionProbe, false);
        ConfigureFrame(additional, FrameSettingsField.PlanarProbe, false);
        ConfigureFrame(additional, FrameSettingsField.ProbeVolume, false);
        ConfigureFrame(additional, FrameSettingsField.SSGI, false);
        ConfigureFrame(additional, FrameSettingsField.RayTracing, false);
        ConfigureFrame(additional, FrameSettingsField.LightLayers, true);
        // Studio directional lights do not allocate or sample city sun shadows.
        ConfigureFrame(additional, FrameSettingsField.ShadowMaps, false);
        // Lane markings are native curved decal meshes. HDRP must build this
        // camera's DBuffer before the forward thumbnail pass shades its road.
        ConfigureFrame(additional, FrameSettingsField.Decals, true);
        ConfigureFrame(additional, FrameSettingsField.OpaqueObjects, true);
        ConfigureFrame(additional, FrameSettingsField.DecalLayers, true);
        ConfigureFrame(additional, FrameSettingsField.SSR, false);
        ConfigureFrame(additional, FrameSettingsField.SSAO, false);
        additional.antialiasing = HDAdditionalCameraData.AntialiasingMode.None;
        _camera.Frame(draws.ViewBounds, _stage.Origin);
        _volumeObject = new GameObject(prefix + "_renderpass");
        _volumeObject.hideFlags = HideFlags.HideAndDontSave;
        _volumeObject.layer = PreviewVolumeLayer;
        _stage.MoveToScene(_volumeObject);
        // Use a LOCAL volume around the far-away preview camera. Layer isolation
        // alone is insufficient: another camera may have an Everything mask.
        _volumeObject.transform.position = _camera.Camera.transform.position;
        _lightingProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        _lightingProfile.hideFlags = HideFlags.HideAndDontSave;
        // A transparent background alone does not disable HDRP sky lighting.
        // Override only this distant LOCAL volume, never global RenderSettings
        // or the city's volume profiles. Dynamic + no sky avoids the baked sky.
        var environment = _lightingProfile.Add<VisualEnvironment>(false);
        environment.skyType.Override(0);
        environment.cloudType.Override(0);
        environment.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
        var indirect = _lightingProfile.Add<IndirectLightingController>(false);
        indirect.indirectDiffuseLightingMultiplier.Override(0f);
        indirect.reflectionLightingMultiplier.Override(0f);
        indirect.reflectionProbeIntensityMultiplier.Override(0f);
        var lightingBounds = _volumeObject.AddComponent<BoxCollider>();
        lightingBounds.isTrigger = true;
        lightingBounds.size = Vector3.one * 2f;
        var lightingVolume = _volumeObject.AddComponent<Volume>();
        lightingVolume.isGlobal = false;
        lightingVolume.blendDistance = 0f;
        lightingVolume.priority = float.MaxValue;
        lightingVolume.sharedProfile = _lightingProfile;
        // Keep the normal HDRP camera result (including its DBuffer lane decals).
        // Redrawing Forward alone is not a substitute for the native decal pass.
        // A separate geometry coverage target supplies alpha: HDRP's opaque
        // camera background is not a usable transparent silhouette.
        _capture = new RenderTexture(ImageWidth * SampleScale, ImageHeight * SampleScale, 24,
            RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        _capture.name = prefix + "_coverage";
        _capture.hideFlags = HideFlags.HideAndDontSave;
        _capture.Create();
        _shadedCapture = new RenderTexture(ImageWidth * SampleScale, ImageHeight * SampleScale, 0,
            RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
        _shadedCapture.name = prefix + "_native_hdr";
        _shadedCapture.hideFlags = HideFlags.HideAndDontSave;
        _shadedCapture.Create();
        _shadedHandle = RTHandles.Alloc(_shadedCapture);
        var volume = _volumeObject.AddComponent<CustomPassVolume>();
        volume.isGlobal = true;
        volume.targetCamera = _camera.Camera;
        volume.injectionPoint = CustomPassInjectionPoint.BeforePostProcess;
        _pass = new PreviewPass { PreviewCamera = _camera.Camera, Draws = draws,
            Target = _capture, ShadedTarget = _shadedHandle };
        volume.customPasses.Add(_pass);
#if DEBUG
        _materialCapture = BridgePreviewMaterialCapture.Begin(prefix, draws);
#endif
    }

    private static void ConfigureFrame(HDAdditionalCameraData camera, FrameSettingsField field, bool enabled)
    {
        camera.renderingPathCustomFrameSettings.SetEnabled(field, enabled);
        camera.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)field] = true;
    }

    internal void Start(Action<string, string> completion)
    {
        if (_disposed || _completion != null) return;
        _completion = completion;
        _stage.SetVisible(true);
        _startedFrame = Time.frameCount;
        _sampleIndex = 0;
        _accumulated = new Color[ImageWidth * ImageHeight];
        BeginSample();
    }

    private void BeginSample()
    {
        _renderedFrame = -1;
        _camera.SetSampleOffset((_sampleIndex & 1) == 0 ? -0.25f : 0.25f,
            (_sampleIndex & 2) == 0 ? -0.25f : 0.25f);
        RenderPipelineManager.endCameraRendering += OnRendered;
        _camera.Camera.enabled = true;
    }

    internal void Tick()
    {
        if (_disposed || _completion == null) return;
        // In the shipped HDRP, EndCameraRendering occurs BEFORE ExecuteCommandBuffer
        // and Submit. Reading in that event captured the untouched/clear target and
        // reported it as a successful preview. Read only on a later engine frame;
        // ReadPixels then synchronizes the already submitted GPU work.
        if (_renderedFrame >= 0 && Time.frameCount > _renderedFrame)
        {
            ReadCompletedFrame();
            return;
        }
        if (Time.frameCount - _startedFrame > 180)
            Finish(string.Empty, "RenderTimeout");
    }

    private void OnRendered(ScriptableRenderContext context, Camera camera)
    {
        if (_disposed || camera != _camera.Camera || _pass.RenderCount == 0) return;
        // Allow the explicitly requested VT tiles to stream before publishing.
        if (_pass.Failure == null && _pass.RenderCount < TextureWarmupFrames) return;
        _renderedFrame = Time.frameCount;
        _camera.Camera.enabled = false;
        RenderPipelineManager.endCameraRendering -= OnRendered;
    }

    private void ReadCompletedFrame()
    {
        if (_pass.Failure is { } failure)
        {
            Finish(string.Empty, "RenderFailed", failure);
            return;
        }
        var previous = RenderTexture.active;
        try
        {
            var target = _shadedCapture;
            RenderTexture.active = target;
            var pixels = _readbackPixels ??= new Texture2D(target.width, target.height, TextureFormat.RGBAFloat, false, true)
            { hideFlags = HideFlags.HideAndDontSave };
            pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
            var linear = pixels.GetPixels();
            RenderTexture.active = _capture;
            var coverage = _readbackCoverage ??= new Texture2D(target.width, target.height, TextureFormat.RGBA32, false, true)
            { hideFlags = HideFlags.HideAndDontSave };
            coverage.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
            var mask = coverage.GetPixels32();
#if DEBUG
            _materialCapture?.Write(_pass.Draws, _camera.Camera, _stage.Origin, pixels, coverage, ImageWidth, ImageHeight);
#endif
            BridgePreviewPixels.Accumulate(linear, mask, _accumulated!, ImageWidth, ImageHeight, SampleScale);
            if (++_sampleIndex < SubpixelSamples)
            {
                // The next sample is another submitted camera frame, not a second
                // read of this target. Keep the stage/material leases alive until
                // all samples have completed; do not use the city's TAA history.
                BeginSample();
                return;
            }
            var output = ResolveCoverage();
            var png = new Texture2D(ImageWidth, ImageHeight, TextureFormat.RGBA32, false);
            try
            {
                png.SetPixels32(output);
                png.Apply(false, false);
                var image = "data:image/png;base64," + Convert.ToBase64String(ImageConversion.EncodeToPNG(png));
                Finish(image, string.Empty);
            }
            finally { BridgePreviewCleanup.Destroy(png); }
        }
        catch (Exception exception) when (_completion != null)
        {
            Finish(string.Empty, "RenderReadFailed", exception);
        }
        finally
        {
            RenderTexture.active = previous;
        }
    }

    private Color32[] ResolveCoverage()
    {
        var exposure = 1f / (1.2f * Mathf.Pow(2f, StudioEV100));
        var output = new Color32[ImageWidth * ImageHeight];
        for (var i = 0; i < output.Length; i++)
        {
            var sum = _accumulated![i];
            if (sum.a <= 0f) continue;
            var unpremultiply = exposure / sum.a;
            output[i] = Display(new Color(
                sum.r * unpremultiply, sum.g * unpremultiply,
                sum.b * unpremultiply, sum.a / (SampleScale * SampleScale * SubpixelSamples)));
        }
        return output;
    }

    private static Color32 Display(Color linear)
    {
        // One exposure/shoulder multiplier for the entire RGB vector. Applying
        // r/(1+r), g/(1+g), b/(1+b) independently changed their ratios: saturated
        // red/copper turned pink and coloured metal highlights became white.
        // A peak-channel shoulder preserves linear chromaticity and fits every
        // channel into the output gamut without independent clipping. Neutral
        // colours retain the original shoulder. Alpha is coverage, not radiance.
        var shoulder = 1f / (1f + Mathf.Max(linear.r, Mathf.Max(linear.g, linear.b)));
        return (Color32)new Color(
            Mathf.LinearToGammaSpace(linear.r * shoulder),
            Mathf.LinearToGammaSpace(linear.g * shoulder),
            Mathf.LinearToGammaSpace(linear.b * shoulder), linear.a);
    }

    private void Finish(string image, string error, Exception? cause = null)
    {
        _camera.Camera.enabled = false;
        _stage.SetVisible(false);
        RenderPipelineManager.endCameraRendering -= OnRendered;
        var completion = _completion;
        _completion = null;
        _accumulated = null;
        if (error.Length != 0)
        {
            var message = $"Preview render failed: stage={error}; request={_diagnosticId}; "
                + $"selection={_selectionKey.Replace('\n', '/')}; "
                + $"frames={Time.frameCount - _startedFrame}; completedSamples={_sampleIndex}/{SubpixelSamples}; "
                + $"output={ImageWidth}x{ImageHeight}; raster={ImageWidth * SampleScale}x{ImageHeight * SampleScale}.";
            if (cause != null) BridgePreviewCleanup.Warn(cause, message);
            else
            {
                try { Mod.Log.Warn(message); }
                catch (Exception) { /* A missing warning sink must not suppress the completion. */ }
            }
        }
        completion?.Invoke(image, error);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _completion = null;
        _accumulated = null;
        BridgePreviewCleanup.Run(() => RenderPipelineManager.endCameraRendering -= OnRendered,
            "Could not unsubscribe the preview camera.");
        if (_camera != null)
            BridgePreviewCleanup.Run(() => _camera.Camera.enabled = false, "Could not disable the preview camera.");
        // Destroy the pass before its camera and before the caller releases meshes.
        BridgePreviewCleanup.Destroy(_volumeObject);
        BridgePreviewCleanup.Run(() =>
        {
            if (_lightingProfile == null) return;
            foreach (var component in _lightingProfile.components)
                BridgePreviewCleanup.Destroy(component);
        }, "Could not release preview lighting components.");
        BridgePreviewCleanup.Destroy(_lightingProfile);
        BridgePreviewCleanup.Release(_capture);
        BridgePreviewCleanup.Run(() => _shadedHandle?.Release(), "Could not release the preview HDR handle.");
        BridgePreviewCleanup.Destroy(_readbackPixels);
        BridgePreviewCleanup.Destroy(_readbackCoverage);
        _readbackPixels = null;
        _readbackCoverage = null;
        BridgePreviewCleanup.Release(_shadedCapture);
        BridgePreviewCleanup.Dispose(_camera);
        BridgePreviewCleanup.Dispose(_stage);
    }

    [Serializable]
    private sealed class PreviewPass : CustomPass
    {
        private static readonly ShaderTagId[] ShaderTags =
        {
            new("Forward"), new("ForwardOnly"), new("SRPDefaultUnlit")
        };
        internal Camera PreviewCamera = null!;
        internal RenderTexture Target = null!;
        internal RTHandle ShadedTarget = null!;
        internal BridgePreviewDrawList Draws = null!;
        internal int RenderCount;
        internal Exception? Failure;

        protected override void Execute(CustomPassContext ctx)
        {
            if (ctx.hdCamera.camera != PreviewCamera || Failure != null) return;
            RenderCount++;
            var infoview = Shader.GetGlobalInt("colossal_InfoviewOn");
            var infoviewKeyword = Shader.IsKeywordEnabled("INFOVIEW_ON");
            try
            {
                Draws.RefreshMaterialBindings();
                // BeforePostProcess still has unclipped linear HDR. Use HDRP's
                // scaled RTHandle copy, not Blit over the backing allocation.
                // The Forward redraw below is used for coverage only.
                HDUtils.BlitCameraTexture(ctx.cmd, ctx.cameraColorBuffer, ShadedTarget);
                ctx.cmd.SetRenderTarget(Target);
                ctx.cmd.SetViewport(new Rect(0, 0, Target.width, Target.height));
                ctx.cmd.ClearRenderTarget(true, true, Color.clear);
                ctx.cmd.DisableShaderKeyword("INFOVIEW_ON");
                ctx.cmd.SetGlobalInt("colossal_InfoviewOn", 0);
                // Match ThumbnailCustomPass: native renderer lists, per-object
                // data and depth state. DrawMesh with arbitrary world matrices
                // bypassed the renderers' HDRP camera-relative setup.
                var desc = new RendererListDesc(ShaderTags, ctx.cullingResults, PreviewCamera)
                {
                    rendererConfiguration = PerObjectData.LightProbe | PerObjectData.LightProbeProxyVolume |
                        PerObjectData.Lightmaps,
                    renderQueueRange = RenderQueueRange.all,
                    sortingCriteria = SortingCriteria.BackToFront,
                    excludeObjectMotionVectors = true,
                    layerMask = 1 << PreviewVolumeLayer,
                    stateBlock = new RenderStateBlock(RenderStateMask.Depth | RenderStateMask.Stencil)
                    {
                        depthState = new DepthState(true, CompareFunction.LessEqual)
                    }
                };
                CoreUtils.DrawRendererList(ctx.renderContext, ctx.cmd, ctx.renderContext.CreateRendererList(desc));
            }
            catch (Exception error)
            {
                Failure = error;
            }
            finally
            {
                ctx.cmd.SetGlobalInt("colossal_InfoviewOn", infoview);
                if (infoviewKeyword) ctx.cmd.EnableShaderKeyword("INFOVIEW_ON");
                else ctx.cmd.DisableShaderKeyword("INFOVIEW_ON");
            }
        }
    }
}
