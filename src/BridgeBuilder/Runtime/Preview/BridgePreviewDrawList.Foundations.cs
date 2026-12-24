using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using BridgeBuilder.Bridges;
using UnityEngine;
using Profile = BridgeBuilder.Runtime.BridgePreviewBeamProfile;

namespace BridgeBuilder.Runtime;

internal sealed partial class BridgePreviewDrawList
{
    private static void RemoveCoveredFaces(Mesh mesh, MovableCompositionDeformation deformation,
        DeckSurfaces ends, bool first)
    {
        var profile = first ? ends.StartProfile : ends.EndProfile;
        if (profile.Length == 0) return;
        var station = first ? ends.Start : ends.End;
        var positions = mesh.vertices;
        var selectors = mesh.colors32;
        var covered = new bool[positions.Length];
        for (int i = 0; i < positions.Length; i++)
        {
            var p = deformation.Evaluate(positions[i], Vector3.up, new Vector4(1,0,0,1),
                Vector4.zero, selectors[i]).Position;
            covered[i] = Profile.Covers(profile, p, station);
        }
        // This is the private composed mesh. Never edit donor meshes or shift
        // the end plane beyond the course to hide z-fighting.
        for (int slot = 0; slot < mesh.subMeshCount; slot++)
        {
            var indices = mesh.GetIndices(slot);
            int keep = 0;
            for (int t = 0; t < indices.Length; t += 3)
            {
                if (covered[indices[t]] && covered[indices[t+1]] && covered[indices[t+2]]) continue;
                indices[keep++] = indices[t];
                indices[keep++] = indices[t+1];
                indices[keep++] = indices[t+2];
            }
            if (keep != indices.Length)
                mesh.SetIndices(indices, 0, keep, MeshTopology.Triangles, slot, false);
        }
    }

    private readonly List<Func<Task>> _closures = new();
    private readonly List<Action> _bottoms = new();
    private readonly List<Draw> _supportDraws = new();
    private readonly List<(DeckSurfaces? Receiver, List<Draw> Parts)> _buildings = new();
    internal DeckSurfaces? Receiver { get; set; }

    internal async Task CompleteGeometryAsync()
    {
        foreach (var close in _closures)
        {
            await GenerationWork.Checkpoint("preview transverse closure");
            await close();
        }
        _closures.Clear();
        foreach (var building in _buildings)
        {
            await GenerationWork.Checkpoint("preview fixed building contacts");
            AddFoundations(building.Parts, building.Receiver);
        }
        _buildings.Clear();
        foreach (var close in _bottoms) close();
        _bottoms.Clear();
        await CloseSupportsAsync();
        _supportDraws.Clear();
    }

    private readonly List<(Vector3 A, Vector3 B, Vector3 C)> _seats = new();

    private void RegisterSeat(Matrix4x4 deck, float left, float right, float height, float near, float far)
    {
        var a = deck.MultiplyPoint3x4(new Vector3(left,height,near));
        var b = deck.MultiplyPoint3x4(new Vector3(right,height,near));
        var c = deck.MultiplyPoint3x4(new Vector3(right,height,far));
        var d = deck.MultiplyPoint3x4(new Vector3(left,height,far));
        _seats.Add((a,b,c));
        _seats.Add((a,c,d));
    }

