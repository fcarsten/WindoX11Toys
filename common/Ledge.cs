using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace WindoX11Toys
{
    /// <summary>Something that an animal can stand on: the bottom of a screen, or a visible part of the top of a
    /// window or of a desktop icon.</summary>
    internal sealed class Ledge
    {
        public IntPtr Window;            // zero for the bottom of a screen; for an icon a number made from its place
        public bool IsIcon;
        public double Left, Right, Y;
        public Point Corner;             // of the window, to notice that it moves

        public bool IsFloor { get { return Window == IntPtr.Zero; } }

        public double Clamp(double x, double margin)
        {
            return Right - Left < 2 * margin ? (Left + Right) / 2 : Math.Max(Left + margin, Math.Min(Right - margin, x));
        }

        /// <summary>Finds all of them.</summary>
        /// <param name="size">Of the animal in pixels. It needs that much room, also below the top of the screen.</param>
        public static List<Ledge> Find(Desktop desk, List<Rectangle> icons, double size)
        {
            var found = new List<Ledge>();
            // Without the taskbar, so its top counts as the bottom of the screen.
            foreach (Rectangle f in desk.Floor) found.Add(new Ledge { Left = f.Left, Right = f.Right, Y = Math.Min(f.Bottom, TaskbarTop(desk, f)) });
            foreach (AppWindow w in desk.Apps)
            {
                Rectangle b = w.Bounds;
                foreach (Screen s in Screen.AllScreens)
                {
                    if (b.Top - size < s.Bounds.Top || b.Top > s.WorkingArea.Bottom - size / 4) continue;
                    var parts = new List<Ledge> { new Ledge { Window = w.Handle, Y = b.Top, Corner = b.Location,
                        Left = Math.Max(b.Left, s.Bounds.Left), Right = Math.Min(b.Right, s.Bounds.Right) } };
                    for (int i = 0; i < w.Level && parts.Count > 0; i++) Cut(parts, desk.Covers[i]);
                    found.AddRange(parts);
                }
            }
            foreach (Rectangle r in icons)
            {
                // A large animal gets a bit more to stand on than the picture.
                int width = Math.Max(r.Width, (int)Math.Ceiling(size * 0.8)), left = r.Left + (r.Width - width) / 2;
                if (!Screen.AllScreens.Any(s => s.WorkingArea.Contains(r.Left + r.Width / 2, r.Top) && r.Top - size >= s.Bounds.Top)) continue;
                var parts = new List<Ledge> { new Ledge { Window = (IntPtr)(-1 - ((r.Top & 0x7FFF) << 15 | r.Left & 0x7FFF)), IsIcon = true,
                    Y = r.Top, Corner = r.Location, Left = left, Right = left + width } };
                foreach (Rectangle c in desk.Covers) Cut(parts, c);
                found.AddRange(parts);
            }
            return Join(found).Where(l => l.Right - l.Left >= size * 0.8).ToList();
        }

        // A taskbar that hides itself is not left out of the floor, so look where it is now.
        static int TaskbarTop(Desktop desk, Rectangle floor)
        {
            for (int i = 0; i < desk.Covers.Count; i++)
            {
                Rectangle c = desk.Covers[i];
                if (!desk.CoverNames[i].StartsWith("Shell_TrayWnd ") && !desk.CoverNames[i].StartsWith("Shell_SecondaryTrayWnd ")) continue;
                if (c.Width > c.Height && c.Bottom >= floor.Bottom && c.Top > floor.Top + floor.Height / 2 &&
                    Rectangle.Intersect(c, floor).Width > floor.Width / 2) return c.Top;
            }
            return int.MaxValue;
        }

        // Takes away what is behind a window.
        static void Cut(List<Ledge> parts, Rectangle cover)
        {
            for (int i = parts.Count - 1; i >= 0; i--)
            {
                Ledge p = parts[i];
                if (p.Y < cover.Top || p.Y >= cover.Bottom || p.Right <= cover.Left || p.Left >= cover.Right) continue;
                parts.RemoveAt(i);
                if (p.Left < cover.Left) parts.Add(p.Piece(p.Left, cover.Left));
                if (p.Right > cover.Right) parts.Add(p.Piece(cover.Right, p.Right));
            }
        }

        /// <summary>
        /// For animals that are drawn below all windows: the pieces above which no window hides them.
        /// </summary>
        /// <param name="room">The height that has to be free, in pixels.</param>
        /// <param name="least">Shorter pieces are left out.</param>
        public static List<Ledge> Open(List<Ledge> ledges, List<Rectangle> covers, double room, double least)
        {
            var parts = new List<Ledge>(ledges);
            foreach (Rectangle c in covers)
                for (int i = parts.Count - 1; i >= 0; i--)
                {
                    Ledge p = parts[i];
                    if (c.Bottom <= p.Y - room || c.Top >= p.Y || p.Right <= c.Left || p.Left >= c.Right) continue;
                    parts.RemoveAt(i);
                    if (p.Left < c.Left) parts.Add(p.Piece(p.Left, c.Left));
                    if (p.Right > c.Right) parts.Add(p.Piece(c.Right, p.Right));
                }
            return parts.Where(p => p.Right - p.Left >= least).ToList();
        }

        Ledge Piece(double left, double right) { return new Ledge { Window = Window, IsIcon = IsIcon, Y = Y, Corner = Corner, Left = left, Right = right }; }

        // Pieces that continue on the next screen.
        static List<Ledge> Join(List<Ledge> all)
        {
            var result = new List<Ledge>();
            foreach (Ledge l in all.OrderBy(l => l.Window.ToInt64()).ThenBy(l => l.Y).ThenBy(l => l.Left))
            {
                Ledge last = result.Count == 0 ? null : result[result.Count - 1];
                if (last != null && last.Window == l.Window && last.Y == l.Y && l.Left <= last.Right) last.Right = Math.Max(last.Right, l.Right);
                else result.Add(l);
            }
            return result;
        }
    }
}
