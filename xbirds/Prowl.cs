using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace WindoX11Toys.XBirds
{
    // What the bird of prey needs to know, and what the others do about it.
    internal sealed partial class World
    {
        /// <summary>Whether a swoop would disturb nobody: the pointer is visible, and no program has the screen to itself.</summary>
        public bool MayHunt;
        /// <summary>Seconds since the mouse or the keyboard was used.</summary>
        public double Idle;
        /// <summary>Whether it swoops at the pointer on its own.</summary>
        public bool SwoopsAtPointer = true;
        /// <summary>Whether it swoops at the starlings.</summary>
        public bool SwoopsAtFlock = true;

        /// <summary>A bird of prey in sight of the others, or null.</summary>
        public Bird Danger { get { return Birds.FirstOrDefault(b => b.Kind.Soars && !b.IsAway && !b.InFront); } }

        // Whether a bird can fly there without passing close to a bird of prey.
        bool IsSafeWay(double x, double y, double toX, double toY)
        {
            Bird hawk = Danger;
            return hawk == null || Distance(new Point((int)x, (int)y), new Point((int)toX, (int)toY), hawk.X, hawk.Y) > 300 * ScaleAt(hawk.X, hawk.Y);
        }

        Bird Hawk { get { return Birds.FirstOrDefault(b => b.Kind.Soars && !b.Departing); } }

        /// <summary>A bird is after the pointer, or on its way back from there.</summary>
        public bool PointerHunt { get { return Birds.Any(b => b.Hunter != null && b.Hunter.Hunting); } }

        /// <summary>One flies fast, in front of the windows or at the flock.</summary>
        public bool Swoops { get { return Birds.Any(b => b.Hunter != null && (b.InFront || b.Hunter.Dives)); } }

        /// <summary>The user has sent one, which has not swooped yet.</summary>
        public bool HawkSent { get { Bird h = Hawk; return raidWish > 0 || (h != null && h.Hunter.Sent); } }

        public string HawkState { get { Bird h = Hawk; return h == null ? "none" : h.IsAway ? "away" : h.InAir ? h.Hunter.State : "perched"; } }

        /// <summary>The user wants to see a swoop.</summary>
        public void SendHawk()
        {
            if (floors.Count == 0) return;
            List<Kind> can = Kinds.Where(k => k.Soars).ToList();
            if (Hawk == null && can.Count > 0) AddGroup(can[rnd.Next(can.Count)], 1);
            Bird h = Hawk;
            if (h == null) return;                     // no such bird in this theme
            h.Hunter.Send();
            h.HurryBack();
            if (h.Settled) h.Soar();
        }

        /// <summary>Goes on while windows hide everything: only birds that swoop may notice the pointer.</summary>
        public void WaitHidden(double dt)
        {
            WatchForRaid(dt);
            Bird h = Hawk;
            if (h != null && h.InAir && h.Window == IntPtr.Zero) h.Hunter.Wait(dt);
        }

        // ---- Birds that are not birds of prey, and swoop at the pointer all the same ----

        /// <summary>Some only swoop at a certain time of the year.</summary>
        public DateTime Today = DateTime.Today;
        double nextRaid, raidWish;           // seconds
        Kind sent;

        /// <summary>The user wants to see such a swoop, in any season.</summary>
        public void SendRaider(Kind kind)
        {
            if (floors.Count == 0) return;
            sent = kind;
            raidWish = 120;
            Bird b = Birds.Where(o => o.Kind == kind && !o.Departing).OrderBy(o => o.IsAway).FirstOrDefault();
            if (b == null) AddGroup(kind, 1); else b.HurryBack();
        }

        /// <summary>Whether the pointer is on a screen, or on its taskbar.</summary>
        public bool PointerOnScreen { get { return Enumerable.Range(0, floors.Count).Any(i => Rectangle.Inflate(floors[i], 0, (int)(80 * scales[i])).Contains(Pointer)); } }

        void WatchForRaid(double dt)
        {
            // One that was about to land when the user sent it.
            Bird hawk = Hawk;
            if (hawk != null && hawk.Hunter.Sent && hawk.Settled) hawk.Soar();
            nextRaid -= dt;
            raidWish -= dt;
            bool wish = raidWish > 0;
            if (!MayHunt || PointerHunt || !(wish ? Idle > 2 : SwoopsAtPointer && nextRaid <= 0 && Idle >= 20)) return;
            if (!PointerOnScreen) return;
            List<Bird> can = Birds.Where(b => b.Hunter == null && b.CanRaid && (wish ? b.Kind == sent : b.Kind.Swoops && b.Kind.IsSeason(Today))).ToList();
            if (can.Count == 0) return;
            nextRaid = 300 + 500 * rnd.NextDouble();
            raidWish = 0;
            Bird one = can[rnd.Next(can.Count)];
            one.Hunter = new Hunter(one, this, rnd);
            one.Raid();
        }

        /// <summary>A bird has given up its swoop, and lives on like before.</summary>
        public void GoOn(Bird b, double speedX, double speedY)
        {
            b.Hunter = null;
            b.FlyFrom(b.Departing ? ExitFor(b) : FindSpot(b), speedX, speedY);
        }

        /// <summary>Nothing may be in front of the windows any longer.</summary>
        public void CallOffHunt() { foreach (Bird b in Birds) if (b.Hunter != null) b.Hunter.CallOff(); }

        /// <summary>A bird of prey comes. Birds that fly flee, others do not move.</summary>
        public void Frighten(double x, double y, double reach)
        {
            foreach (Bird b in Birds)
            {
                if (!b.Settled || b.Kind.Soars) continue;
                double far = Math.Sqrt((b.X - x) * (b.X - x) + (b.Y - y) * (b.Y - y)) / reach;
                if (far > 1) continue;
                if (b.Kind.Flies) b.Startle(x, y, 0.05 + 0.5 * far + 0.2 * rnd.NextDouble(), 0);
                else b.Freeze(4 + 4 * rnd.NextDouble());
            }
        }

        // It has lost the place where it wanted to land.
        void Redirect(Bird b) { if (b.Kind.Soars || b.Hunter != null) b.Soar(); else b.FlyTo(FindSpot(b)); }

        // A bird of prey that was out of sight comes back.
        void Return(Bird b)
        {
            int side;
            Spot g = Gate(b.X, b.Y, false, out side);
            Rectangle f = FloorAt(g.X, g.Y);
            double scale = ScaleAt(g.X, g.Y);
            b.X = g.X + side * 140 * scale;
            b.Y = Math.Min(g.Y, f.Top + 0.45 * f.Height);
            b.Enter(new Spot { X = g.X - side * 400 * scale, Y = b.Y }, this);
        }

        public Rectangle AnyFloor() { return floors[rnd.Next(floors.Count)]; }

        /// <summary>Whether no window is this close to a place on the screen.</summary>
        public bool IsOpen(double x, double y, double far)
        {
            var r = new Rectangle((int)(x - far), (int)(y - far), (int)(2 * far), (int)(2 * far));
            return !IsOutside(x, y, 0) && !covers.Any(c => c.IntersectsWith(r));
        }

        /// <summary>The nearest place in the air on the same screen that no window is close to.</summary>
        public bool FindOpen(double x, double y, double far, out Spot spot)
        {
            Rectangle f = FloorAt(x, y);
            double step = far / 2, least = double.MaxValue;
            spot = new Spot();
            for (double py = f.Top + far; py <= f.Bottom - far; py += step)
                for (double px = f.Left + far; px <= f.Right - far; px += step)
                {
                    double way = (px - x) * (px - x) + (py - y) * (py - y);
                    if (way >= least || !IsOpen(px, py, far)) continue;
                    least = way;
                    spot = new Spot { X = px, Y = py };
                }
            return least < double.MaxValue;
        }

        /// <summary>A free place on the highest window top that is wide enough.</summary>
        public bool FindHighTop(Bird b, out Spot spot)
        {
            // Not so high up that it would be above the screen itself.
            foreach (Ledge l in tops.Where(l => !l.IsIcon && l.Y - FloorAt(l.Left, l.Y).Top > 100 * ScaleAt(l.Left, l.Y) && l.Right - l.Left > 160 * ScaleAt(l.Left, l.Y)).OrderBy(l => l.Y - FloorAt(l.Left, l.Y).Top))
                if (TryPlace(b, l, SomewhereOn(l), out spot)) return true;
            spot = new Spot();
            return false;
        }

        /// <summary>A place outside to which the way leads on, and up.</summary>
        /// <param name="to">The side: -1 for left, 1 for right.</param>
        public Spot WayOut(double x, double y, int to)
        {
            double scale = ScaleAt(x, y), far = 400 * scale, top = FloorAt(x, y).Top + 90 * scale;
            Rectangle f = FloorAt(x, y);
            var goal = new Spot();
            // Other screens may follow, higher or lower than this one.
            for (int i = 0; i <= floors.Count; i++)
            {
                goal.X = to < 0 ? f.Left - far : f.Right + far;
                goal.Y = Math.Max(top, y - 0.5 * Math.Abs(goal.X - x));
                f = floors.FirstOrDefault(o => goal.X > o.Left - 200 * scale && goal.X < o.Right + 200 * scale && goal.Y > o.Top - 200 * scale && goal.Y < o.Bottom + 200 * scale);
                if (f.IsEmpty) break;
            }
            return goal;
        }
    }
}
