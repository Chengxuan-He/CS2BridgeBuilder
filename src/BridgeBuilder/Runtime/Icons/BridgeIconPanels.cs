using System;
using System.Globalization;
using System.Text;

namespace BridgeBuilder.Bridges;

internal static partial class BridgeSvgFactory
{
    private sealed partial class StructureFactory
    {
        // The attachment follows three displaced fascia vertices. The image
        // supplies colors, vertical drop and rib spacing, not view depths.
        private string Panels(byte[] source, double[] points, HardcodedNumbers template)
        {
            var dimensions = lateral[0];
            var samples = lateral[1];
            var offsets = lateral[2];
            int Anchor(int i) => 3 * (template.I32[0] + (int)offsets[i]);
            int a = Anchor(0), b = Anchor(1), c = Anchor(2);
            double scale = dimensions[0], drop = dimensions[1] / scale;
            double pitch = dimensions[2] / scale, ribWidth = dimensions[3] / scale;
            var pixels = DecodePng(source, out int width, out _);
            string Color(int i)
            {
                int x = (int)samples[i], y = (int)samples[i + 1];
                return (pixels[(y + 1) * (width + 2) + x + 1] & 0xffffff)
                    .ToString("x6", CultureInfo.InvariantCulture);
            }

            var svg = new StringBuilder();
            void Panel(string color, double x0, double y0, double x1, double y1)
            {
                Include(x0, y0 + drop);
                Include(x1, y1 + drop);
                svg.Append("<path fill=\"#").Append(color).Append("\" d=\"M")
                    .Append(Number(x0)).Append(' ').Append(Number(y0)).Append('L')
                    .Append(Number(x1)).Append(' ').Append(Number(y1)).Append(' ')
                    .Append(Number(x1)).Append(' ').Append(Number(y1 + drop)).Append(' ')
                    .Append(Number(x0)).Append(' ').Append(Number(y0 + drop)).Append("Z\"/>");
            }

            double ax = points[a], ay = points[a + 1], bx = points[b], by = points[b + 1];
            string face = Color(0), rib = Color(2);
            Panel(face, ax, ay, bx, by);
            Panel(rib, bx, by, points[c], points[c + 1]);
            // The repeat is measured along the source image's horizontal axis.
            // Keep its phase at the first anchor and trim the final rib at the cap.
            int direction = Math.Sign(bx - ax);
            if (direction != 0)
            {
                double slope = (by - ay) / (bx - ax);
                for (double x = ax; direction * (bx - x) > 0; x += direction * pitch)
                {
                    double end = x + direction * Math.Min(Math.Abs(bx - x), ribWidth);
                    Panel(rib, x, ay + (x - ax) * slope, end, ay + (end - ax) * slope);
                }
            }
            return svg.ToString();
        }
    }
}
