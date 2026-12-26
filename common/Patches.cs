using System.Collections.Generic;
using System.Drawing;

namespace WindoX11Toys
{
    /// <summary>
    /// The changed parts of a picture as rectangles, so that small things far apart do not make all
    /// in between change. Many small ones cost less than a few large ones, in memory above all.
    /// </summary>
    internal static class Patches
    {
        /// <summary>Joins those that overlap, and cuts off what is outside. In rare cases some still overlap a little.</summary>
        public static List<Rectangle> Join(IEnumerable<Rectangle> parts, Rectangle within)
        {
            var sorted = new List<Rectangle>();
            foreach (Rectangle part in parts)
            {
                Rectangle r = Rectangle.Intersect(part, within);
                if (r.Width > 0 && r.Height > 0) sorted.Add(r);
            }
            sorted.Sort((a, b) => a.Left.CompareTo(b.Left));
            // From left to right, only those that reach this far can overlap the next one.
            List<Rectangle> done = new List<Rectangle>(), open = new List<Rectangle>();
            foreach (Rectangle next in sorted)
            {
                Rectangle r = next;
                for (int i = open.Count - 1; i >= 0; i--)
                {
                    Rectangle o = open[i];
                    if (o.IntersectsWith(r))
                    {
                        r = Rectangle.Union(r, o);
                        RemoveAt(open, i);
                        i = open.Count;          // it may reach others now
                    }
                    else if (o.Right <= next.Left)
                    {
                        done.Add(o);
                        RemoveAt(open, i);
                    }
                }
                open.Add(r);
            }
            done.AddRange(open);
            return done;
        }

        // The order does not matter.
        static void RemoveAt(List<Rectangle> list, int i)
        {
            list[i] = list[list.Count - 1];
            list.RemoveAt(list.Count - 1);
        }
    }
}
