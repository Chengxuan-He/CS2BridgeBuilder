using BridgeBuilder.Bridges;
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Prefabs;
using Game.Rendering;
using Unity.Mathematics;
using UnityEngine;
using ObjectStack = Game.Objects.Stack;

namespace BridgeBuilder.Runtime;

/// <summary>
/// Explicit draw commands for the isolated preview. Draws are not inserted into
/// the simulation or the main camera's renderer list.
/// </summary>
internal sealed partial class BridgePreviewDrawList : IDisposable
{
    internal readonly struct Draw
    {
        internal Draw(Mesh mesh, Material material, int subMesh, Matrix4x4 transform, MaterialPropertyBlock properties, Bounds? localBounds = null, string? source = null)
        {
            Mesh = mesh;
            Material = material;
            SubMesh = subMesh;
            Transform = transform;
            Properties = properties;
            _localBounds = localBounds;
            Source = source ?? mesh.name;
        }
        internal string Source { get; }
        private readonly Bounds? _localBounds;
        // Deformed network bounds are finalized after draw collection, before staging.
        internal Bounds LocalBounds => _localBounds ?? Mesh.bounds;
        internal Mesh Mesh { get; }
        internal Material Material { get; }
        internal int SubMesh { get; }
        internal Matrix4x4 Transform { get; }
        internal MaterialPropertyBlock Properties { get; }
    }

    private readonly BridgePreviewRenderResources _resources;
    private readonly List<(Mesh Mesh, Matrix4x4 Transform, BridgePreviewFraming.LocalEnvelope Envelope)> _culling = new();
    private readonly List<Draw> _draws = new();
    private readonly HashSet<ObjectGeometryPrefab> _objectPath = new();
    private readonly Dictionary<ObjectGeometryPrefab, BridgePreviewObjectLayout> _objectLayouts = new();
    private readonly BridgePreviewNetMesh _network = new();
    private readonly BridgePreviewLaneMesh _lanes = new();
    private readonly Dictionary<RenderPrefab, BridgePreviewOpenPose> _openPoses = new();
    private bool _disposed;
    private bool _hasBounds;
    internal Bounds Bounds { get; private set; }
    internal Bounds ViewBounds { get; private set; }
    private readonly List<BridgePreviewFraming.Contribution> _viewContributions = new();
    internal IReadOnlyList<Draw> Draws => _draws;
#if DEBUG
    internal IEnumerable<KeyValuePair<RenderPrefab, BridgePreviewOpenPose>> DiagnosticPoses => _openPoses;
    internal void WriteDiagnosticSources(System.IO.TextWriter text) => _resources.WriteDiagnosticSources(text);
#endif

    internal BridgePreviewDrawList(BridgePreviewSession session, BridgeAppearanceProfile? appearance = null)
        => _resources = new BridgePreviewRenderResources(session, appearance);

    internal void RefreshMaterialBindings() => _resources.RefreshMaterialBindings();

    internal void ApplyPalette(ColorSet palette, ISet<RenderPrefab> eligible)
    {
        _resources.ApplyPalette(palette, eligible);
    }

    internal async System.Threading.Tasks.Task<bool> AddLanesAsync(BridgePreviewLanes.Lane[] lanes,
        bool leftHandTraffic, Matrix4x4 deckTransform, float elevation, float2 domain)
    {
        var matrix = deckTransform * Matrix4x4.Translate(new Vector3(0f, -elevation, 0f));
        return await _lanes.BuildAsync(lanes, leftHandTraffic, matrix, _resources, _draws, domain);
    }

