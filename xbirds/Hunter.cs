using System;
using System.Drawing;

namespace WindoX11Toys.XBirds
{
    /// <summary>
    /// Flies the bird of prey: it circles and climbs, glides to the next place to circle, and now and
    /// then swoops at the flock or at a pointer that lies still. It never touches the real pointer.
    /// Other birds that swoop get one only for the time of a single swoop at the pointer.
    /// </summary>
    internal sealed class Hunter
    {
        enum Phase { Circle, Glide, Stalk, Hover, Dive, Strike, Leave, Done }

        const double Flat = 0.16;                  // circles are seen nearly from the side
        const double Slow = 150, Fast = 250;       // circling and gliding, in pixels per second

        readonly Bird bird;
        readonly World world;
        readonly Random rnd;
        readonly bool once;                        // no bird of prey
        Phase phase = Phase.Glide;
        double vx, vy, clock, left, scale = 1;
        double goalX, goalY;
        double centerX, centerY, turn;             // of the circle
        bool chosen;                               // where it goes after circling
        double nextFlock, nextSwoop, wish;         // seconds
        // The attack.
        bool atPointer, viaOutside;
        double startX, startY, aimX, aimY, along, speed;
        int side;                                  // on which it starts: -1 for left of the prey

        public Hunter(Bird bird, World world, Random rnd)
        {
            this.bird = bird;
            this.world = world;
            this.rnd = rnd;
            once = !bird.Kind.Soars;
            nextFlock = Between(8, 40);
            nextSwoop = Between(90, 300);
        }

        /// <summary>It is drawn in front of the windows.</summary>
        public bool InFront { get; private set; }
        /// <summary>It has what it wanted in its claws or its beak.</summary>
        public bool Carries { get; private set; }
        /// <summary>It is after the pointer, or on its way back from there.</summary>
        public bool Hunting { get { return InFront || (atPointer && Attacks) || (once && phase == Phase.Glide); } }
        /// <summary>The user has sent it, and it waits for the pointer to lie still.</summary>
        public bool Sent { get { return wish > 0; } }
        public double SpeedX { get { return vx; } }
        public double SpeedY { get { return vy; } }
        public bool Dives { get { return phase == Phase.Dive || phase == Phase.Strike; } }
        bool Attacks { get { return phase == Phase.Stalk || phase == Phase.Hover || Dives; } }
        public string State { get { return phase.ToString().ToLowerInvariant() + (Attacks ? atPointer ? " (pointer)" : " (flock)" : ""); } }

        double Between(double lo, double hi) { return lo + rnd.NextDouble() * (hi - lo); }

        /// <summary>Lets it swoop at the pointer as soon as that lies still.</summary>
        public void Send() { wish = 120; }

        /// <summary>It has just come onto the screen, and does not swoop at the pointer right away.</summary>
        public void Arrive() { nextSwoop = Math.Max(nextSwoop, Between(90, 180)); }

        /// <summary>Starts it in the air.</summary>
        public void Begin(double speedX, double speedY)
        {
            vx = speedX;
            vy = speedY;
            InFront = Carries = false;
            scale = world.ScaleAt(bird.X, bird.Y);
            if (once) Stalk(true); else PickThermal();
        }

        /// <summary>Takes it from in front of the windows at once.</summary>
        public void CallOff()
        {
            if (!InFront) { if (Hunting) GiveUp(); return; }
            EndOutside();
        }

        /// <summary>Counts the time in which windows hide everything, and nothing else moves.</summary>
        public void Wait(double dt)
        {
            nextSwoop -= dt;
            wish -= dt;
            if (!Attacks && phase != Phase.Leave && PointerIsPrey) StalkPointer();
        }

