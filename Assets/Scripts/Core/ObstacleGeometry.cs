using System;
using System.Collections.Generic;

namespace PipHop.Core
{
    /// <summary>The same cap and body vertices as 1.7. Drawing and collision share these arrays.</summary>
    public static class ObstacleGeometry
    {
        private static readonly Dictionary<string, double[]> Caps = new Dictionary<string, double[]>();
        private static readonly Dictionary<string, double[]> Bodies = new Dictionary<string, double[]>();

        static ObstacleGeometry()
        {
            Caps["orchard"] = new double[] { 0, 48, 0, 12, 5, 5, 20, 1, 40, 0, 60, 1, 75, 5, 80, 12, 80, 48 };
            Bodies["orchard"] = new double[] { 0, 0, 0, 128, 80, 128, 80, 0 };
            Caps["meadow"] = new double[] { 0, 48, 3, 16, 10, 5, 31, 0, 53, 3, 72, 8, 78, 20, 80, 48 };
            Bodies["meadow"] = new double[] { 0, 0, 3, 30, 1, 57, 5, 86, 2, 110, 0, 128, 80, 128, 77, 98, 79, 65, 75, 37, 80, 0 };
            Caps["lake"] = new double[] { 0, 48, 4, 32, 9, 27, 7, 10, 18, 2, 34, 0, 53, 5, 71, 1, 77, 14, 73, 31, 80, 48 };
            Bodies["lake"] = new double[] { 0, 0, 3, 30, 1, 57, 5, 86, 2, 110, 0, 128, 80, 128, 77, 98, 79, 65, 75, 37, 80, 0 };
            Caps["rain"] = new double[] { 0, 48, 0, 18, 7, 9, 16, 11, 24, 2, 39, 0, 50, 5, 64, 2, 75, 12, 80, 22, 80, 48 };
            Bodies["rain"] = new double[] { 0, 0, 3, 30, 1, 57, 5, 86, 2, 110, 0, 128, 80, 128, 77, 98, 79, 65, 75, 37, 80, 0 };
            Caps["snow"] = new double[] { 0, 48, 2, 17, 9, 8, 19, 6, 29, 1, 40, 0, 52, 4, 63, 3, 74, 13, 78, 27, 80, 48 };
            Bodies["snow"] = new double[] { 0, 0, 3, 30, 1, 57, 5, 86, 2, 110, 0, 128, 80, 128, 77, 98, 79, 65, 75, 37, 80, 0 };
            Caps["aurora"] = new double[] { 0, 48, 0, 30, 10, 9, 22, 19, 37, 0, 51, 17, 62, 6, 80, 31, 80, 48 };
            Bodies["aurora"] = new double[] { 0, 0, 4, 26, 1, 52, 7, 75, 4, 99, 0, 128, 80, 128, 77, 105, 73, 82, 77, 55, 74, 28, 80, 0 };
            Caps["bamboo"] = new double[] { 0, 48, 0, 18, 4, 18, 4, 4, 25, 0, 29, 4, 29, 11, 32, 11, 32, 1, 55, 0, 59, 5, 59, 14, 62, 14, 62, 8, 76, 7, 80, 14, 80, 48 };
            Bodies["bamboo"] = new double[] { 0, 0, 3, 18, 0, 23, 3, 28, 3, 84, 0, 89, 3, 94, 0, 128, 80, 128, 77, 104, 80, 99, 77, 94, 77, 40, 80, 35, 77, 30, 80, 0 };
            Caps["jungle"] = new double[] { 0, 48, 5, 30, 1, 19, 10, 7, 26, 5, 35, 0, 55, 1, 71, 8, 75, 23, 80, 32, 80, 48 };
            Bodies["jungle"] = new double[] { 0, 0, 3, 30, 1, 57, 5, 86, 2, 110, 0, 128, 80, 128, 77, 98, 79, 65, 75, 37, 80, 0 };
            Caps["waterfall"] = new double[] { 0, 48, 3, 29, 0, 20, 12, 6, 29, 0, 50, 2, 69, 11, 80, 26, 76, 36, 80, 48 };
            Bodies["waterfall"] = new double[] { 0, 0, 6, 24, 1, 45, 8, 70, 3, 94, 0, 128, 80, 128, 74, 106, 78, 80, 72, 54, 77, 28, 80, 0 };
            Caps["canyon"] = new double[] { 0, 48, 0, 29, 7, 25, 7, 15, 21, 11, 27, 3, 49, 0, 64, 10, 72, 10, 80, 27, 80, 48 };
            Bodies["canyon"] = new double[] { 0, 0, 4, 17, 2, 32, 7, 56, 3, 73, 6, 96, 2, 114, 0, 128, 80, 128, 77, 112, 74, 92, 78, 72, 73, 51, 77, 29, 75, 14, 80, 0 };
            Caps["mushrooms"] = new double[] { 0, 48, 8, 26, 0, 21, 4, 13, 17, 5, 32, 0, 49, 0, 65, 6, 77, 14, 80, 23, 70, 28, 76, 48 };
            Bodies["mushrooms"] = new double[] { 0, 0, 3, 30, 1, 57, 5, 86, 2, 110, 0, 128, 80, 128, 77, 98, 79, 65, 75, 37, 80, 0 };
            Caps["fireflies"] = new double[] { 0, 48, 4, 26, 2, 12, 14, 4, 34, 0, 48, 4, 65, 1, 78, 14, 76, 32, 80, 48 };
            Bodies["fireflies"] = new double[] { 0, 0, 3, 30, 1, 57, 5, 86, 2, 110, 0, 128, 80, 128, 77, 98, 79, 65, 75, 37, 80, 0 };
            Caps["islands"] = new double[] { 0, 48, 3, 26, 0, 19, 9, 7, 24, 5, 29, 0, 49, 1, 56, 8, 72, 7, 80, 20, 77, 32, 80, 48 };
            Bodies["islands"] = new double[] { 0, 0, 6, 24, 1, 45, 8, 70, 3, 94, 0, 128, 80, 128, 74, 106, 78, 80, 72, 54, 77, 28, 80, 0 };
            Caps["golden"] = new double[] { 0, 48, 2, 22, 12, 11, 23, 6, 32, 0, 52, 2, 60, 8, 73, 11, 80, 27, 80, 48 };
            Bodies["golden"] = new double[] { 0, 0, 3, 30, 1, 57, 5, 86, 2, 110, 0, 128, 80, 128, 77, 98, 79, 65, 75, 37, 80, 0 };
        }