    internal bool AddNativeComposition(BridgePreviewComposition.Piece[] pieces, NetCompositionData data,
        BatchDataHelpers.CompositionParameters parameters, Colossal.Mathematics.Bounds3 worldBounds,
        Matrix4x4 deckTransform, float elevation, float? beamCapStation = null, bool reverseCap = false,
        DeckSurfaces? waterfront = null, bool first = false, bool last = false, bool nodeCut = false)
    {
        if (!Array.Exists(pieces, p => BridgePreviewNetMesh.Visible(p.Composition))) return true;
        var faces = beamCapStation.HasValue || (waterfront != null && !nodeCut) ? new List<BridgePreviewNetMesh.SourceFace>() : null;
        if (!_network.Build(pieces, data, _resources, Math.Max(data.m_Width, 1f), out var mesh, out var materials, out var properties,
            resolvedFaces: faces)) return false;
        var matrices = new[] { parameters.m_CompositionMatrix0, parameters.m_CompositionMatrix1,
            parameters.m_CompositionMatrix2, parameters.m_CompositionMatrix3, parameters.m_CompositionMatrix4,
            parameters.m_CompositionMatrix5, parameters.m_CompositionMatrix6, parameters.m_CompositionMatrix7 };
        for (int i = 0; i < matrices.Length; i++) properties.SetMatrix("colossal_CompositionMatrix" + i, matrices[i]);
        var sync = new[] { parameters.m_CompositionSync0, parameters.m_CompositionSync1, parameters.m_CompositionSync2, parameters.m_CompositionSync3 };
        for (int i = 0; i < sync.Length; i++) properties.SetVector("colossal_CompositionSync" + i, sync[i]);
        var t = parameters.m_TransformMatrix;
        var nativeTransform = new Matrix4x4(new Vector4(t.c0.x,t.c0.y,t.c0.z,0), new Vector4(t.c1.x,t.c1.y,t.c1.z,0),
            new Vector4(t.c2.x,t.c2.y,t.c2.z,0), new Vector4(t.c3.x,t.c3.y,t.c3.z,1));
        var inverse = nativeTransform.inverse;
        var bounds = new Bounds(inverse.MultiplyPoint3x4(worldBounds.min), Vector3.zero);
        for (int corner = 0; corner < 8; corner++)
            bounds.Encapsulate(inverse.MultiplyPoint3x4(new Vector3((corner & 1)==0?worldBounds.min.x:worldBounds.max.x,
                (corner & 2)==0?worldBounds.min.y:worldBounds.max.y, (corner & 4)==0?worldBounds.min.z:worldBounds.max.z)));
        var matrix = deckTransform * Matrix4x4.Translate(new Vector3(0,-elevation,0)) * nativeTransform;
        var source = "native-composition flags=" + data.m_Flags + " pieces="
            + string.Join(" | ", pieces.Select(p => p.Prefab.name + ":" + p.Composition.m_PieceFlags));
        // The native network height range can omit structure below the road.
        // Extend it with the same deformed points used for visible framing.
        var deformation = new MovableCompositionDeformation(parameters, new float3(0, elevation, 0));
        void Publish()
        {
            for (int sub = 0; sub < mesh.subMeshCount; sub++)
                if (mesh.GetIndexCount(sub) != 0) _draws.Add(new Draw(mesh, materials[sub], sub, matrix, properties, source: source));
            var envelope = new BridgePreviewFraming.LocalEnvelope(bounds);
            _culling.Add((mesh, matrix, envelope));
            IncludeMeshView(mesh, deckTransform, deformation, envelope);
        }
        var receiver = Receiver;
        if (waterfront == null && !beamCapStation.HasValue) Publish();
        else _closures.Add(async () =>
        {
            if (waterfront != null)
            {
                if (!nodeCut)
                    await AddSolidEndsAsync(mesh, materials, pieces, faces!, deformation, deckTransform, waterfront, first, last);
                if (first) RemoveCoveredFaces(mesh, deformation, waterfront, true);
                if (last) RemoveCoveredFaces(mesh, deformation, waterfront, false);
            }
            if (beamCapStation.HasValue)
                await AddBeamCapAsync(mesh, materials, pieces, faces!, deformation, deckTransform, beamCapStation.Value, reverseCap, receiver);
            Publish();
        });
        return true;
    }

