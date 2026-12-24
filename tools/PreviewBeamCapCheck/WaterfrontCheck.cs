using System.Text.Json;
using Unity.Mathematics;
using Profile = BridgeBuilder.Runtime.BridgePreviewBeamProfile;

internal static class WaterfrontCheck
{
    private record Source(string Name, float[][] Edges, float Depth);

    internal static void Run(string path)
    {
        BottomCheck.Run();
        var rows = JsonSerializer.Deserialize<Source[]>(File.ReadAllText(path))!;
        if (rows.Length != 8) throw new Exception("Expected both ends of four native profiles.");
        foreach (var group in rows.GroupBy(r => r.Name))
        foreach (var width in new[] { 8f, 15f, 22.5f, 32f, 48f })
        {
            var ends = new List<Profile.Strip>();
            foreach (var row in group)
            {
                var dam = row.Name.StartsWith("Hydroelectric");
                var walls = new List<Profile.Edge>();
                foreach (var edge in row.Edges)
                foreach (int side in dam ? new[] { 1 } : new[] { -1, 1 })
                {
                    float2 Point(float x, float y) => new(y, dam
                        ? -(x + Math.Sign(x) * (width-15)/2) : -side * (x + width/2 + 1));
                    walls.Add(new(Point(edge[0], edge[1]), Point(edge[2], edge[3]), default, default, 0, 0));
                }
                var strips = Profile.Waterfront(walls);
                if (strips.Length == 0 || Math.Abs(strips[0].A.x + row.Depth) > .001f
                    || Math.Abs(strips[^1].B.x) > .001f) throw new Exception("Open end " + row.Name);
                if (dam)
                {
                    float station = ends.Count == 0 ? 0 : 192;
                    if (!Profile.Covers(strips, new float3(0,-10,station), station)
                        || Profile.Covers(strips, new float3(0,-10,station+1), station)
                        || Profile.Covers(strips, new float3(0,1,station), station)
                        || Profile.Covers(strips, new float3(width+20,-10,station), station))
                        throw new Exception("Dam cut coverage");
                    foreach (float outside in new[] { -width/2-8.5f, width/2+18.41f })
                    {
                        var bank = Profile.Footing(strips, outside);
                        if (bank.Length != strips.Length) throw new Exception("Incomplete footing");
                        for (int i = 0; i < bank.Length; i++)
                        {
                            CheckTriangles(bank[i], true);
                            CheckTriangles(bank[i], false);
                            if (outside < 0
                                ? !bank[i].A.Equals(strips[i].D) || !bank[i].B.Equals(strips[i].C)
                                : !bank[i].C.Equals(strips[i].B) || !bank[i].D.Equals(strips[i].A))
                                throw new Exception("Dam footing seam");
                        }
                    }
                }
                var previous = -row.Depth;
                foreach (var strip in strips)
                {
                    if (Math.Abs(strip.A.x - previous) > .001f) throw new Exception("Vertical gap");
                    previous = strip.B.x;
                    CheckTriangles(strip, ends.Count == 0);
                }
                ends.Add(strips[0]);
            }
            if (ends.Count != 2) throw new Exception("Endpoint count");
            var floor = Profile.Floor(ends[0], ends[1], 0, 120);
            CheckTriangles(floor, false);
            if (floor.A.x != -ends[0].D.y || floor.C.x != -ends[1].A.y) throw new Exception("Floor seam");
            Console.WriteLine($"PASS {group.Key} {width} m, both ends and floor");
        }
    }

    private static void CheckTriangles(Profile.Strip strip, bool reverse)
    {
        var points = new[] {strip.A, strip.B, strip.C, strip.D};
        var indices = strip.Indices(reverse).ToArray();
        if (indices.Length != 6) throw new Exception("Unfilled strip");
        for (int i = 0; i < indices.Length; i += 3)
        {
            var a = points[indices[i]];
            var b = points[indices[i+1]] - a;
            var c = points[indices[i+2]] - a;
            if (!((b.x*c.y - b.y*c.x) * (reverse ? -1 : 1) > 0)) throw new Exception("Winding");
        }
    }
}