        public void Update(double dt)
        {
            scale = world.ScaleAt(bird.X, bird.Y);
            clock += dt;
            left -= dt;
            nextFlock -= dt;
            nextSwoop -= dt;
            wish -= dt;
            if (bird.Departing && !Attacks && phase != Phase.Leave) Leave();
            if (phase == Phase.Circle || phase == Phase.Glide)
            {
                if (PointerIsPrey) StalkPointer();
                else if (nextFlock <= 0 && world.SwoopsAtFlock && world.Flock.IsPrey) { nextFlock = Between(35, 80); Stalk(false); }
            }
            else if (Attacks && phase != Phase.Strike)
            {
                // The pointer has moved, or there is something else to be careful of.
                if (atPointer && (!world.MayHunt || world.Idle < 0.4)) { if (InFront) Leave(); else GiveUp(); }
                else if (!atPointer && !(world.SwoopsAtFlock && world.Flock.IsPrey)) PickThermal();
            }
            switch (phase)
            {
                case Phase.Circle: Circle(dt); break;
                case Phase.Glide: Glide(dt); break;
                case Phase.Stalk: Stalk(dt); break;
                case Phase.Hover: Hover(dt); break;
                case Phase.Dive: Dive(dt); break;
                case Phase.Strike:
                    Move(dt);
                    bird.Show(once ? Beating(0) : new Pose(Act.Strike), vx < 0);
                    if (left <= 0) Leave();
                    break;
                case Phase.Leave: Leave(dt); break;
            }
        }

        // ---- Circling and gliding ----

        void Circle(double dt)
        {
            double radius = 260 * scale, before = Math.Cos(turn);
            turn += dt * Slow * scale / radius;
            // It climbs, and drifts with the wind.
            centerY += Math.Max(-13 * scale * dt, Math.Min(13 * scale * dt, goalY - centerY));
            centerX += Math.Max(-9 * scale * dt, Math.Min(9 * scale * dt, goalX - centerX));
            double x = bird.X, y = bird.Y;
            bird.X = centerX + Math.Cos(turn) * radius;
            bird.Y = centerY + Math.Sin(turn) * radius * Flat;
            if (dt > 0) { vx = (bird.X - x) / dt; vy = (bird.Y - y) / dt; }
            // From the side, except for a moment at both ends of the circle: turning towards the
            // viewer it shows its back, and turning away its lower side.
            const double brief = 0.45;
            double end = Math.IEEERemainder(turn, Math.PI), part = (end + brief) / (2 * brief);
            bool rightEnd = Math.Cos(turn) > 0;
            if (part >= 0 && part < 1)
            {
                int roll = (rightEnd ? BirdArt.FromAbove : BirdArt.FromBelow) + (int)Math.Round(4 * part - 2);
                bird.Show(new Pose(Act.Soar, (roll + BirdArt.Rolls) % BirdArt.Rolls, Look.Ahead, BirdArt.Heading(rightEnd ? 360 - 180 * part : 180 - 180 * part)), false);
            }
            // Now and then a few beats of the wings.
            else bird.Show(clock % 9 < 1.2 ? Beating(0) : new Pose(Act.Glide), Math.Sin(turn) > 0);

            // It is not after the flock all the time, and leaves it some room.
            if (left > 3 && world.Flock.IsThere && Math.Abs(centerX - world.Flock.CenterX) < 850 * scale && !chosen) left = 3;
            if (left > 0) return;
            if (!chosen)
            {
                chosen = true;
                Spot high;
                if (rnd.NextDouble() < 0.4 && world.FindHighTop(bird, out high)) { bird.FlyFrom(high, vx, vy); return; }
                PickGoal();
            }
            // It leaves the circle where that leads to its goal.
            if (before * Math.Cos(turn) <= 0 && Math.Sin(turn) > 0 == goalX < bird.X) phase = Phase.Glide;
        }

        void PickThermal()
        {
            PickGoal();
            phase = Phase.Glide;
        }

        // Before it was in front of the windows.
        void GiveUp()
        {
            if (!once) { PickThermal(); return; }
            phase = Phase.Done;
            world.GoOn(bird, vx, vy);
        }

