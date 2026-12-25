using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace WindoX11Toys.XBirds
{
    // Who comes and goes, so that there are always some birds and never too many.
    internal sealed partial class World
    {
        /// <summary>Whether birds can leave the screens and others come.</summary>
        public bool MayLeave = true;
        int wanted = 15, groups;
        bool arriving;                       // at the start
        double nextArrival;

        /// <summary>Begins with an empty desktop, to which about this many birds come.</summary>
        public void Restart(int count)
        {
            Birds.Clear();
            wanted = count;
            arriving = true;
            nextArrival = 0.3;
        }

        void ComeAndGo(double dt)
        {
            int now = Birds.Count(b => !b.Departing);
            if (arriving)
            {
                if ((nextArrival -= dt) > 0) return;
                nextArrival = Math.Min(6, 30 * 2.2 / wanted) * (0.5 + rnd.NextDouble());
                Come(Math.Max(1, (int)(wanted * 1.1)) - now);
                arriving = Birds.Count < wanted;
                return;
            }
            if (!MayLeave) return;
            // The fewer there are, the sooner others come and the later any leave.
            double full = now / (double)wanted, rate = Math.Max(0.4, wanted / 15.0) / 50 * dt;
            if (rnd.NextDouble() < rate * Math.Max(0, 1.5 - full) * (full < 0.6 ? 6 : 2)) Come((int)(wanted * 1.5) - now);
            else if (rnd.NextDouble() < rate * Math.Max(0, full - 1 / 3.0) * 1.5) Leave(now - (int)Math.Ceiling(wanted / 3.0));
        }

        static int SizeOf(Kind k) { return k.Young != null ? 1 + Young : k.GroupLeast; }
        const int Young = 4;

        void Come(int most)
        {
            // Kinds that are not there are more likely, and of some there is only one group.
            var from = new List<KeyValuePair<Kind, double>>();
            foreach (Kind k in Kind.All)
            {
                bool there = Birds.Any(b => b.Kind == k);
                if (SizeOf(k) > most || (there && k.Share == 1)) continue;
                from.Add(new KeyValuePair<Kind, double>(k, k.Share * (there ? 1 : arriving && k.Share == 1 ? 6 : 3)));
            }
            double dice = rnd.NextDouble() * from.Sum(p => p.Value);
            foreach (KeyValuePair<Kind, double> p in from) if ((dice -= p.Value) <= 0) { AddGroup(p.Key, most); return; }
        }

        void AddGroup(Kind kind, int most)
        {
            Ledge to = PickLedge(kind, IntPtr.Zero);
            double x = SomewhereOn(to), scale = ScaleAt(x, to.Y);
            int size = Math.Min(most, rnd.Next(kind.GroupLeast, kind.GroupMost + 1)), side, number = ++groups;
            if (!kind.Flies)
            {
                // They walk in.
                Spot door = Gate(x, to.Y, true, out side);
                var parent = new Bird(kind, door.X + side * 40 * scale, door.Y, rnd) { Group = number };
                parent.WalkIn(NearestSeen(door.X - side * (100 + 300 * rnd.NextDouble()) * scale, door.Y));
                Birds.Add(parent);
                for (int i = 0; kind.Young != null && i < Young; i++) Birds.Add(new Bird(kind.Young, parent.X + side * (34 + 17 * i) * scale, door.Y, rnd, parent, 34 + 17 * i) { Group = number });
                return;
            }
            Spot gate = Gate(x, to.Y, false, out side);
            if (kind.Soars)
            {
                Rectangle f = FloorAt(gate.X, gate.Y);
                var b = new Bird(kind, gate.X + side * 380 * scale, f.Top + f.Height * (0.18 + 0.2 * rnd.NextDouble()), rnd) { Group = number };
                b.Enter(new Spot { X = f.Left + f.Width * (0.2 + 0.6 * rnd.NextDouble()), Y = b.Y }, this);
                Birds.Add(b);
                return;
            }
            for (int i = 0; i < size; i++)
            {
                var b = new Bird(kind, gate.X + side * (20 + 50 * i) * scale, gate.Y + (rnd.NextDouble() - 0.5) * 80 * scale, rnd) { Group = number };
                Spot s;
                if (!TryPlace(b, to, x, out s)) s = FindSpot(b);
                b.Enter(s, this);
                Birds.Add(b);
            }
        }

        void Leave(int most)
        {
            List<Bird[]> can = Birds.Where(b => !b.Departing).GroupBy(b => b.Group).Select(g => g.ToArray()).Where(g => g.Length <= most).ToList();
            if (can.Count == 0) return;
            foreach (Bird b in can[rnd.Next(can.Count)]) b.Depart(ExitFor(b));
        }

        // ---- The edges of the screens, but not where another screen follows ----

        /// <summary>A place at such an edge, more likely a near one.</summary>
        /// <param name="side">Where it is outside: -1 for left, 1 for right.</param>
        Spot Gate(double x, double y, bool onGround, out int side)
        {
            Spot best = new Spot();
            side = 0;
            double least = double.MaxValue;
            for (int i = 0, found = 0; i < 40 && found < 3; i++)
            {
                int k = rnd.Next(floors.Count), s = rnd.Next(2) * 2 - 1;
                Rectangle f = floors[k];
                double gx = s < 0 ? f.Left : f.Right, gy = onGround ? ground[k] : f.Top + f.Height * (0.1 + 0.55 * rnd.NextDouble());
                // There may be a taskbar in between.
                if (floors.Any(o => o.Contains((int)gx + s * 30, (int)gy - 5) || o.Contains((int)gx + s * 150, (int)gy - 5))) continue;
                found++;
                double far = Math.Abs(gx - x) + Math.Abs(gy - y);
                if (far >= least) continue;
                least = far;
                side = s;
                best = new Spot { X = gx, Y = gy };
            }
            if (side != 0) return best;
            // Never seen: screens all around. Then the leftmost.
            side = -1;
            int first = Enumerable.Range(0, floors.Count).OrderBy(i => floors[i].Left).First();
            return new Spot { X = floors[first].Left, Y = onGround ? ground[first] : floors[first].Top + floors[first].Height * 0.3 };
        }

        /// <summary>A goal far enough outside that the bird does not slow down before it is out of sight.</summary>
        Spot ExitFor(Bird b)
        {
            int side;
            double scale = ScaleAt(b.X, b.Y);
            Spot g = Gate(b.X, b.Y, !b.Kind.Flies, out side);
            g.X += side * (b.Kind.Soars ? 900 : b.Kind.Flies ? 420 : 180) * scale;
            double most = 0.4 * Math.Abs(g.X - b.X);
            if (b.Kind.Flies) g.Y = b.Y + Math.Max(-most, Math.Min(most, g.Y - b.Y));
            return g;
        }

        /// <summary>Whether a place is this far away from all screens.</summary>
        public bool IsOutside(double x, double y, double far)
        {
            return !floors.Any(f => x >= f.Left - far && x <= f.Right + far && y >= f.Top - far && y <= f.Bottom + far);
        }
    }
}
