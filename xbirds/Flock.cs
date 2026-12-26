using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace WindoX11Toys.XBirds
{
    /// <summary>
    /// The starlings that come as one large guest: they roam, make a murmuration, settle on the
    /// windows and leave. In the air they are further away, so they look smaller. Every bird only
    /// follows its nearest neighbours, in three dimensions. The third shows as birds crossing and
    /// the flock getting denser.
    /// </summary>
    internal sealed class Flock
    {
        enum Phase { None, Roam, Murmur, Settle, Rest, Leave }

        sealed class Member
        {
            public Bird Bird;
            public double X, Y, Z, VX, VY, VZ, Wait;       // the last one until it lands or takes off, in seconds
            public bool Flies;
        }

        /// <summary>A turn that runs through the flock.</summary>
        sealed class Wave { public double X, Y, Z, AX, AY, AZ, Far; }

        const int Neighbours = 7;
        public const double Afar = 0.5;                    // the size in the air

        /// <summary>How many birds. Zero for no flock.</summary>
        public int Size = 40;
        public bool IsThere { get { return phase != Phase.None; } }
        /// <summary>Whether enough of them fly for a bird of prey to come.</summary>
        public bool IsPrey { get { return (phase == Phase.Murmur || phase == Phase.Roam) && flying >= 8 && !world.IsOutside(CenterX, CenterY, -120 * scale); } }
        /// <summary>The middle of those that fly.</summary>
        public double CenterX { get; private set; }
        public double CenterY { get; private set; }
        public string State { get { return phase.ToString().ToLowerInvariant(); } }

        readonly World world;
        readonly Random rnd;
        readonly List<Member> members = new List<Member>();
        readonly List<Wave> waves = new List<Wave>();
        Phase phase = Phase.None;
        double left = 60, clock, goalX, goalY, goalZ, nextGoal, nextWave, middleX, middleY, scale = 1;
        bool wished;
        int flying;

        public Flock(World world, Random rnd) { this.world = world; this.rnd = rnd; }

        double Between(double lo, double hi) { return lo + rnd.NextDouble() * (hi - lo); }

        /// <summary>Forgets the birds. The next visit is some time away.</summary>
        public void Reset()
        {
            members.Clear();
            waves.Clear();
            flying = 0;
            phase = Phase.None;
            left = Between(50, 110);
            wished = false;
        }

        /// <summary>The user wants to see a murmuration now.</summary>
        public void Perform()
        {
            wished = true;
            if (phase == Phase.None || phase == Phase.Leave) left = 0;
            else if (phase == Phase.Rest || phase == Phase.Settle) Rise(null);
            else Begin(Phase.Murmur);
        }

        /// <summary>Leaves now, for example because its kind is not wanted any more.</summary>
        public void Disband()
        {
            if (phase == Phase.None || phase == Phase.Leave) return;
            if (phase == Phase.Rest || phase == Phase.Settle) Rise(null);
            if (members.All(m => m.Flies)) Begin(Phase.Leave); else leaveNext = true;
        }

        public Kind Kind { get { return members.Count == 0 ? null : members[0].Bird.Kind; } }

        void Begin(Phase p)
        {
            phase = p;
            waves.Clear();
            nextWave = 1;
            nextGoal = 0;
            if (p == Phase.Murmur) { left = Between(50, 100); wished = false; PickMiddle(); }
            else if (p == Phase.Roam) left = wished ? Between(4, 7) : Between(12, 30);
            else if (p == Phase.Leave) { double side = world.Way(middleX, middleY, out goalX, out goalY); goalX += side * 900 * scale; goalZ = 0; left = 90; }
        }

        public void Update(double dt)
        {
            clock += dt;
            members.RemoveAll(m => m.Bird.Gone);
            if (phase == Phase.None)
            {
                if ((left -= dt) <= 0) Arrive();
                return;
            }
            if (members.Count == 0) { Reset(); left = Between(300, 720); return; }
            left -= dt;
            switch (phase)
            {
                case Phase.Roam: if (left <= 0) Begin(Phase.Murmur); break;
                case Phase.Murmur:
                    if (left > 0) break;
                    if (rnd.NextDouble() < 0.7 || !world.MayLeave) Settle(); else Begin(Phase.Leave);
                    break;
                case Phase.Settle: if (members.All(m => !m.Flies && !m.Bird.InAir)) { phase = Phase.Rest; left = world.MayLeave ? Between(35, 90) : Between(240, 600); } break;
                case Phase.Rest:
                    if (left <= 0) { Rise(null); if (world.MayLeave && rnd.NextDouble() < 0.6) leaveNext = true; }
                    break;
                case Phase.Leave:
                    foreach (Member m in members) if (left <= 0 || world.IsOutside(m.X, m.Y, 60 * scale)) m.Bird.Gone = true;
                    break;
            }
            foreach (Member m in members)
            {
                if (m.Wait > 0 && (m.Wait -= dt) <= 0)
                {
                    if (phase == Phase.Settle && m.Flies) { m.Flies = false; m.Bird.FlyTo(world.PlaceInFlock(m.Bird, rows)); }
                    else if (phase != Phase.Settle && phase != Phase.Rest && !m.Flies) m.Bird.JoinFlock();
                }
                if (!m.Flies && m.Bird.Flocking)
                {
                    // It has taken off.
                    m.Flies = true;
                    m.X = m.Bird.X;
                    m.Y = m.Bird.Y;
                    m.Z = Between(-30, 30) * scale;
                    m.VX = (m.Bird.FacesLeft ? -1 : 1) * 120 * scale;
                    m.VY = -170 * scale;
                    m.VZ = 0;
                }
            }
            if (leaveNext && phase == Phase.Roam && members.All(m => m.Flies)) { leaveNext = false; Begin(Phase.Leave); }
            Steer(dt);
        }

        bool leaveNext;
        List<Ledge> rows;

        void Arrive()
        {
            Kind kind = world.PickFlockKind();
            if (Size == 0 || kind == null || !PickMiddle()) { left = 20; return; }        // windows cover everything
            double x, y, side = world.Way(middleX, middleY, out x, out y);
            scale = world.ScaleAt(x, y);
            for (int i = 0; i < Size; i++)
            {
                double a = rnd.NextDouble() * 6.28, r = Math.Sqrt(rnd.NextDouble());
                var m = new Member { X = x + side * (260 + 200 * r * Math.Cos(a)) * scale, Y = y + 90 * r * Math.Sin(a) * scale, Z = Between(-60, 60) * scale, VX = -side * 220 * scale, Flies = true };
                m.Bird = world.AddToFlock(kind, m.X, m.Y);
                members.Add(m);
            }
            leaveNext = false;
            Begin(Phase.Roam);
        }

        // Where the sky is free. Returns false if windows cover nearly everything.
        bool PickMiddle()
        {
            double free = world.FreeSky(out middleX, out middleY);
            scale = world.ScaleAt(middleX, middleY);
            return free > 0.25;
        }

        void Settle()
        {
            rows = world.RowsFor(members.Count, middleX, middleY);
            phase = Phase.Settle;
            left = 60;
            nextGoal = 0;
            // One after the other, those close to it first.
            foreach (Member m in members) m.Wait = 0.3 + 5 * rnd.NextDouble() * rnd.NextDouble() + Math.Abs(m.X - middleX) / (400 * scale);
        }

        /// <summary>All of them take off, as one is frightened or the rest is over.</summary>
        /// <param name="first">The one that is frightened, or null.</param>
        public void Rise(Bird first)
        {
            if (phase != Phase.Rest && phase != Phase.Settle) return;
            Begin(Phase.Roam);
            Bird from = first ?? members[rnd.Next(members.Count)].Bird;
            middleX = from.X;
            middleY = from.Y;
            foreach (Member m in members)
            {
                double dx = m.Bird.X - from.X, dy = m.Bird.Y - from.Y;
                m.Wait = m.Flies ? 0 : 0.03 + Math.Sqrt(dx * dx + dy * dy) / (900 * scale) + 0.15 * rnd.NextDouble();
            }
            nextGoal = 0;
        }

        // ---- Flying together ----

        void PickGoal(double dt)
        {
            if (phase == Phase.Leave) return;
            Rectangle f = world.FloorAt(middleX, middleY);
            if (phase == Phase.Murmur)
            {
                // Around the middle, on a way that never repeats.
                goalX = middleX + Math.Min(300 * scale, f.Width * 0.18) * Math.Sin(clock * 0.61) + 60 * scale * Math.Sin(clock * 1.7);
                goalY = middleY + Math.Min(140 * scale, f.Height * 0.13) * Math.Sin(clock * 0.83 + 1);
                goalZ = 110 * scale * Math.Sin(clock * 0.47);
                if ((nextWave -= dt) <= 0)
                {
                    // Starts at one bird and turns all of them.
                    nextWave = Between(1.4, 4);
                    Member m = members[rnd.Next(members.Count)];
                    double a = rnd.NextDouble() * 6.28, up = Between(-0.7, 0.7);
                    waves.Add(new Wave { X = m.X, Y = m.Y, Z = m.Z, AX = Math.Cos(a), AY = up, AZ = Math.Sin(a) });
                }
                return;
            }
            if ((nextGoal -= dt) > 0) return;
            nextGoal = Between(3, 6);
            if (phase == Phase.Roam) PickMiddle();
            goalX = middleX + Between(-0.2, 0.2) * f.Width;
            goalY = middleY + Between(-0.12, 0.12) * f.Height;
            goalZ = Between(-60, 60) * scale;
        }

        void Steer(double dt)
        {
            Member[] all = members.Where(m => m.Flies).ToArray();
            flying = all.Length;
            if (all.Length == 0) return;
            PickGoal(dt);
            for (int i = waves.Count - 1; i >= 0; i--) if ((waves[i].Far += 620 * scale * dt) > 1500 * scale) waves.RemoveAt(i);
            bool murmurs = phase == Phase.Murmur;
            // The flock breathes: it draws together and spreads again.
            double apart = 46 * scale * (murmurs ? 1 + 0.28 * Math.Sin(clock * 0.9) + 0.14 * Math.Sin(clock * 2.3) : 1.1);
            double speed = (murmurs ? 235 : 215) * scale, cx = 0, cy = 0, cz = 0;
            foreach (Member m in all) { cx += m.X; cy += m.Y; cz += m.Z; }
            cx /= all.Length;
            cy /= all.Length;
            cz /= all.Length;
            CenterX = cx;
            CenterY = cy;
            // A bird of prey splits the flock, which draws together at the same time.
            Bird hawk = world.Birds.FirstOrDefault(b => b.Kind.Soars && !b.IsAway && !b.InFront);
            bool attack = hawk != null && hawk.Hunter.Dives;
            double feared = (attack ? 200 : 130) * scale;
            if (attack) { apart *= 0.8; speed *= 1.25; }
            Rectangle f = world.FloorAt(middleX, middleY);
            double top = f.Top + 50 * scale, bottom = f.Top + f.Height * 0.72, wall = 9;
            // The goal pulls the flock as a whole. Pulling each bird there would squeeze them together.
            double gx = goalX - cx, gy = goalY - cy, gz = goalZ - cz, g = Math.Max(1, Math.Sqrt(gx * gx + gy * gy + gz * gz)), pull = (murmurs ? 420 : 300) * Math.Min(1, g / (120 * scale)) * scale / g;
            // It is as large as its number of birds needs, wider than high. Only stragglers are called back.
            double large = 0.62 * apart * Math.Pow(all.Length, 1 / 3.0) + 20 * scale;
            var near = new int[Neighbours];
            var how = new double[Neighbours];
            var ax = new double[all.Length];
            var ay = new double[all.Length];
            var az = new double[all.Length];
            for (int i = 0; i < all.Length; i++)
            {
                Member m = all[i];
                int found = 0;
                for (int j = 0; j < all.Length; j++)
                {
                    if (j == i) continue;
                    double ox = all[j].X - m.X, oy = all[j].Y - m.Y, oz = all[j].Z - m.Z, d = ox * ox + oy * oy + oz * oz;
                    if (found == Neighbours && d >= how[found - 1]) continue;
                    int k = found < Neighbours ? found++ : found - 1;
                    for (; k > 0 && how[k - 1] > d; k--) { how[k] = how[k - 1]; near[k] = near[k - 1]; }
                    how[k] = d;
                    near[k] = j;
                }
                double sx = 0, sy = 0, sz = 0, nx = 0, ny = 0, nz = 0, ux = 0, uy = 0, uz = 0;
                for (int k = 0; k < found; k++)
                {
                    Member o = all[near[k]];
                    double ox = o.X - m.X, oy = o.Y - m.Y, oz = o.Z - m.Z, d = Math.Max(1, Math.Sqrt(how[k]));
                    nx += ox / found; ny += oy / found; nz += oz / found;
                    ux += (o.VX - m.VX) / found; uy += (o.VY - m.VY) / found; uz += (o.VZ - m.VZ) / found;
                    if (d >= apart) continue;
                    double push = (1 - d / apart) * 900 * scale;
                    sx -= ox / d * push; sy -= oy / d * push; sz -= oz / d * push;
                }
                double hx = (cx - m.X) / 1.9, hy = (cy - m.Y) / 0.85, hz = cz - m.Z, h = Math.Max(1, Math.Sqrt(hx * hx + hy * hy + hz * hz)), call = Math.Max(0, h - large) * 4 / h;
                double x = sx + 0.9 * nx + 2.4 * ux + hx * call + gx * pull, y = sy + 1.1 * ny + 2.4 * uy + hy * call + gy * pull, z = sz + 0.9 * nz + 2.4 * uz + hz * call + gz * pull;
                foreach (Wave w in waves)
                {
                    double wx = m.X - w.X, wy = m.Y - w.Y, wz = m.Z - w.Z, late = w.Far - Math.Sqrt(wx * wx + wy * wy + wz * wz);
                    if (late < 0 || late > 170 * scale) continue;
                    x += w.AX * 1100 * scale; y += w.AY * 1100 * scale; z += w.AZ * 1100 * scale;
                }
                // Around the pointer.
                double px = m.X - world.Pointer.X, py = m.Y - world.Pointer.Y, pd = Math.Max(1, Math.Sqrt(px * px + py * py));
                if (world.Afraid && pd < 150 * scale) { x += px / pd * 1400 * scale * (1 - pd / (150 * scale)); y += py / pd * 1400 * scale * (1 - pd / (150 * scale)); }
                if (m.Y < top) y += (top - m.Y) * wall;
                if (m.Y > bottom) y -= (m.Y - bottom) * wall * 0.6;
                double v = Math.Max(1, Math.Sqrt(m.VX * m.VX + m.VY * m.VY + m.VZ * m.VZ)), keep = (speed - v) * 2 / v;
                x += m.VX * keep + Between(-70, 70) * scale;
                y += m.VY * keep + Between(-70, 70) * scale;
                z += m.VZ * keep + Between(-70, 70) * scale;
                double a = Math.Sqrt(x * x + y * y + z * z), most = 1100 * scale;
                if (a > most) { x *= most / a; y *= most / a; z *= most / a; }
                if (hawk != null)
                {
                    // They get out of its way, not only away from where it is.
                    double sx1 = attack ? hawk.Hunter.SpeedX * 0.4 : 0, sy1 = attack ? hawk.Hunter.SpeedY * 0.4 : 0, long2 = sx1 * sx1 + sy1 * sy1;
                    double at = long2 < 1 ? 0 : Math.Max(0, Math.Min(1, ((m.X - hawk.X) * sx1 + (m.Y - hawk.Y) * sy1) / long2));
                    double fx = m.X - hawk.X - at * sx1, fy = m.Y - hawk.Y - at * sy1, d = Math.Max(1, Math.Sqrt(fx * fx + fy * fy));
                    if (d < feared)
                    {
                        double push = (attack ? 9000 : 1500) * scale * (1 - d / feared) / d;
                        x += fx * push;
                        y += fy * push;
                    }
                }
                ax[i] = x; ay[i] = y; az[i] = z;
            }
            for (int i = 0; i < all.Length; i++)
            {
                Member m = all[i];
                m.VX += ax[i] * dt; m.VY += ay[i] * dt; m.VZ += az[i] * dt;
                double v = Math.Max(1, Math.Sqrt(m.VX * m.VX + m.VY * m.VY + m.VZ * m.VZ)), fastest = speed * (attack ? 1.9 : 1.5), limit = v > fastest ? fastest / v : v < speed * 0.6 ? speed * 0.6 / v : 1;
                m.VX *= limit; m.VY *= limit; m.VZ *= limit;
                m.X += m.VX * dt; m.Y += m.VY * dt; m.Z += m.VZ * dt;
                m.Bird.InFlock(m.X, m.Y, m.VX, m.VY, m.VZ, dt, scale);
            }
        }
    }
}
