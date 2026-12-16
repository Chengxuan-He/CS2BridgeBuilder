using System;
using System.Collections.Generic;
using System.Linq;
using BridgeBuilder.Runtime;
using Colossal.AssetPipeline;
using Colossal.AssetPipeline.Importers;
using Colossal.IO.AssetDatabase;
using Colossal.Mathematics;
using Game.Prefabs;
using Unity.Mathematics;
using Unity.Collections;
using UnityEngine;

namespace BridgeBuilder.Bridges;

/// <summary>
/// Builds the native render graph for evaluated road and marking triangles. The caller supplies
/// measured partitions and evaluated road geometry. Native network surfaces enter the existing-material
/// resolver before this call; this class never bakes materials. Prefabs join the owned
/// PrefabAssetWriter plan, so dependencies use the ordinary per-bridge persistence path.
/// </summary>
internal static class MovableRoadAssets
{
    // A measured part from another LOD, appended to the same render asset. It is
    // structural geometry, so road paint must never be projected onto its underside.
    internal sealed class Supplement
    {
        internal readonly RenderPrefab Source;
        internal readonly int Mesh;
        internal readonly MovableStructureModel.Plan Plan;
        internal readonly string? SemanticKey;
        internal readonly int? RigidBone;
        internal readonly int SubMesh;
        internal Supplement(RenderPrefab source, int mesh, MovableStructureModel.Plan plan, string? semanticKey = null,
            int? rigidBone = null, int subMesh = 0)
        { Source = source; Mesh = mesh; Plan = plan; SemanticKey = semanticKey; RigidBone = rigidBone; SubMesh = subMesh; }
    }

    internal sealed class Level
    {
        internal readonly RenderPrefab Source;
        internal readonly IReadOnlyList<MovableRoadGeometry.Triangle> Triangles;
        internal readonly SurfaceAsset[] Surfaces;
        internal readonly MovableRoadGeometry.Partition? Partition;
        // Road occurrences index composition pieces; lane occurrences index visual batches.
        // They are different domains and must never share an array by index coincidence.
        internal readonly MovableRoadGeometry.Partition[]? RoadPartitions, LanePartitions;
        internal readonly IReadOnlyDictionary<(int Occurrence, int SourceTriangle), MovableRoadGeometry.Partition>? RoadTrianglePartitions;
        internal readonly bool HasRoad;
        // Local render metadata, not the final object culling envelope. Native
        // StandingObject/StackData contribute the latter during object initialization.
        internal readonly Bounds3 RenderBounds;
        internal readonly MovableStructureModel.Plan[]? Structure;
        internal readonly ProceduralAnimationProperties? Skeleton;
        internal readonly MovableLaneGeometry.Result? Lanes;
        internal readonly IReadOnlyList<MovablePaintDeck> Decals = Array.Empty<MovablePaintDeck>();
        internal readonly Matrix4x4 ClosedWorld;
        internal readonly Pose RoadToObject;
        internal readonly Matrix4x4[]? ClosedSkinInverse;
        internal readonly int AppearancePageSize;
        internal readonly float TexelsPerMeter;
        internal readonly Supplement? ExtraStructure;
        internal readonly Supplement[] AdditionalStructures = Array.Empty<Supplement>();
        internal IEnumerable<Supplement> StructuralSupplements
        {
            get
            {
                if (ExtraStructure != null) yield return ExtraStructure;
                foreach (var supplement in AdditionalStructures) yield return supplement;
            }
        }
        internal readonly MovableNetworkRoadMapping? NetworkRoad;
        internal Level(RenderPrefab source, Bounds3 bounds, MovableNetworkRoadMapping mapping)
        {
            Decals = Array.Empty<MovablePaintDeck>();
            Source = source; RenderBounds = bounds; NetworkRoad = mapping;
            Triangles = Array.Empty<MovableRoadGeometry.Triangle>();
            Surfaces = Array.Empty<SurfaceAsset>();
            ClosedWorld = Matrix4x4.identity;
            RoadToObject = new Pose(Vector3.zero, Quaternion.identity);
        }

        // Carries the same compiled receivers and lane result into the existing appearance,
        // partition, skinning and owned-asset path. Decals remain subject to that path's checks.
        internal Level(RenderPrefab source, MovableClosedRoad.Result road,
            MovableRoadGeometry.Partition partition, Bounds3 renderBounds, Pose roadToObject,
            MovableStructureModel.Plan[]? structure = null, ProceduralAnimationProperties? skeleton = null,
            Matrix4x4? closedWorld = null, int appearancePageSize = 2048, float texelsPerMeter = 32f,
            IReadOnlyList<MovableRoadGeometry.Partition>? roadPartitions = null,
            IReadOnlyList<MovableRoadGeometry.Partition>? lanePartitions = null,
            IReadOnlyDictionary<(int Occurrence, int SourceTriangle), MovableRoadGeometry.Partition>? roadTrianglePartitions = null,
            Supplement? extraStructure = null, IReadOnlyList<Supplement>? additionalStructures = null,
            IReadOnlyList<MovablePaintDeck>? decals = null, Matrix4x4[]? closedSkinInverse = null)
            : this(source, road.Triangles, road.Surfaces, partition, renderBounds, roadToObject,
                structure, skeleton, road.LaneGeometry, closedWorld, appearancePageSize, texelsPerMeter,
                roadPartitions, lanePartitions, roadTrianglePartitions, extraStructure, additionalStructures, decals, closedSkinInverse) { }

