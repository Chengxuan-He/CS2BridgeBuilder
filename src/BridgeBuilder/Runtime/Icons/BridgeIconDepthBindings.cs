using System;
using System.Collections.Generic;

namespace BridgeBuilder.Bridges;

internal static partial class BridgeSvgFactory
{
    private sealed partial class StructureFactory
    {
        private readonly Dictionary<int,double[][]> depthFaces=new();
        private readonly Dictionary<int,double[][]> fasciaFaces=new();
        private readonly double depthError;

        // Only reviewed span bindings have measured signed transverse edges.
        // Read the displaced UV directly from the road factory's input. Its
        // third coordinate stores lateral position, never the view depth.
        private static double[][] SpanFaces(Deck deck,double width,double[] data,int offset)
        {
            var d=new double[4];
            ProjectedIcon.Displace(data,offset,offset+4,(deck.IconWidth-width)/2,d);
            var p=deck.Corners;
            // Independently fitted end sections need not form one affine plane.
            return new[]
            {
                new[]{p[0],p[1],d[0], p[3],p[4],d[1], p[6],p[7],d[2]},
                new[]{p[0],p[1],d[0], p[6],p[7],d[2], p[9],p[10],d[3]}
            };
        }

        private void BindDepth(DepthScene scene,int slot,string layer,int[] roadIndices,string[] roads)
        {
            if(projectedPaths!=null)
            {
                if(slot<0)return;
                int cut=ProjectedIcon.Pavement(projection!);
                for(int i=slot==0?0:cut;i<(slot==0?cut:projectedPaths.Length);i++)
                {
                    var fragment=projectedPaths[i];
                    if(fragment.Svg!=null)scene.Add(fragment.Svg,fragment.Faces);
                }
                if(layer.Length!=0)scene.Add(layer);
                foreach(int index in roadIndices)
                {
                    var p=surfaces[index].Corners;
                    scene.AddRoad(roads[index],
                        new[]{p[0],p[1],p[2],p[3],p[4],p[5],p[6],p[7],p[8]},
                        new[]{p[0],p[1],p[2],p[6],p[7],p[8],p[9],p[10],p[11]});
                }
                return;
            }
            // At a reviewed shared slot the support and its replacement paint
            // move together. A separately indexed fascia keeps its source slot
            // and uses the same span's footprint for precedence constraints.
            if(roadIndices.Length==1&&depthFaces.TryGetValue(roadIndices[0],out var faces))
            {
                scene.AddCalibratedRoad(layer+roads[roadIndices[0]],depthError,faces);
                return;
            }
            if(fasciaFaces.TryGetValue(slot,out var support))
                scene.AddCalibrated(layer,depthError,support);
            else
                scene.Add(layer);
            foreach(int i in roadIndices) scene.AddRoad(roads[i]);
        }
    }
}
