using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace WindoX11Toys.XBirds
{
    /// <summary>
    /// The large flock of starlings. It forms from small groups that come in and from starlings that are
    /// there already, makes a murmuration, and flies off. A few of them stay. In the air they are further away, so they look smaller.
    /// They fly like birds and not like fish: the speed hardly changes, and to turn a bird has to
    /// bank, which takes a moment and costs height. A turn starts with one bird, and the others copy it
    /// from their neighbours, each on a curve of its own. This is what bends and folds the flock.
    /// They are seen from slightly below, so what is further away is lower on the screen.
    /// </summary>
    internal sealed class Flock
    {
        enum Phase { None, Gather, Murmur, Part, Leave }

        sealed class Member
        {
            public Bird Bird;
            public double X, Y, Z, VX, VY, VZ, Wait;       // the last one until it takes off or lands, in seconds
            public bool Flies;
            public double Bank;                            // in radians, positive if the heading grows
            public Turn Turn, Last;                        // the one it flies now, and the last one it has copied
            public double Since, Delay;                    // seconds since it began that, and how fast it reacts
            public double Fold;                            // seconds left of its way round a bird of prey
            public int Half;                               // on which side
            public int Seen;                               // how many are close
        }

        /// <summary>A turn that passes from neighbour to neighbour. All fly the same curve, but not at the same time.</summary>
        sealed class Turn { public double Heading, Bank, Climb; public int Way; }

        const int Neighbours = 7;
        public const double Afar = 0.4;                    // the size in the air
        const double Tilt = 0.38;                          // how much of the depth shows as height
        const double Cruise = 320, Gravity = 520;          // pixels per second, and per second again
        const double RollRate = 4.6, FoldTime = 2.1;       // radians per second, and seconds
        const double Safe = 380;                           // pixels to a bird of prey

        /// <summary>How many birds. Zero for no flock.</summary>
        public int Size = 40;
        public bool IsThere { get { return phase != Phase.None; } }
        /// <summary>Whether enough of them fly for a bird of prey to come.</summary>
        public bool IsPrey { get { return (phase == Phase.Gather || phase == Phase.Murmur) && flying >= 8 && !world.IsOutside(CenterX, CenterY, -120 * scale); } }
        /// <summary>The middle of those that fly.</summary>
        public double CenterX { get; private set; }
        public double CenterY { get; private set; }
        public string State { get { return phase.ToString().ToLowerInvariant(); } }

        readonly World world;
        readonly Random rnd;
        readonly List<Member> members = new List<Member>();
        Phase phase = Phase.None;
        double left = 60, clock, goalX, goalY, goalZ, nextGoal, nextTurn, lastTurn, lastAttack = -100, middleX, middleY, scale = 1;
        double wideX, wideZ;                               // how far they go from the goal before they turn back
        double foldX, foldY, foldSide;                     // where they meet again behind a bird of prey
        bool attacked;
        Member lead;                                       // in the middle of the largest group
        double nextGroup, hawkX = double.NaN;
        Kind kind;
        bool wished;
        int flying, toCome;

        public Flock(World world, Random rnd) { this.world = world; this.rnd = rnd; }

        double Between(double lo, double hi) { return lo + rnd.NextDouble() * (hi - lo); }

        /// <summary>Forgets the birds. The next visit is some time away.</summary>
        public void Reset()
        {
            members.Clear();
            flying = 0;
            phase = Phase.None;
            left = Between(50, 110);
            wished = false;
            toCome = 0;
        }

        /// <summary>The user wants to see a murmuration now.</summary>
        public void Perform()
        {
            if (Size == 0) return;
            if (phase == Phase.None) { wished = true; left = 0; }
            else if (phase == Phase.Murmur) Begin(Phase.Murmur);
            else if (phase != Phase.Gather)
            {
                // They turn back, and others take the places of those that are gone.
                foreach (Member m in members) m.Wait = 0;
                toCome = Math.Max(0, Size - members.Count);
                Begin(Phase.Gather);
            }
        }

        /// <summary>Leaves now, for example because its kind is not wanted any more.</summary>
        public void Disband()
        {
            if (phase == Phase.None || phase == Phase.Leave) return;
            members.RemoveAll(m => !m.Flies && !m.Bird.OfFlock);
            Begin(Phase.Leave);
        }

        public Kind Kind { get { return phase == Phase.None ? null : kind; } }

        void Begin(Phase p)
        {
            phase = p;
            nextTurn = Between(1, 2);
            nextGoal = 0;
            if (p == Phase.Gather) { left = 40; nextGroup = 0; }
            else if (p == Phase.Murmur) left = Between(28, 48);
            else if (p == Phase.Leave)
            {
                toCome = 0;
                // Behind some edges there is another screen a little further up or down.
                for (int i = 0; i < 12; i++)
                {
                    double side = world.Way(flying > 0 ? CenterX : middleX, flying > 0 ? CenterY : middleY, out goalX, out goalY);
                    goalX += side * 900 * scale;
                    if (world.IsOutside(goalX, goalY, 200 * scale)) break;
                }
                goalZ = 0;
                wideX = wideZ = 1;
                left = 25;
            }
        }

        public void Update(double dt)
        {
            clock += dt;
            members.RemoveAll(m => m.Bird.Gone);
            left -= dt;
            if (phase == Phase.None)
            {
                if (left <= 0) Form();
                return;
            }
            if (members.Count == 0 && toCome == 0) { Reset(); left = Between(300, 720); return; }
            switch (phase)
            {
                case Phase.Gather:
                    if (toCome > 0 && (nextGroup -= dt) <= 0) Arrive();
                    // When nearly all of them are together.
                    if (left <= 0 || (toCome == 0 && members.All(m => m.Flies) && lead != null && lead.Seen > 0.6 * flying)) Begin(Phase.Murmur);
                    break;
                case Phase.Murmur: if (left <= 0) Part(); break;
                case Phase.Part: if (members.All(m => m.Wait <= 0)) Begin(Phase.Leave); break;
                case Phase.Leave:
                    foreach (Member m in members) if (world.IsOutside(m.Bird.X, m.Bird.Y, 60 * scale)) m.Bird.Gone = true;
                    if (left <= 0) Begin(Phase.Leave);      // another way out
                    break;
            }
            foreach (Member m in members.ToArray())
            {
                if (m.Wait > 0 && (m.Wait -= dt) <= 0)
                {
                    if (m.Flies)
                    {
                        // From now on it is a bird like any other.
                        members.Remove(m);
                        world.StayFromFlock(m.Bird, rows);
                        continue;
                    }
                    if (!m.Bird.Settled || m.Bird.Departing || m.Bird.OfFlock) { members.Remove(m); continue; }
                    m.Bird.OfFlock = true;
                    m.Bird.JoinFlock();
                }
                if (!m.Flies && m.Bird.Flocking)
                {
                    // It has taken off.
                    m.Flies = true;
                    m.X = m.Bird.X;
                    m.Z = Between(-30, 30) * scale;
                    m.Y = m.Bird.Y - m.Z * Tilt;
                    m.VX = (m.Bird.FacesLeft ? -1 : 1) * 120 * scale;
                    m.VY = -170 * scale;
                    m.VZ = 0;
                }
            }
            Steer(dt);
        }

        List<Ledge> rows;

        void Form()
        {
            kind = world.PickFlockKind();
            if (Size == 0 || kind == null || (!PickMiddle() && !wished)) { left = 20; return; }        // windows cover everything
            wished = false;
            goalX = goalY = double.MinValue / 1e200;
            lead = null;
            // Those that are there take off once the first ones have come.
            foreach (Bird b in world.Birds.Where(b => b.Kind == kind && b.Settled && !b.Departing && !b.OfFlock).OrderBy(b => Math.Abs(b.X - middleX)).Take(Math.Min(Size / 2, world.SpareForFlock)))
                members.Add(new Member { Bird = b, Delay = Between(0.08, 0.2), Wait = Between(4, 11) });
            toCome = Size - members.Count;
            Begin(Phase.Gather);
        }

        // A small group comes in, and flies to the others.
        void Arrive()
        {
            int size = Math.Min(toCome, rnd.Next(3, 7) + Size / 12);
            if (toCome - size < 3) size = toCome;
            toCome -= size;
            nextGroup = Between(0.7, 1.7) * Math.Min(3, 12.0 * size / Size);
            double x, y, side = world.Way(middleX, middleY, out x, out y), z = Between(-150, 150) * scale, wide = 28 * Math.Sqrt(size);
            for (int i = 0; i < size; i++)
            {
                double a = rnd.NextDouble() * 6.28, r = Math.Sqrt(rnd.NextDouble());
                var m = new Member { Delay = Between(0.08, 0.2), X = x + side * (80 + wide * (1.2 + 1.2 * r * Math.Cos(a))) * scale, Y = y + 0.5 * wide * r * Math.Sin(a) * scale, Z = z + Between(-1, 1) * wide * scale, VX = -side * Cruise * scale, Flies = true };
                m.Bird = world.AddToFlock(kind, m.X, m.Y + m.Z * Tilt);
                members.Add(m);
            }
        }

        // It breaks up. A few look for a place to sit, those first that can be seen, and that have been there before.
        void Part()
        {
            phase = Phase.Part;
            int few = world.RoomAfterFlock(rnd.Next(3, 8));
            rows = world.RowsFor(few, middleX, middleY);
            foreach (Member m in members.Where(m => m.Flies).OrderBy(m => world.IsOutside(m.Bird.X, m.Bird.Y, 0)).ThenByDescending(m => m.Bird.Group >= 0).ThenBy(m => m.Bird.Y < middleY).Take(few)) m.Wait = Between(0.1, 3.5);
        }

        // Where the sky is free. Returns false if windows cover nearly everything.
        bool PickMiddle()
        {
            double free = world.FreeSky(world.Danger, out middleX, out middleY);
            scale = world.ScaleAt(middleX, middleY);
            return free > 0.25;
        }

        // ---- Flying together ----

        // The place above which they stay. It drifts, and they turn back to it on wide curves.
        void PickGoal(double dt)
        {
            if (phase == Phase.Leave) return;
            Rectangle f = world.FloorAt(middleX, middleY);
            wideX = Math.Max(0.1 * f.Width, Math.Min(0.21 * f.Width, 480 * scale) - 6 * Math.Sqrt(flying) * scale);
            wideZ = 210 * scale;
            double toX = Math.Max(f.Left + 1.7 * wideX, Math.Min(f.Right - 1.7 * wideX, middleX)) + 0.06 * f.Width * Math.Sin(clock * 0.13);
            Bird hawk = world.Danger;
            if (hawk == null || !f.Contains((int)hawk.X, (int)Math.Max(f.Top, hawk.Y))) hawkX = double.NaN;
            else
            {
                // They keep to the side of the screen where there is more room. The hawk goes in circles, so its middle counts.
                hawkX = double.IsNaN(hawkX) ? hawk.X : hawkX + (hawk.X - hawkX) * (1 - Math.Exp(-dt / 4));
                double before = hawkX - f.Left, after = f.Right - hawkX, from = 2 * wideX + Safe * scale;
                if (Math.Abs(toX - hawkX) < from)
                {
                    bool right = after > before * (goalX > hawkX ? 0.7 : 1.4);
                    toX = right ? Math.Min(f.Right - 0.19 * f.Width, hawkX + from) : Math.Max(f.Left + 0.19 * f.Width, hawkX - from);
                    wideX = Math.Max(0.08 * f.Width, Math.Min(wideX, (Math.Abs(toX - hawkX) - Safe * scale) * 0.6));
                }
            }
            double toY = f.Top + Math.Max(0.3 * f.Height, Math.Min(0.42 * f.Height, middleY - f.Top)) + 0.06 * f.Height * Math.Sin(clock * 0.21 + 1);
            double dx = toX - goalX, dy = toY - goalY, far = Math.Sqrt(dx * dx + dy * dy), step = (double.IsNaN(hawkX) ? 70 : 200) * scale * dt;
            bool other = far > 0.8 * f.Width;                // another screen
            goalX = other || far <= step ? toX : goalX + dx / far * step;
            goalY = other || far <= step ? toY : goalY + dy / far * step;
            goalZ = 60 * scale * Math.Sin(clock * 0.11);
            if ((nextGoal -= dt) > 0) return;
            nextGoal = Between(18, 35);
            PickMiddle();
        }

        static double Angle(double a) { return Math.Atan2(Math.Sin(a), Math.Cos(a)); }

        // One bird begins to turn, and the others will copy it.
        void BeginTurn(Member m, double heading, Bird hawk)
        {
            heading = Angle(heading);
            // Mostly across the screen and not into the depth, where it would seem to stand still.
            double side = Math.Cos(heading) < 0 ? Math.PI : 0, off = Angle(heading - side);
            if (Math.Abs(off) > 0.9) heading = side + Math.Sign(off) * Between(0.4, 0.9);
            if (hawk != null)
            {
                double hx = hawk.X - m.Bird.X, hy = hawk.Y - m.Bird.Y;
                if (hx * hx + hy * hy < 2.2 * Safe * Safe * scale * scale && hx * Math.Cos(heading) > 0) heading = Math.PI - heading;
            }
            double by = Angle(heading - Math.Atan2(m.VZ, m.VX));
            if (Math.Abs(by) < 0.35) return;
            // Half a turn goes to the side where there is more room.
            int way = Math.Abs(by) < 2.5 ? Math.Sign(by) : (goalZ - m.Z) * Math.Cos(Math.Atan2(m.VZ, m.VX)) > 0 ? 1 : -1;
            m.Turn = m.Last = new Turn { Heading = heading, Way = way, Bank = Between(0.85, 1.12), Climb = Between(-0.16, 0.2) };
            m.Since = 0;
            lastTurn = clock;
        }

        void StartTurns(Member[] all, double cx, double cz, Bird hawk, double dt)
        {
            if (phase == Phase.Leave || clock - lastTurn < 0.9) return;
            // The first one that comes too close to a bird of prey turns away.
            if (hawk != null)
                foreach (Member m in all)
                {
                    double x = hawk.X - m.Bird.X - 0.7 * m.VX, y = hawk.Y - m.Bird.Y, now = hawk.X - m.Bird.X;
                    if (m.Turn != null || m.Fold > 0 || now * m.VX < 0 || Math.Min(x * x, now * now) + y * y > Safe * Safe * scale * scale) continue;
                    BeginTurn(m, (hawk.X > m.Bird.X ? Math.PI : 0) + Between(-0.5, 0.5), hawk);
                    return;
                }
            // The first one that gets too far from the goal turns back.
            foreach (Member m in all)
            {
                if (m.Turn != null || m.Fold > 0) continue;
                double x = (m.X - goalX) / wideX, z = (m.Z - goalZ) / wideZ;
                if (x * x + z * z < 1 || x * m.VX / wideX + z * m.VZ / wideZ < 0) continue;
                BeginTurn(m, Math.Atan2(goalZ - m.Z, goalX - m.X) + Between(-0.6, 0.6), hawk);
                return;
            }
            if ((nextTurn -= dt) > 0) return;
            nextTurn = phase == Phase.Gather ? Between(4, 9) : Between(1.6, 4);
            // Or one at the tip of the flock just does.
            double a = rnd.NextDouble() * 6.28, most = double.MinValue;
            Member tip = null;
            foreach (Member m in all)
            {
                double out1 = (m.X - cx) * Math.Cos(a) + (m.Z - cz) * Math.Sin(a);
                if (m.Turn != null || m.Fold > 0 || out1 < most) continue;
                most = out1;
                tip = m;
            }
            if (tip != null) BeginTurn(tip, Math.Atan2(tip.VZ, tip.VX) + (rnd.Next(2) * 2 - 1) * Between(0.6, 2.2), hawk);
        }

        void Steer(double dt)
        {
            // In small steps, as they roll fast.
            int steps = Math.Max(1, (int)Math.Ceiling(dt / 0.04));
            for (int i = 0; i < steps; i++) Step(dt / steps);
            foreach (Member m in members) if (m.Flies) m.Bird.InFlock(m.X, m.Y + m.Z * Tilt, m.VX, m.VY + m.VZ * Tilt, m.VZ, dt, scale);
        }

        void Step(double dt)
        {
            Member[] all = members.Where(m => m.Flies).ToArray();
            flying = all.Length;
            if (all.Length == 0) { attacked = false; return; }
            PickGoal(dt);
            double cx = 0, cy = 0, cz = 0;
            foreach (Member m in all) { cx += m.X; cy += m.Y; cz += m.Z; }
            cx /= all.Length;
            cy /= all.Length;
            cz /= all.Length;
            CenterX = cx;
            CenterY = cy + cz * Tilt;
            Bird hawk = world.Danger;
            bool attack = hawk != null && hawk.Hunter.Dives;
            double feared = (attack ? 230 : 300) * scale;
            if (attack && !attacked)
            {
                // It splits the flock. The halves fly round it to both sides, and meet above the place where it came from.
                foldSide = hawk.X < cx ? -1 : 1;
                foldX = Math.Max(goalX - wideX, Math.Min(goalX + wideX, cx + foldSide * 240 * scale));
                foldY = cy - 110 * scale;
                foreach (Member m in all) { m.Half = m.Z > cz ? 1 : -1; m.Fold = 0; }
            }
            if (attack) lastAttack = clock;
            attacked = attack;
            StartTurns(all, cx, cz, hawk, dt);

            Rectangle f = world.FloorAt(middleX, middleY);
            double apart = 64 * scale, sight = 170 * scale, large = (60 + 26 * Math.Sqrt(all.Length)) * scale * (clock - lastAttack < 9 ? 0.45 : 1), top = f.Top + 60 * scale, bottom = f.Top + 0.72 * f.Height;
            // Those that have lost the flock fly after its largest group.
            if (lead == null || !lead.Flies || !members.Contains(lead) || lead.Seen < 0.3 * all.Length) lead = all.OrderByDescending(m => m.Seen).First();
            double mx = 0, my = 0, mz = 0, mvx = 0, mvz = 0;
            int group = 0;
            foreach (Member m in all)
            {
                double dx = m.X - lead.X, dy = m.Y - lead.Y, dz = m.Z - lead.Z;
                if (dx * dx + dy * dy + dz * dz > sight * sight) continue;
                mx += m.X; my += m.Y; mz += m.Z; mvx += m.VX; mvz += m.VZ;
                group++;
            }
            mx /= group; my /= group; mz /= group; mvx /= group; mvz /= group;
            var near = new int[Neighbours];
            var how = new double[Neighbours];
            var bank = new double[all.Length];              // wanted
            var ax = new double[all.Length];
            var ay = new double[all.Length];
            var az = new double[all.Length];
            var copied = new Turn[all.Length];
            for (int i = 0; i < all.Length; i++)
            {
                Member m = all[i];
                int found = 0, seen = 0;
                double ex = 0, ey = 0, ez = 0;
                for (int j = 0; j < all.Length; j++)
                {
                    if (j == i) continue;
                    double ox = all[j].X - m.X, oy = all[j].Y - m.Y, oz = all[j].Z - m.Z, d = ox * ox + oy * oy + oz * oz;
                    if (d < sight * sight) { double e = Math.Max(1, Math.Sqrt(d)); ex += ox / e; ey += oy / e; ez += oz / e; seen++; }
                    if (found == Neighbours && d >= how[found - 1]) continue;
                    int k = found < Neighbours ? found++ : found - 1;
                    for (; k > 0 && how[k - 1] > d; k--) { how[k] = how[k - 1]; near[k] = near[k - 1]; }
                    how[k] = d;
                    near[k] = j;
                }
                m.Seen = seen;
                double x = 0, y = 0, z = 0, ux = 0, uz = 0, level = 0;
                for (int k = 0; k < found; k++)
                {
                    Member o = all[near[k]];
                    double ox = o.X - m.X, oy = o.Y - m.Y, oz = o.Z - m.Z, d = Math.Max(1, Math.Sqrt(how[k]));
                    ux += (o.VX - m.VX) / found; uz += (o.VZ - m.VZ) / found; level += oy / found;
                    // It sees a neighbour turn, and does the same a moment later.
                    if (o.Last != null && o.Last != m.Last && o.Turn == o.Last && o.Since > m.Delay && m.Turn == null) copied[i] = o.Last;
                    if (d >= apart) continue;
                    double push = (1 - d / apart) * 1100 * scale;
                    x -= ox / d * push; y -= oy / d * push; z -= oz / d * push;
                }
                // Inside the flock there are neighbours all around, which cancel out. So only those at the edge
                // pull inwards. This leaves the flock free to take any shape.
                double gx = mx - m.X, gz = mz - m.Z, g = Math.Max(1, Math.Sqrt(gx * gx + gz * gz)), chase = 0;
                if (seen > 3) { x += ex / seen * 230 * scale; y += ey / seen * 280 * scale; z += ez / seen * 270 * scale; }
                else { x += gx / g * 620 * scale; z += gz / g * 620 * scale; }
                x += 1.1 * ux;
                z += 1.1 * uz;

                double flat = Math.Max(1, Math.Sqrt(m.VX * m.VX + m.VZ * m.VZ)), dirX = m.VX / flat, dirZ = m.VZ / flat, heading = Math.Atan2(m.VZ, m.VX);
                double across = z * dirX - x * dirZ, along = x * dirX + z * dirZ, climb = 0;
                // Too far away, it turns to the goal by itself.
                double tx = goalX - m.X, tz = goalZ - m.Z, qx = tx / Math.Max(1, wideX), qz = tz / Math.Max(1, wideZ), q = Math.Sqrt(qx * qx + qz * qz);
                // So far that the others must not lead it any further away.
                bool lost = phase != Phase.Leave && q > 2.4;
                if (phase == Phase.Leave || q > 1.35)
                    across += Math.Max(-1, Math.Min(1, 1.2 * Angle(Math.Atan2(tz, tx) - heading))) * (phase == Phase.Leave ? 700 : Math.Min(900, 900 * (q - 1.35))) * scale;
                bank[i] = Math.Max(-0.85, Math.Min(0.85, Math.Atan(across / (Gravity * scale))));

                double hx = 0, hy = 0, hd = double.MaxValue;
                if (hawk != null)
                {
                    // They get out of its way, not only away from where it is.
                    double wx = attack ? hawk.Hunter.SpeedX * 0.4 : 0, wy = attack ? hawk.Hunter.SpeedY * 0.4 : 0, w = wx * wx + wy * wy, bx = m.X - hawk.X, by = m.Y + m.Z * Tilt - hawk.Y;
                    double at = w < 1 ? 0 : Math.Max(0, Math.Min(1, (bx * wx + by * wy) / w));
                    hx = bx - at * wx;
                    hy = by - at * wy;
                    hd = Math.Max(1, Math.Sqrt(hx * hx + hy * hy));
                    if (attack && m.Fold <= 0 && hd < 2 * feared) { m.Fold = FoldTime; m.Turn = null; }
                }
                if (lost && m.Fold <= 0) m.Turn = copied[i] = null;
                else if (m.Fold <= 0 && g > large && phase != Phase.Leave)
                {
                    // Not to where the group is, but to where it will be.
                    double wx = mvx + 1.3 * gx, wz = mvz + 1.3 * gz;
                    chase = Math.Max(0.85, Math.Min(1.3, Math.Sqrt(wx * wx + wz * wz) / (Cruise * scale)));
                    bank[i] = Math.Max(-1.15, Math.Min(1.15, 2 * Angle(Math.Atan2(wz, wx) - heading) + 0.2 * bank[i]));
                    climb = Math.Max(-0.35, Math.Min(0.35, (m.Y - my) / (250 * scale)));
                    m.Turn = copied[i] = null;
                }
                if (m.Fold > 0)
                {
                    m.Fold -= dt;
                    copied[i] = null;
                    bool outwards = m.Fold > FoldTime - 0.9;
                    double wish = outwards ? Math.Atan2(m.Half * 0.9, -foldSide * 0.6) : Math.Atan2(cz - m.Z, foldX - m.X);
                    bank[i] = Math.Max(-1.25, Math.Min(1.25, 2 * Angle(wish - heading) + 0.3 * bank[i]));
                    climb = outwards ? 0 : Math.Max(-0.3, Math.Min(0.3, (m.Y - foldY) / (250 * scale)));
                }
                else if (m.Turn != null)
                {
                    // Rolls level again early enough to end in the right direction.
                    double rest = m.Turn.Way * Angle(m.Turn.Heading - heading), rate = Gravity * scale * Math.Tan(Math.Abs(m.Bank)) / flat;
                    if (rest < -1.6) rest += 2 * Math.PI;
                    m.Since += dt;
                    if (rest < 0.08 + rate * Math.Abs(m.Bank) / RollRate / 2.5 || m.Since > 4) m.Turn = null;
                    else { bank[i] = m.Turn.Way * m.Turn.Bank + 0.25 * bank[i]; climb = m.Turn.Climb; }
                }

                // Up and down: level with the neighbours, which makes the flock thin, and at the height of the goal.
                double v = Math.Max(1, Math.Sqrt(flat * flat + m.VY * m.VY)), shown = m.Y + m.Z * Tilt;
                double up = -climb * v + 0.7 * level + 0.35 * y + 0.28 * (goalY - cy);
                if (shown < top + 90 * scale) up += (top + 90 * scale - shown) * 2;
                if (shown > bottom - 90 * scale) up -= (shown - bottom + 90 * scale) * 2;
                up = Math.Max(-0.42 * v, Math.Min(0.42 * v, up)) + 0.42 * v * (1 - Math.Cos(m.Bank));       // less lift in a turn
                ay[i] = (up - m.VY) * 3.2;
                // The speed: a little faster on the way down, and to catch up.
                double pace = Cruise * scale * (chase > 0 ? chase : attack || m.Fold > FoldTime - 0.9 ? 1.3 : 1 + Math.Max(-0.1, Math.Min(0.1, along / (2200 * scale) + 0.12 * m.VY / v)));
                double thrust = (pace - v) * 2.2 / v;
                ax[i] = m.VX * thrust;
                az[i] = m.VZ * thrust;

                // Only a fright makes it jump aside.
                double px = m.X - world.Pointer.X, py = shown - world.Pointer.Y, pd = Math.Max(1, Math.Sqrt(px * px + py * py));
                if (pd < 170 * scale) { double push = 2200 * scale * (1 - pd / (170 * scale)) / pd; ax[i] += px * push; ay[i] += py * push; }
                if (hd < feared) { double push = (attack ? 13000 : 3000) * scale * (1 - hd / feared) / hd; ax[i] += hx * push; ay[i] += hy * push; }
            }
            for (int i = 0; i < all.Length; i++)
            {
                Member m = all[i];
                if (copied[i] != null) { m.Turn = m.Last = copied[i]; m.Since = 0; }
                double roll = RollRate * dt;
                m.Bank += Math.Max(-roll, Math.Min(roll, bank[i] - m.Bank));
                double flat = Math.Max(1, Math.Sqrt(m.VX * m.VX + m.VZ * m.VZ)), by = Gravity * scale * Math.Tan(m.Bank) / flat * dt, cos = Math.Cos(by), sin = Math.Sin(by);
                double vx = m.VX * cos - m.VZ * sin + ax[i] * dt, vz = m.VX * sin + m.VZ * cos + az[i] * dt, vy = m.VY + ay[i] * dt;
                double v = Math.Max(1, Math.Sqrt(vx * vx + vy * vy + vz * vz)), limit = Math.Min(1, 1.85 * Cruise * scale / v);
                m.VX = vx * limit; m.VY = vy * limit; m.VZ = vz * limit;
                m.X += m.VX * dt; m.Y += m.VY * dt; m.Z += m.VZ * dt;
            }
        }
    }
}