        internal Level(RenderPrefab source, IReadOnlyList<MovableRoadGeometry.Triangle> triangles,
            SurfaceAsset[] surfaces, MovableRoadGeometry.Partition partition, Bounds3 renderBounds, Pose roadToObject,
            MovableStructureModel.Plan[]? structure = null, ProceduralAnimationProperties? skeleton = null,
            MovableLaneGeometry.Result? lanes = null, Matrix4x4? closedWorld = null,
            int appearancePageSize = 2048, float texelsPerMeter = 32f,
            IReadOnlyList<MovableRoadGeometry.Partition>? roadPartitions = null,
            IReadOnlyList<MovableRoadGeometry.Partition>? lanePartitions = null,
            IReadOnlyDictionary<(int Occurrence, int SourceTriangle), MovableRoadGeometry.Partition>? roadTrianglePartitions = null,
            Supplement? extraStructure = null, IReadOnlyList<Supplement>? additionalStructures = null,
            IReadOnlyList<MovablePaintDeck>? decals = null, Matrix4x4[]? closedSkinInverse = null)
        {
            HasRoad = true;
            Source = source; Triangles = triangles; Surfaces = (SurfaceAsset[])surfaces.Clone();
            Partition = partition; RenderBounds = renderBounds;
            RoadPartitions = roadPartitions?.ToArray(); LanePartitions = lanePartitions?.ToArray();
            RoadTrianglePartitions = roadTrianglePartitions?.ToDictionary(entry => entry.Key, entry => entry.Value);
            Structure = structure == null ? null : (MovableStructureModel.Plan[])structure.Clone();
            Skeleton = skeleton ?? source.GetComponent<ProceduralAnimationProperties>();
            Lanes = lanes;
            Decals = decals ?? Array.Empty<MovablePaintDeck>();
            ClosedWorld = closedWorld ?? Matrix4x4.identity;
            RoadToObject = roadToObject;
            ClosedSkinInverse = closedSkinInverse == null ? null : (Matrix4x4[])closedSkinInverse.Clone();
            AppearancePageSize = appearancePageSize; TexelsPerMeter = texelsPerMeter;
            ExtraStructure = extraStructure;
            AdditionalStructures = additionalStructures?.ToArray() ?? Array.Empty<Supplement>();
        }

        // Fixed support renders share geometry ownership, LOD remapping and rollback with
        // the moving render graph. They contain no selected-road batch or fabricated bone.
        internal Level(RenderPrefab source, Bounds3 bounds, MovableStructureModel.Plan[] structure)
        {
            Source = source; RenderBounds = bounds;
            Structure = (MovableStructureModel.Plan[])structure.Clone();
            Triangles = Array.Empty<MovableRoadGeometry.Triangle>();
            Surfaces = Array.Empty<SurfaceAsset>();
            Skeleton = source.GetComponent<ProceduralAnimationProperties>();
            ClosedWorld = Matrix4x4.identity;
            RoadToObject = new Pose(Vector3.zero, Quaternion.identity);
        }
    }

    internal static bool NativeNetworkGraph(IReadOnlyList<Level> levels)
        =>levels.Count!=0 && levels[0]?.Source is NetPiecePrefab &&
            levels.All(level=>level!=null && !level.HasRoad && level.Skeleton==null);

    // Levels contain the root first and every reachable native LOD exactly once. Output resources
    // stay in this call's rollback list until the entire graph succeeds; no partial LOD is published.
    internal sealed class Creation
    {
        internal bool Success;internal RenderPrefab[] Created=Array.Empty<RenderPrefab>();internal string? Error;
    }
    internal static bool TryCreate(string owner,string name,string styleId,IReadOnlyList<Level> levels,
        PreviewGeometry? preview,out RenderPrefab[] created,out string? error)
    {
        var result=GenerationWork.Synchronous(()=>CreateAsync(owner,name,styleId,levels,preview));
        created=result.Created;error=result.Error;return result.Success;
    }
    internal static async System.Threading.Tasks.Task<Creation> CreateAsync(string owner,string name,string styleId,IReadOnlyList<Level> levels,PreviewGeometry? preview)
    {
        var result=new Creation();
        try{result.Success=await CreateCoreAsync(owner,name,styleId,levels,preview,result);}
        catch(OperationCanceledException){throw;}
        catch (Exception exception)
        {
            BridgeCreationDiagnostics.Capture(exception);
            result.Error = $"Moving material graph setup/cleanup failed: style={styleId}; {exception.GetType().Name}: {exception.Message}";
        }
        if(!result.Success)result.Created=Array.Empty<RenderPrefab>();return result;
    }

