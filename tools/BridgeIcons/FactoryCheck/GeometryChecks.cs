using static BridgeBuilder.Bridges.RoadIconFactory;

namespace BridgeBuilder.Bridges;

// Tests inspect numeric inputs before any SVG path or raster is produced.
// Only the blue template has source-bound XYZ. Other profiles retain source XY
// and signed side coordinates, never inferred depths for hidden geometry.
internal static partial class BridgeSvgFactory
{
    private static void RequireGeometry(bool valid,string message)
    {
        if(!valid) throw new InvalidDataException(message);
    }

    private static void Close(double a,double b,string label)
    {
        RequireGeometry(Math.Abs(a-b)<1e-8,$"{label}: {a} != {b}");
    }

    internal static void CheckLayout(Strip[] strips,double expected)
    {
        double x=-expected/2;
        foreach(var s in strips)
        {
            RequireGeometry(double.IsFinite(s.Width)&&s.Width>0,"Invalid strip width");
            x+=s.Width;
            RequireGeometry(x<=expected/2+1e-8,"Lane crosses envelope");
        }
        Close(x,expected/2,"Centered strip sum");
    }

    internal static readonly double[] WidthMatrix={1,4,10,13,24,33,48,64};

    private static void CheckPatch(double[] p,double width,int patch,double[] original)
    {
        RequireGeometry(p.All(double.IsFinite),"Invalid fitted corners");
        // The Jacobian of a bilinear patch is affine over the unit square.
        // Its four corner values must all have the same nonzero sign.
        double sign=(original[2]-original[0])*(original[7]-original[1])-
                    (original[3]-original[1])*(original[6]-original[0]);
        for(int i=0;i<4;i++)
        {
            int a=3*i,b=3*((i+1)%4),c=3*((i+3)%4);
            double cross=(p[b]-p[a])*(p[c+1]-p[a+1])-(p[b+1]-p[a+1])*(p[c]-p[a]);
            RequireGeometry(double.IsFinite(cross)&&Math.Abs(cross)>1e-8&&cross*sign>0,
                $"Degenerate, reversed or folded patch {patch}, corner {i}, width {width}");
        }
    }

    internal static int CheckSourceModel(string style,string hash,bool dual,(double Reference,double Factor,double WideFactor) calibration)
    {
        using var scope=GenerationParameters.Attach(GenerationParameters.Capture()) ?? GenerationParameters.Begin();
        var profile=BridgeIconProfiles.Load(style,hash);
        int count=0;
        Close(profile.F64[0],calibration.Reference,"Effective artwork reference");
        Close(profile.F64[1],calibration.Factor,"Effective artwork factor");
        Close(profile.F64[2],calibration.WideFactor,"Effective wide artwork factor");
        var widths=WidthMatrix.Append(calibration.Reference).Concat(new[]{
            12.999999,13.000001,32.999999,33.000001,63.999999,64.000001,84
        });
        foreach(double width in widths.Distinct())
        {
            var road=new[]{new Strip(.25*width,0x333333,false),new Strip(.75*width,0x333333,true)};
            CheckLayout(road,width);
            var frame=new StructureFactory(style,profile,road,dual?road:null,dual?DeckArrangement.For(-10):null);
            double target=calibration.Reference+calibration.Factor*(Math.Min(width,13)-calibration.Reference)
                +calibration.WideFactor*Math.Max(0,width-13);
            target=ExpectedWidth(style,frame,width,target,false);
            foreach(var deck in frame.Decks) Close(deck.IconWidth,target,"Artwork calibration");
            if(!BridgeStyleDefinitions.IsQuasi(style))
                VerifyWidthRatio(width,ReferenceDeck(style,frame,false).Corners);
            count+=frame.VerifyModel(style,width);
        }
        return count;
    }

    private sealed partial class StructureFactory
    {
        internal int VerifyModel(string style,double width)
        {
            if(style=="ClarkStreet")
            {
                RequireGeometry(surfaces.Length==1 && surfaces[0]==Decks[0] &&
                    Decks[0].Original.SequenceEqual(new double[]{59,164,412,386,457,361,100,141.5}),
                    "Clark Street must retain its single closed native surface");
            }
            if(style=="GOViaduct")
            {
                RequireGeometry(surfaces.Length==1 && surfaces[0].After==15 &&
                    omit.SetEquals(new[]{16,17,18}),"GO road must replace only the three catalogue surface paths");
                var p=surfaces[0].Corners;
                Close((p[4]-p[1])/(p[3]-p[0]),29122d/44767,"GO near rim slope");
                Close((p[7]-p[10])/(p[6]-p[9]),27949d/44469,"GO far rim slope");
            }

            for(int s=0;s<surfaces.Length;s++)
            {
                var d=surfaces[s];
                var p=d.Corners;
                Close(width,d.Width,"Road width");
                RequireGeometry(double.IsFinite(d.IconWidth)&&d.IconWidth>0,"Invalid illustrated width");
                CheckPatch(p,width,s,d.Original);
                for(int i=0;i<4;i++)
                {
                    if(projection!=null)continue; // Real depth is checked against XYZ below.
                    int a=3*i;
                    int k=i<2?1:-1;
                    Close(p[a+2],k*d.IconWidth/2,"Signed side coordinate");
                    var parent=surfaces==Decks?d:Decks[0];
                    double x=d.Original[2*i],y=d.Original[2*i+1];
                    var shift=parent.Shift(x,y,k);
                    Close(x+shift.X,p[a],"Surface X attachment");
                    Close(y+shift.Y,p[a+1],"Surface Y attachment");
                }
                if(s==0||surfaces==Decks)continue;
                var prev=surfaces[s-1];
                // A and B may have an intentional gap at an open hinge. Each
                // corresponding pair must retain its original signed gap vector.
                foreach(var (end,start) in new[]{(1,0),(2,3)})
                    for(int axis=0;axis<2;axis++)
                        Close(d.Corners[3*start+axis]-prev.Corners[3*end+axis],
                            d.Original[2*start+axis]-prev.Original[2*end+axis],"Hinge seam");
            }
            return surfaces.Length;
        }
    }