        public static double[] Cap(string world, int variant)
        {
            double[] p;
            if (!Caps.TryGetValue(world, out p)) p = Caps["orchard"];
            if (variant % 2 == 0) return p;
            double[] mirrored = (double[])p.Clone();
            for (int i = 0; i < mirrored.Length; i += 2) mirrored[i] = 80 - mirrored[i];
            return mirrored;
        }

        public static double[] Body(string world)
        {
            double[] p;
            return Bodies.TryGetValue(world, out p) ? p : null;
        }

        /// <summary>Collision polygons of one log between low and high (y-up), cap first, then clipped body tiles.</summary>
        public static List<double[]> Polygons(double low, double high, bool upper, string world, int variant)
        {
            List<double[]> result = new List<double[]>();
            double h = Math.Min(48, high - low);
            double[] tip = (double[])Cap(world, variant).Clone();
            for (int i = 0; i < tip.Length; i += 2) tip[i + 1] = upper ? low + tip[i + 1] / 48 * h : high - tip[i + 1] / 48 * h;
            result.Add(tip);
            double bottom = low + (upper ? h : 0), top = high - (upper ? 0 : h);
            double[] tile = Body(world);
            for (double y = bottom - variant * 27; y < top; y += 128)
            {
                double[] poly = (double[])tile.Clone();
                for (int i = 0; i < poly.Length; i += 2) poly[i + 1] = y + 128 - poly[i + 1];
                poly = Clip(Clip(poly, bottom, true), top, false);
                if (poly.Length >= 6) result.Add(poly);
            }
            return result;
        }

        private static double[] Clip(double[] points, double edge, bool above)
        {
            if (points.Length == 0) return points;
            List<double> output = new List<double>();
            double px = points[points.Length - 2], py = points[points.Length - 1];
            for (int i = 0; i < points.Length; i += 2)
            {
                double x = points[i], y = points[i + 1];
                bool a = above ? py >= edge : py <= edge, b = above ? y >= edge : y <= edge;
                if (a != b)
                {
                    double t = (edge - py) / (y - py);
                    output.Add(px + t * (x - px));
                    output.Add(edge);
                }
                if (b) { output.Add(x); output.Add(y); }
                px = x;
                py = y;
            }
            return output.ToArray();
        }

        /// <summary>True when the circle touches or lies inside the polygon (flat x,y array).</summary>
        public static bool Hits(double x, double y, double radius, double[] polygon)
        {
            bool inside = false;
            for (int i = 0; i < polygon.Length; i += 2)
            {
                int j = (i + 2) % polygon.Length;
                double ax = polygon[i], ay = polygon[i + 1], bx = polygon[j], by = polygon[j + 1];
                if ((ay > y) != (by > y) && x < (bx - ax) * (y - ay) / (by - ay) + ax) inside = !inside;
                double dx = bx - ax, dy = by - ay, length = dx * dx + dy * dy;
                double t = length > 0 ? GameEngine.Clamp(((x - ax) * dx + (y - ay) * dy) / length, 0, 1) : 0;
                double ex = x - ax - t * dx, ey = y - ay - t * dy;
                if (ex * ex + ey * ey <= radius * radius) return true;
            }
            return inside;
        }
    }
}