    internal async System.Threading.Tasks.Task<bool> AddRenderPrefabAsync(RenderPrefab prefab, Matrix4x4 transform, BridgePreviewOpenPose? pose = null)
    {
        // Unity type-pattern matching accepts wrappers whose native object has
        // already been destroyed. Do not touch name/materials on those wrappers.
        if (prefab == null)
        {
            return false;
        }
        var meshes = _resources.Meshes(prefab);
        var materials = _resources.Materials(prefab);
        var properties = _resources.Properties(prefab);
        pose?.Bind(properties);
        var materialIndex = 0;
        var added = false;
        foreach (var mesh in meshes)
        {
            await GenerationWork.Checkpoint("preview render mesh bounds");
            if (mesh == null) continue;
            var localBounds = mesh.bounds;
            if (pose != null)
            {
                var measured = await BridgePreviewSkinBounds.MeasureAsync(mesh, pose.Skin,
                    Matrix4x4.Rotate(Quaternion.Inverse(BridgePreviewCamera.ViewRotation)) * transform);
                localBounds = measured.Local;
                IncludeView(measured.View);
            }
            for (var subMesh = 0; subMesh < mesh.subMeshCount; subMesh++)
            {
                _draws.Add(new Draw(mesh, materials[materialIndex++], subMesh, transform, properties, localBounds));
                added = true;
            }
            if (pose == null) IncludeMeshView(mesh, transform);
            Encapsulate(localBounds, transform, includeView: false);
        }
        return added;
    }