    internal static int CheckSuspensionModel(ref int verticalChecks)
    {
        using var scope=GenerationParameters.Attach(GenerationParameters.Capture()) ?? GenerationParameters.Begin();
        var src=BridgeIconProfiles.Projection("Suspension")!;
        var data=src.F64;
        int count=src.I32[1],origin=1+5*count,gains=origin+3*count;
        var vertical=new List<(int A,int B)>();
        int command=2,point=0;
        for(int path=0;path<src.U32.Length;path++)
        {
            int ops=src.I32[command++],start=point;
            void Edge(int from,int to)
            {
                if(path>=ProjectedIcon.Pavement(src)&&path<ProjectedIcon.FirstFront(src)) return; // replaced pavement
                if(Math.Abs(data[origin+from]-data[origin+to])<1e-7&&
                   Math.Abs(data[origin+from+1]-data[origin+to+1])>1e-6)
                    vertical.Add((from,to));
            }
            for(int j=0;j<ops;j++)
            {
                char op=(char)src.I32[command++];
                if(op=='L') Edge(point-3,point);
                point+=op=='S'?6:3;
            }
            Edge(point-3,start);
        }
        RequireGeometry(point==3*count,"Unexpected suspension command count");
        double p=58655d/185565,q=Math.Tan((Math.Atan(29122d/44767)+Math.Atan(27949d/44469))/2);
        double a=Math.Sqrt(q/(p+q)),b=Math.Sqrt(p/(p+q)),c=Math.Sqrt(1-p*q);
        double scale=1.85565/(4*a);
        var sourceDeck=data.Skip(1+3*count+2*src.I32[0]).Take(8).ToArray();
        int checks=0;
        foreach(double width in WidthMatrix.Concat(new[]{data[0],2,11.374999,11.375,11.375001}).Distinct())
        {
            var frame=new ProjectedIcon.StructureFactory(src,new StructureFactory("Suspension",
                HardcodedNumbers.Load("Types_Suspension_IconProfile1"),new[]{new Strip(width,0,false)},null,null).Decks[0].IconWidth);
            double target=width<11.375 ? 8.5+.5*width : 2+1.3*(width-2);
            Close(frame.IconWidth,BlueTarget(src,width,target),"Suspension width branch");
            Close(new ProjectedIcon.StructureFactory(src,width).IconWidth,width,"Double suspension bypass");
            double half=(frame.IconWidth-data[0])/2;
            var actual=new double[3*count];
            ProjectedIcon.Displace(data,origin,gains,half,actual);
            foreach(var edge in vertical)
            {
                Close(actual[edge.A],actual[edge.B],"Suspension vertical edge");
                verticalChecks++;
            }
            for(int i=0;i<3*count;i+=3)
            {
                double x=data[1+i],y=data[2+i],z=data[3+i],side=x/(data[0]/2);
                RequireGeometry(double.IsFinite(x+y+z)&&Math.Abs(side)<=1,"Invalid XYZ envelope");
                x+=side*half;
                RequireGeometry(Math.Abs(x)<=frame.IconWidth/2+1e-8,"Shifted vertex outside envelope");
                double depth=b*c*x+a*b*(p+q)*y+a*c*z;
                RequireGeometry(depth*depth<=x*x+y*y+z*z+1e-7,"Depth outside orthogonal projection bound");
                Close(actual[i],32+scale*(-a*x+b*z),"Suspension U");
                Close(actual[i+1],32+scale*(a*p*x-c*y+b*q*z),"Suspension V");
                Close(actual[i+2],depth,"Suspension depth");
            }
            var deck=frame.Deck();
            VerifyWidthRatio(width,deck);
            CheckPatch(deck,width,0,sourceDeck);
            checks+=count;
            for(int i=0;i<12;i++)Close(deck[i],actual[3*src.I32[0]+i],"Suspension deck binding");
        }
        return checks;
    }
}
