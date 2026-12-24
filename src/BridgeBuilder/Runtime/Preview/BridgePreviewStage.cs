using BridgeBuilder.Bridges;
using HarmonyLib;
using Unity.Collections;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;

namespace BridgeBuilder.Runtime;

/// <summary>
/// An actual temporary bridge object in a separate scene. Like the game's
/// RenderPrefabRenderer, use MeshFilter/MeshRenderer so Unity supplies the
/// per-object matrices (including HDRP camera-relative matrices) and light data.
/// There are no net entities, registered prefabs or save-game objects here.
/// </summary>
internal sealed class BridgePreviewStage : IDisposable
{
    internal const int Layer = 31;
    private const uint LightingLayer = 128;
    // Fixed studio daylight for the EV11 GPU resolve, including the underside.
    private const float AmbientFillLux = 1350f;
    private const string FilterOwner = "BridgeBuilder.PreviewLighting";
    private static readonly Dictionary<Camera, BridgePreviewStage> Stages = new();
    private static bool _installed;
    private Camera? _camera;

    private void RegisterLighting(Camera camera)
    {
        if (!_installed)
        {
            var builder = typeof(HDRPDotsInputs).Assembly.GetType(
                "UnityEngine.Rendering.HighDefinition.HDProcessedVisibleLightsBuilder", true);
            var method = AccessTools.DeclaredMethod(builder, "StartProcessVisibleLightJob")
                ?? throw new MissingMethodException(builder.FullName, "StartProcessVisibleLightJob");
            new Harmony(FilterOwner).Patch(method,
                prefix: new HarmonyMethod(typeof(BridgePreviewStage), nameof(FilterLights)));
            _installed = true;
        }
        Stages.Add(camera, this);
        _camera = camera;
    }

    // HDRP rebuilds these indices for each camera, then applies its own AOV filter.
    // Use the same negative-index rejection before scheduling the light job. The
    // suffix after the Unity lights contains the city's appended ECS lights.
    private static void FilterLights(HDCamera hdCamera, NativeArray<VisibleLight> visibleLights,
        NativeArray<int> ___m_VisibleLightEntityDataIndices, int ___m_Size)
    {
        if (Stages.Count == 0 || !Stages.TryGetValue(hdCamera.camera, out var stage)) return;
        for (int i = 0; i < ___m_Size; i++)
        {
            if (i >= visibleLights.Length || !stage._lights.Contains(visibleLights[i].light))
                ___m_VisibleLightEntityDataIndices[i] = -1;
        }
    }

    internal static void StopLighting()
    {
        Stages.Clear();
        if (_installed) new Harmony(FilterOwner).UnpatchAll(FilterOwner);
        _installed = false;
    }

    private Scene _scene;
    private GameObject _root = null!;
    private readonly List<Renderer> _renderers = new();
    private readonly Dictionary<(Mesh, Matrix4x4), Renderer> _drawRenderers = new();
    private readonly List<Light> _lights = new();
    private bool _disposed, _visible;
    internal Vector3 Origin => _root.transform.position;

    internal void Initialize(string prefix, Camera camera, BridgePreviewDrawList draws) =>
        GenerationWork.Synchronous(async () => { await InitializeAsync(prefix, camera, draws); return true; });

