using System;
using System.IO;

namespace BridgeBuilder.Bridges;

// A source has its own scale and viewing angle. Measure perpendicular width
// against its projected centerline before fitting the icon to the canvas.
internal static class IconWidthFloor
{
    internal static double Ratio(double width) =>
        width <= 13 ? .14 + (width-4)*(.08/9) :
        width <= 33 ? .22 + (width-13)*(.14/20) :
        width <= 64 ? .36 + (width-33)*(.12/31) :
        .48 + (width-64)*.002;

    // Corners are A0,A1,B1,B0, in the source's own UV or UVD frame.
    // The blue frame carries gains per metre of HALF-width change.
    internal static double Apply(double nativeWidth, double mappedWidth, double sourceWidth,
        double[] corners, int start=0, int stride=2, int gains=-1)
    {
        double Along(int i) => .5*((corners[i+stride]-corners[i])+
            (corners[i+2*stride]-corners[i+3*stride]));
        double Across(int i) => .5*((corners[i]-corners[i+3*stride])+
            (corners[i+stride]-corners[i+2*stride]));
        double x=Along(start), y=Along(start+1), lengthSquared=x*x+y*y;
        double Cross(int i) => x*Across(i+1)-y*Across(i);
        double source=Cross(start);
        double perMetre=gains<0 ? source/sourceWidth : .5*Cross(gains);
        if(!(lengthSquared>0 && source*perMetre>0))
            throw new InvalidDataException("Invalid source deck projection or width gain.");
        double floor=sourceWidth+(Ratio(nativeWidth)*lengthSquared-Math.Abs(source))/Math.Abs(perMetre);
        return Math.Max(mappedWidth,floor);
    }
}
