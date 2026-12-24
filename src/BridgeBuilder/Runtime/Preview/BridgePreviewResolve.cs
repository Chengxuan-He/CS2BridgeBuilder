using System;
using System.IO;
using Colossal.UI;
using UnityEngine;
using cohtml.Net;

namespace BridgeBuilder.Runtime;

// A completed frame stays resident even if Cohtml releases and re-requests its image.
internal sealed class BridgePreviewLiveImage : IDisposable
{
    private readonly UserImagesManager _manager;
    private readonly RenderTexture _frame;
    internal RenderTexture Output => _frame;
    private readonly string _path, _url;
    private RenderTexture? _ui;
    internal readonly string Visit;
    internal int Width => _frame.width;
    internal int Height => _frame.height;

    internal BridgePreviewLiveImage(string visit, int width, int height)
    {
        Visit = visit;
        _path = "/bridgebuilder-preview-" + Guid.NewGuid().ToString("N");
        _url = "live://bridgebuilder" + _path;
        _manager = UIManager.defaultUISystem.userImagesManager;
        _frame = BridgePreviewResolve.Target(width, height, RenderTextureFormat.ARGB32);
        _manager.AllocateUserImageData += Bind;
    }

    private ResourceResponse.UserImageData Bind(string path, int width, int height)
    {
        if (path != _path) return null!;
        if (_ui == null)
        {
            var texture = BridgePreviewResolve.Target(Width, Height, RenderTextureFormat.ARGB32, false);
            texture.name = _path;
            texture.wrapMode = TextureWrapMode.Clamp;
            try
            {
                Graphics.CopyTexture(_frame, texture);
                var data = _manager.GetUserImageData(texture, UserImagesManager.ResourceType.Managed, true);
                _ui = texture;
                return data;
            }
            catch
            {
                BridgePreviewCleanup.Release(texture);
                throw;
            }
        }
        return _manager.GetUserImageData(_ui, UserImagesManager.ResourceType.Managed, true);
    }

    internal string Publish()
    {
        if (_ui != null)
        {
            Graphics.CopyTexture(_frame, _ui);
            _ui.IncrementUpdateCount();
        }
        return _url;
    }

    public void Dispose()
    {
        _manager.AllocateUserImageData -= Bind;
        // Managed textures are released by the native manager on its last UI reference.
        _ui = null;
        BridgePreviewCleanup.Release(_frame);
    }
}

internal sealed class BridgePreviewResolve : IDisposable
{
    private readonly ComputeShader _program;
    private readonly int _navigator, _resolve, _blend, _scale;
    private int _edges, _weights;
    private RenderTexture? _color, _edgeMap, _weightMap;
    private int _width, _height;
    private bool _scaleOutput;
    private Texture2D? _area, _search;
    private BridgePreviewLiveImage? _main, _detail;

