using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace BridgeBuilder.Bridges;

internal static partial class BridgeSvgFactory
{
    private sealed partial class StructureFactory
    {
        // Only digest-bound original RGBA icons enter this path. Read them into
        // transient color regions and trace closed boundaries including holes.
        // No encoded raster, external reference or converted source file survives.
        // ARGB pixels with a one-pixel transparent border, before palette reduction.
        private int[] DecodePng(byte[] source, out int width, out int height)
        {
            int Read(int at) => BinaryPrimitives.ReadInt32BigEndian(source.AsSpan(at,4));
            width=Read(16);
            height=Read(20);
            if(source[24]!=8 || source[25]!=6 || source[28]!=0)
                throw new InvalidDataException("Unsupported PNG prototype encoding.");
            using var data=new MemoryStream();
            for(int offset=8;offset<source.Length;)
            {
                int length=Read(offset);
                if(Read(offset+4)==0x49444154) data.Write(source,offset+8,length);
                offset+=12+length;
            }
            data.Position=2; // DeflateStream consumes the deflate payload after the zlib header.
            using var decoder=new DeflateStream(data,CompressionMode.Decompress);
            var row=new byte[4*width];
            var previous=new byte[row.Length];
            int stride=width+2;
            var pixels=new int[stride*(height+2)];
            for(int y=1;y<=height;y++)
            {
                int kind=decoder.ReadByte();
                for(int pos=0;pos<row.Length;)
                {
                    int count=decoder.Read(row,pos,row.Length-pos);
                    if(count==0) throw new EndOfStreamException("Incomplete PNG scanline.");
                    pos+=count;
                }
                for(int i=0;i<row.Length;i++)
                {
                    int a=i>=4?row[i-4]:0, b=previous[i], c=i>=4?previous[i-4]:0;
                    int predict=kind switch {
                        0=>0,1=>a,2=>b,3=>(a+b)/2,4=>Paeth(a,b,c),
                        _=>throw new InvalidDataException("Invalid PNG filter.")
                    };
                    row[i]=unchecked((byte)(row[i]+predict));
                }
                for(int x=0;x<width;x++)
                {
                    int pos=4*x;
                    pixels[y*stride+x+1]=(row[pos+3]<<24)|(row[pos]<<16)|(row[pos+1]<<8)|row[pos+2];
                }
                (previous,row)=(row,previous);
            }

            // Remove any mapped source badges before palette reduction.
            foreach(var polygon in exclusions)
            {
                var crossings=new List<double>();
                for(int rowIndex=0;rowIndex<height;rowIndex++)
                {
                    double v=rowIndex+0.5;
                    crossings.Clear();
                    for(int i=0,j=polygon.Length-2;i<polygon.Length;j=i,i+=2)
                    {
                        double y0=polygon[j+1],y1=polygon[i+1];
                        if((y0>v)==(y1>v)) continue;
                        crossings.Add(polygon[j]+(polygon[i]-polygon[j])*(v-y0)/(y1-y0));
                    }
                    crossings.Sort();
                    for(int i=0;i<crossings.Count;i+=2)
                    {
                        int start=Math.Max(0,(int)Math.Ceiling(crossings[i]-0.5));
                        int end=Math.Min(width,(int)Math.Ceiling(crossings[i+1]-0.5));
                        if(end<=start) continue;
                        int first=(rowIndex+1)*stride+1+start;
                        Array.Clear(pixels,first,end-start);
                    }
                }
            }
            return pixels;
        }

        private string[] BuildPng(byte[] source)
        {
            var pixels=DecodePng(source,out int width,out int height);
            return TracePng(pixels,width,height,false);
        }