        // Far enough to one side that the way is not steep.
        void PickGoal()
        {
            double most = double.MinValue;
            double x0 = bird.X, y0 = bird.Y;
            for (int i = 0; i < 5; i++)
            {
                Rectangle f = i < 4 ? world.FloorAt(x0, y0) : world.AnyFloor();
                double edge = world.Flock.IsThere ? 0.1 : 0.2, x = f.Left + f.Width * Between(edge, 1 - edge), y = f.Top + f.Height * Between(0.26, 0.42), worth = Math.Min(900 * scale, Math.Abs(x - x0)) - 1.5 * Math.Abs(y - y0);
                // Not into the flock, unless it hunts.
                double flock = world.Flock.CenterX;
                if (world.Flock.IsThere) worth -= 1.5 * Math.Max(0, 900 * scale - Math.Abs(x - flock)) + ((flock - x) * (flock - x0) < 0 ? 1500 * scale : 0);
                if (worth <= most) continue;
                most = worth;
                goalX = x;
                goalY = y;
            }
        }

        void Glide(double dt)
        {
            Steer(goalX, goalY, Fast, 1.7, dt);
            ShowFlight();
            if (Math.Abs(goalX - bird.X) > 40 * scale || Speed > Fast * 1.3 * scale) return;
            // Into a new circle, of which this is the near or the far side.
            Rectangle f = world.FloorAt(bird.X, bird.Y);
            phase = Phase.Circle;
            chosen = false;
            left = Between(22, 55);
            turn = vx < 0 ? Math.PI / 2 : -Math.PI / 2;
            centerX = bird.X;
            centerY = bird.Y - Math.Sin(turn) * 260 * scale * Flat;
            goalX = world.Flock.IsThere ? centerX : Math.Max(f.Left + 0.2 * f.Width, Math.Min(f.Right - 0.2 * f.Width, centerX + Between(-200, 200) * scale));
            goalY = f.Top + f.Height * Between(0.14, 0.3);
        }

        // ---- Leaving ----

        /// <summary>Flies on and up until it is out of sight.</summary>
        void Leave()
        {
            phase = Phase.Leave;
            int way = vx < 0 ? -1 : 1;
            Spot to = world.WayOut(bird.X, bird.Y, way);
            goalX = to.X;
            goalY = to.Y;
            if (!InFront) return;
            // Over the upper edge, if that is shorter. It should not be in the way for long.
            double top = world.FloorAt(bird.X, bird.Y).Top - 160 * scale, x = bird.X + way * 1.1 * (bird.Y - top);
            if (Math.Abs(x - bird.X) > Math.Abs(goalX - bird.X) || !world.IsOutside(x, top, 115 * world.ScaleAt(x, top))) return;
            goalX = x;
            goalY = top;
        }

        void Leave(double dt)
        {
            Steer(goalX, goalY, InFront || Carries ? 460 : Fast, 2.6, dt);
            ShowFlight();
            // Where no window is near, nobody notices that it changes sides.
            if (InFront && world.IsOpen(bird.X, bird.Y, 110 * scale))
            {
                InFront = false;
                // After nothing but a disturbance it stays.
                if (!Carries && !once && !bird.Departing) { PickThermal(); return; }
            }
            if (world.IsOutside(bird.X, bird.Y, 110 * scale)) EndOutside();
        }

        void EndOutside()
        {
            bool disturbed = InFront && !Carries && !once;
            InFront = Carries = false;
            phase = once ? Phase.Done : Phase.Glide;
            if (once) bird.Hunter = null;
            // Without its prey it soon comes back.
            bird.StayAway(disturbed ? Between(3, 8) : Between(20, 60));
        }

        // ---- The attack ----

        bool PointerIsPrey
        {
            get
            {
                if (bird.Departing || !world.MayHunt || world.PointerHunt || !(Sent ? world.Idle > 2 : world.SwoopsAtPointer && nextSwoop <= 0 && world.Idle >= 20)) return false;
                return world.PointerOnScreen;
            }
        }

        void StalkPointer()
        {
            wish = 0;
            nextSwoop = Between(240, 600);
            Stalk(true);
        }