    private static async System.Threading.Tasks.Task<bool> CreateCoreAsync(string owner, string name, string styleId, IReadOnlyList<Level> levels,
        PreviewGeometry? preview, Creation result)
    {
        RenderPrefab[] created = Array.Empty<RenderPrefab>(); string? error = null;
        try
        {
        name = TowerPrefabNaming.Safe(name);
        if (!MovableAssetOwnership.Matches(name, owner, preview))
        { error = "Moving road assets require their generation owner and a complete measured LOD graph."; return false; }

        MovableAssemblyTiming? timing = null;
#if DEBUG && BRIDGE_PROFILING
        timing = new MovableAssemblyTiming(name, styleId);
#endif
        var models = new List<ModelImporter.Model>();
        var levelModels = new List<ModelImporter.Model[]>();
        var levelSurfaces = new List<SurfaceAsset[]>();
        var levelNames = new List<string>();
        var levelRoles = new List<int[]>();
        var semanticRoles = new Dictionary<string, int>(StringComparer.Ordinal);
        bool completeSemanticRoles = true;
        var renderBounds = new List<Bounds3>();
        var roadSlotStarts = new List<int>();
        var laneSlotStarts = new List<int>();
        var prefabs = new List<RenderPrefab>();
        var assets = new List<AssetData>();
        var nativeNetworkGraph = NativeNetworkGraph(levels);
        var structureTiles = new MovableStructureTiles(styleId,nativeNetworkGraph);
        var success = false;
        // Validation is immutable during this graph build; no cross-owner cache.
#if DEBUG
        var replayCapture=MovableRoadReplayCapture.Begin(styleId,name,preview!=null);
        bool captureReplay = replayCapture != null;
#else
        const bool captureReplay = false;
#endif
        var roadReuse = new MovableRoadLodCache();
        var laneReuse = new MovableRoadLodCache();
        var decalReuse = new List<(IReadOnlyList<MovablePaintDeck> Decks, int Bones, Matrix4x4[]? Inverse, MovableBoneDecals.Result Result)>();
        var convertedMaterials = new Dictionary<SurfaceAsset, SurfaceAsset>();
        var receiverMaterials = new Dictionary<SurfaceAsset, SurfaceAsset>();
        var materialMappings = new Dictionary<SurfaceAsset, MovableMaterialCompatibility.Mapping>();
        try
        {
            var indices = new Dictionary<RenderPrefab, int>();
            for (var i = 0; i < levels.Count; i++)
            {
                await GenerationWork.Next("render assembly LOD "+i);
                timing?.Stage("lodSetup", i);
                var level = levels[i];
                if (timing != null) { timing.Current.RoadIn = level.Triangles?.Count ?? 0; }
                if (timing != null) { timing.Current.LaneIn = level.Lanes?.Triangles?.Length ?? 0; }
                indices.Add(level.Source, i);
                var bounds = level.RenderBounds;
                var skeleton = level.Skeleton;
                var boneCount = skeleton?.m_Bones.Length ?? 0;
                var levelName = i == 0 ? name : name + " LOD" + i;
                if (preview == null && AssetDatabase.user.Exists<GeometryAsset>(
                        BridgeBuilder.Runtime.BridgePrefabPersistence.ResourcePath(levelName, "Geometry"), out _))
                { error = $"Movable render geometry already exists: '{levelName}'."; return false; }
                timing?.Stage("roadCopy");
                var roadTriangles = level.Triangles;
                var roadSurfaces = (SurfaceAsset[])level.Surfaces.Clone();
                var roadModels = Array.Empty<ModelImporter.Model>();
                if (level.HasRoad)
                {
                    // Surface tables may retain unused source slots. Only actual faces
                    // require an object representation; validate their indices first.
                    timing?.Stage("roadMaterials");
                    foreach (var slot in roadTriangles.Select(t => t.Material).Distinct())
                    {
                        var surface = roadSurfaces[slot];
                        if (!convertedMaterials.TryGetValue(surface, out var converted))
                        {
                            if (timing != null) { timing.Current.RoadMisses++; }
                            timing?.Stage("roadConversion");
                            var geometry = new MovableMaterialConversion.GeometryInput(true, true, boneCount);
                            if (!MovableMaterialConversion.TryCreateMapped(surface, geometry, name, styleId, preview, assets, out converted, out var protocolError, out var mapping))
                            { error = $"Moving road material: owner={owner}; style={styleId}; LOD={i}; slot={slot}; source={surface.id}; {protocolError}"; return false; }
                            timing?.Stage("roadMaterials");
                            convertedMaterials.Add(surface, converted); materialMappings.Add(surface,mapping);
                        }
                        else if (timing != null) { timing.Current.RoadHits++; }
                        roadSurfaces[slot] = converted;
                    }
                    timing?.Stage("roadReuseCheck");
                    var roadKey=new MovableRoadLodCache.Key(roadTriangles!,level.RoadToObject,level.Partition!,
                        level.RoadPartitions,level.RoadTrianglePartitions,level.Surfaces,roadSurfaces,materialMappings,skeleton!,level.ClosedSkinInverse);
                    var reusedRoad=roadReuse.Find(roadKey);
                    if(reusedRoad!=null)
                    {
                        if (timing != null) { timing.Current.RoadReused = true; timing.Current.RoadOut = reusedRoad.TriangleCount; }
                        roadModels=reusedRoad.NamedModels(levelName);roadSurfaces=reusedRoad.Surfaces;
                        if(reusedRoad.TriangleCount!=0){Include(ref bounds,reusedRoad.Minimum);Include(ref bounds,reusedRoad.Maximum);}
                    }
                    else
                    {
                    // Appearance is evaluated in the selected-road frame. Only evaluated geometry
                    // moves into the measured mechanism frame before partitioning and bone binding.
                    timing?.Stage("roadBindAndEncode");
                    var roadResult=await MovableRoadGpu.BuildNativeAsync(roadTriangles!,level.Partition!,skeleton!.m_Bones.Length,roadSurfaces,
                        capture:captureReplay,occurrencePartitions:level.RoadPartitions,trianglePartitions:level.RoadTrianglePartitions,pose:level.RoadToObject,mappings:roadKey.Mappings,closedSkinInverse:level.ClosedSkinInverse);
                    var roadPrepared=roadResult.Prepared;var triangles=roadResult.Bound;
                    if(!roadResult.Success){error=$"Moving road LOD {i}: {roadResult.Error}";return false;}
                    if (timing != null) { timing.Current.RoadOut = roadPrepared?.TriangleCount ?? triangles.Length; }
                    timing?.Stage("roadDiagnosticCapture");
#if DEBUG
                    replayCapture?.Write(i,"road",roadKey,triangles);
#endif
                    // Motion partitioning interpolates seam vertices. Include
                    // the emitted positions, not only pre-conversion input extrema.
                    if (roadPrepared != null && roadPrepared.TriangleCount != 0) { Include(ref bounds,roadPrepared.Minimum); Include(ref bounds,roadPrepared.Maximum); }
                    else foreach (var triangle in triangles)
                    {
                        Include(ref bounds, triangle.Geometry.A.Position);
                        Include(ref bounds, triangle.Geometry.B.Position);
                        Include(ref bounds, triangle.Geometry.C.Position);
                    }
                    // Preserve partitioned road triangles; do not coalesce or retriangulate them.
                    timing?.Stage("roadMeshes");
                    if (roadPrepared != null) { roadModels=await roadPrepared.ModelsAsync(levelName,models); roadSurfaces=roadPrepared.Slots.Select(slot=>roadSurfaces[slot]).ToArray(); }
                    else roadModels = BuildMaterialMeshes(levelName, triangles, roadSurfaces,
                        skeleton.m_Bones.Length, models, out roadSurfaces, timing, null);
                    timing?.Stage("roadReuseStore");
                    roadReuse.Add(roadPrepared != null ? new MovableRoadLodCache.Result(roadKey,levelName,roadModels,roadSurfaces,roadPrepared.TriangleCount,roadPrepared.Minimum,roadPrepared.Maximum) : new MovableRoadLodCache.Result(roadKey,levelName,roadModels,roadSurfaces,triangles));
                    }
                }
                var batch = new List<ModelImporter.Model>();
                var surfaces = new List<SurfaceAsset>();
                if (level.NetworkRoad != null)
                {
                    if(!level.NetworkRoad.TryAppend(levelName, level.Source, models, batch, surfaces,out error))return false;
                }
                timing?.Stage("structureSetup");
                if (level.Structure != null)
                {
                    Mesh[]? loaded = null;
                    try
                    {
                        timing?.Stage("structureRead");
                        loaded = PrivateGeometryReader.Read(level.Source);
                        timing?.Stage("structureValidate");
                        var originals = level.Source.surfaceAssets?.ToArray() ?? Array.Empty<SurfaceAsset>();
                        for (var part = 0; part < loaded.Length; part++)
                        {
                            await GenerationWork.Next("structure model "+i+"/"+part);
                            timing?.Stage("structureBuild");
                            if (!MovableStructureModel.TryBuild(levelName + " Structure " + part, loaded[part],
                                    level.Structure[part], boneCount, out var structureModel, out error)) return false;
                            models.Add(structureModel!);
                            timing?.Stage("structureRetile");
                            if(!MovableStructureRetile.TryAppend(levelName, level.Source.name, part,
                                level.Structure[part], structureModel!, originals[part], structureTiles,
                                models, batch, surfaces,out error))return false;
                            timing?.Stage("structureBounds");
                            // A static support retains native authored stacking bounds. Native
                            // decoded vertices can slightly exceed those bounds through compression;
                            // the model builder computes accurate submesh bounds independently.
                            // Procedural renders also enclose the generated closed-pose structure.
                            if (skeleton != null)
                                foreach (var position in level.Structure[part].Positions)
                                    Include(ref bounds, position);
                        }
                        // Rigid domains preserve original VT references; widened rectangular
                        // domains use owner-local crops with the same native shader properties.
                    }
                    finally { timing?.Stage("structureRelease"); PrivateGeometryReader.Release(loaded); }
                    timing?.Stage("structureOverhead");
                }
                timing?.Stage("supplementSetup");
                var roles = Enumerable.Repeat(0, batch.Count).ToList();
                var seenSupplementRoles = new HashSet<string>(StringComparer.Ordinal);
                foreach (var extra in level.StructuralSupplements)
                {
                    int firstSupplementSlot = batch.Count;
                    int supplementRole = -1;
                    if (string.IsNullOrEmpty(extra.SemanticKey) || !seenSupplementRoles.Add(extra.SemanticKey!))
                        completeSemanticRoles = false;
                    else if (!semanticRoles.TryGetValue(extra.SemanticKey!, out supplementRole))
                        semanticRoles.Add(extra.SemanticKey!, supplementRole = semanticRoles.Count + 1);
                    Mesh[]? loaded = null;
                    try
                    {
                        loaded = PrivateGeometryReader.Read(extra.Source);
                        if (!MovableStructureModel.TryBuild(levelName + " Underside", loaded[extra.Mesh],
                                extra.Plan, boneCount, out var model, out error, rigidBone: extra.RigidBone, sourceSubMesh: extra.SubMesh)) return false;
                        models.Add(model!);
                        var slot = loaded.Take(extra.Mesh).Sum(mesh => mesh.subMeshCount) + extra.SubMesh;
                        var extraSurface = extra.Source.GetSurfaceAsset(slot);
                        if(!MovableStructureRetile.TryAppend(levelName + " Underside", extra.Source.name, extra.Mesh,
                            extra.Plan, model!, extraSurface, structureTiles, models, batch, surfaces,out error))return false;
                        for (var slotIndex = 0; slotIndex < extra.Plan.SourceIndices.Length; slotIndex++)
                            for (var face = 0; face < extra.Plan.RemoveTriangles[slotIndex].Length; face++)
                                if (!extra.Plan.RemoveTriangles[slotIndex][face])
                                    for (var corner = 0; corner < 3; corner++)
                                        Include(ref bounds, extra.Plan.Positions[extra.Plan.SourceIndices[slotIndex][face * 3 + corner]]);
                    }
                    finally { PrivateGeometryReader.Release(loaded); }
                    roles.AddRange(Enumerable.Repeat(supplementRole, batch.Count - firstSupplementSlot));
                }
                // Original slots retain their order across every structural mesh; converted road
                // slots follow them. Native structural descriptors, textures and UVs
                // remain unchanged across preview and persisted geometry.
                timing?.Stage("laneSetupCopy");
                roadSlotStarts.Add(surfaces.Count);
                if (roadModels.Length != 0) { batch.AddRange(roadModels); surfaces.AddRange(roadSurfaces); }
                roles.AddRange(Enumerable.Repeat(int.MaxValue - 1, batch.Count - roles.Count));
                laneSlotStarts.Add(surfaces.Count);
                var lanes = level.Lanes;
                if (lanes != null)
                {
                    if (lanes.Triangles.Length != 0)
                    {
                        var laneSourceSurfaces=(SurfaceAsset[])lanes.Surfaces.Clone();
                        timing?.Stage("laneMaterials");
                        foreach(var slot in lanes.Triangles.Select(t=>t.Material).Distinct())
                        {
                            var source=laneSourceSurfaces[slot];
                            if(!convertedMaterials.TryGetValue(source,out var converted))
                            {
                                if (timing != null) { timing.Current.LaneMisses++; }
                                timing?.Stage("laneConversion");
                                if(!MovableMaterialConversion.TryCreateMapped(source,new MovableMaterialConversion.GeometryInput(true,true,boneCount),
                                    name,styleId,preview,assets,out converted,out error,out var mapping))return false;
                                timing?.Stage("laneMaterials");
                                convertedMaterials.Add(source,converted);materialMappings.Add(source,mapping);
                            }
                            else if (timing != null) { timing.Current.LaneHits++; }
                            laneSourceSurfaces[slot]=converted;
                        }
                        timing?.Stage("laneReuseCheck");
                        var laneName=levelName+" Lanes";
                        var laneKey=new MovableRoadLodCache.Key(lanes.Triangles,level.RoadToObject,level.Partition!,
                            level.LanePartitions,null,lanes.Surfaces,laneSourceSurfaces,materialMappings,skeleton!,level.ClosedSkinInverse);
                        var reusedLane=laneReuse.Find(laneKey);
                        if(reusedLane!=null)
                        {
                            if (timing != null) { timing.Current.LaneReused = true; timing.Current.LaneOut = reusedLane.TriangleCount; }
                            batch.AddRange(reusedLane.NamedModels(laneName));surfaces.AddRange(reusedLane.Surfaces);
                            if(reusedLane.TriangleCount!=0){Include(ref bounds,reusedLane.Minimum);Include(ref bounds,reusedLane.Maximum);}
                        }
                        else
                        {
                        timing?.Stage("laneBindAndEncode");
                        var laneResult=await MovableRoadGpu.BuildNativeAsync(lanes.Triangles,level.Partition!,boneCount,laneSourceSurfaces,
                            capture:captureReplay,allowEmpty:true,occurrencePartitions:level.LanePartitions,pose:level.RoadToObject,mappings:laneKey.Mappings,closedSkinInverse:level.ClosedSkinInverse);
                        var lanePrepared=laneResult.Prepared;var boundLanes=laneResult.Bound;
                        if(!laneResult.Success){error=$"Moving lane LOD {i}: {laneResult.Error}";return false;}
                        if (timing != null) { timing.Current.LaneOut = lanePrepared?.TriangleCount ?? boundLanes.Length; }
                        timing?.Stage("laneDiagnosticCapture");
#if DEBUG
                        replayCapture?.Write(i,"lane",laneKey,boundLanes);
#endif
                        if (lanePrepared != null && lanePrepared.TriangleCount != 0) { Include(ref bounds,lanePrepared.Minimum); Include(ref bounds,lanePrepared.Maximum); }
                        else foreach (var triangle in boundLanes)
                        {
                            Include(ref bounds, triangle.Geometry.A.Position);
                            Include(ref bounds, triangle.Geometry.B.Position);
                            Include(ref bounds, triangle.Geometry.C.Position);
                        }
                        // A marking wholly inside an authored gap has no receiver. Do not
                        // fabricate an empty render mesh or retain unused material slots.
                        if ((lanePrepared?.TriangleCount ?? boundLanes.Length) != 0)
                        {
                            timing?.Stage("laneMeshes");
                            SurfaceAsset[] laneSurfaces; ModelImporter.Model[] laneModels;
                            if (lanePrepared != null) { laneModels=await lanePrepared.ModelsAsync(laneName,models); laneSurfaces=lanePrepared.Slots.Select(slot=>laneSourceSurfaces[slot]).ToArray(); }
                            else laneModels=BuildMaterialMeshes(laneName,boundLanes,
                                laneSourceSurfaces,boneCount,models,out laneSurfaces,timing,null);
                            batch.AddRange(laneModels);
                            timing?.Stage("laneReuseStore");
                            laneReuse.Add(lanePrepared != null ? new MovableRoadLodCache.Result(laneKey,laneName,laneModels,laneSurfaces,lanePrepared.TriangleCount,lanePrepared.Minimum,lanePrepared.Maximum) : new MovableRoadLodCache.Result(laneKey,laneName,laneModels,laneSurfaces,boundLanes));
                            surfaces.AddRange(laneSurfaces);
                        }
                        else laneReuse.Add(new MovableRoadLodCache.Result(laneKey,laneName,
                            Array.Empty<ModelImporter.Model>(),Array.Empty<SurfaceAsset>(),boundLanes));
                        }
                    }
                }
                timing?.Stage("decalModels");
                if (level.Decals.Count != 0)
                {
                    var decalIndex = decalReuse.FindIndex(entry => ReferenceEquals(entry.Decks, level.Decals)
                        && entry.Bones == level.Skeleton!.m_Bones.Length
                        && MovableRoadLodCache.MatricesEqual(entry.Inverse, level.ClosedSkinInverse));
                    MovableBoneDecals.Result decalResult;
                    if (decalIndex < 0)
                    {
                        decalResult = await MovableBoneDecals.BuildAsync(name, level.Decals,
                            level.Skeleton!.m_Bones.Length, preview, assets, models, level.ClosedSkinInverse);
                        if (!decalResult.Success) { error = decalResult.Error; return false; }
                        decalReuse.Add((level.Decals, level.Skeleton!.m_Bones.Length, level.ClosedSkinInverse, decalResult));
                    }
                    else decalResult = decalReuse[decalIndex].Result;
                    batch.AddRange(decalResult.Models); surfaces.AddRange(decalResult.Surfaces);
                    if (decalResult.Models.Length != 0)
                    { Include(ref bounds, decalResult.Bounds.min); Include(ref bounds, decalResult.Bounds.max); }
                }
                timing?.Stage("lodFinalize");
                // The authored grate can share its material with structural steel.
                // Preserve that boundary while enabling only native opaque receivers.
                if (skeleton != null && name.StartsWith(owner + " Mechanism", StringComparison.Ordinal))
                    for (int slot = 0; slot < surfaces.Count; slot++)
                    {
                        var source = surfaces[slot];
                        if (!receiverMaterials.TryGetValue(source, out var receiver))
                        {
                            if (!MovableRoadReceiverMaterial.TryEnable(source, name, preview, assets, out receiver, out error)) return false;
                            receiverMaterials.Add(source, receiver);
                        }
                        surfaces[slot] = receiver;
                    }
                roles.AddRange(Enumerable.Repeat(int.MaxValue, batch.Count - roles.Count));
                levelRoles.Add(roles.ToArray());
                levelModels.Add(batch.ToArray()); levelSurfaces.Add(surfaces.ToArray()); levelNames.Add(levelName);
                renderBounds.Add(bounds);
            }

            timing?.Stage("grouping", -1);

            var visited = new HashSet<RenderPrefab>();

            // Road and lane materials are realized before their UVs are encoded;
            // a compatibility mapping must not be lost in a late Surface-only pass.

            // Far LODs can have fewer material units than the number of groups
            // needed by near geometry. Partition existing triangle streams, never
            // texture-period cuts or duplicated/missing far faces.
            // Choose semantic groups before balancing can insert slots and erase
            // their boundaries. Native area/count-based LOD thresholds need not
            // agree between groups: each complete road stays in one renderer.
            var renderGroups = MovableMaterialSlots.RoadRenderGroups(
                levelModels.Select(level => level.Length).ToArray(), roadSlotStarts);
            if (renderGroups == null)
            {
                var identities = new Dictionary<SurfaceAsset, int>();
                var surfaceKeys = levelSurfaces.Select(level => level.Select(surface =>
                {
                    if (!identities.TryGetValue(surface, out var key))
                        identities.Add(surface, key = identities.Count);
                    return key;
                }).ToArray()).ToArray();
                renderGroups = MovableMaterialSlots.StructureRoadRenderGroups(surfaceKeys, roadSlotStarts);
                if (renderGroups == null && completeSemanticRoles && semanticRoles.Count != 0)
                    renderGroups = MovableMaterialSlots.StableRoleGroups(levelRoles.ToArray(), surfaceKeys);
            }
            if (renderGroups == null)
            {
                if (BalanceAppearanceBatches(levelModels, levelSurfaces, models))
                    for (int i=0;i<laneSlotStarts.Count;i++) laneSlotStarts[i]=0;
                renderGroups = MovableMaterialSlots.RenderGroups(
                    levelModels.Select(level => level.Length).ToArray(), laneSlotStarts);
            }

            // Every extra object mesh has an independent native LOD budget. Each
            // group keeps the complete original LOD links, skeleton and bounds.
            await GenerationWork.Next("native render publication");
            timing?.Stage("nativeFinalize");
            var originalModels = levelModels.ToArray();
            var originalSurfaces = levelSurfaces.ToArray();
            var originalNames = levelNames.ToArray();
            var originalBounds = renderBounds.ToArray();
            levelModels.Clear(); levelSurfaces.Clear(); levelNames.Clear(); renderBounds.Clear();
            for (var group = 0; group < renderGroups.Length; group++)
                for (var i = 0; i < levels.Count; i++)
                {
                    var slots = renderGroups[group][i];
                    levelModels.Add(slots.Select(slot => originalModels[i][slot]).ToArray());
                    levelSurfaces.Add(slots.Select(slot => originalSurfaces[i][slot]).ToArray());
                    levelNames.Add(originalNames[i] + (group == 0 ? "" : " Appearance Group " + group));
                    renderBounds.Add(originalBounds[i]);
                }

            for (var i = 0; i < levelModels.Count; i++)
            {
                await GenerationWork.Checkpoint("native render publication model " + i);
                var level = levels[i % levels.Count];
                // Network structure must retain NetPiece fields as well as render data.
                // LOD-only render sources stay RenderPrefab; the root keeps native network semantics.
                RenderPrefab prefab;
                if (level.Source is NetPiecePrefab sourcePiece)
                {
                    var piece = ScriptableObject.CreateInstance<NetPiecePrefab>();
                    piece.m_Layer = sourcePiece.m_Layer;
                    piece.m_Width = sourcePiece.m_Width;
                    piece.m_Length = sourcePiece.m_Length;
                    piece.m_HeightRange = sourcePiece.m_HeightRange;
                    piece.m_WidthOffset = sourcePiece.m_WidthOffset;
                    piece.m_NodeOffset = sourcePiece.m_NodeOffset;
                    piece.m_SideConnectionOffset = sourcePiece.m_SideConnectionOffset;
                    piece.m_SurfaceHeights = sourcePiece.m_SurfaceHeights;
                    prefab = piece;
                }
                else prefab = ScriptableObject.CreateInstance<RenderPrefab>();
                prefabs.Add(prefab);
                prefab.name = levelNames[i];
                foreach (var component in level.Source.components)
                    if (component != null && component is not ProceduralAnimationProperties &&
                        !(i>=levels.Count && component is PlaceableNetPiece)) prefab.AddComponentFrom(component);
                if (level.Skeleton != null) prefab.AddComponentFrom(level.Skeleton);
                prefab.surfaceAssets = levelSurfaces[i];
                // Generated atlas receivers need full native VT requests. Otherwise
                // ManagedBatchSystem's alpha-test fallback caps requests at 8 texels;
                // empty atlas space can then erase opaque small charts in coarse mips.
                // Persist the native flag so cold loads work without this mod as well.
                prefab.manualVTRequired = level.Source.manualVTRequired ||
                    (level.HasRoad && levelSurfaces[i].Any(surface => surface.isVTMaterial));
                prefab.bounds = renderBounds[i];
                prefab.vertexCount = levelModels[i].Sum(model => model.vertexCount);
                prefab.indexCount = levelModels[i].Sum(model => model.indexCount);
                prefab.meshCount = levelModels[i].Length;
                // The temporary Geometry wrapper only reads the model for this calculation.
                prefab.surfaceArea = new Geometry(levelModels[i]).CalcSurfaceArea();
            }
            for (var i = 0; i < levelModels.Count; i++)
            {
                await GenerationWork.Checkpoint("native render publication model " + i);
                BridgeLodSources.BindOwned(prefabs[i], indices, prefabs, (i / levels.Count) * levels.Count);
            }

            for (var i = 0; i < levelModels.Count; i++)
            {
                await GenerationWork.Checkpoint("native render publication model " + i);
                if (preview != null)
                {
                    prefabs[i].hideFlags = HideFlags.HideAndDontSave;
                    if (!preview.Capture(prefabs[i], levelModels[i], levelSurfaces[i]))
                    { error = $"Could not capture moving road LOD {i} preview geometry."; return false; }
                    continue;
                }
                var asset = AssetDatabase.user.AddAsset(
                    BridgeBuilder.Runtime.BridgePrefabPersistence.ResourcePath(prefabs[i].name, "Geometry"),
                    new Geometry(levelModels[i]));
                assets.Add(asset);
                // AddAsset copies model buffers into native asset data (CreateDataFromGeometry).
                // The input importer models remain ours to dispose in both preview and save paths.
                prefabs[i].geometryAsset = asset;
                asset.Save();
                asset.Unload();
            }
            created = prefabs.ToArray();

            // The release pass can still roll back this graph.
            success = true;
        }
        catch (OperationCanceledException){throw;}
        catch (Exception exception)
        {
            BridgeCreationDiagnostics.Capture(exception);
            error = $"Moving road assembly failed: style={styleId}; nativeNetwork={nativeNetworkGraph}; {exception.GetType().Name}: {exception.Message}";
            return false;
        }
        finally
        {
            timing?.Stage("dispose", -1);
            Exception? releaseError = null;
            int releaseFailures = 0;
            foreach (var model in models)
            {
                try { model.Dispose(); }
                catch (Exception exception)
                {
                    BridgeCreationDiagnostics.Capture(exception);
                    releaseError ??= exception;
                    releaseFailures++;
                }
            }
            if (releaseError != null)
            {
                var stage = $"Moving model release failed: graph={name}; failures={releaseFailures}. Rolling back.";
                if (success)
                {
                    success = false;
                    error = stage + " " + CS2Mods.Shared.Infrastructure.ExportReport.Reason(releaseError);
                }
                else Mod.Log.Warn(releaseError, stage);
            }
            if (!success)
            {
                created = Array.Empty<RenderPrefab>();
                Exception? assetError = null, prefabError = null;
                string? refused = null;
                int assetFailures = 0, prefabFailures = 0, refusals = 0;
                foreach (var asset in assets)
                {
                    // Delete only resources allocated by this failed call, including converted
                    // lane surfaces. Original materials/textures and existing assets are untouched.
                    try
                    {
                        if (MovableAssetOwnership.Matches(asset.path, owner, preview)
                            && (preview == null || ReferenceEquals(asset.database, preview.NativeAssets)))
                            asset.database.DeleteAsset(asset);
                        else { refused ??= asset.path; refusals++; }
                    }
                    catch (Exception exception)
                    {
                        BridgeCreationDiagnostics.Capture(exception);
                        assetError ??= exception;
                        assetFailures++;
                    }
                }
                foreach (var prefab in prefabs)
                {
                    try
                    {
                        foreach (var component in prefab.components)
                            if (component != null) UnityEngine.Object.DestroyImmediate(component);
                        UnityEngine.Object.DestroyImmediate(prefab);
                    }
                    catch (Exception exception)
                    {
                        BridgeCreationDiagnostics.Capture(exception);
                        prefabError ??= exception;
                        prefabFailures++;
                    }
                }
                if (refusals != 0)
                    Mod.Log.Warn($"Moving resource rollback skipped {refusals} unowned path(s): graph={name}; first={refused}.");
                if (assetError != null)
                    Mod.Log.Warn(assetError, $"Moving resource rollback failed: graph={name}; failures={assetFailures}.");
                if (prefabError != null)
                    Mod.Log.Warn(prefabError, $"Moving prefab rollback failed: graph={name}; failures={prefabFailures}.");
            }
            timing?.Finish(success);
        }
        return success;
        }
        finally { result.Created=created;result.Error=error; }
    }

