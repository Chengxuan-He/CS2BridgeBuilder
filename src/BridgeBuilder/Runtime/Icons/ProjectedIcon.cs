using System;
using System.Globalization;
using System.Numerics;
using System.Text;

namespace BridgeBuilder.Bridges;

// A projected template binds source paths to interleaved U,V,depth triples.
// Its I32 trailer identifies the road interval and the unmeasured silhouettes.
internal static class ProjectedIcon
{
    internal static int Pavement(HardcodedNumbers template) => template.I32[template.I32.Length - 4];
    internal static int FirstFront(HardcodedNumbers template) => template.I32[template.I32.Length - 3];

    // The offline compiler folds the X-only movement into ordered U,V,depth gains.
    // Vector blocks may cross point boundaries. No component gathers or FMA.
    internal static void Displace(double[] data, int origin, int gains, double half, double[] output)
    {
        int i = 0;
        var amount = new Vector<double>(half);
        for (; i <= output.Length - Vector<double>.Count; i += Vector<double>.Count)
        {
            var delta = new Vector<double>(data, gains + i) * amount;
            (new Vector<double>(data, origin + i) + delta).CopyTo(output, i);
        }
        for (; i < output.Length; i++)
            output[i] = data[origin + i] + data[gains + i] * half;
    }

    internal sealed class StructureFactory
    {
        private readonly HardcodedNumbers source;
        private readonly int count, deck, origin, gains;
        private readonly double half;
        internal double IconWidth { get; }

        internal StructureFactory(HardcodedNumbers source, double illustratedWidth)
        {
            this.source = source;
            count = source.I32[1];
            deck = source.I32[0];
            // F64: reference width, XYZ, original UV, projected UVD, gains, arc data.
            origin = 1 + 5 * count;
            gains = origin + 3 * count;
            IconWidth = illustratedWidth;
            half = (IconWidth - source.F64[0]) / 2;
        }

        internal double[] Deck()
        {
            var corners = new double[12];
            Displace(source.F64, origin + 3 * deck, gains + 3 * deck, half, corners);
            return corners;
        }

        internal (string Back, string Front, double[] Points) Generate() => Generate(null);

        internal (string Back, string Front, double[] Points) Generate(
            (string Svg, double[][] Faces)[]? fragments)
        {
            var points = new double[3 * count];
            Displace(source.F64, origin, gains, half, points);
            var back = new StringBuilder();
            var front = new StringBuilder();
            int pavement = Pavement(source), firstFront = FirstFront(source);
            int firstUnbound = source.I32[source.I32.Length - 2], lastUnbound = source.I32[source.I32.Length - 1];
            int op = 2, point = 0, arc = gains + points.Length;
            for (int path = 0; path < source.U32.Length; path++)
            {
                int commands = source.I32[op++];
                // Original pavement and its lane stripes are owned by RoadFactory.
                if (path >= pavement && path < firstFront)
                {
                    op += commands;
                    point += 3 * commands;
                    continue;
                }
                var layer = path < pavement ? back : front;
                int start = point;
                Start(layer, source.U32[path]);
                for (int i = 0; i < commands; i++)
                {
                    char command = (char)source.I32[op++];
                    layer.Append(command);
                    if (command == 'A')
                        for (int k = 0; k < 5; k++) Number(layer, source.F64[arc++]);
                    if (command == 'S') Point(layer, points, ref point);
                    Point(layer, points, ref point);
                }
                layer.Append("Z\"/>");
                if (fragments != null)
                {
                    // Unmeasured silhouettes keep their source paint order.
                    double[][] faces = path >= firstUnbound && path <= lastUnbound
                        ? Array.Empty<double[]>() : Triangles(points, start, point);
                    fragments[path] = (layer.ToString(), faces);
                    layer.Clear();
                }
            }
            return (back.ToString(), front.ToString(), points);
        }
    }

    // Keep each original path intact for paint. Triangulate only its depth field,
    // including non-planar crossbeams and the two authored pavement slopes.
    private static double[][] Triangles(double[] points, int start, int end)
    {
        var faces = new double[(end - start) / 3 - 2][];
        for (int i = 0; i < faces.Length; i++)
        {
            var triangle = new double[9];
            Array.Copy(points, start, triangle, 0, 3);
            Array.Copy(points, start + 3 * (i + 1), triangle, 3, 6);
            faces[i] = triangle;
        }
        return faces;
    }

    private static void Start(StringBuilder svg, uint color) =>
        svg.Append("<path fill=\"#").Append(color.ToString("x6", CultureInfo.InvariantCulture)).Append("\" d=\"");

    private static void Number(StringBuilder svg, double value) =>
        svg.Append(value.ToString("0.#########", CultureInfo.InvariantCulture)).Append(' ');

    private static void Point(StringBuilder svg, double[] points, ref int i)
    {
        Number(svg, points[i]);
        Number(svg, points[i+1]);
        i += 3;
    }
}
