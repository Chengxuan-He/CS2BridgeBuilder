using System.Text.RegularExpressions;

namespace BridgeBuilder.Bridges;

// The offline project excludes the UI and registry dependencies. Take its
// classification directly from the repository's native style predicate.
internal static class BridgeStyleDefinitions
{
    private static readonly HashSet<string> Quasi=Regex.Matches(
        File.ReadLines("src/BridgeBuilder/Bridges/BridgeStyleDefinitions.cs").Single(
            line=>line.Contains("bool IsQuasi(",StringComparison.Ordinal)), "\"(\\w+)\"")
        .Select(match=>match.Groups[1].Value).ToHashSet(StringComparer.Ordinal);
    internal static bool IsQuasi(string id) => Quasi.Contains(id);
}

internal static partial class BridgeSvgFactory
{
    // Independent area measurement. For a convex quadrilateral, dividing
    // its area by the squared midline length yields the projected ratio.
    private static double DeckRatio(double[] p,int step)
    {
        double area=0;
        for(int i=0,j=3*step;i<4*step;j=i,i+=step)
            area+=p[j]*p[i+1]-p[j+1]*p[i];
        double Mid(int i)=>(p[i+step]+p[i+2*step]-p[i+3*step]-p[i])/2;
        return Math.Abs(area)/(2*(Mid(0)*Mid(0)+Mid(1)*Mid(1)));
    }

    private static double ExpectedRatio(double w)
    {
        var points=new (double W,double R)[]{(4,.14),(13,.22),(33,.36),(64,.48),(84,.52)};
        int i=1;
        while(i<points.Length-1 && w>points[i].W) i++;
        var (a,ra)=points[i-1];
        var (b,rb)=points[i];
        return (ra*(b-w)+rb*(w-a))/(b-a);
    }

    private static void VerifyWidthRatio(double w,double[] corners) =>
        RequireGeometry(DeckRatio(corners,3)>=ExpectedRatio(w)-1e-9,"Deck below width floor at "+w);

    private static Deck ReferenceDeck(string style,StructureFactory frame,bool lower) =>
        frame.Decks[style=="SwingBridge" || lower&&frame.Decks.Length==2 ? 1 : 0];

    private static double BlueTarget(HardcodedNumbers template,double width,double prior)
    {
        var source=template.F64[0];
        double Ratio(double value)=>DeckRatio(new ProjectedIcon.StructureFactory(template,value).Deck(),3);
        return Math.Max(prior,source+(ExpectedRatio(width)-Ratio(source))/(Ratio(source+1)-Ratio(source)));
    }

    private static double ExpectedWidth(string style,StructureFactory frame,double width,double prior,bool lower)
    {
        if(style is "SuspensionDouble" or "Suspension")return BlueTarget(BridgeIconProfiles.Projection(style)!,width,
            style=="Suspension"?Math.Max(prior,17+.5*(width-17)):prior);
        if(style.StartsWith("Quay",StringComparison.Ordinal)||style.Contains("Pier")||style=="Dam") return prior;
        var d=ReferenceDeck(style,frame,lower);
        return Math.Max(prior,d.SourceWidth*ExpectedRatio(width)/DeckRatio(d.Original,2));
    }
}
