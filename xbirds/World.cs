using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace WindoX11Toys.XBirds
{
    /// <summary>A place to land.</summary>
    internal struct Spot
    {
        public double X, Y;
        /// <summary>The window or icon, or zero for the ground.</summary>
        public IntPtr Window;
    }

    /// <summary>The birds and the places that they know. All screens together are one world.</summary>
    internal sealed class World
    {
        public readonly List<Bird> Birds = new List<Bird>();
        public Point Pointer = new Point(int.MinValue / 2, 0);
        readonly Random rnd;
        List<Rectangle> floors = new List<Rectangle>();
        List<double> scales = new List<double>();
        double[] ground = new double[0];                             // of each floor, which the taskbar may cover
        List<Ledge> tops = new List<Ledge>(), grounds = new List<Ledge>();   // where a bird can be seen

        public World(Random rnd) { this.rnd = rnd; }

        /// <summary>Tells it about the screens.</summary>
        /// <param name="scales">For each of them, 1 for the usual size.</param>
        public void SetFloors(List<Rectangle> floors, List<double> scales)
        {
            this.floors = floors;
            this.scales = scales;
            if (ground.Length != floors.Count) ground = floors.Select(f => (double)f.Bottom).ToArray();
        }

        /// <summary>Tells it what there is to stand on now. Birds that have lost their place fly up.</summary>
        /// <param name="all">With what windows hide.</param>
        /// <param name="open">Only where a bird can be seen.</param>
        public void SetPlaces(List<Ledge> all, List<Ledge> open)
        {
            for (int i = 0; i < floors.Count; i++)
            {
                double middle = floors[i].Left + floors[i].Width / 2.0;
                Ledge l = all.FirstOrDefault(x => x.IsFloor && middle >= x.Left && middle < x.Right && x.Y > floors[i].Top && x.Y <= floors[i].Bottom);
                ground[i] = l == null ? floors[i].Bottom : l.Y;
            }
            tops = open.Where(l => !l.IsFloor).ToList();
            grounds = open.Where(l => l.IsFloor).ToList();
            foreach (Bird b in Birds)
                if (b.Window != IntPtr.Zero && !tops.Any(l => Holds(l, b.Window, b.PlaceX, b.PlaceY))) b.FlyTo(FindSpot(b));
        }

        static bool Holds(Ledge l, IntPtr window, double x, double y) { return l.Window == window && Math.Abs(l.Y - y) < 3 && x >= l.Left - 2 && x <= l.Right + 2; }

        /// <summary>A window has moved. Birds go along, unless it is too fast for them.</summary>
        public void MoveWindow(IntPtr window, double dx, double dy)
        {
            foreach (Bird b in Birds)
            {
                if (b.Window != window) continue;
                double most = 28 * ScaleAt(b.X, b.Y);
                b.Ride(dx, dy);
                if (!b.InAir && dx * dx + dy * dy > most * most) b.FlyTo(FindSpot(b, window));
            }
            // Until the next look at all windows.
            foreach (Ledge l in tops) if (l.Window == window) { l.Left += dx; l.Right += dx; l.Y += dy; }
        }

        int Nearest(double x, double y)
        {
            int best = 0;
            double least = double.MaxValue;
            y -= 1;                          // feet are on the line below the last one
            for (int i = 0; i < floors.Count; i++)
            {
                double dx = Math.Max(0, Math.Max(floors[i].Left - x, x - floors[i].Right + 1)), dy = Math.Max(0, Math.Max(floors[i].Top - y, y - floors[i].Bottom + 1)), far = dx * dx + dy * dy;
                if (far < least) { least = far; best = i; }
            }
            return best;
        }

        public Rectangle FloorAt(double x, double y) { return floors[Nearest(x, y)]; }
        public double ScaleAt(double x, double y) { return scales[Nearest(x, y)]; }
        public double GroundAt(double x, double y) { return ground[Nearest(x, y)]; }

        /// <summary>The nearest place to x on the same floor as another place.</summary>
        public double KeepOnFloor(double x, double fromX, double fromY)
        {
            Rectangle f = FloorAt(fromX, fromY);
            double edge = 30 * ScaleAt(fromX, fromY);
            return Math.Max(f.Left + edge, Math.Min(f.Right - edge, x));
        }

        /// <summary>Whether no window hides a bird on the ground here.</summary>
        public bool IsSeen(double x, double y) { return grounds.Any(l => Math.Abs(l.Y - y) < 60 && x >= l.Left && x <= l.Right); }

        /// <summary>The nearest place on the same ground where a bird can be seen, or x if there is none.</summary>
        public double NearestSeen(double x, double y)
        {
            Rectangle f = FloorAt(x, y);
            double margin = 24 * ScaleAt(x, y), best = x, least = double.MaxValue;
            foreach (Ledge l in grounds)
            {
                double left = Math.Max(l.Left, f.Left) + margin, right = Math.Min(l.Right, f.Right) - margin;
                if (Math.Abs(l.Y - y) >= 60 || left > right) continue;
                double to = Math.Max(left, Math.Min(right, x));
                if (Math.Abs(to - x) < least) { least = Math.Abs(to - x); best = to; }
            }
            return best;
        }

        // ---- Finding a place ----

        bool IsFree(Bird who, IntPtr window, double x, double y, double scale)
        {
            foreach (Bird b in Birds)
                if (b != who && !b.Kind.Soars && b.Window == window && Math.Abs(b.PlaceY - y) < 40 * scale && Math.Abs(b.PlaceX - x) < (b.Kind.Room + who.Kind.Room) * scale) return false;
            return true;
        }

        /// <summary>Whether a bird can go to there on the ground without ending up in another.</summary>
        public bool HasRoom(Bird b, double x) { return IsFree(b, IntPtr.Zero, x, b.Y, ScaleAt(b.X, b.Y)); }

        /// <summary>Whether a bird on a window can go sideways to there, without pushing others aside.</summary>
        public bool CanShuffle(Bird b, double to)
        {
            double scale = ScaleAt(b.X, b.Y), room = b.Kind.Room * scale;
            if (!tops.Any(l => Holds(l, b.Window, b.X, b.Y) && to >= l.Left + room && to <= l.Right - room)) return false;
            return IsFree(b, b.Window, to, b.Y, scale) && !Birds.Any(o => o != b && o.Window == b.Window && (o.PlaceX - b.X) * (o.PlaceX - to) < 0);
        }

        /// <summary>Chooses an edge for a bird, or for several that stay together.</summary>
        /// <param name="not">A window to stay away from.</param>
        Ledge PickLedge(Kind kind, IntPtr not)
        {
            // Wide windows are better than narrow ones, and there may be very many icons.
            Func<Ledge, double> worth = l => l.IsIcon ? 0.25 : Math.Min(3, Math.Sqrt((l.Right - l.Left) / 200));
            List<Ledge> from = rnd.NextDouble() < kind.Perches ? tops.Where(l => l.Window != not).ToList() : null;
            if (from == null || from.Count == 0) { from = grounds; worth = l => l.Right - l.Left; }
            double dice = rnd.NextDouble() * from.Sum(worth);
            foreach (Ledge l in from) if ((dice -= worth(l)) <= 0) return l;
            // Windows cover all of the ground. Then it is behind them.
            int i = rnd.Next(floors.Count);
            return new Ledge { Left = floors[i].Left, Right = floors[i].Right, Y = ground[i] };
        }

        bool TryPlace(Bird b, Ledge l, double around, out Spot spot)
        {
            double scale = ScaleAt(around, l.Y), room = b.Kind.Room * scale;
            spot = new Spot { X = l.Clamp(around, room), Y = l.Y, Window = l.Window };
            if (l.IsFloor) around += (rnd.NextDouble() - 0.5) * 200 * scale;
            // The nearest free place to either side.
            for (int i = 0; i < 80; i++)
            {
                double x = around + (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * room * 0.5;
                if (x < l.Left + room || x > l.Right - room || !IsFree(b, l.Window, x, l.Y, scale)) continue;
                spot.X = x;
                return true;
            }
            return false;
        }

        double SomewhereOn(Ledge l) { return l.Left + (l.Right - l.Left) * rnd.NextDouble(); }

        Spot FindSpot(Bird b, IntPtr not = default(IntPtr))
        {
            Spot s = new Spot();
            for (int i = 0; i < 6; i++)
            {
                Ledge l = PickLedge(b.Kind, not);
                if (TryPlace(b, l, SomewhereOn(l), out s)) return s;
            }
            // Everything is taken. On the ground it does not matter.
            int f = rnd.Next(floors.Count);
            return new Spot { X = floors[f].Left + floors[f].Width * (0.1 + 0.8 * rnd.NextDouble()), Y = ground[f] };
        }

        /// <summary>A bird flies somewhere else, and some of its kind that are close to it come along.</summary>
        public void Move(Bird first)
        {
            double scale = ScaleAt(first.X, first.Y), x = first.X, y = first.Y;
            IntPtr from = first.Window;
            Ledge to = PickLedge(first.Kind, from);
            double around = SomewhereOn(to);
            foreach (Bird b in Birds)
            {
                if (b != first && (b.Kind != first.Kind || b.InAir || b.Window != from || Math.Abs(b.X - x) > 200 * scale || Math.Abs(b.Y - y) > 40 * scale || rnd.Next(4) == 0)) continue;
                Spot s;
                b.FlyTo(TryPlace(b, to, around, out s) ? s : FindSpot(b, from));
            }
        }

        // ---- The company ----

        /// <summary>Makes a mixed company of about this many birds.</summary>
        public void Populate(int count)
        {
            Birds.Clear();
            if (floors.Count == 0) return;
            foreach (Kind k in Kind.All.Where(k => k.Share == 1 && Birds.Count < count)) AddGroup(k);      // one of each of the special ones
            Kind[] lots = Kind.All.Where(k => k.Share > 1).SelectMany(k => Enumerable.Repeat(k, k.Share)).ToArray();
            while (Birds.Count < count) AddGroup(lots[rnd.Next(lots.Length)]);
        }

        void AddGroup(Kind kind)
        {
            Ledge to = PickLedge(kind, IntPtr.Zero);
            double x = SomewhereOn(to), scale = ScaleAt(x, to.Y);
            Rectangle f = FloorAt(x, to.Y);
            if (!kind.Flies)
            {
                x = to.Clamp(x, 30 * scale);
                var parent = new Bird(kind, x, to.Y, rnd);
                Birds.Add(parent);
                for (int i = 0; kind.Young != null && i < 4; i++) Birds.Add(new Bird(kind.Young, x, to.Y, rnd, parent, 34 + 17 * i));
                return;
            }
            bool fromLeft = rnd.Next(2) == 0;
            int size = rnd.Next(kind.GroupLeast, kind.GroupMost + 1);
            for (int i = 0; i < size; i++)
            {
                double startX = kind.Soars ? x : fromLeft ? f.Left - (20 + 50 * i) * scale : f.Right + (20 + 50 * i) * scale;
                var b = new Bird(kind, startX, f.Top + f.Height * (0.2 + 0.4 * rnd.NextDouble()), rnd);
                Spot s = new Spot { X = x, Y = b.Y };
                if (!kind.Soars && !TryPlace(b, to, x, out s)) s = FindSpot(b);
                b.Enter(s, this);
                Birds.Add(b);
            }
        }

        public void Update(double dt)
        {
            if (floors.Count == 0) return;
            foreach (Bird b in Birds) b.Update(dt, this);
        }
    }
}