        void Stalk(bool pointer)
        {
            atPointer = pointer;
            Aim();
            Rectangle f = world.FloorAt(aimX, aimY);
            side = bird.X < aimX ? -1 : 1;
            double room = 470 * world.ScaleAt(aimX, aimY);
            if (side < 0 ? aimX - room < f.Left : aimX + room > f.Right) side = -side;
            phase = Phase.Stalk;
            left = 45;
            viaOutside = false;
            FindStart();
            if (!pointer || world.IsOpen(bird.X, bird.Y, 110 * scale) || world.IsOutside(bird.X, bird.Y, 110 * scale)) { InFront = pointer; return; }
            if (world.IsOpen(startX, startY, 140 * scale)) return;
            // Windows are in the way. It changes sides where there are none, or else out of sight.
            viaOutside = true;
            Spot open;
            if (world.FindOpen(bird.X, bird.Y, 120 * scale, out open)) { goalX = open.X; goalY = open.Y; return; }
            // The other screen may have larger birds, which need more room to be out of sight.
            double large = Math.Max(scale, world.ScaleAt(aimX, aimY)), up = bird.Y - f.Top + 150 * large;
            goalX = bird.X + (bird.X < aimX ? 1 : -1) * 1.3 * up;
            goalY = f.Top - 150 * large;
            if (world.IsOutside(goalX, goalY, 115 * world.ScaleAt(goalX, goalY))) return;
            Spot to = world.WayOut(bird.X, bird.Y, vx < 0 ? -1 : 1);
            goalX = to.X;
            goalY = to.Y;
        }

        // Where the prey is.
        void Aim()
        {
            if (atPointer) { aimX = world.Pointer.X; aimY = world.Pointer.Y; }
            else { aimX = world.Flock.CenterX; aimY = world.Flock.CenterY; }
        }

        // From where it dives.
        void FindStart()
        {
            double s = world.ScaleAt(aimX, aimY);
            Rectangle f = world.FloorAt(aimX, aimY);
            startX = aimX + side * 430 * s;
            startY = Math.Max(f.Top + 65 * s, aimY - 350 * s);
            // So high up it can only come from above the screen.
            if (atPointer && aimY < f.Top + 190 * s && world.IsOutside(startX, f.Top - 125 * s, 110 * s)) startY = f.Top - 125 * s;
        }

        void Stalk(double dt)
        {
            if (left <= 0) { if (InFront) Leave(); else GiveUp(); return; }
            if (viaOutside)
            {
                Steer(goalX, goalY, 330, 2, dt);
                ShowFlight();
                if (!world.IsOutside(bird.X, bird.Y, 110 * scale) && !world.IsOpen(bird.X, bird.Y, 110 * scale)) return;
                viaOutside = false;
                InFront = true;
                return;
            }
            Aim();
            FindStart();
            double dx = startX - bird.X, dy = startY - bird.Y, far = Math.Sqrt(dx * dx + dy * dy);
            Steer(startX, startY, (atPointer ? 300 : 380) * Math.Min(1, 0.2 + far / (180 * scale)), 2.6, dt);
            ShowFlight();
            if (far > (atPointer ? 26 : 60) * scale) return;
            if (atPointer) { InFront = true; phase = Phase.Hover; left = once ? Between(0.5, 0.9) : Between(1.1, 1.8); }
            else BeginDive();
        }

        void Hover(double dt)
        {
            double stop = Math.Exp(-dt * 5);
            vx *= stop;
            vy = vy * stop + Math.Sin(clock * 5) * 30 * scale * dt;
            Move(dt);
            bird.Show(Pose.Cycle(Act.Fly, clock * Math.Max(5.5, bird.Kind.Beat), 30), aimX < bird.X);
            if (left <= 0) BeginDive();
        }

        void BeginDive()
        {
            phase = Phase.Dive;
            startX = bird.X;
            startY = bird.Y;
            along = clock = 0;
            speed = Math.Max(120 * scale, Speed);
            world.Frighten(aimX, aimY, (once ? 200 : 1300) * scale);
        }