    internal BridgePreviewResolve()
    {
        using var stream = typeof(BridgePreviewResolve).Assembly.GetManifestResourceStream("BridgeBuilder.PreviewGpu")
            ?? throw new InvalidOperationException("Missing preview shader bundle.");
        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);
        var bundle = AssetBundle.LoadFromMemory(bytes.ToArray());
        if (bundle == null) throw new InvalidOperationException("Cannot load preview shader bundle.");
        try { _program = bundle.LoadAsset<ComputeShader>("Assets/PreviewResolve.compute"); }
        finally { bundle.Unload(false); }
        if (_program == null) throw new InvalidOperationException("Missing preview shader.");
        try
        {
            _navigator = _program.FindKernel("Navigator");
            _resolve = _program.FindKernel("Resolve");
            _blend = _program.FindKernel("Blend");
            _scale = _program.FindKernel("Scale");
        }
        catch { BridgePreviewCleanup.Destroy(_program); throw; }
    }

    internal static RenderTexture Target(int width, int height, RenderTextureFormat format, bool writable = true)
    {
        var rt = new RenderTexture(width, height, 0, format, RenderTextureReadWrite.Linear)
        {
            enableRandomWrite = writable, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };
        if (format == RenderTextureFormat.ARGB32)
            rt.graphicsFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_UNorm;
        if (rt.Create()) return rt;
        BridgePreviewCleanup.Destroy(rt);
        throw new InvalidOperationException("Could not allocate preview GPU target.");
    }

    private static Texture2D Lookup(string name, int width, int height, TextureFormat format)
    {
        using var stream = typeof(BridgePreviewResolve).Assembly.GetManifestResourceStream("BridgeBuilder.Smaa." + name)
            ?? throw new InvalidOperationException("Missing SMAA lookup " + name);
        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);
        var tex = new Texture2D(width, height, format, false, true)
            { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        try
        {
            tex.LoadRawTextureData(bytes.ToArray());
            tex.Apply(false, true);
            return tex;
        }
        catch { BridgePreviewCleanup.Destroy(tex); throw; }
    }

    internal void Resize(int width, int height, int outputWidth, int outputHeight, string quality)
    {
        ReleaseTargets();
        _width = outputWidth;
        _height = outputHeight;
        _scaleOutput = width != outputWidth || height != outputHeight;
        bool smaa = quality != "Off";
        if (smaa || _scaleOutput) _color = Target(width, height, RenderTextureFormat.ARGB32);
        if (smaa)
        {
            _edges = _program.FindKernel("Edges" + quality);
            _weights = _program.FindKernel("Weights" + quality);
            _area ??= Lookup("Area.bin", 160, 560, TextureFormat.RG16);
            _search ??= Lookup("Search.bin", 64, 16, TextureFormat.R8);
            _edgeMap = Target(width, height, RenderTextureFormat.ARGB32);
            _weightMap = Target(width, height, RenderTextureFormat.ARGB32);
        }
    }

    private void Resolve(RenderTexture hdr, RenderTexture coverage, RenderTexture output)
    {
        // The last pass writes the persistent image directly. Only the native
        // UI binding needs a copy, independent of scale and SMAA settings.
        _program.SetTexture(_resolve, "Coverage", coverage);
        var color = _color ?? output;
        Dispatch(_resolve, hdr, color);
        if (_edgeMap != null)
        {
            Dispatch(_edges, color, _edgeMap);
            _program.SetTexture(_weights, "Area", _area);
            _program.SetTexture(_weights, "Search", _search);
            Dispatch(_weights, _edgeMap, _weightMap!);
            _program.SetTexture(_blend, "BlendMap", _weightMap);
            Dispatch(_blend, color, _scaleOutput ? _edgeMap : output);
        }
        if (_scaleOutput) Dispatch(_scale, _edgeMap ?? color, output);
    }

    private void Dispatch(int kernel, Texture input, RenderTexture output)
    {
        _program.SetTexture(kernel, "Input", input);
        _program.SetTexture(kernel, "Output", output);
        _program.Dispatch(kernel, (output.width + 7) / 8, (output.height + 7) / 8, 1);
    }

    private BridgePreviewLiveImage? _model;
    private Texture2D? _pose;
    private Quaternion _rotation;
    private Vector3 _hover;
    private static string _modelVisit = "", _modelUrl = "";
    internal static string ModelUrl => BridgePreviewState.InDetail && _modelVisit == BridgePreviewState.DetailToken
        ? _modelUrl : "";

    internal void UpdateNavigator()
    {
        string visit = BridgePreviewState.DetailToken;
        if (_model != null && _model.Visit != visit) ReleaseNavigator();
        if (!BridgePreviewState.InDetail) return;
        var q = BridgePreviewNavigation.ViewRotation;
        var hover = BridgePreviewNavigation.Hover;
        if (_model != null && q.Equals(_rotation) && hover.Equals(_hover)) return;
        const int width = 468, height = 876;
        _model ??= new BridgePreviewLiveImage(visit, width, height);
        _pose ??= new Texture2D(2, 1, TextureFormat.RGBAFloat, false, true)
            { hideFlags = HideFlags.HideAndDontSave };
        _pose.SetPixel(0, 0, new Color(q.x, q.y, q.z, q.w));
        _pose.SetPixel(1, 0, new Color(hover.x, hover.y, hover.z, 0));
        _pose.Apply(false, false);
        Dispatch(_navigator, _pose, _model.Output);
        _modelUrl = _model.Publish();
        _modelVisit = visit;
        _rotation = q;
        _hover = hover;
    }

    private void ReleaseNavigator()
    {
        if (_model?.Visit == _modelVisit) _modelVisit = _modelUrl = "";
        BridgePreviewCleanup.Dispose(_model);
        BridgePreviewCleanup.Destroy(_pose);
        _model = null;
        _pose = null;
    }

    internal void RetireDetail()
    {
        if (_detail == null || _detail.Visit == BridgePreviewState.DetailToken) return;
        BridgePreviewCleanup.Dispose(_detail);
        _detail = null;
    }

    internal string Publish(string visit, RenderTexture hdr, RenderTexture coverage)
    {
        ref var image = ref (visit.Length == 0 ? ref _main : ref _detail);
        if (image == null || image.Width != _width || image.Height != _height || image.Visit != visit)
        {
            var next = new BridgePreviewLiveImage(visit, _width, _height);
            BridgePreviewCleanup.Dispose(image);
            image = next;
        }
        Resolve(hdr, coverage, image.Output);
        return image.Publish();
    }

    private void ReleaseTargets()
    {
        BridgePreviewCleanup.Release(_color);
        BridgePreviewCleanup.Release(_edgeMap);
        BridgePreviewCleanup.Release(_weightMap);
        _edgeMap = _weightMap = _color = null;
    }

    public void Dispose()
    {
        ReleaseNavigator();
        BridgePreviewCleanup.Dispose(_main);
        BridgePreviewCleanup.Dispose(_detail);
        ReleaseTargets();
        BridgePreviewCleanup.Destroy(_area);
        BridgePreviewCleanup.Destroy(_search);
        BridgePreviewCleanup.Destroy(_program);
    }
}