    private void FitDeckPads(List<Draw> parts, DeckSurfaces deck)
    {
        // Only a flat, rectangular grade pad entirely over a measured beam can
        // supply a plinth. Piles, overhangs, gaps and interrupted spans stay open.
        if (deck.Beam.Length == 0) return;
        var inverse = deck.Deck.inverse;
        var contacts = new HashSet<Vector3>();
        foreach (var part in parts)
        {
            var matrix = inverse * part.Transform;
            var vertices = part.Mesh.vertices;
            foreach (var index in part.Mesh.GetIndices(part.SubMesh))
            {
                var v = vertices[index];
                var p = matrix.MultiplyPoint3x4(v);
                if (p.y <= 0) return;
                if (Math.Abs(v.y) <= .001f) contacts.Add(p);
            }
        }
        if (contacts.Count != 4) return;
        var low = contacts.Aggregate(Vector3.Min);
        var high = contacts.Aggregate(Vector3.Max);
        if (high.y-low.y > .001f || low.x >= high.x || low.z >= high.z ||
            contacts.Select(p => (p.x,p.z)).Distinct().Count() != 4 ||
            contacts.Any(p => (p.x != low.x && p.x != high.x) || (p.z != low.z && p.z != high.z)) ||
            !deck.Intervals.Any(span => span.Start <= low.z && span.End >= high.z)) return;
        foreach (var beam in deck.Beam.OrderByDescending(s => s.C.y))
        {
            float y = beam.C.y;
            if (beam.A.x > low.x || beam.B.x < high.x || Math.Abs(beam.D.y-y) > .001f ||
                y >= low.y-.001f) continue;
            var front = new Profile.Strip(new(low.x,y),new(high.x,y),new(high.x,low.y),new(low.x,low.y),beam.Source);
            var side = new Profile.Strip(new(y,low.z),new(low.y,low.z),new(low.y,high.z),new(y,high.z),beam.Source);
            Matrix4x4 At(float x,float h,float z) => deck.Deck * Matrix4x4.Translate(new Vector3(x,h,z));
            var rotate = Matrix4x4.Rotate(Quaternion.Euler(-90,0,0));
            var turn = Matrix4x4.Rotate(Quaternion.Euler(0,0,90));
            DrawCut(new[]{front},deck.BeamMaterials,At(0,0,low.z)*rotate,true);
            DrawCut(new[]{front},deck.BeamMaterials,At(0,0,high.z)*rotate,false);
            DrawCut(new[]{side},deck.BeamMaterials,At(low.x,0,0)*turn,true);
            DrawCut(new[]{side},deck.BeamMaterials,At(high.x,0,0)*turn,false);
            // The beam owns the lower contact. The open building base owns
            // neither an extra lid nor a second bottom over this footprint.
            RegisterSeat(deck.Deck,low.x,high.x,low.y,low.z,high.z);
            RegisterSeat(deck.Deck,low.x,high.x,y,low.z,high.z);
            return;
        }
    }

    private void AddFoundations(List<Draw> parts, DeckSurfaces? ends)
    {
        if (ends == null) return;
        var profile = ends.StartProfile.Length > 0 ? ends.StartProfile : ends.EndProfile;
        if (profile.Length == 0) { FitDeckPads(parts, ends); return; }
        var inverse = ends.Deck.inverse;
        Bounds? left = null, right = null;
        foreach (var part in parts)
        {
            var matrix = inverse * part.Transform;
            var vertices = part.Mesh.vertices;
            foreach (var index in part.Mesh.GetIndices(part.SubMesh))
            {
                var vertex = vertices[index];
                if (Math.Abs(vertex.y) > .001f) continue;
                var p = matrix.MultiplyPoint3x4(vertex);
                ref var bank = ref (p.x < 0 ? ref left : ref right);
                var bounds = bank ?? new Bounds(p, Vector3.zero);
                bounds.Encapsulate(p);
                bank = bounds;
            }
        }
        if (left.HasValue) DrawBank(left.Value.min.x, left.Value);
        if (right.HasValue) DrawBank(right.Value.max.x, right.Value);

        void DrawBank(float outside, Bounds bank)
        {
            float near = bank.min.z, far = bank.max.z;
            var section = Profile.Footing(profile, outside);
            if (section.Length == 0 || far <= near) return;
            var bottom = section[0];
            var top = section[section.Length-1];
            var materials = ends.WallMaterials;
            var uv = ends.ConcreteUv;
            var turn = Quaternion.Euler(0,0,90);
            Matrix4x4 End(float z) => ends.Deck * Matrix4x4.TRS(new Vector3(0,0,z),
                turn * Quaternion.Euler(-90,0,0), Vector3.one);
            DrawCut(section, materials, End(near), true, uv);
            DrawCut(section, materials, End(far), false, uv);
            var side = section.Select(s => new Profile.Strip(new(s.A.x,near), new(s.B.x,near),
                new(s.B.x,far), new(s.A.x,far), s.Source)).ToArray();
            DrawCut(side, materials, ends.Deck * Matrix4x4.TRS(new Vector3(outside,0,0), turn, Vector3.one), outside < 0, uv);
            _bottoms.Add(() => DrawCut(new[] { Profile.Floor(bottom, bottom, near, far) }, materials,
                ends.Deck * Matrix4x4.Translate(new Vector3(0,bottom.A.x,0)), false, uv));
            RegisterSeat(ends.Deck, -top.C.y,-top.B.y,top.B.x,near,far);
            var lid = new Profile.Strip(top.B, top.B, top.C, top.C, top.Source);
            DrawCut(new[] { Profile.Floor(lid, lid, near, far) }, materials,
                ends.Deck * Matrix4x4.Translate(new Vector3(0,top.B.x,0)), true, uv);
        }
    }
}