    // Native MeshSystem interprets RenderPrefab.meshCount as the number of material
    // draw batches. Match the native importer: one geometry model per material slot.
    // A multi-submesh road model would count as one and hide the remaining surfaces.
    private static ModelImporter.Model[] BuildMaterialMeshes(string name,
        IReadOnlyList<MovableRoadGeometry.BoundTriangle> triangles, SurfaceAsset[] surfaces,
        int boneCount, List<ModelImporter.Model> owned, out SurfaceAsset[] usedSurfaces, MovableAssemblyTiming? timing = null, uint[]? encoded = null)
    {
        var meshes = new List<ModelImporter.Model>();
        var materials = new List<SurfaceAsset>();
        var canonical = MovableMaterialSlots.Canonical(surfaces, triangles.Select(t => t.Geometry.Material));
        foreach (var group in Enumerable.Range(0,triangles.Count).GroupBy(index => canonical[triangles[index].Geometry.Material]).OrderBy(g => g.Key))
        {
            var selected = group.Select(index => triangles[index]).Select(t => new MovableRoadGeometry.BoundTriangle(
                new MovableRoadGeometry.Triangle(t.Geometry.A, t.Geometry.B, t.Geometry.C,
                    0, t.Geometry.Occurrence, t.Geometry.SourceTriangle), t.Bone)).ToArray();
            long encodingStart = timing == null ? 0 : System.Diagnostics.Stopwatch.GetTimestamp();
            ModelImporter.Model? mesh;
            try
            {
                string? error;
                bool built;
                if(encoded==null)built=MovableRoadModel.TryBuild(name+" Material "+group.Key,selected,1,boneCount,out mesh,out error);
                else
                {
                    var packed=new uint[checked(selected.Length*33)];var destination=0;
                    foreach(var index in group){Array.Copy(encoded,index*33,packed,destination,33);destination+=33;}
                    built=MovableRoadModel.TryBuildPacked(name+" Material "+group.Key,selected,1,boneCount,packed,out mesh,out error);
                }
                if(!built)throw new InvalidOperationException(error);
            }
            finally { if (timing != null) timing.Current.Encoding += System.Diagnostics.Stopwatch.GetTimestamp() - encodingStart; }
            owned.Add(mesh!);
            meshes.Add(mesh!);
            materials.Add(surfaces[group.Key]);
        }
        usedSurfaces = materials.ToArray();
        return meshes.ToArray();
    }