    internal async System.Threading.Tasks.Task InitializeAsync(string prefix, Camera camera, BridgePreviewDrawList draws)
    {
        // Scene unloading completes asynchronously. A new capture of the same
        // saved owner must not reuse the name of a scene still being unloaded.
        _scene = SceneManager.CreateScene(prefix + "_preview_scene_" + Guid.NewGuid().ToString("N"));
        _root = new GameObject(prefix + "_bridge_segment");
        _root.hideFlags = HideFlags.HideAndDontSave;
        _root.layer = Layer;
        // Isolate through the preview scene and rendering layer.
        // Never toggle lights per camera: HDRP collects multiple
        // cameras before executing their render requests and shadow preparation.
        // Avoid 0.0078125 m float spacing in absolute-world calculations
        // beside 0.001 m decal clearance. Camera-relative depth is separate.
        _root.transform.position = new Vector3(0f, -1000f, 0f);
        SceneManager.MoveGameObjectToScene(_root, _scene);
        SceneManager.MoveGameObjectToScene(camera.gameObject, _scene);
        camera.scene = _scene;
        camera.cullingMask = 1 << Layer;

        var groups = new Dictionary<(Mesh, Matrix4x4), Material[]>();
        var properties = new Dictionary<(Mesh, Matrix4x4), MaterialPropertyBlock>();
        var localBounds = new Dictionary<(Mesh, Matrix4x4), Bounds>();
        foreach (var draw in draws.Draws)
        {
            await GenerationWork.Checkpoint("preview draw grouping");
            var key = (draw.Mesh, draw.Transform);
            if (!groups.TryGetValue(key, out var materials))
            {
                groups.Add(key, materials = new Material[draw.Mesh.subMeshCount]);
                properties.Add(key, draw.Properties);
                localBounds.Add(key, draw.LocalBounds);
            }
            materials[draw.SubMesh] = draw.Material;
        }
        foreach (var group in groups)
        {
            await GenerationWork.Checkpoint("preview native renderer creation");
            var obj = AddChild(prefix + "_part_" + _renderers.Count);
            var matrix = group.Key.Item2;
            var x = (Vector3)matrix.GetColumn(0);
            var y = (Vector3)matrix.GetColumn(1);
            var z = (Vector3)matrix.GetColumn(2);
            obj.transform.localPosition = matrix.GetColumn(3);
            obj.transform.localRotation = Quaternion.LookRotation(z, y);
            obj.transform.localScale = new Vector3(
                x.magnitude * (matrix.determinant < 0f ? -1f : 1f), y.magnitude, z.magnitude);
            obj.AddComponent<MeshFilter>().sharedMesh = group.Key.Item1;
            var renderer = obj.AddComponent<MeshRenderer>();
            renderer.enabled = false;
            renderer.sharedMaterials = group.Value;
            renderer.localBounds = localBounds[group.Key];
            renderer.SetPropertyBlock(properties[group.Key]);
            renderer.renderingLayerMask = LightingLayer;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _renderers.Add(renderer);
            _drawRenderers.Add(group.Key, renderer);
        }

        // Neutral daylight presentation, independent of the city's time/weather.
        // Keep specular response on the key; the fill approximates diffuse sky
        // illumination instead of producing a second hard white sun reflection.
        // Front/top key close to the fixed camera's (35.264, 45) direction:
        // visible tower faces and deck are lit rather than silhouetted.
        // No cast shadows: a private directional key must not claim the city's
        // single sun cascade atlas. Surface normals retain relief and contrast.
        // None of these lights references or mutates the city's sun.
        AddLight(prefix + "_key", new Vector3(45f, 35f, 0f), 36000f, true, draws.Bounds);
        AddLight(prefix + "_fill", new Vector3(35f, 145f, 0f), 9000f, false, draws.Bounds);
        // A weak neutral diffuse environment approximation, including the underside.
        // Opposing parallel lights avoid a completely unlit normal without changing material
        // colours, exposure, city RenderSettings or the transparent background. Each
        // non-key light has no specular contribution; all lights are shadowless.
        AddLight(prefix + "_ambient_front", Vector3.zero, AmbientFillLux, false, draws.Bounds);
        AddLight(prefix + "_ambient_back", new Vector3(0f, 180f, 0f), AmbientFillLux, false, draws.Bounds);
        AddLight(prefix + "_ambient_left", new Vector3(0f, 90f, 0f), AmbientFillLux, false, draws.Bounds);
        AddLight(prefix + "_ambient_right", new Vector3(0f, -90f, 0f), AmbientFillLux, false, draws.Bounds);
        AddLight(prefix + "_ambient_top", new Vector3(90f, 0f, 0f), AmbientFillLux, false, draws.Bounds);
        AddLight(prefix + "_ambient_bottom", new Vector3(-90f, 0f, 0f), AmbientFillLux, false, draws.Bounds);
        RegisterLighting(camera);
        SetVisible(true);
    }

    // SetPropertyBlock copies values. Reapply the retained blocks when only the
    // palette changes; renderer, mesh, material and camera identities stay intact.
    internal void RefreshProperties(BridgePreviewDrawList draws)
    {
        foreach (var draw in draws.Draws)
            _drawRenderers[(draw.Mesh, draw.Transform)].SetPropertyBlock(draw.Properties);
    }

    internal void MoveToScene(GameObject obj) => SceneManager.MoveGameObjectToScene(obj, _scene);

    private GameObject AddChild(string name)
    {
        var obj = new GameObject(name);
        try
        {
            obj.transform.SetParent(_root.transform, false);
            obj.hideFlags = HideFlags.HideAndDontSave;
            obj.layer = Layer;
            return obj;
        }
        catch
        {
            BridgePreviewCleanup.Destroy(obj);
            throw;
        }
    }

    private void AddLight(string name, Vector3 angles, float lux, bool key, Bounds bounds)
    {
        var obj = AddChild(name);
        var rotation = Quaternion.Euler(angles);
        obj.transform.localRotation = rotation;
        obj.transform.localPosition = bounds.center;
        var light = obj.AddComponent<Light>();
        light.enabled = false;
        light.type = LightType.Directional;
        light.color = Color.white;
        light.useColorTemperature = false;
        light.cullingMask = 1 << Layer;
        var hd = obj.AddComponent<HDAdditionalLightData>();
        // HDRP sorts the merged Unity/ECS lights by GPU type, then source index.
        // PreprocessVisibleLights treats the first s_NumUnityLights sorted entries
        // as Unity database entries. ProjectorBox fills sort AFTER city ECS points,
        // allowing an ECS dataIndex into that Unity-only lookup even without shadows.
        // Directional lights sort BEFORE points. Do not reintroduce ProjectorBox here.
        hd.SetLightTypeAndShape(HDLightTypeAndShape.Directional);
        hd.SetLightLayer((LightLayerEnum)LightingLayer, (LightLayerEnum)LightingLayer);
        hd.EnableShadows(false);
        hd.affectSpecular = key;
        hd.affectsVolumetric = false;
        // Directional illuminance is uniform across the bridge, independent of
        // distance/size.
        hd.SetIntensity(lux, LightUnit.Lux);
        _lights.Add(light);
    }

    internal void SetVisible(bool visible)
    {
        // Called only during stage setup or completion on a later engine frame,
        // never from camera callbacks while HDRP holds queued culling results.
        if (_visible == visible) return;
        _visible = visible;
        foreach (var renderer in _renderers) renderer.enabled = visible;
        foreach (var light in _lights) light.enabled = visible;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_camera is not null) Stages.Remove(_camera);
        _camera = null;
        BridgePreviewCleanup.Destroy(_root);
        // The caller disposes camera/pass first, so only an empty scene remains.
        BridgePreviewCleanup.Run(() =>
        {
            if (_scene.IsValid() && _scene.isLoaded) SceneManager.UnloadSceneAsync(_scene);
        }, "Could not unload the preview scene.");
    }
}