        private string[] TracePng(int[] pixels,int width,int height,bool fixedPosition)
        {
            right=width;bottom=height;
            inset=Math.Max(width,height)/64.0;
            // A coverage-weighted palette removes antialiasing slivers. Keep at
            // least two samples per 64px target pixel, including elongated views.
            int step=Math.Max(1,Math.Max(width,height)/128);
            int sourceWidth=width, sourceHeight=height;
            pixels=Regions(pixels,width,height,step);
            width=(width+step-1)/step;
            height=(height+step-1)/step;
            int stride=width+2;
            // Each boundary edge keeps its solid region on its right. A corner
            // touching another region at one vertex may have more than one exit.
            var edges=new SortedDictionary<int,Dictionary<int,Stack<int>>>();
            for(int y=1;y<=height;y++)
            for(int x=1;x<=width;x++)
            {
                int p=y*stride+x, color=pixels[p];
                if(color==0) continue;
                void Edge(int neighbor,int start,int end)
                {
                    if(pixels[neighbor]==color) return;
                    if(!edges.TryGetValue(color,out var group))
                        edges.Add(color,group=new Dictionary<int,Stack<int>>());
                    if(!group.TryGetValue(start,out var list)) group.Add(start,list=new Stack<int>());
                    list.Push(end);
                }
                Edge(p-stride,p,p+1);
                Edge(p+1,p+1,p+stride+1);
                Edge(p+stride,p+stride+1,p+stride);
                Edge(p-1,p+stride,p);
            }
            var packed=new double[6*pixels.Length];
            var displaced=new double[3*pixels.Length];
            foreach(var group in edges.Values)
            foreach(int v in group.Keys)
            {
                int x=Math.Min(sourceWidth,(v%stride-1)*step),y=Math.Min(sourceHeight,(v/stride-1)*step);
                var deck=Nearest(x,y);
                double k=fixedPosition ? 0 : deck.Lateral(x,y);
                packed[3*v]=x;packed[3*v+1]=y;
                (packed[displaced.Length+3*v],packed[displaced.Length+3*v+1])=deck.Shift(x,y,k);
            }
            if(!fixedPosition) BindContourRuns(pixels,stride,width,height,packed);
            ProjectedIcon.Displace(packed,0,displaced.Length,1,displaced);
            var svg=new StringBuilder();
            foreach(var region in edges)
            {
                int color=region.Key;
                svg.Append("<path fill=\"#").Append((color&0xffffff).ToString("x6",CultureInfo.InvariantCulture))
                    .Append("\" fill-rule=\"evenodd\" opacity=\"").Append(Number(((uint)color>>24)/255.0)).Append("\" d=\"");
                var outgoing=region.Value;
                foreach(var item in outgoing)
                while(item.Value.Count>0)
                {
                    int first=item.Key, q=first, last=0;
                    var outline=new List<int>();
                    do
                    {
                        int next=outgoing[q].Pop();
                        if(next-q!=last) outline.Add(q);
                        last=next-q;
                        q=next;
                    } while(q!=first);
                    char command='M';
                    foreach(int v in outline)
                    {
                        double u=displaced[3*v],w=displaced[3*v+1];
                        Include(u,w);
                        svg.Append(command).Append(u.ToString("0.##",CultureInfo.InvariantCulture))
                            .Append(' ').Append(w.ToString("0.##",CultureInfo.InvariantCulture));
                        command=' ';
                    }
                    svg.Append('Z');
                }
                svg.Append("\"/>");
            }
            return new[]{svg.ToString()};
        }

        // Vertical color boundaries share grid vertices on the two adjoining
        // regions. Keep a continuous run together, ignoring short raster steps.
        private void BindContourRuns(int[] pixels,int stride,int width,int height,double[] packed)
        {
            int baseIndex=3*pixels.Length;
            for(int x=1;x<=width+1;x++)
            {
                int start=0;
                for(int y=1;y<=height+1;y++)
                {
                    int v=y*stride+x;
                    if(pixels[v-1]!=pixels[v])
                    {
                        if(start==0)start=v;
                        continue;
                    }
                    if(start==0)continue;
                    if(v-start>=4*stride)
                    {
                        double u=packed[3*start],topY=packed[3*start+1],bottomY=packed[3*v+1];
                        int seat=Nearest(u,topY).DistanceSquared(u,topY)<=
                            Nearest(u,bottomY).DistanceSquared(u,bottomY)?start:v;
                        for(int i=start;i<=v;i+=stride)
                        {
                            packed[baseIndex+3*i]=packed[baseIndex+3*seat];
                            packed[baseIndex+3*i+1]=packed[baseIndex+3*seat+1];
                        }
                    }
                    start=0;
                }
            }
        }

        private static int[] Regions(int[] rgba,int width,int height,int step)
        {
            int stride=(width+step-1)/step+2;
            var result=new int[stride*((height+step-1)/step+2)];
            for(int y=0;y<height;y+=step)
            for(int x=0;x<width;x+=step)
            {
                int alpha=0,red=0,green=0,blue=0;
                for(int j=y;j<Math.Min(y+step,height);j++)
                for(int i=x;i<Math.Min(x+step,width);i++)
                {
                    int color=rgba[(j+1)*(width+2)+i+1],a=(color>>24)&255;
                    alpha+=a;
                    red+=((color>>16)&255)*a;
                    green+=((color>>8)&255)*a;
                    blue+=(color&255)*a;
                }
                int opacity=alpha/(step*step);
                if(opacity<48) continue;
                int Channel(int n)=>Math.Min(255,(n/alpha+8)/16*16);
                result[(y/step+1)*stride+x/step+1]=((opacity<160?128:255)<<24)
                    |(Channel(red)<<16)|(Channel(green)<<8)|Channel(blue);
            }
            return result;
        }

        private static int Paeth(int a,int b,int c)
        {
            int p=a+b-c, da=Math.Abs(p-a), db=Math.Abs(p-b), dc=Math.Abs(p-c);
            return da<=db&&da<=dc?a:db<=dc?b:c;
        }
    }
}