    private static bool BalanceAppearanceBatches(List<ModelImporter.Model[]> levels,
        List<SurfaceAsset[]> materials, List<ModelImporter.Model> owned)
    {
        var target=MovableMaterialSlots.MinimumLodSlots(levels.Select(level=>level.Length).ToArray());
        bool changed=false;
        for(int lod=0;lod<levels.Count;lod++)
        {
            if(levels[lod].Length>=target)continue;
            var models=levels[lod].ToList();var surfaces=materials[lod].ToList();
            while(models.Count<target)
            {
                int slot=Enumerable.Range(0,models.Count).OrderByDescending(i=>models[i].indexCount).First();
                var source=models[slot];
                int split=(source.indexCount/6)*3;
                ModelImporter.Model Slice(int start,int count)
                {
                    var attributes=new List<ModelImporter.Model.VertexData>();NativeArray<int> indices=default;
                    try
                    {
                        foreach(var a in source)attributes.Add(new ModelImporter.Model.VertexData(a.attribute,a.format,a.dimension,
                            new NativeArray<byte>(a.data,Allocator.Persistent),a.isPacked));
                        indices=new NativeArray<int>(source.indices.GetSubArray(start,count),Allocator.Persistent);
                        var submesh=source.subMeshes[0];submesh.indexStart=0;submesh.indexCount=count;
                        var result=new ModelImporter.Model(source.name+" Batch "+owned.Count,source.transform,source.vertexCount,
                            indices,attributes.ToArray(),new[]{submesh},source.rootBoneIndex,source.bones);
                        owned.Add(result);return result;
                    }
                    catch {if(indices.IsCreated)indices.Dispose();foreach(var a in attributes)a.Dispose();throw;}
                }
                models[slot]=Slice(0,split);models.Insert(slot+1,Slice(split,source.indexCount-split));
                surfaces.Insert(slot+1,surfaces[slot]);changed=true;
            }
            levels[lod]=models.ToArray();materials[lod]=surfaces.ToArray();
        }
        return changed;
    }

    private static void Include(ref Bounds3 bounds, Vector3 position)
    {
        bounds.min = math.min(bounds.min, (float3)position);
        bounds.max = math.max(bounds.max, (float3)position);
    }
}
