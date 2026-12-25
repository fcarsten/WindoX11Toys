using System;
using System.Drawing;
using System.Linq;

namespace WindoX11Toys.XBirds
{
    // What frightens birds, how it spreads, and how they get used to it.
    internal sealed partial class World
    {
        Point lastPointer = new Point(int.MinValue / 2, 0);
        double usedToPointer, usedToWindows, pointerPause;       // 0 for not at all, 1 for completely

        void WatchPointer(double dt)
        {
            usedToPointer *= Math.Exp(-dt / 90);
            usedToWindows *= Math.Exp(-dt / 90);
            pointerPause -= dt;
            Point from = lastPointer;
            lastPointer = Pointer;
            if (from.X < int.MinValue / 4 || Pointer.X < int.MinValue / 4 || dt <= 0) return;
            double mx = Pointer.X - from.X, my = Pointer.Y - from.Y, speed = Math.Sqrt(mx * mx + my * my) / dt;
            bool noticed = false;
            foreach (Bird b in Birds)
            {
                if (!b.Settled || b.Unmoved > 0 || b.Kind.Soars) continue;
                double scale = ScaleAt(b.X, b.Y), reach = b.Kind.Shy * scale * (1 - 0.7 * usedToPointer);
                bool fast = speed > 700 * scale;
                if (speed < 40 * scale || Distance(from, Pointer, b.X, b.Y - 20 * scale) > (fast ? reach : reach * 0.35)) continue;
                b.Unmoved = 2;
                noticed = true;
                if (rnd.NextDouble() > (fast ? 0.9 : 0.6) * (1 - 0.95 * usedToPointer)) continue;
                // Some only hop aside.
                if (b.Window == IntPtr.Zero && b.Leader == null && b.Kind.Flies && rnd.NextDouble() < 0.35) b.RunFrom(Pointer.X, (40 + 50 * rnd.NextDouble()) * scale, this);
                else b.Startle(Pointer.X, Pointer.Y, 0.05 + 0.25 * rnd.NextDouble(), 0);
            }
            if (!noticed || pointerPause > 0) return;
            pointerPause = 1;
            usedToPointer = Math.Min(1, usedToPointer + 0.15);
        }

        // Of a point from the way of the pointer.
        static double Distance(Point a, Point b, double x, double y)
        {
            double dx = b.X - a.X, dy = b.Y - a.Y, all = dx * dx + dy * dy;
            double t = all == 0 ? 0 : Math.Max(0, Math.Min(1, ((x - a.X) * dx + (y - a.Y) * dy) / all));
            dx = a.X + t * dx - x;
            dy = a.Y + t * dy - y;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>A window has appeared or gone. Birds near it flee.</summary>
        public void WindowAlarm(Rectangle area)
        {
            bool noticed = false;
            foreach (Bird b in Birds)
            {
                if (!b.Settled) continue;
                double scale = ScaleAt(b.X, b.Y), y = b.Y - 20 * scale, reach = 110 * scale;
                double x0 = Math.Max(area.Left, Math.Min(area.Right, b.X)), y0 = Math.Max(area.Top, Math.Min(area.Bottom, y));
                double far = Math.Sqrt((x0 - b.X) * (x0 - b.X) + (y0 - y) * (y0 - y));
                if (far > reach) continue;
                noticed = true;
                if (rnd.NextDouble() < (1 - 0.6 * far / reach) * (1 - 0.9 * usedToWindows)) b.Startle(x0, y0, 0.03 + 0.2 * rnd.NextDouble(), 0);
            }
            if (noticed) usedToWindows = Math.Min(1, usedToWindows + 0.2);
        }

        /// <summary>A bird flees, and its neighbours may do so a moment later.</summary>
        /// <param name="wave">How many birds have passed on the alarm.</param>
        public void Scatter(Bird b, double fromX, double fromY, int wave)
        {
            double scale = ScaleAt(b.X, b.Y), reach = 170 * scale;
            foreach (Bird o in Birds)
            {
                if (o == b || !o.Settled || o.Unmoved > 0) continue;
                double far = Math.Sqrt((o.X - b.X) * (o.X - b.X) + (o.Y - b.Y) * (o.Y - b.Y));
                if (far < reach && rnd.NextDouble() < 0.65 * (1 - far / reach) * Math.Pow(0.75, wave))
                    o.Startle(fromX, fromY, 0.08 + 0.3 * far / reach + 0.1 * rnd.NextDouble(), wave + 1);
            }
            if (!b.Kind.Flies) { b.RunFrom(fromX, (150 + 150 * rnd.NextDouble()) * scale, this); return; }
            if (MayLeave && rnd.NextDouble() < 0.3) { b.Flee(ExitFor(b), true); return; }
            // The best of several places: far from the cause, and not on the other side of it.
            Spot best = new Spot();
            double most = double.MinValue;
            for (int i = 0; i < 6; i++)
            {
                Spot s = FindSpot(b, b.Window);
                double dx = s.X - fromX, dy = s.Y - fromY, worth = Math.Min(800 * scale, Math.Sqrt(dx * dx + dy * dy));
                if ((s.X - fromX) * (b.X - fromX) < 0) worth *= 0.5;
                if (worth > most) { most = worth; best = s; }
            }
            b.Flee(best, false);
        }

        /// <summary>A bird that fled has calmed down. Most return to where they were, some go elsewhere.</summary>
        public void SendHome(Bird b)
        {
            Spot home = b.Home, to;
            double scale = ScaleAt(home.X, home.Y), dx = Pointer.X - home.X, dy = Pointer.Y - home.Y, near = b.Kind.Shy * 1.3 * scale;
            if (b.Leader != null || !b.Kind.Flies) return;
            // Not if the pointer is there now.
            bool again = dx * dx + dy * dy < near * near;
            if (!again && rnd.NextDouble() < 0.75)
            {
                Ledge l = (home.Window == IntPtr.Zero ? grounds : tops).FirstOrDefault(x => x.Window == home.Window && home.X >= x.Left && home.X <= x.Right);
                if (l != null && TryPlace(b, l, home.X, out to)) { b.FlyTo(to); return; }
            }
            if (b.IsAway) b.FlyTo(FindSpot(b));
        }
    }
}