        // On a curve that is steep at first and then flattens.
        void Dive(double dt)
        {
            Aim();
            double toX = aimX, toY = aimY;
            if (atPointer) { toX += side * bird.Kind.GrabX * scale; toY -= bird.Kind.GrabY * scale; }        // so that the claws or the beak get there
            double dx = toX - startX, dy = toY - startY, bendX = startX + 0.35 * dx, bendY = startY + 0.8 * dy;
            speed = Math.Min(950 * scale, speed + 1500 * scale * dt);
            double sx, sy, slope;
            Slope(bendX, bendY, toX, toY, out sx, out sy, out slope);
            along = Math.Min(1, along + speed * dt / slope);
            double a = (1 - along) * (1 - along), b = 2 * along * (1 - along), c = along * along;
            bird.X = a * startX + b * bendX + c * toX;
            bird.Y = a * startY + b * bendY + c * toY;
            Slope(bendX, bendY, toX, toY, out sx, out sy, out slope);
            vx = sx / slope * speed;
            vy = sy / slope * speed;
            if (once)
            {
                // Seen from the side. It closes its wings on the steep part.
                int angle = (int)Math.Round(Math.Max(-60, Math.Min(0, -Math.Atan2(vy, Math.Abs(vx) + 1) * 180 / Math.PI)) / 15) * 15;
                bird.Show(clock < 0.2 ? Beating(angle) : new Pose(angle < -30 ? Act.Bound : Act.Glide, 0, Look.Ahead, angle), aimX < bird.X);
            }
            // It turns over at the start, folds its wings, and rolls once on the way.
            double rest = Math.Sqrt((toX - bird.X) * (toX - bird.X) + (toY - bird.Y) * (toY - bird.Y));
            double roll = clock < 0.16 ? 3 + 3 * clock / 0.16 : clock > 0.32 && clock < 0.72 ? 6 + 12 * (clock - 0.32) / 0.4 : 6;
            Act act = clock < 0.16 ? Act.Soar : clock < 0.26 || rest < 110 * scale ? Act.Tuck : Act.Dive;
            if (!once) bird.Show(new Pose(act, (int)Math.Round(roll) % BirdArt.Rolls, Look.Ahead, BirdArt.Heading(Math.Atan2(-vy, vx) * 180 / Math.PI)), false);
            if (along < 1) return;
            if (!atPointer) { PickThermal(); return; }
            phase = Phase.Strike;
            left = once ? 0.12 : 0.24;
            vx = -side * (once ? 420 : 190) * scale;
            vy = 0;
            Carries = bird.Kind.Takes != Prize.Nothing;
            if (world.MayLeave && !once) bird.LeaveForGood();
        }

        void Slope(double bendX, double bendY, double toX, double toY, out double x, out double y, out double length)
        {
            x = 2 * (1 - along) * (bendX - startX) + 2 * along * (toX - bendX);
            y = 2 * (1 - along) * (bendY - startY) + 2 * along * (toY - bendY);
            length = Math.Max(1, Math.Sqrt(x * x + y * y));
        }

        // ---- Flying ----

        double Speed { get { return Math.Sqrt(vx * vx + vy * vy); } }

        void Steer(double toX, double toY, double pace, double grip, double dt)
        {
            double dx = toX - bird.X, dy = toY - bird.Y, far = Math.Max(1, Math.Sqrt(dx * dx + dy * dy)), g = 1 - Math.Exp(-dt * grip);
            vx += (dx / far * pace * scale - vx) * g;
            vy += (dy / far * pace * scale - vy) * g;
            Move(dt);
        }

        void Move(double dt)
        {
            bird.X += vx * dt;
            bird.Y += vy * dt;
        }

        Pose Beating(int angle) { return Pose.Cycle(Act.Fly, clock * (once ? bird.Kind.Beat : 2.6), angle); }

        // While it is still fast from a dive it is seen from above, like before.
        void ShowFlight()
        {
            if (Speed > 520 * scale && !Carries && !once)
            {
                bird.Show(new Pose(Speed > 750 * scale ? Act.Tuck : Act.Soar, BirdArt.FromAbove, Look.Ahead, BirdArt.Heading(Math.Atan2(-vy, vx) * 180 / Math.PI)), false);
                return;
            }
            double climb = Math.Atan2(-vy, Math.Abs(vx) + 1) * 180 / Math.PI;
            int angle = (int)Math.Round(Math.Max(-30, Math.Min(45, climb * 0.8)) / 15) * 15;
            bird.Show(Carries || climb > 5 || clock % 6 < 1 ? Beating(angle) : new Pose(Act.Glide, 0, Look.Ahead, angle), Math.Abs(vx) > 12 * scale ? vx < 0 : bird.FacesLeft);
        }
    }
}
