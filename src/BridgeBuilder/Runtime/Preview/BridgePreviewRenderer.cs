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
    private bool _motion;
    private PreviewPass _pass = null!;
    private Action<string, string>? _completion;
    private bool _disposed;
    private string _diagnosticId = string.Empty;
    private string _selectionKey = string.Empty;
    private int _startedFrame;
    private int _renderedFrame = -1;
    private BridgePreviewResolve _gpu = null!;
    private int _revision;
    private string _visit = string.Empty;
#if DEBUG
    private BridgePreviewMaterialCapture? _materialCapture;
#endif
    private const int TextureWarmupFrames = 8;
    private const int PreviewVolumeLayer = BridgePreviewStage.Layer;
    private int ImageWidth, ImageHeight;
    internal static (int Scale, string Smaa) CurrentQuality =>
        (Mathf.Clamp(Mod.Setting?.PreviewScale ?? 100, 50, 100), Mod.Setting?.PreviewSmaaQuality ?? "High");
    internal (int Scale, string Smaa) Quality { get; private set; } = CurrentQuality;
    private int RasterWidth => Math.Max(1, (ImageWidth * Quality.Scale + 50) / 100);
    private int RasterHeight => Math.Max(1, (ImageHeight * Quality.Scale + 50) / 100);

    internal bool Rendering => _completion != null;
    internal void RefreshProperties(BridgePreviewDrawList draws) => _stage.RefreshProperties(draws);
    internal (int Width, int Height) OutputSize => (ImageWidth, ImageHeight);
    internal BridgePreviewRenderer((int Width, int Height) size)
    {
        (ImageWidth, ImageHeight) = size;
    }

    internal void Initialize(string prefix, BridgePreviewDrawList draws) =>
        GenerationWork.Synchronous(async () => { await InitializeAsync(prefix, draws); return true; });

    internal async System.Threading.Tasks.Task InitializeAsync(string prefix, BridgePreviewDrawList draws)
    {
        _gpu = new BridgePreviewResolve();
        _camera = new BridgePreviewCamera(prefix, RasterWidth, RasterHeight);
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
        _camera.Camera.aspect = (float)ImageWidth / ImageHeight;
        _camera.Frame(draws.ViewBounds, _stage.Origin);
        _volumeObject = new GameObject(prefix + "_renderpass");
        _volumeObject.hideFlags = HideFlags.HideAndDontSave;
        _volumeObject.layer = PreviewVolumeLayer;
        _stage.MoveToScene(_volumeObject);
        // Use a LOCAL volume around the far-away preview camera. Layer isolation
        // alone is insufficient: another camera may have an Everything mask.
        // Sample the stationary local profile even during paused camera motion.
        // A moving collider may otherwise lag behind the camera's new transform.
        _volumeObject.transform.position = _stage.Origin;
        additional.volumeAnchorOverride = _volumeObject.transform;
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
        AllocateTargets(prefix);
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

    private void AllocateTargets(string prefix)
    {
        _gpu.Resize(RasterWidth, RasterHeight, ImageWidth, ImageHeight, Quality.Smaa);
        _capture = new RenderTexture(RasterWidth, RasterHeight, 24,
            RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        _capture.name = prefix + "_coverage";
        _capture.hideFlags = HideFlags.HideAndDontSave;
        _capture.Create();
        _shadedCapture = new RenderTexture(RasterWidth, RasterHeight, 0,
            RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
        _shadedCapture.name = prefix + "_native_hdr";
        _shadedCapture.hideFlags = HideFlags.HideAndDontSave;
        _shadedCapture.Create();
        _shadedHandle = RTHandles.Alloc(_shadedCapture);
    }

    private void ReleaseTargets()
    {
        BridgePreviewCleanup.Release(_capture);
        BridgePreviewCleanup.Run(() => _shadedHandle?.Release(), "Could not release the preview HDR handle.");
        BridgePreviewCleanup.Release(_shadedCapture);
        _shadedHandle = null!;
        _capture = _shadedCapture = null!;
    }

    internal void Resize((int Width, int Height) size)
    {
        Quality = CurrentQuality;
        (ImageWidth, ImageHeight) = size;
        _camera.Resize(RasterWidth, RasterHeight);
        ReleaseTargets();
        AllocateTargets(_diagnosticId);
        _pass.Target = _capture;
        _pass.ShadedTarget = _shadedHandle;
    }

    internal bool FovChanged => _camera.FovChanged;

    internal void SetView()
    {
        _camera.Camera.aspect = (float)ImageWidth / ImageHeight;
        var bounds = _pass.Draws.ViewBounds;
        if (BridgePreviewState.InDetail) BridgePreviewNavigation.Apply(_camera, bounds, _stage.Origin);
        else _camera.Frame(bounds, _stage.Origin);
    }

    internal void Start(Action<string, string> completion, bool motion)
    {
        if (_disposed || _completion != null) return;
        _pass.Motion = motion;
        _motion = motion;
        _pass.Failure = null;
        _completion = completion;
        _stage.SetVisible(true);
        _startedFrame = Time.frameCount;
        _revision = BridgePreviewState.Revision;
        _visit = BridgePreviewState.DetailToken;
        _renderedFrame = -1;
        // SetView owns the projection and culling matrices, including intermediate dolly frames.
        RenderPipelineManager.endCameraRendering += OnRendered;
        _camera.Camera.enabled = true;
    }

    internal void Tick()
    {
        if (_disposed) return;
        _gpu.RetireDetail();
        _gpu.UpdateNavigator();
        if (_completion == null)
        {
            if (_motion) { _stage.SetVisible(false); _motion = false; }
            return;
        }
        try
        {
            // HDRP submits after endCameraRendering. Dispatch on the next engine
            // frame on the same graphics queue, never wait on the game thread.
            if (_renderedFrame >= 0 && Time.frameCount > _renderedFrame)
            {
                ResolveSample();
                return;
            }
            if (Time.frameCount - _startedFrame > 180)
                Finish(string.Empty, "RenderTimeout");
        }
        catch (Exception exception) when (_completion != null)
        {
            Finish(string.Empty, "RenderFailed", exception);
        }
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

    private void ResolveSample()
    {
        if (_pass.Failure is { } failure)
        {
            Finish(string.Empty, "RenderFailed", failure);
            return;
        }
        if (_visit != BridgePreviewState.DetailToken || OutputSize != BridgePreviewState.Viewport ||
            Quality != CurrentQuality)
        {
            // Retire stale output only after HDRP has submitted its camera work.
            _completion = null;
            _stage.SetVisible(false);
            return;
        }
#if DEBUG
        _materialCapture?.Write(_pass.Draws, _camera.Camera, _stage.Origin, _shadedCapture, _capture, ImageWidth, ImageHeight);
#endif
        PublishFrame();
    }

    private void PublishFrame()
    {
        // Resolve, CopyTexture and UI sampling are ordered on one graphics queue.
        // No async-compute fence or CPU wait is needed, including on D3D11.
        bool current = _revision == BridgePreviewState.Revision &&
            _visit == BridgePreviewState.DetailToken && OutputSize == BridgePreviewState.Viewport;
        Finish(current ? _gpu.Publish(_visit, _shadedCapture, _capture) : string.Empty, string.Empty);
        if (current && !_disposed) _gpu.UpdateNavigator();
    }

    private void Finish(string image, string error, Exception? cause = null)
    {
        _camera.Camera.enabled = false;
        if (!_motion || error.Length != 0) _stage.SetVisible(false);
        RenderPipelineManager.endCameraRendering -= OnRendered;
        var completion = _completion;
        _completion = null;
        if (error.Length != 0)
        {
            var message = $"Preview render failed: stage={error}; request={_diagnosticId}; "
                + $"selection={_selectionKey.Replace('\n', '/')}; "
                + $"frames={Time.frameCount - _startedFrame}; "
                + $"output={ImageWidth}x{ImageHeight}; raster={_pass.Target.width}x{_pass.Target.height}.";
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
        ReleaseTargets();
        BridgePreviewCleanup.Dispose(_gpu);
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
        internal bool Motion;
        private float _nextBindingRefresh;
        internal Exception? Failure;

        protected override void Execute(CustomPassContext ctx)
        {
            if (ctx.hdCamera.camera != PreviewCamera || Failure != null) return;
            RenderCount++;
            var infoview = Shader.GetGlobalInt("colossal_InfoviewOn");
            var infoviewKeyword = Shader.IsKeywordEnabled("INFOVIEW_ON");
            try
            {
                // Streaming changes need periodic refresh, but rotating the
                // camera does not invalidate every material and VT request.
                float now = Time.realtimeSinceStartup;
                if (!Motion || RenderCount <= TextureWarmupFrames || now >= _nextBindingRefresh)
                {
                    Draws.RefreshMaterialBindings();
                    _nextBindingRefresh = now + 0.25f;
                }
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