    internal async System.Threading.Tasks.Task<bool> AddObjectAsync(ObjectGeometryPrefab prefab, Matrix4x4 transform, ObjectStack? alignedStack = null,
        float objectElevation = 0f, bool carried = false, bool support = false)
    {
        // Reject recursive ownership rather than walking a corrupt graph forever.
        if (!_objectPath.Add(prefab))
        {
            return false;
        }
        try
        {
            // Each first/middle/last mesh is a template for native stack
            // batching, not a complete tower to draw at its authored origin.
            var layoutFound = TryObjectLayout(prefab, out var layout);
            var movable = prefab.GetComponent<MoveableBridge>();
            bool building = prefab is BuildingPrefab || prefab is BuildingExtensionPrefab;
            support |= building || prefab.Has<PillarObject>() || layoutFound && layout.HasStack;
            var objectStart = _draws.Count;
            var tileCounts = new int3(1);
            var offsets = float3.zero;
            var scales = new float3(1f);
            if (layoutFound && layout.HasStack)
                BatchDataHelpers.CalculateStackSubMeshData(alignedStack ?? layout.InitialStack(objectElevation),
                    layout.StackData, out tileCounts, out offsets, out scales);
            // Success means that the active object graph was assembled, not
            // that every authored child emitted a mesh. A child whose meshes
            // require an inactive object state legitimately draws nothing.
            // Treating that as failure aborted its entire parent tower (and
            // hence the bridge) when traversing mounted props/decorations.
            foreach (var part in prefab.m_Meshes ?? Array.Empty<ObjectMeshInfo>())
            {
                await GenerationWork.Checkpoint("preview object mesh");
                if (part?.m_Mesh is not RenderPrefab mesh || part.m_RequireState != 0) continue;
                if (mesh.meshCount == 0) continue;
                var flags = BridgePreviewObjectLayout.Flags(mesh);
                var count = flags == SubMeshFlags.IsStackStart ? tileCounts.x :
                    flags == SubMeshFlags.IsStackMiddle ? tileCounts.y :
                    flags == SubMeshFlags.IsStackEnd ? tileCounts.z : 1;
                for (var tile = 0; tile < count; tile++)
                {
                    var position = part.m_Position;
                    var scale = new float3(1f);
                    if (flags != 0 && layoutFound && layout.HasStack)
                        BatchDataHelpers.CalculateStackSubMeshData(layout.StackData, offsets, scales,
                            tile, flags, ref position, ref scale);
                    var local = Matrix4x4.TRS(position, part.m_Rotation, scale);
                    BridgePreviewOpenPose? pose = null;
                    if (movable != null && movable.active &&
                        mesh.TryGet<ProceduralAnimationProperties>(out var animation) && animation.active &&
                        animation.m_Bones is { Length: > 0 })
                    {
                        if (!_openPoses.TryGetValue(mesh, out pose))
                        {
                            // Native waterway signal group uses the second lift target.
                            pose = new BridgePreviewOpenPose(animation,
                                local.inverse.MultiplyPoint3x4(new Vector3(0f, movable.m_LiftOffsets.y, 0f)));
                            _openPoses.Add(mesh, pose);
                        }
                        _resources.EnableProceduralAnimation(mesh);
                    }
                    var firstDraw = _draws.Count;
                    if (!await AddRenderPrefabAsync(mesh, transform * local, pose)) return false;
                    if (!carried && pose == null && support)
                        for (int i = firstDraw; i < _draws.Count; i++)
                            _supportDraws.Add(_draws[i]);
                }
            }
            if (building && !carried && movable == null && _draws.Count > objectStart)
                _buildings.Add((Receiver, _draws.GetRange(objectStart, _draws.Count - objectStart)));
            // Authored children are part of the created object, not independent
            // icons. Follow their local placement; a freshly built bridge has no
            // damaged/destroyed/construction object state.
            if (prefab.TryGet<ObjectSubObjects>(out var children))
            {
                var random = new System.Random(0);
                foreach (var child in children.m_SubObjects ?? Array.Empty<ObjectSubObjectInfo>())
                {
                    if (child?.m_Object is not ObjectGeometryPrefab geometry ||
                        random.Next(100) >= child.m_Probability) continue;
                    // An object without its own mesh can still own visible
                    // grandchildren. Preserve that traversal as the game does.
                    var position = (Vector3)child.m_Position;
                    // Native child initialization inherits the parent's stored
                    // Elevation, NOT its final aligned world height. ParentMesh
                    // is a bone connection code, never a stack tile index.
                    var childElevation = 0f;
                    if (child.m_ParentMesh == -1) position.y = -objectElevation;
                    else childElevation = BridgePreviewObjectLayout.ChildElevation(objectElevation, position.y);
                    var local = Matrix4x4.TRS(position, child.m_Rotation, Vector3.one);
                    if (movable != null && movable.active)
                        local = AttachmentPose(prefab, child.m_ParentMesh) * local;
                    if (!await AddObjectAsync(geometry, transform * local, objectElevation: childElevation,
                            carried: carried || (movable != null && movable.active && child.m_ParentMesh >= 0), support: support))
                    {
                        return false;
                    }
                }
            }
            return true;
        }
        finally { _objectPath.Remove(prefab); }
    }

    internal bool TryObjectLayout(ObjectGeometryPrefab prefab, out BridgePreviewObjectLayout layout)
    {
        if (_objectLayouts.TryGetValue(prefab, out layout)) return true;
        if (!BridgePreviewObjectLayout.TryCreate(prefab, out layout)) return false;
        _objectLayouts.Add(prefab, layout);
        return true;
    }

    private Matrix4x4 AttachmentPose(ObjectGeometryPrefab prefab, int connection)
    {
        var parts = prefab.m_Meshes ?? Array.Empty<ObjectMeshInfo>();
        if (connection <= 0 || connection < parts.Length) return Matrix4x4.identity;
        // RenderingUtils.FindBoneIndex increments the connection code per mesh slot.
        foreach (var part in parts)
        {
            if (part?.m_Mesh is RenderPrefab render && _openPoses.TryGetValue(render, out var pose))
            {
                var bones = part.m_Mesh.GetComponent<ProceduralAnimationProperties>().m_Bones;
                for (var i = 0; i < bones.Length; i++)
                    if (bones[i].m_ConnectionID == connection)
                    {
                        var local = Matrix4x4.TRS(part.m_Position, part.m_Rotation, Vector3.one);
                        return local * pose.Delta[i] * local.inverse;
                    }
            }
            connection++;
        }
        throw new InvalidOperationException("Movable preview attachment has no matching bone connection.");
    }

