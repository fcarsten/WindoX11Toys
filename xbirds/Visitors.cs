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
            nextRaid = 90 + 210 * rnd.NextDouble();
            raidWish = 0;
            Flock.Reset();
            wanted = count;
            arriving = true;
            nextArrival = 0.3;
        }

        /// <summary>Changes how many there should be. With birds that stay, the rest comes or leaves now.</summary>
        public void SetCount(int count)
        {
            wanted = count;
            if (MayLeave) return;
            arriving = Birds.Count(b => !b.Departing && !b.OfFlock) < wanted;
            for (int now, before = int.MaxValue; (now = Birds.Count(b => !b.Departing && !b.OfFlock)) > wanted && now < before; before = now) Leave(now - wanted);
        }

        /// <summary>Changes which kinds may come. The others leave.</summary>
        public void SetKinds(List<Kind> kinds)
        {
            Kinds = kinds;
            foreach (Bird b in Birds.Where(b => !b.Departing && !b.OfFlock && !kinds.Contains(b.Kind) && !kinds.Any(k => k.Young == b.Kind)).ToArray()) b.Depart(ExitFor(b));
            if (Flock.Kind != null && !kinds.Contains(Flock.Kind)) Flock.Disband();
            if (!MayLeave) SetCount(wanted);
        }

        void ComeAndGo(double dt)
        {
            int now = Birds.Count(b => !b.Departing && !b.OfFlock);
            if (arriving)
            {
                if ((nextArrival -= dt) > 0) return;
                nextArrival = Math.Min(6, 30 * 2.2 / wanted) * (0.5 + rnd.NextDouble());
                // Some themes only have birds of which there is just one.
                arriving = Come(Math.Max(1, (int)(wanted * 1.1)) - now) && Birds.Count(b => !b.OfFlock) < wanted;
                return;
            }
            if (!MayLeave || Flock.IsThere) return;        // some of them are in the flock now
            // The fewer there are, the sooner others come and the later any leave.
            double full = now / (double)wanted, rate = Math.Max(0.4, wanted / 15.0) / 50 * dt;
            if (rnd.NextDouble() < rate * Math.Max(0, 1.5 - full) * (full < 0.6 ? 6 : 2)) Come((int)(wanted * 1.5) - now);
            else if (rnd.NextDouble() < rate * Math.Max(0, full - 1 / 3.0) * 1.5) Leave(now - (int)Math.Ceiling(wanted / 3.0));
        }

        // Returns false if there is nobody who could come.
        bool Come(int most)
        {
            // Kinds that are not there are more likely, and of some there is only one group.
            var from = new List<KeyValuePair<Kind, double>>();
            foreach (Kind k in Kinds)
            {
                bool there = Birds.Any(b => b.Kind == k && !b.OfFlock);
                if (k.Least > most || k.Share <= 0 || (there && k.Single) || (k.Soars && Birds.Any(b => b.Kind.Soars))) continue;
                from.Add(new KeyValuePair<Kind, double>(k, k.Share * (there ? 1 : arriving && k.Single ? 6 : 3)));
            }
            double dice = rnd.NextDouble() * from.Sum(p => p.Value);
            foreach (KeyValuePair<Kind, double> p in from) if ((dice -= p.Value) <= 0) { AddGroup(p.Key, most); return true; }
            return false;
        }

        void AddGroup(Kind kind, int most)
        {
            Ledge to = PickLedge(kind, IntPtr.Zero);
            double x = SomewhereOn(to), scale = ScaleAt(x, to.Y);
            int size = Math.Min(most, rnd.Next(kind.GroupLeast, kind.GroupMost + 1)), side, number = ++groups;
            if (!kind.Flies)
            {
                // They walk in, the young in a line behind the first.
                Spot door = Gate(x, to.Y, true, out side);
                double goal = door.X - side * (100 + 300 * rnd.NextDouble()) * scale, behind = 2 * kind.Room + 4;
                if (kind.Young != null) size = Math.Max(1, Math.Min(size, most - kind.Chicks));
                bool[] walkers = kind.Mix(size, rnd);
                for (int n = 0; n < size; n++)
                {
                    var b = new Bird(kind, door.X + side * (behind + n * (behind + 10)) * scale, door.Y, rnd) { Group = number, Female = walkers[n] };
                    b.WalkIn(NearestSeen(goal + side * n * (behind + 10) * scale, door.Y));
                    Birds.Add(b);
                    for (int i = 0; n == 0 && kind.Young != null && i < kind.Chicks; i++)
                    {
                        double place = kind.Room + kind.Young.Room + 9 + (2 * kind.Young.Room + 3) * i;
                        Birds.Add(new Bird(kind.Young, b.X + side * place * scale, door.Y, rnd, b, place) { Group = number });
                    }
                }
                return;
            }
            Spot gate = Gate(x, to.Y, false, out side);
            for (int i = 0; i < 6 && !kind.Soars && !IsSafeWay(gate.X, gate.Y, x, to.Y); i++)
            {
                to = PickLedge(kind, IntPtr.Zero);
                x = SomewhereOn(to);
                gate = Gate(x, to.Y, false, out side);
            }
            scale = ScaleAt(x, to.Y);
            if (kind.Soars)
            {
                // Not where the flock is.
                for (int i = 0; i < 8 && Flock.IsThere && Math.Abs(gate.X - Flock.CenterX) < 900 * scale; i++) gate = Gate(SomewhereOn(PickLedge(kind, IntPtr.Zero)), to.Y, false, out side);
                Rectangle f = FloorAt(gate.X, gate.Y);
                var b = new Bird(kind, gate.X + side * 140 * scale, f.Top + f.Height * (0.18 + 0.2 * rnd.NextDouble()), rnd) { Group = number, Female = kind.Mix(1, rnd)[0] };
                b.Hunter = new Hunter(b, this, rnd);
                b.Enter(new Spot { X = gate.X - side * 400 * scale, Y = b.Y }, this);
                Birds.Add(b);
                return;
            }
            bool[] females = kind.Mix(size, rnd);
            for (int i = 0; i < size; i++)
            {
                var b = new Bird(kind, gate.X + side * (20 + 50 * i) * scale, gate.Y + (rnd.NextDouble() - 0.5) * 80 * scale, rnd) { Group = number, Female = females[i] };
                Spot s;
                if (!WantsSide(b, IntPtr.Zero, out s) && !TryPlace(b, to, x, out s)) s = FindSpot(b);
                b.Enter(s, this);
                Birds.Add(b);
            }
        }

        void Leave(int most)
        {
            // Not those that have only just come.
            List<Bird[]> can = Birds.Where(b => !b.Departing && !b.OfFlock && !(b.Hunter != null && (b.Hunter.Sent || b.Hunter.Hunting))).GroupBy(b => b.Group).Select(g => g.ToArray()).Where(g => g.Length <= most && g.All(b => b.Here > (b.Kind.Soars ? 240 : 60))).ToList();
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
                // On foot it stays on its own screen, if that has such an edge.
                int k = onGround && i < 20 ? Nearest(x, y) : rnd.Next(floors.Count), s = rnd.Next(2) * 2 - 1;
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
            Spot g = OneExitFor(b);
            // Behind some edges there is another screen a little further up or down.
            for (int i = 0; i < 12 && !IsOutside(g.X, g.Y, 80 * ScaleAt(g.X, g.Y)); i++) g = OneExitFor(b);
            return g;
        }

        Spot OneExitFor(Bird b)
        {
            int side;
            double scale = ScaleAt(b.X, b.Y);
            Spot g = Gate(b.X, b.Y, !b.Kind.Flies, out side);
            g.X += side * (b.Kind.Flies ? 420 : 180) * scale;
            double most = 0.4 * Math.Abs(g.X - b.X);
            if (b.Kind.Flies) g.Y = b.Y + Math.Max(-most, Math.Min(most, g.Y - b.Y));
            return g;
        }

        // ---- For the flock ----

        /// <summary>A place in the air at the edge of the screens. Returns the side: -1 for left, 1 for right.</summary>
        public double Way(double nearX, double nearY, out double x, out double y)
        {
            int side;
            Spot g = Gate(nearX, nearY, false, out side);
            for (int i = 0; i < 8 && !IsSafeWay(g.X, g.Y, nearX, nearY); i++) g = Gate(nearX, nearY, false, out side);
            Rectangle f = FloorAt(g.X, g.Y);
            x = g.X;
            y = Math.Min(g.Y, f.Top + f.Height * 0.45);
            return side;
        }

        /// <summary>A kind that comes as a large flock, or null.</summary>
        public Kind PickFlockKind()
        {
            List<Kind> can = Kinds.Where(k => k.Flocks).ToList();
            return can.Count == 0 ? null : can[rnd.Next(can.Count)];
        }

        public Bird AddToFlock(Kind kind, double x, double y)
        {
            var b = new Bird(kind, x, y, rnd) { Group = -1, Female = kind.Mix(1, rnd)[0] };
            b.StartInFlock();
            Birds.Add(b);
            return b;
        }

        /// <summary>How many birds of the flock may stay, of those that would like to.</summary>
        public int RoomAfterFlock(int few)
        {
            // Otherwise no birds leave, so there must not be more after every visit.
            if (!MayLeave) few = Math.Max(few, wanted - Birds.Count(b => !b.Departing && !b.OfFlock));
            int most = MayLeave ? (int)(wanted * 1.5) : wanted + Math.Min(4, wanted / 3);
            return Math.Max(0, Math.Min(few, most - Birds.Count(b => !b.Departing && !b.OfFlock)));
        }

        /// <summary>How many birds can join the flock, so that it does not become empty here.</summary>
        public int SpareForFlock { get { return Math.Max(0, Birds.Count(b => !b.Departing && !b.OfFlock) - (int)Math.Ceiling(wanted / 3.0)); } }

        /// <summary>A bird leaves the flock and stays.</summary>
        public void StayFromFlock(Bird b, List<Ledge> rows)
        {
            b.OfFlock = false;
            b.Group = ++groups;
            b.FlyTo(PlaceInFlock(b, rows));
        }

        /// <summary>Looks for a place in the air that windows leave free, and not close to a bird of prey. Returns how free it is, from 0 to 1.</summary>
        public double FreeSky(Bird hawk, out double x, out double y)
        {
            x = y = 0;
            double most = 0, best = double.MinValue;
            for (int i = 0; i < 14; i++)
            {
                Rectangle f = floors[rnd.Next(floors.Count)];
                double cx = f.Left + f.Width * (0.22 + 0.56 * rnd.NextDouble()), cy = f.Top + f.Height * (0.22 + 0.26 * rnd.NextDouble());
                int free = 0;
                for (int k = 0; k < 25; k++)
                {
                    var p = new Point((int)(cx + (k % 5 - 2) * f.Width * 0.09), (int)(cy + (k / 5 - 2) * f.Height * 0.09));
                    if (!covers.Any(c => c.Contains(p))) free++;
                }
                double worth = free / 25.0 - (hawk == null ? 0 : 0.6 * Math.Max(0, 1 - Math.Abs(hawk.X - cx) / (900 * ScaleAt(cx, cy))));
                if (worth <= best) continue;
                best = worth;
                most = free / 25.0;
                x = cx;
                y = cy;
            }
            return most;
        }

        /// <summary>Edges with room for the whole flock, the best first. The ground takes the rest.</summary>
        public List<Ledge> RowsFor(int count, double x, double y)
        {
            var rows = new List<Ledge>();
            double each = 26 * ScaleAt(x, y), room = 0;
            foreach (Ledge l in tops.Where(l => !l.IsIcon && l.Right - l.Left > 5 * each).OrderByDescending(l => (l.Right - l.Left) - 0.4 * (Math.Abs(l.Clamp(x, 0) - x) + Math.Abs(l.Y - y))))
            {
                rows.Add(l);
                if ((room += l.Right - l.Left) > count * each * 1.3) return rows;
            }
            rows.AddRange(grounds.OrderByDescending(l => l.Right - l.Left).Take(2));
            return rows;
        }

        /// <summary>A free place on one of the edges for a bird of the flock.</summary>
        public Spot PlaceInFlock(Bird b, List<Ledge> rows)
        {
            Spot s;
            foreach (Ledge l in rows)
                if (rnd.Next(6) > 0 && TryPlace(b, l, l.Clamp(b.X, 0) * 0.5 + (l.Left + l.Right) * 0.25, out s) && (l.IsFloor || tops.Any(t => Holds(t, s.Window, s.X, s.Y)))) return s;
            return FindSpot(b);
        }

        /// <summary>Whether a place is this far away from all screens.</summary>
        public bool IsOutside(double x, double y, double far)
        {
            return !floors.Any(f => x >= f.Left - far && x <= f.Right + far && y >= f.Top - far && y <= f.Bottom + far);
        }
    }
}
