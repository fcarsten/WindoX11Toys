using System;
using System.Collections.Generic;
using System.Drawing;

namespace WindoX11Toys.XBirds
{
    /// <summary>A visible part of the left or right edge of a window, with free desktop next to it. A bird can cling to it.</summary>
    internal sealed class Side
    {
        public IntPtr Window;
        /// <summary>On which side of the window the bird is: -1 for left, 1 for right.</summary>
        public int Of;
        public double X, Top, Bottom;

        /// <param name="covers">All windows, the front one first.</param>
        /// <param name="room">The width that a bird needs, in pixels.</param>
        /// <param name="least">Shorter parts are left out.</param>
        public static List<Side> Find(List<AppWindow> windows, List<Rectangle> covers, List<Rectangle> floors, double room, double least)
        {
            var found = new List<Side>();
            foreach (AppWindow w in windows)
                foreach (Rectangle f in floors)
                    for (int of = -1; of <= 1; of += 2)
                    {
                        double x = of < 0 ? w.Bounds.Left : w.Bounds.Right, outside = x + of * room;
                        if (Math.Min(x, outside) < f.Left || Math.Max(x, outside) > f.Right) continue;
                        var parts = new List<Side> { new Side { Window = w.Handle, Of = of, X = x, Top = Math.Max(f.Top, w.Bounds.Top), Bottom = Math.Min(f.Bottom, w.Bounds.Bottom) } };
                        for (int i = 0; i < covers.Count && parts.Count > 0; i++)
                        {
                            // Nothing may hide the bird, and nothing in front the edge.
                            Rectangle c = covers[i];
                            bool hides = i != w.Level && c.Left < Math.Max(x, outside) && c.Right > Math.Min(x, outside);
                            bool inFront = i < w.Level && c.Left <= x - of && c.Right >= x - of;
                            if (hides || inFront) Cut(parts, c.Top, c.Bottom);
                        }
                        foreach (Side s in parts) if (s.Bottom - s.Top >= least) found.Add(s);
                    }
            return found;
        }

        static void Cut(List<Side> parts, double top, double bottom)
        {
            for (int i = parts.Count - 1; i >= 0; i--)
            {
                Side p = parts[i];
                if (bottom <= p.Top || top >= p.Bottom) continue;
                parts.RemoveAt(i);
                if (p.Top < top) parts.Add(new Side { Window = p.Window, Of = p.Of, X = p.X, Top = p.Top, Bottom = top });
                if (p.Bottom > bottom) parts.Add(new Side { Window = p.Window, Of = p.Of, X = p.X, Top = bottom, Bottom = p.Bottom });
            }
        }
    }
}