    private void IncludeMeshView(Mesh mesh, Matrix4x4 transform,
        MovableCompositionDeformation? deformation = null, BridgePreviewFraming.LocalEnvelope? envelope = null)
    {
        var positions = mesh.vertices;
        var selectors = deformation == null ? Array.Empty<Color32>() : mesh.colors32;
        var indices = new List<int>();
        for (var slot = 0; slot < mesh.subMeshCount; slot++) indices.AddRange(mesh.GetIndices(slot));
        if (indices.Count == 0) return;
        var view = Matrix4x4.Rotate(Quaternion.Inverse(BridgePreviewCamera.ViewRotation)) * transform;
        _viewContributions.Add(new BridgePreviewFraming.Contribution(token =>
        {
            Vector3 Point(int index)
            {
                if (deformation == null) return view.MultiplyPoint3x4(positions[index]);
                var vertex = deformation.Evaluate(positions[index], Vector3.up, new Vector4(1, 0, 0, 1),
                    Vector4.zero, selectors[index], out var local);
                envelope!.Include(local);
                return view.MultiplyPoint3x4(vertex.Position);
            }
            return BridgePreviewFraming.Measure(positions.Length,indices,Point,token);
        }));
    }

    private void Encapsulate(Bounds local, Matrix4x4 transform, bool includeView = true)
    {
        // Bounds are used only for camera framing, never to infer bridge transforms.
        for (var x = -1; x <= 1; x += 2)
        for (var y = -1; y <= 1; y += 2)
        for (var z = -1; z <= 1; z += 2)
        {
            var point = transform.MultiplyPoint3x4(local.center +
                Vector3.Scale(local.extents, new Vector3(x, y, z)));
            if (includeView) IncludeView(new Bounds(
                Quaternion.Inverse(BridgePreviewCamera.ViewRotation) * point, Vector3.zero));
            if (!_hasBounds)
            {
                Bounds = new Bounds(point, Vector3.zero);
                _hasBounds = true;
            }
            else
            {
                var bounds = Bounds;
                bounds.Encapsulate(point);
                Bounds = bounds;
            }
        }
    }

    private void IncludeView(Bounds value)
    {
        _viewContributions.Add(new BridgePreviewFraming.Contribution(value));
    }

    internal async System.Threading.Tasks.Task CompleteFramingAsync()
    {
        if (_viewContributions.Count == 0) return;
        // Transfer only detached inputs; cancellation can dispose native resources while this runs.
        var contributions = _viewContributions.ToArray();
        _viewContributions.Clear();
        ViewBounds = await GenerationWork.Background("preview visible framing batch",
            token => BridgePreviewFraming.MeasureBatch(contributions,token));
        foreach (var (mesh, transform, envelope) in _culling)
        {
            var local = envelope.Bounds;
            mesh.bounds = local;
            for (int sub = 0; sub < mesh.subMeshCount; sub++)
            {
                var descriptor = mesh.GetSubMesh(sub);
                descriptor.bounds = local;
                mesh.SetSubMesh(sub, descriptor, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
            }
            Encapsulate(local, transform, includeView: false);
        }
        _culling.Clear();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _draws.Clear();
        _culling.Clear();
        _viewContributions.Clear();
        _closures.Clear();
        _bottoms.Clear();
        _supportDraws.Clear();
        _buildings.Clear();
        _seats.Clear();
        Receiver = null;
        _objectPath.Clear();
        _objectLayouts.Clear();
        foreach (var pose in _openPoses.Values) BridgePreviewCleanup.Dispose(pose);
        _openPoses.Clear();
        foreach (var cap in _beamCapMeshes) BridgePreviewCleanup.Destroy(cap);
        _beamCapMeshes.Clear();
        BridgePreviewCleanup.Dispose(_network);
        BridgePreviewCleanup.Dispose(_lanes);
        BridgePreviewCleanup.Dispose(_resources);
    }
}
