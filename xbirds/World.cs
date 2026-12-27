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
        /// <summary>For a bird that clings to the left (-1) or right (1) side of the window.</summary>
        public int Side;
    }

    /// <summary>The birds and the places that they know. All screens together are one world.</summary>
    internal sealed partial class World
    {
        public readonly List<Bird> Birds = new List<Bird>();
        public Point Pointer = new Point(int.MinValue / 2, 0);
        readonly Random rnd;
        List<Rectangle> floors = new List<Rectangle>();
        List<double> scales = new List<double>();
        double[] ground = new double[0];                             // of each floor, which the taskbar may cover
        List<Ledge> tops = new List<Ledge>(), grounds = new List<Ledge>();   // where a bird can be seen

        List<Side> sides = new List<Side>();
        List<Rectangle> covers = new List<Rectangle>();

        public readonly Flock Flock;
        /// <summary>That may come.</summary>
        public List<Kind> Kinds = Kind.European.ToList();

        public World(Random rnd)
        {
            this.rnd = rnd;
            Flock = new Flock(this, rnd);
        }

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
        /// <param name="sides">Of windows, where a bird can cling.</param>
        /// <param name="covers">All windows.</param>
        public void SetPlaces(List<Ledge> all, List<Ledge> open, List<Side> sides, List<Rectangle> covers)
        {
            this.sides = sides;
            this.covers = new List<Rectangle>(covers);
            for (int i = 0; i < floors.Count; i++)
            {
                double middle = floors[i].Left + floors[i].Width / 2.0;
                Ledge l = all.FirstOrDefault(x => x.IsFloor && middle >= x.Left && middle < x.Right && x.Y > floors[i].Top && x.Y <= floors[i].Bottom);
                ground[i] = l == null ? floors[i].Bottom : l.Y;
            }
            tops = open.Where(l => !l.IsFloor).ToList();
            grounds = open.Where(l => l.IsFloor).ToList();
            foreach (Bird b in Birds)
            {
                if (b.Window == IntPtr.Zero || HasHold(b)) continue;
                if (b.InAir) Redirect(b); else Scatter(b, b.X, b.Y, 0);
            }
        }

        bool HasHold(Bird b)
        {
            if (b.Side == 0) return tops.Any(l => Holds(l, b.Window, b.PlaceX, b.PlaceY));
            return sides.Any(s => s.Window == b.Window && s.Of == b.Side && Math.Abs(s.X - b.PlaceX) < 3 && b.PlaceY >= s.Top && b.PlaceY <= s.Bottom);
        }

        static bool Holds(Ledge l, IntPtr window, double x, double y) { return l.Window == window && Math.Abs(l.Y - y) < 3 && x >= l.Left - 2 && x <= l.Right + 2; }

        /// <summary>A window has moved. Birds go along, unless it is too fast for them.</summary>
        public void MoveWindow(IntPtr window, Rectangle was, Rectangle now)
        {
            // One that only gets wider or narrower does not take birds on its top along.
            double alongTop = was.Width == now.Width ? now.Left - was.Left : 0, dy = now.Top - was.Top;
            foreach (Side s in sides)
                if (s.Window == window) { s.X += s.Of < 0 ? now.Left - was.Left : now.Right - was.Right; s.Top += dy; s.Bottom += dy; }
            foreach (Bird b in Birds)
            {
                if (b.Window != window) continue;
                double dx = b.Side == 0 ? alongTop : b.Side < 0 ? now.Left - was.Left : now.Right - was.Right, most = 28 * ScaleAt(b.X, b.Y);
                // One that is minimized goes far away in one jump. The birds stay and fly up.
                if (!b.InAir && dx * dx + dy * dy > 100 * most * most) { Scatter(b, b.X, b.Y, 0); continue; }
                b.Ride(dx, dy);
                if (!b.InAir && dx * dx + dy * dy > most * most) Scatter(b, b.X, b.Y, 0);
            }
            // Until the next look at all windows.
            foreach (Ledge l in tops) if (l.Window == window) { l.Left += alongTop; l.Right += alongTop; l.Y += dy; }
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

        /// <summary>Whether any of its young can still be seen.</summary>
        public bool IsFollowed(Bird leader) { return Birds.Any(b => b.Leader == leader && !IsOutside(b.X, b.Y, 20 * ScaleAt(b.X, b.Y))); }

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
            if (IsNearPointer(who.Kind, x, y, scale)) return false;
            foreach (Bird b in Birds)
            {
                // Nobody lands close to a bird of prey.
                if (b != who && b.Kind.Soars && !b.InAir && !b.IsAway && Math.Abs(b.X - x) < 230 * scale && Math.Abs(b.Y - y) < 200 * scale) return false;
                if (b != who && b.Window == window && Math.Abs(b.PlaceY - y) < 40 * scale && Math.Abs(b.PlaceX - x) < (b.Kind.Room + who.Kind.Room) * scale) return false;
            }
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
            for (int i = 0; i < 240; i++)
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
            if (WantsSide(b, not, out s)) return s;
            for (int i = 0; i < 6; i++)
            {
                Ledge l = PickLedge(b.Kind, not);
                if (TryPlace(b, l, SomewhereOn(l), out s)) return s;
            }
            // Everything is taken. On the ground it does not matter.
            int f = rnd.Next(floors.Count);
            return new Spot { X = floors[f].Left + floors[f].Width * (0.1 + 0.8 * rnd.NextDouble()), Y = ground[f] };
        }

        bool WantsSide(Bird b, IntPtr not, out Spot spot)
        {
            spot = new Spot();
            return b.Kind.Clings && rnd.NextDouble() < b.Kind.Sides && FindSide(b, not, out spot);
        }

        // Low, to have a way up.
        bool FindSide(Bird b, IntPtr not, out Spot spot)
        {
            spot = new Spot();
            List<Side> from = sides.Where(s => s.Window != not).ToList();
            if (from.Count == 0) from = sides;
            for (int i = 0; i < 8 && from.Count > 0; i++)
            {
                double dice = rnd.NextDouble() * from.Sum(s => s.Bottom - s.Top);
                Side to = from.FirstOrDefault(s => (dice -= s.Bottom - s.Top) <= 0) ?? from[0];
                double scale = ScaleAt(to.X, to.Top), y = to.Top + (to.Bottom - to.Top) * (0.35 + 0.6 * rnd.NextDouble());
                y = Math.Max(to.Top + 40 * scale, Math.Min(to.Bottom - 34 * scale, y));
                if (!IsFree(b, to.Window, to.X, y, scale)) continue;
                spot = new Spot { X = to.X, Y = y, Window = to.Window, Side = to.Of };
                return true;
            }
            return false;
        }

        /// <summary>How far up and down a clinging bird can go.</summary>
        public bool ClimbRange(Bird b, out double top, out double bottom)
        {
            Side s = sides.FirstOrDefault(x => x.Window == b.Window && x.Of == b.Side && Math.Abs(x.X - b.X) < 3 && b.Y >= x.Top && b.Y <= x.Bottom);
            double scale = ScaleAt(b.X, b.Y);
            top = s == null ? b.Y : Math.Min(b.Y, s.Top + 36 * scale);
            bottom = s == null ? b.Y : Math.Max(b.Y, s.Bottom - 30 * scale);
            return s != null;
        }

        /// <summary>A bird flies somewhere else, and some of its kind that are close to it come along.</summary>
        public void Move(Bird first)
        {
            if (first.OfFlock) return;                 // only with all the others
            double scale = ScaleAt(first.X, first.Y), x = first.X, y = first.Y;
            IntPtr from = first.Window;
            if (first.Kind.Soars) { first.Soar(); return; }
            if (first.Kind.Clings)
            {
                // One that rarely does so stays with the others otherwise.
                Spot side;
                IntPtr not = rnd.Next(3) == 0 ? IntPtr.Zero : from;
                if (WantsSide(first, not, out side)) { first.FlyTo(side); return; }
                if (first.Kind.Sides > 0.5) { first.FlyTo(FindSpot(first, not)); return; }
            }
            Ledge to = PickLedge(first.Kind, from);
            double around = SomewhereOn(to);
            for (int i = 0; !IsSafeWay(x, y, around, to.Y); i++)
            {
                if (i == 6) return;                    // it waits until the bird of prey is somewhere else
                to = PickLedge(first.Kind, from);
                around = SomewhereOn(to);
            }
            foreach (Bird b in Birds)
            {
                if (b != first && (b.Kind != first.Kind || b.OfFlock || !b.Settled || b.Window != from || Math.Abs(b.X - x) > 200 * scale || Math.Abs(b.Y - y) > 40 * scale || rnd.Next(4) == 0)) continue;
                Spot s;
                b.FlyTo(TryPlace(b, to, around, out s) ? s : FindSpot(b, from));
            }
        }

        public void Update(double dt)
        {
            if (floors.Count == 0) return;
            WatchPointer(dt);
            ComeAndGo(dt);
            WatchForRaid(dt);
            Flock.Update(dt);
            foreach (Bird b in Birds) b.Update(dt, this);
            Birds.RemoveAll(b => b.Gone || (b.Leader != null && b.Leader.Gone));
        }
    }
}
