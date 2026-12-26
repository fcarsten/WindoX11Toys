using System.Collections.Generic;
using System.Drawing;

namespace WindoX11Toys
{
    /// <summary>The changed parts of a picture as a few rectangles, so that small things far apart do not make all in between change.</summary>
    internal static class Patches
    {
        /// <summary>One more rectangle costs about as much as copying this many pixels.</summary>
        const int Worth = 20000;

        /// <summary>Joins those that overlap or are close together, and cuts off what is outside.</summary>
        public static List<Rectangle> Join(IEnumerable<Rectangle> parts, Rectangle within)
        {
            var result = new List<Rectangle>();
            foreach (Rectangle part in parts)
            {
                Rectangle r = Rectangle.Intersect(part, within);
                if (r.Width <= 0 || r.Height <= 0) continue;
                // A larger one may reach others that were too far away before.
                for (int i = 0; i < result.Count; i++)
                {
                    Rectangle o = result[i], both = Rectangle.Union(r, o);
                    if (!r.IntersectsWith(o) && Size(both) > Size(r) + Size(o) + Worth) continue;
                    r = both;
                    result.RemoveAt(i);
                    i = -1;
                }
                result.Add(r);
            }
            return result;
        }

        static long Size(Rectangle r) { return (long)r.Width * r.Height; }
    }
}
