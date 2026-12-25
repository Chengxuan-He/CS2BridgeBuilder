using System;
using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using static BridgeBuilder.Bridges.RoadIconFactory;

namespace BridgeBuilder.Bridges;

internal static partial class BridgeSvgFactory
{
    private sealed partial class StructureFactory
    {
        [Flags] private enum Options : uint
        {
            FitDeck=1, Panels=2, NativeMarks=4, NoFloor=8, Separate=16, LightBed=32,
            Program=64, RoadLimits=128, CenterFrame=256, AlternateWidth=512
        }
        private readonly Options options;
        private readonly double spacing=2.7;
        private readonly double[]? limits,center;
        private readonly HardcodedNumbers? projection;
        private readonly ProjectedIcon.StructureFactory? projected;
        private readonly (string Svg,double[][] Faces)[]? projectedPaths;
        private readonly double[]? program;
        private readonly int programStart;

        internal RailArt Rails(byte[] source)
        {
            int extent=projection==null && source[0]==137
                ? Math.Max(BinaryPrimitives.ReadInt32BigEndian(source.AsSpan(16,4)),
                    BinaryPrimitives.ReadInt32BigEndian(source.AsSpan(20,4))) : 64;
            return new RailArt(extent,spacing,(options&Options.Separate)!=0,(options&Options.LightBed)!=0);
        }

        internal string[] Build(byte[] source)
        {
            if(projected!=null)
            {
                var points=projected.Generate(projectedPaths!).Points;
                left=top=double.PositiveInfinity;
                right=bottom=double.NegativeInfinity;
                if(center!=null)
                {
                    inset=center[3];
                    left=center[0]-center[2];right=center[0]+center[2];
                    top=center[1]-center[2];bottom=center[1]+center[2];
                }
                for(int i=0;i<points.Length;i+=3)Include(points[i],points[i+1]);
                return new[]{(options&Options.Panels)!=0 ? Panels(source,points,projection!) : "", ""};
            }
            if(program!=null)return DrawProgram(source,program,programStart);
            var layers=BuildVectors(source);
            if((options&Options.FitDeck)!=0)
            {
                var p=Decks[0].Original;
                inset=p[0];
                left=top=0;
                right=bottom=p[4]+inset;
            }
            return layers;
        }

        // Palette, optional contour window and path commands are compiled from
        // measured landmarks. Every coordinate binds to a specified deck.
        private string[] DrawProgram(byte[] source,double[] data,int cursor)
        {
            int Next()=>(int)data[cursor++];
            var pixels=DecodePng(source,out int width,out int height);
            var colors=new string[Next()];
            for(int i=0;i<colors.Length;i++)
            {
                int x=Next(),y=Next();
                colors[i]="#"+(pixels[(y+1)*(width+2)+x+1]&0xffffff).ToString("x6",CultureInfo.InvariantCulture);
            }
            inset=data[cursor++];
            string background="";
            if(Next()!=0)
            {
                int outer=cursor, size=Next();
                cursor+=size;
                int hole=cursor;
                size=Next();
                cursor+=size;
                bool Inside(int index,double x,double y)
                {
                    bool hit=false;
                    int start=index+1,end=start+(int)data[index];
                    for(int i=start,j=end-2;i<end;j=i,i+=2)
                    {
                        double a=data[i+1],b=data[j+1];
                        if((a>y)!=(b>y) && x<data[i]+(data[j]-data[i])*(y-a)/(b-a))hit=!hit;
                    }
                    return hit;
                }
                for(int y=0;y<height;y++)
                for(int x=0;x<width;x++)
                    if(!Inside(outer,x+.5,y+.5)||Inside(hole,x+.5,y+.5))
                        pixels[(y+1)*(width+2)+x+1]=0;
                background=TracePng(pixels,width,height,true)[0];
            }
            else
            {
                left=top=double.PositiveInfinity;
                right=bottom=double.NegativeInfinity;
            }

            (double X,double Y) Point()
            {
                var deck=Decks[Next()];
                double k=data[cursor++],x=data[cursor++],y=data[cursor++];
                int anchor=Next();
                var c=deck.Corners;
                if(anchor>=0 && anchor<4)return (c[3*anchor]+x,c[3*anchor+1]+y);
                if(anchor==4 || anchor==5)
                {
                    // A measured longitudinal station plus vertical offset.
                    int a=anchor==4?0:3,b=anchor==4?1:2;
                    var p=deck.Original;
                    double t=(x-p[2*a])/(p[2*b]-p[2*a]);
                    return (c[3*a]+t*(c[3*b]-c[3*a]),c[3*a+1]+t*(c[3*b+1]-c[3*a+1])-y);
                }
                var shift=deck.Shift(x,y,k);
                x+=shift.X;y+=shift.Y;
                if(anchor==6){x+=data[cursor++];y+=data[cursor++];}
                return (x,y);
            }
            const string round="stroke-linejoin=\"round\" stroke-linecap=\"round\" ";
            var layers=new string[Next()];
            for(int i=0;i<layers.Length;i++)
            {
                var layer=new StringBuilder(i==0?background:"");
                for(int n=Next();n>0;n--)
                {
                    string color=colors[Next()];
                    double stroke=data[cursor++];
                    bool close=Next()!=0,roundFirst=Next()!=0;
                    double radius=data[cursor++];
                    int count=Next();
                    if(radius>0)
                    {
                        cursor++;
                        var (x,y)=Point();
                        Include(x-radius,y-radius);Include(x+radius,y+radius);
                        layer.Append("<circle cx=\"").Append(Number(x)).Append("\" cy=\"").Append(Number(y))
                            .Append("\" r=\"").Append(Number(radius)).Append("\" fill=\"").Append(color).Append("\"/>");
                        continue;
                    }
                    layer.Append("<path ");
                    if(roundFirst)layer.Append(round);
                    if(stroke>0)
                        layer.Append("fill=\"none\" ").Append(roundFirst?"":round).Append("stroke=\"").Append(color)
                            .Append("\" stroke-width=\"").Append(Number(stroke)).Append('"');
                    else layer.Append("fill=\"").Append(color).Append('"');
                    layer.Append(" d=\"");
                    for(int j=0;j<count;j++)
                    {
                        char command=(char)Next();
                        var (x,y)=Point();
                        Include(x,y);
                        layer.Append(command).Append(Number(x)).Append(' ').Append(Number(y));
                    }
                    if(close)layer.Append('Z');
                    layer.Append("\"/>");
                }
                layers[i]=layer.ToString();
            }
            return layers;
        }
    }
}
