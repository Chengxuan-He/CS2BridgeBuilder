using BridgeBuilder.Runtime;
using Unity.Mathematics;

internal static class BottomCheck
{
    internal static void Run()
    {
        var ends = new BridgePreviewEnds(new[] {0,0,0,1,2,0});
        if (ends.Start.Free || !ends.End.Free || !ends.Reverse().Start.Free ||
            ends.Reverse().End.Closure != PreviewClosure.Beam) throw new Exception("Reversed endpoints");

        foreach (var x in new[] { 0f, 1f, 2f })
        foreach (var z in new[] { 0f, 1f, 100f })
        {
            var w = BridgePreviewBottom.Weights(new(x,0,z), new(2,0,0), new(0,0,0), new(0,1,0));
            if (!math.all(w >= 0) || math.abs(math.csum(w)-1) > 1e-6f || (z == 0 && w.x != x/2))
                throw new Exception("Atlas extrapolation or reversed rim");
        }
        var builder = new BridgePreviewBottom.Builder();
        void Box(float x, float z, float h, float width, bool closed=false, int sides=4)
        {
            var p = new[] {new float3(x,h,z), new float3(x+width,h,z),
                new float3(x+width,h,z+width), new float3(x,h,z+width)};
            for (int i=0; i<sides; i++)
            {
                var a=p[i]; var b=p[(i+1)%4]; var up=new float3(0,1,0);
                builder.Add(new[]{a,b,b+up,a+up},new[]{0,1,2,2,3,0},i);
            }
            if (closed) builder.Add(p,new[]{0,1,2,2,3,0},0);
        }
        Box(0,0,-30,4);
        Box(1,1,-30,2);
        Box(6,0,-30,1);
        Box(8,0,-30,2,true);
        Box(11,0,-30,2,false,3);
        Box(0,0,-29,4,true);
        // A separate seat with unrelated vertices covers only half the foot.
        builder.Seat(new(5,-30,-1),new(6.5f,-30,-1),new(6.5f,-30,2));
        builder.Seat(new(5,-30,-1),new(6.5f,-30,2),new(5,-30,2));
        var faces=builder.Finish();
        float area=0;
        foreach (var f in faces)
        {
            if (f.Third != 2 || f.Vertex != 0 || f.Next != 1) throw new Exception("Lost wall triangle");
            var normal=math.cross(f.B-f.A,f.C-f.A);
            if (normal.y>=0 || f.A.y!=-30 || f.A.x>7) throw new Exception("Bottom winding or overlap");
            area+=-normal.y*.5f;
        }
        if (Math.Abs(area-12.5f)>.001f) throw new Exception("Bottom area "+area);
        Console.WriteLine("PASS reversed ends, isolated feet, hole, open chain, seam, partial seat and existing bottom");
    }
}
