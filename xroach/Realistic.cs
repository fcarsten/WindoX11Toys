using System;
using System.Drawing;

namespace WindoX11Toys.XRoach
{
    /// <summary>State for the default, realistic movement (see Colony.Move for -classic). Angles are radians, counterclockwise from right.</summary>
    internal sealed class Gait
    {
        public double Angle;
        public double Pace;        // this individual's speed relative to -speed
        public double Goal;        // current burst speed, 0 while pausing
        public double Speed;       // actual speed, catches up with Goal
        public double BurstLeft;   // seconds until the next change of speed
        public double Wobble;      // turning rate of the random wander
        public double Aim, AimLeft;    // heading to hold, and for how many seconds
        public bool FollowingEdge;
        public double LookAround;  // how far to turn while pausing
    }

    internal sealed partial class Colony
    {
        const double HeadingStep = 2 * Math.PI / SpriteSet.Headings;
        const double WobbleDecay = 3, WobbleNoise = 3;   // typical turn rate about 1.2 rad/s
        const double LookTurn = 1.5;                     // rad/s while pausing
        const double SnapTurn = 12;                      // rad/s when meeting an edge
        const double ShelterPull = 0.9;                  // rad/s at most; weak, so they stay in view a while
        const double ShelterRange = 15;                  // in roach sizes

        bool Classic
        {
            get { return opt.Classic; }
            set
            {
                opt.Classic = value;
                foreach (Roach r in roaches)
                    if (value) r.Target = r.Heading; else InitGait(r);
            }
        }

        double Between(double lo, double hi) { return lo + rnd.NextDouble() * (hi - lo); }

        void InitGait(Roach r)
        {
            Gait g = r.Gait;
            g.Angle = r.Heading * HeadingStep;
            g.Pace = Between(0.8, 1.2);
            g.Speed = g.Wobble = g.AimLeft = 0;
            g.FollowingEdge = false;
            NewBurst(g);
        }

        void NewBurst(Gait g)
        {
            if (g.Goal > 0 && rnd.NextDouble() < 0.45)
            {
                g.Goal = 0;
                g.BurstLeft = Between(0.1, 0.7);
                g.LookAround = 0;
                if (rnd.NextDouble() < 0.2)          // now and then it takes a longer look
                {
                    g.BurstLeft = Between(1, 2.5);
                    if (!g.FollowingEdge) g.LookAround = Between(-0.9, 0.9);
                }
                return;
            }
            g.Goal = Between(0.5, 1.3);
            g.BurstLeft = Between(0.4, 2.2);
        }

        // Losing its cover makes a roach bolt from a standstill.
        void Startle(Roach r)
        {
            r.Gait.Speed = 0;
            r.Gait.Goal = 1.6;
            r.Gait.BurstLeft = Between(0.6, 1.4);
        }

        void Scurry(Roach r, double dt, bool tick)
        {
            Gait g = r.Gait;
            if ((g.BurstLeft -= dt) <= 0) NewBurst(g);
            g.Speed += (g.Goal * g.Pace - g.Speed) * Math.Min(1, dt * 12);

            double scale = r.Sprites.Size / (48 * opt.Size);
            double dist = opt.Speed * TicksPerSecond * dt * scale * g.Speed;
            if (tick) AvoidOthers(r);
            if (g.Goal > 0) Steer(r, dt);
            else if (g.LookAround != 0)
            {
                double turn = Math.Max(-LookTurn * dt, Math.Min(LookTurn * dt, g.LookAround));
                g.Angle += turn;
                g.LookAround -= turn;
            }
            Step(r, dist);

            r.Heading = r.Target = Wrap((int)Math.Round(AngleTo(0, g.Angle) / HeadingStep));      // for a change to -classic
        }

