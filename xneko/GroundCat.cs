using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace WindoX11Toys.XNeko
{
    /// <summary>
    /// A cat with its feet on the ground. It walks along ledges and jumps between them to get
    /// close to the pointer. Now and then it leaps at the pointer, and falls back down.
    /// Knows nothing about windows or drawing. Lengths are in pixels, mostly times its size.
    /// </summary>
    internal sealed class GroundCat
    {
        const double StepsPerSecond = 8;
        const double Highest = 10;           // that it leaps at the pointer. A ledge can be any height.
        const double Widest = 6;             // gap that it can cross
        const double Worthwhile = 2;         // how much closer to the pointer another ledge has to be
        const double Gravity = 55;           // per second squared
        const double Margin = 0.35;          // from the middle of the cat to the end of a ledge
        // How far the paws reach, from the middle of the cat to the side and from its feet up.
        const double SidePaw = 0.47, HighPaw = 0.22, SideReach = 0.87, HighReach = 1;
        const double LowPaw = 0.17, LowReach = 0.36;           // down over the edge of a window
        const int BoredAfter = 160;          // steps without the pointer moving
        const int MostLeaps = 3;             // at a pointer that does not move

        /// <summary>The middle of the cat, and its feet.</summary>
        public double X, Feet;
        public Pose Pose = Pose.Awake;
        /// <summary>Since the pose began.</summary>
        public int Steps;
        /// <summary>What it stands on, or null in the air.</summary>
        public Ledge Ground { get; private set; }
        public bool InAir { get { return Ground == null; } }
        public bool Walking { get; private set; }
        /// <summary>In pixels per second.</summary>
        public double Speed = 256;
        /// <summary>How far the pointer may move unnoticed.</summary>
        public double Idle = 6;

        double size;
        List<Ledge> ledges = new List<Ledge>();
        readonly Random rnd;
        double stepLeft;
        int lasts;

        // On the ground
        bool interested = true;
        Point seen;
        int calm, leaps, leapIn, clawIn;     // in steps
        bool arrived;                        // at a new place on a window, and has not pawed down there yet
        int sincePaw = 1000;                 // steps since it pawed down
        double walkedFrom;
        bool caught;                         // it has clawed at the pointer, once is enough
        /// <summary>Where its paws are when it claws to the side or down, in the units of <see cref="Cat"/>.</summary>
        public float Paw = Cat.UsualPaw;
        double goX;                          // where it walks to
        Action jump;                         // after crouching

        // In the air
        double vx, vy;
        Ledge target;                        // null: whatever comes first
        bool leaping;                        // at the pointer

        public GroundCat(double x, double feet, double size, Point pointer, Random rnd)
        {
            X = x;
            Feet = feet;
            this.size = size;
            this.rnd = rnd;
            seen = pointer;
            leapIn = NextLeap();
            clawIn = NextClaw();
            Pose = Pose.FallRight;
        }

        int NextLeap() { return rnd.Next(70, 160); }

        int NextClaw() { return rnd.Next(80, 200); }

        double Middle { get { return Feet - size / 2; } }

        static double Distance(double dx, double dy) { return Math.Sqrt(dx * dx + dy * dy); }

        bool IsLeft { get { return Pose == Pose.Left || Pose == Pose.CrouchLeft || Pose == Pose.LeapLeft || Pose == Pose.FallLeft || Pose == Pose.ClawLeft; } }

        void Become(Pose p, int forSteps)
        {
            Pose = p;
            Steps = 0;
            lasts = forSteps;
        }

        // ---- The ground changes -------------------------------------------------------------

        /// <summary>Tells it what there is to stand on now. It rides along if its window
        /// moves. If that goes, it jumps to something close by or falls.</summary>
        public void SetLedges(List<Ledge> now, double newSize)
        {
            size = newSize;
            ledges = now;
            if (target != null) target = now.FirstOrDefault(l => l.Window == target.Window && Math.Abs(l.Y - target.Y) < 2 && Holds(l, l.Clamp(X, 0)));
            if (Ground == null) return;
            List<Ledge> same = now.Where(l => l.Window == Ground.Window).ToList();
            if (Ground.IsFloor)
            {
                // The taskbar may have come or gone.
                Ledge floor = same.Where(l => Holds(l, X)).OrderBy(l => Math.Abs(l.Y - Feet)).FirstOrDefault();
                if (floor == null || floor.Y > Feet + 1) { Fall(); return; }
                Ground = floor;
                Feet = floor.Y;
                return;
            }
            if (same.Count > 0) Ride(same[0].Corner);
            Ledge still = same.FirstOrDefault(l => Holds(l, X));
            if (still != null) { Ground = still; return; }
            Fall();
            Ledge rescue = Nearby();
            if (rescue != null) JumpTo(rescue.Clamp(X, size * Margin), rescue.Y, rescue);
        }

        // Something other than the floor to save itself on, unless it falls onto that anyway.
        Ledge Nearby()
        {
            Ledge best = ledges.Where(l => !l.IsFloor && l.Y > Feet - 4 * size && l.Y < Feet + Highest * size &&
                Math.Abs(l.Clamp(X, size * Margin) - X) < Widest * size).
                OrderBy(l => Distance(l.Clamp(X, size * Margin) - X, l.Y - Feet)).FirstOrDefault();
            return best != null && best.Y >= Feet && Holds(best, X) ? null : best;
        }

        /// <summary>Goes along with its window, whose corner is here now.</summary>
        public void Ride(Point corner)
        {
            if (Ground == null || Ground.IsFloor) return;
            double dx = corner.X - Ground.Corner.X, dy = corner.Y - Ground.Corner.Y;
            if (dx == 0 && dy == 0) return;
            X += dx;
            goX += dx;
            Feet += dy;
            Ground = new Ledge { Window = Ground.Window, Corner = corner, Left = Ground.Left + dx, Right = Ground.Right + dx, Y = Ground.Y + dy };
        }

        bool Holds(Ledge l, double x) { return x >= l.Left - size * 0.1 && x <= l.Right + size * 0.1; }

        void Fall()
        {
            bool left = IsLeft;
            Ground = target = null;
            Walking = leaping = false;
            jump = null;
            vx = vy = 0;
            Become(left ? Pose.FallLeft : Pose.FallRight, 0);
        }

        // ---- Moving -------------------------------------------------------------------------

        public void Update(Point pointer, double seconds)
        {
            if (InAir) Fly(pointer, seconds);
            else if (Walking) Walk(seconds);
            stepLeft -= seconds * StepsPerSecond;
            if (stepLeft > 0) return;
            stepLeft = Math.Max(0, stepLeft + 1);
            Steps++;
            Notice(pointer);
            if (!InAir) Decide(pointer);
        }

        void Walk(double seconds)
        {
            double go = Speed * seconds, d = goX - X;
            X = Math.Abs(d) <= go ? goX : X + Math.Sign(d) * go;
            if (X == goX) stepLeft = 0;          // decide at once what to do there
            if (!Holds(Ground, X)) Fall();
        }

        void Fly(Point pointer, double seconds)
        {
            double before = Feet, g = Gravity * size;
            Feet += vy * seconds + g * seconds * seconds / 2;
            vy += g * seconds;
            X += vx * seconds;
            // The world ends at the sides of the outermost screens.
            List<Ledge> floors = ledges.Where(l => l.IsFloor).ToList();
            if (floors.Count == 0) return;
            X = Math.Max(floors.Min(l => l.Left) + size * Margin, Math.Min(floors.Max(l => l.Right) - size * Margin, X));

            if (vy > 0)
            {
                if (leaping) { leaping = false; vx *= 0.4; }
                if (target != null && before > target.Y + 1) target = null;            // missed it
                Ledge land = (target != null ? new[] { target }.AsEnumerable() : ledges).
                    Where(l => l.Y >= before - 1 && l.Y <= Feet && Holds(l, X)).OrderBy(l => l.Y).FirstOrDefault();
                if (land == null && Feet > floors.Max(l => l.Y))
                {
                    // Below everything, for example next to a screen that has gone.
                    land = floors.OrderBy(l => Math.Abs(l.Clamp(X, size * Margin) - X)).First();
                    X = land.Clamp(X, size * Margin);
                }
                if (land != null) { Land(land); return; }
            }
            bool left = vx < 0 || (vx == 0 && IsLeft);
            Pose p = Distance(pointer.X - X, pointer.Y - Middle) < size * 1.1 ? Pose.ClawUp :
                vy < 0 ? left ? Pose.LeapLeft : Pose.LeapRight : left ? Pose.FallLeft : Pose.FallRight;
            if (p != Pose) Become(p, 0);
        }

        void Land(Ledge l)
        {
            Ground = l;
            Feet = l.Y;
            arrived = !l.IsFloor;
            target = null;
            vx = vy = 0;
            Become(IsLeft ? Pose.CrouchLeft : Pose.CrouchRight, 1);
        }

        /// <summary>Flies in an arc to a place, over a point that is a bit higher.</summary>
        void JumpTo(double x, double y, Ledge land)
        {
            double g = Gravity * size, top = Math.Min(Feet, y) - size * 0.7;
            double up = Math.Sqrt(2 * (Feet - top) / g), down = Math.Sqrt(2 * (y - top) / g);
            Take(x - X, up + down, -g * up, land);
        }

        /// <summary>Jumps so that its middle is at the pointer when it is highest, or as close as it gets.</summary>
        void LeapAt(Point p)
        {
            double g = Gravity * size, height = Math.Max(size * 0.8, Math.Min(size * Highest, Middle - p.Y)), up = Math.Sqrt(2 * height / g);
            double across = Math.Max(-Widest * size, Math.Min(Widest * size, p.X - X));
            leaps++;
            Take(across, up, -g * up, null);
            leaping = true;
        }

        void Take(double across, double time, double speedUp, Ledge land)
        {
            target = land;
            Ground = null;
            Walking = false;
            vx = across / time;
            vy = speedUp;
            Become(across < 0 ? Pose.LeapLeft : Pose.LeapRight, 0);
        }

        // ---- Deciding -----------------------------------------------------------------------

        void Notice(Point pointer)
        {
            calm++;
            if (Distance(pointer.X - seen.X, pointer.Y - seen.Y) <= Idle) return;
            seen = pointer;
            calm = leaps = 0;
            if (interested) return;
            interested = true;
            leapIn = NextLeap();
            // A dozing cat needs longer to get going.
            if (!InAir) Become(Pose.Awake, Pose == Pose.Sleep || Pose == Pose.Yawn ? 5 : 2);
        }

        void Decide(Point pointer)
        {
            leapIn--;
            clawIn--;
            sincePaw++;
            if (Pose == Pose.Awake || Pose == Pose.CrouchLeft || Pose == Pose.CrouchRight)
            {
                if (Steps < lasts) return;
                if (jump != null) { Action j = jump; jump = null; j(); return; }
                if (Pose != Pose.Awake) Become(Pose.Sit, 1);
            }
            if (!interested) { Routine(); return; }

            Hop next;
            double goal = Plan(pointer, out next);
            double from = next == null ? goal : next.From, d = from - X;
            // Small moves of the pointer are not worth getting up for.
            if (Math.Abs(d) > (Walking || next != null ? 1 : InReach(pointer, goal) && !caught ? 2 : size * 0.5))
            {
                caught = false;
                if (!Walking) walkedFrom = X;
                goX = from;
                Walking = true;
                Pose p = d < 0 ? Pose.Left : Pose.Right;
                if (p != Pose) Become(p, 0);
                return;
            }
            if (Walking)
            {
                Walking = false;
                if (!Ground.IsFloor && Math.Abs(X - walkedFrom) > 2 * size) arrived = true;
                Become(Pose.Sit, pointer.Y > Feet ? 0 : 3);
            }
            if (next != null)
            {
                Hop h = next;
                Crouch(h.To - X, () =>
                {
                    // It may have gone or moved in the meantime.
                    Ledge l = ledges.FirstOrDefault(x => x.Window == h.Ledge.Window && Math.Abs(x.Y - h.Ledge.Y) < 2 && Holds(x, h.To));
                    if (l != null) JumpTo(h.To, l.Y, l);
                });
                return;
            }

            if (InReach(pointer, X))
            {
                if (caught)
                {
                    if (Steps >= lasts) { interested = false; Become(Pose.Sit, 6); }
                    return;
                }
                caught = true;
                double high = (Feet - pointer.Y) / size;
                if (high < 0) { PawDown(-high, 3); return; }
                Paw = (float)Math.Max(5, Math.Min(26, 32 * (1 - high)));
                Become(high > SideReach ? Pose.ClawUp : pointer.X < X ? Pose.ClawLeft : Pose.ClawRight, 3);
                return;
            }
            caught = false;

            if (calm > BoredAfter || (leaps >= MostLeaps && calm > 24)) { interested = false; Become(Pose.Sit, 6); return; }
            if (Steps < lasts) return;
            double dx = pointer.X - X, dy = pointer.Y - Middle;
            if (dy < 0 && leapIn <= 0)
            {
                leapIn = NextLeap();
                Crouch(dx, () => LeapAt(seen));
            }
            else if (Pose != Pose.Sit) Become(Pose.Sit, 10);
            else if ((clawIn <= 0 || (arrived && dy > 0 && sincePaw > 40)) && Math.Abs(dy) > Math.Abs(dx) && (dy < 0 || !Ground.IsFloor))
            {
                clawIn = NextClaw();
                if (dy < 0) Become(Pose.ClawUp, 6); else PawDown(LowReach, 6);
            }
        }

        void PawDown(double depth, int forSteps)
        {
            arrived = false;
            sincePaw = 0;
            Paw = (float)Math.Max(Cat.EdgeAt + 2, Math.Min(29.4, Cat.EdgeAt + 32 * depth - 1.5));      // the paw is round
            Become(Pose.PawDown, forSteps);
        }

        // Can its paws touch the pointer from there?
        bool InReach(Point p, double x)
        {
            if (p.Y > Feet) return !Ground.IsFloor && p.Y <= Feet + LowReach * size && Math.Abs(p.X - x) <= size * (LowPaw + 0.08);
            return p.Y >= Feet - HighReach * size && Math.Abs(p.X - x) <= size * (SidePaw + 0.08);
        }

        void Crouch(double towards, Action then)
        {
            jump = then;
            Become(towards < 0 ? Pose.CrouchLeft : Pose.CrouchRight, 3);
        }

        // What the original does when it has caught the pointer.
        void Routine()
        {
            Walking = false;
            if (Steps < lasts) return;
            switch (Pose)
            {
                case Pose.Wash: Become(Pose.Scratch, 6); break;
                case Pose.Scratch: Become(Pose.Yawn, 6); break;
                case Pose.Yawn: case Pose.Sleep: if (Pose != Pose.Sleep) Become(Pose.Sleep, int.MaxValue); break;
                case Pose.Sit: Become(Pose.Wash, 10); break;
                default: Become(Pose.Sit, 6); break;
            }
        }

        // ---- Finding the way ----------------------------------------------------------------

        sealed class Hop
        {
            public Ledge Ledge;              // to land on
            public double From, To;          // x
        }

        // Returns null if it is too far.
        Hop HopTo(Ledge a, Ledge b, double x)
        {
            double m = size * Margin, from = a.Clamp(x, m), to = b.Clamp(from, m);
            from = a.Clamp(to, m);
            // The bottoms of two screens can be far apart.
            if (!(a.IsFloor && b.IsFloor) && Math.Abs(to - from) > size * Widest + Math.Max(0, b.Y - a.Y) / 2) return null;
            return new Hop { Ledge = b, From = from, To = to };
        }

        /// <summary>Returns the x to go to, and the first jump on the way if it is on another ledge.</summary>
        double Plan(Point pointer, out Hop first)
        {
            first = null;
            var cost = new Dictionary<Ledge, double> { { Ground, 0 } };
            var at = new Dictionary<Ledge, double> { { Ground, X } };
            var start = new Dictionary<Ledge, Hop> { { Ground, null } };
            var done = new HashSet<Ledge>();
            Ledge best = Ground;
            double bestValue = double.MaxValue;
            while (true)
            {
                Ledge a = null;
                foreach (Ledge l in cost.Keys) if (!done.Contains(l) && (a == null || cost[l] < cost[a])) a = l;
                if (a == null) break;
                done.Add(a);
                double value = Distance(Place(a, pointer) - pointer.X, a.Y - size / 2 - pointer.Y) + cost[a] * 0.05 - (a == Ground ? size * Worthwhile : 0);
                if (value < bestValue) { bestValue = value; best = a; }
                foreach (Ledge b in ledges)
                {
                    if (done.Contains(b) || (b.Window == a.Window && b.Y == a.Y && Holds(b, X) && a == Ground)) continue;
                    Hop h = HopTo(a, b, at[a]);
                    if (h == null) continue;
                    double c = cost[a] + Math.Abs(h.From - at[a]) + Math.Abs(h.To - h.From) + Math.Abs(a.Y - b.Y) + size * 2, old;
                    if (cost.TryGetValue(b, out old) && old <= c) continue;
                    cost[b] = c;
                    at[b] = h.To;
                    start[b] = start[a] ?? h;
                }
            }
            first = start[best];
            return Place(best, pointer);
        }

        // Right under the pointer, or where the paws just touch it if it is low enough.
        double Place(Ledge l, Point pointer)
        {
            double m = size * Margin;
            if (pointer.Y > l.Y + (l.IsFloor ? 0 : LowReach * size) || pointer.Y < l.Y - size * HighReach) return l.Clamp(pointer.X, m);
            double off = size * (pointer.Y > l.Y ? LowPaw : pointer.Y < l.Y - size * SideReach ? HighPaw : SidePaw);
            double side = l == Ground && X < pointer.X || l != Ground && pointer.X > (l.Left + l.Right) / 2 ? -1 : 1;
            double x = l.Clamp(pointer.X + side * off, m);
            return Math.Abs(x - pointer.X) > off * 0.9 ? x : l.Clamp(pointer.X - side * off, m);
        }
    }
}