        void Steer(Roach r, double dt)
        {
            Gait g = r.Gait;
            if (g.AimLeft > 0)
            {
                g.AimLeft -= dt;
                double max = SnapTurn * dt, off = AngleTo(g.Angle, g.Aim);
                g.Angle += Math.Max(-max, Math.Min(max, off));
                if (g.AimLeft <= 0 && g.FollowingEdge) LeaveEdge(r);
                return;
            }
            // Mean-reverting noise gives smooth curves instead of jitter.
            double noise = Math.Sqrt(-2 * Math.Log(1 - rnd.NextDouble())) * Math.Cos(2 * Math.PI * rnd.NextDouble());
            g.Wobble += -g.Wobble * Math.Min(1, WobbleDecay * dt) + noise * WobbleNoise * Math.Sqrt(dt);
            g.Angle += g.Wobble * dt;

            double shelter;
            if (FindShelter(r, out shelter)) g.Angle += Math.Sin(AngleTo(g.Angle, shelter)) * ShelterPull * dt;
        }

        // Direction to the nearest spot where a window would hide this roach.
        bool FindShelter(Roach r, out double direction)
        {
            int s = r.Sprites.Size;
            double best = ShelterRange * s, dx = 0, dy = 0;
            foreach (AppWindow app in desk.Apps)
            {
                Rectangle n = app.Bounds;
                if (n.Width < s || n.Height < s) continue;
                double x = Math.Max(n.Left + s / 2.0, Math.Min(n.Right - s / 2.0, r.X)) - r.X;
                double y = Math.Max(n.Top + s / 2.0, Math.Min(n.Bottom - s / 2.0, r.Y)) - r.Y;
                double d = Math.Sqrt(x * x + y * y);
                if (d < best) { best = d; dx = x; dy = y; }
            }
            direction = Math.Atan2(-dy, dx);
            return dx != 0 || dy != 0;
        }

        void Step(Roach r, double dist)
        {
            if (dist <= 0) return;
            Gait g = r.Gait;
            double nx = r.X + Math.Cos(g.Angle) * dist, ny = r.Y - Math.Sin(g.Angle) * dist;
            if (!Fits(r, nx, ny))
            {
                if (!Fits(r, r.X, r.Y) && !Nudge(r)) { r.Stranded = true; return; }
                FollowEdge(r);
                // Slide along the edge while turning.
                if (Fits(r, nx, r.Y)) ny = r.Y;
                else if (Fits(r, r.X, ny)) nx = r.X;
                else return;
            }
            r.X = nx; r.Y = ny;
        }

        bool Fits(Roach r, double x, double y) { return Desktop.Contains(desk.Floor, r.BoundsAt(x, y)); }

        bool IsOpen(Roach r, double angle)
        {
            double d = r.Sprites.Size / 5.0;
            return Fits(r, r.X + Math.Cos(angle) * d, r.Y - Math.Sin(angle) * d);
        }

        // Turns to whichever open direction along the edge needs the smallest turn.
        void FollowEdge(Roach r)
        {
            Gait g = r.Gait;
            double best = double.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                double a = i * Math.PI / 2, turn = Math.Abs(AngleTo(g.Angle, a));
                if (turn < best && IsOpen(r, a)) { best = turn; g.Aim = a; }
            }
            if (best == double.MaxValue) g.Aim = g.Angle + Math.PI;
            if (!g.FollowingEdge) g.AimLeft = Between(0.4, 2.5);
            g.FollowingEdge = true;
            g.Wobble = 0;
        }

        void LeaveEdge(Roach r)
        {
            Gait g = r.Gait;
            g.FollowingEdge = false;
            double side = IsOpen(r, g.Aim + Math.PI / 2) ? 1 : -1;
            g.Aim += side * Between(0.4, 1.3);
            g.AimLeft = 0.25;
        }

        // Real roaches tolerate contact, so they only veer apart gently.
        void AvoidOthers(Roach r)
        {
            Rectangle b = r.Bounds;
            foreach (Roach o in roaches)
            {
                if (o == r || o.Hidden || !o.Bounds.IntersectsWith(b)) continue;
                double toOther = Math.Atan2(r.Y - o.Y, o.X - r.X);
                r.Gait.Wobble += AngleTo(r.Gait.Angle, toOther) > 0 ? -0.5 : 0.5;
                return;
            }
        }

        // Signed smallest turn from one angle to another, in -pi..pi.
        static double AngleTo(double from, double to) { return Math.IEEERemainder(to - from, 2 * Math.PI); }
    }
}
