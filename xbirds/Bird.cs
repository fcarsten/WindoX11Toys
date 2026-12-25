using System;
using System.Drawing;

namespace WindoX11Toys.XBirds
{
    /// <summary>One bird: what it does, where it is and how it looks. Its place is that of its feet.</summary>
    internal sealed class Bird
    {
        enum Doing { Stand, Walk, Peck, Preen, Sleep, Stretch, Settle, Leap, Fly, Soar }

        public readonly Kind Kind;
        public readonly Bird Leader;         // that it follows on foot, or null
        public double X, Y;
        public bool FacesLeft;
        public Pose Pose { get; private set; }
        /// <summary>The window or icon that it is on or flies to, or zero for the ground.</summary>
        public IntPtr Window { get; private set; }
        /// <summary>Where it is or will be when it has arrived.</summary>
        public double PlaceX { get { return Leaving || doing == Doing.Walk ? goalX : X; } }
        public double PlaceY { get { return Leaving ? goalY : Y; } }
        bool Leaving { get { return doing == Doing.Leap || doing == Doing.Fly; } }
        public bool InAir { get { return doing == Doing.Fly || doing == Doing.Soar; } }

        readonly Random rnd;
        readonly double place;               // behind the leader
        Doing doing = Doing.Stand;
        double left, clock, vx, vy, goalX, goalY, beat, lookLeft;
        Look look;
        bool fromPerch;
        int detour;                          // the side to which it flies first, or 0
        double centerX, centerY, turn;       // of the circle that it soars in

        public Bird(Kind kind, double x, double y, Random rnd, Bird leader = null, double place = 0)
        {
            Kind = kind;
            X = x;
            Y = y;
            this.rnd = rnd;
            Leader = leader;
            this.place = place;
            FacesLeft = rnd.Next(2) == 0;
            left = rnd.NextDouble() * 3;
        }

        double Between(double lo, double hi) { return lo + rnd.NextDouble() * (hi - lo); }

        /// <summary>Takes off, or changes its goal if it flies already.</summary>
        public void FlyTo(Spot to)
        {
            goalX = to.X;
            goalY = to.Y;
            bool perched = Window != IntPtr.Zero;
            Window = to.Window;
            if (InAir || doing == Doing.Leap) return;
            FacesLeft = to.X < X;
            fromPerch = perched;
            doing = Doing.Leap;
            left = 0.12;
        }

        /// <summary>Its window has moved, and it goes along.</summary>
        public void Ride(double dx, double dy)
        {
            if (Leaving) { goalX += dx; goalY += dy; }
            else { X += dx; Y += dy; goalX += dx; }
        }

        /// <summary>Starts it in the air.</summary>
        public void Enter(Spot to, World world)
        {
            goalX = to.X;
            goalY = to.Y;
            Window = to.Window;
            doing = Kind.Soars ? Doing.Soar : Doing.Fly;
            FacesLeft = goalX < X;
            vx = (FacesLeft ? -1 : 1) * Kind.Speed * world.ScaleAt(X, Y);
            centerX = X;
            centerY = Y;
            turn = rnd.NextDouble() * 6.28;
        }

        public void Update(double dt, World world)
        {
            double scale = world.ScaleAt(X, Y);
            clock += dt;
            left -= dt;
            if (doing == Doing.Soar) { Soar(dt, scale, world); return; }
            if (doing == Doing.Fly) { Fly(dt, scale, world); return; }
            if (doing == Doing.Leap)
            {
                Pose = fromPerch ? new Pose(Act.Flutter, left > 0.06 ? 1 : 0, Look.Front) : new Pose(Act.Crouch);
                if (left > 0) return;
                doing = Doing.Fly;
                double speed = Kind.Speed * scale;
                vx = (FacesLeft ? -1 : 1) * speed * 0.35;
                vy = -speed * 0.55;
                beat = 0;
                return;
            }
            if (Window != IntPtr.Zero) { Perch(dt, scale, world); return; }
            // The taskbar may come and go.
            double ground = world.GroundAt(X, Y), lift = 500 * scale * dt;
            Y = Math.Abs(ground - Y) < lift || Math.Abs(ground - Y) > 120 * scale ? ground : Y + Math.Sign(ground - Y) * lift;
            if (Leader != null) Follow(scale);
            else if (left <= 0) Choose(world, scale);
            Glance(dt, scale, world);
            switch (doing)
            {
                case Doing.Walk:
                    double way = goalX - X, step = Kind.Pace * scale * dt;
                    FacesLeft = way < 0;
                    if (Math.Abs(way) <= step) { X = goalX; Rest(); break; }
                    // Pigeons and hopping birds do not move evenly.
                    if (Kind.Hops)
                    {
                        double part = clock * 3.2 % 1;
                        if (part < 0.5) { X += Math.Sign(way) * step * 2; Y -= Math.Sin(part * 2 * Math.PI) * 7 * scale; }
                        Pose = new Pose(part < 0.5 ? Act.Crouch : Act.Stand);
                        break;
                    }
                    X += Math.Sign(way) * step;
                    Pose = new Pose(Act.Walk, (int)(clock * Kind.Pace / 5.5) % BirdArt.Steps);
                    break;
                case Doing.Peck: Pose = new Pose(Act.Peck, clock * 2.6 % 1 < 0.55 ? 0 : 1); break;
                case Doing.Preen: Pose = new Pose(Act.Preen, clock * 2.2 % 1 < 0.5 ? 0 : 1); break;
                default: Pose = new Pose(Act.Stand, 0, look); break;
            }
        }

        void Rest()
        {
            doing = Doing.Stand;
            left = Window != IntPtr.Zero ? Between(1.5, 7) : Between(0.8, 4);
            Pose = new Pose(Window != IntPtr.Zero ? Act.Perch : Act.Stand, 0, look);
        }

        void Choose(World world, double scale)
        {
            double dice = rnd.NextDouble();
            if (doing != Doing.Stand) { Rest(); return; }
            // Out of sight behind a window it soon goes elsewhere.
            bool seen = world.IsSeen(X, Y);
            if (Kind.Flies && dice < (seen ? 0.08 : 0.4)) { world.Move(this); return; }
            if (dice < 0.45)
            {
                doing = Doing.Walk;
                goalX = world.KeepOnFloor(X + (rnd.Next(2) == 0 ? -1 : 1) * Between(30, 160) * scale, X, Y);
                if (!seen || !world.IsSeen(goalX, Y)) goalX = world.NearestSeen(goalX, Y);
                if (seen && !world.HasRoom(this, goalX)) { goalX = X; Rest(); return; }
                left = seen ? 20 : 60;
            }
            else if (dice < 0.75) { doing = Doing.Peck; left = Between(1, 3); }
            else if (dice < 0.88) { doing = Doing.Preen; left = Between(2, 5); }
            else Rest();
        }

        // ---- On a window or an icon, where it looks at the viewer like from a wire ----

        void Perch(double dt, double scale, World world)
        {
            if (left <= 0) ChoosePerched(world, scale);
            if (doing == Doing.Leap) return;
            Glance(dt, scale, world);
            switch (doing)
            {
                case Doing.Walk:
                    double way = goalX - X, step = 26 * scale * dt;
                    FacesLeft = way < 0;
                    if (Math.Abs(way) <= step) { X = goalX; Rest(); break; }
                    // Sideways, one foot after the other.
                    if (clock * 4 % 1 < 0.5) X += Math.Sign(way) * step * 2;
                    Pose = new Pose(Act.Shuffle, (int)(clock * 8) % 2, Look.Ahead);
                    break;
                case Doing.Preen: Pose = new Pose(Act.Groom, clock * 2.2 % 1 < 0.5 ? 0 : 1); break;
                case Doing.Sleep: Pose = new Pose(Act.Doze); break;
                case Doing.Stretch: Pose = new Pose(Act.Flutter, left > 0.9 || left < 0.2 ? 1 : 0, Look.Front); break;
                case Doing.Settle: Pose = new Pose(Act.Flutter, left > 0.16 ? 0 : 1, Look.Front); break;
                default: Pose = new Pose(Act.Perch, 0, look); break;
            }
        }

        void ChoosePerched(World world, double scale)
        {
            if (doing != Doing.Stand) { Rest(); return; }
            double dice = rnd.NextDouble();
            if (dice < 0.09) { world.Move(this); return; }
            if (dice < 0.32)
            {
                double to = X + (rnd.Next(2) == 0 ? -1 : 1) * Between(8, 45) * scale;
                if (!world.CanShuffle(this, to)) { Rest(); return; }
                goalX = to;
                doing = Doing.Walk;
                left = 10;
            }
            else if (dice < 0.58)
            {
                doing = Doing.Preen;
                left = Between(2, 6);
                if (rnd.Next(2) == 0) FacesLeft = !FacesLeft;
            }
            else if (dice < 0.65) { doing = Doing.Stretch; left = 1.1; }
            else if (dice < 0.75) { doing = Doing.Sleep; left = Between(8, 25); }
            else Rest();
        }

        void Follow(double scale)
        {
            double to = Leader.X + (Leader.FacesLeft ? 1 : -1) * place * scale, way = Math.Abs(to - X);
            if (way > (doing == Doing.Walk ? 3 : 16) * scale) { doing = Doing.Walk; goalX = to; }
            else if (doing == Doing.Walk) Rest();
            else if (left <= 0)
            {
                bool peck = doing == Doing.Stand && rnd.Next(2) == 0;
                Rest();
                if (peck) doing = Doing.Peck;
            }
        }

        // Looks around, or at the pointer if that is near.
        void Glance(double dt, double scale, World world)
        {
            double dx = world.Pointer.X - X, dy = world.Pointer.Y - (Y - 20 * scale), far = Math.Sqrt(dx * dx + dy * dy);
            bool near = far < Kind.Notice * scale;
            if (near && doing == Doing.Sleep) Rest();
            if (near && doing == Doing.Stand && Window != IntPtr.Zero)
            {
                look = -dy > Math.Abs(dx) * 0.6 ? Look.Up : Math.Abs(dx) < 16 * scale ? Look.Front : dy > Math.Abs(dx) * 0.6 ? Look.Down : Look.Ahead;
                FacesLeft = dx < 0;
                lookLeft = 0.5;
                return;
            }
            if (near && doing == Doing.Stand)
            {
                bool behind = dx < 0 != FacesLeft, up = -dy > Math.Abs(dx) * 0.45, down = dy > Math.Abs(dx) * 0.45;
                look = Math.Abs(dx) < 12 * scale ? (up ? Look.Up : Look.Front) : behind ? (up ? Look.BackUp : Look.Back) : up ? Look.Up : down ? Look.Down : Look.Ahead;
                lookLeft = 0.5;
                return;
            }
            if ((lookLeft -= dt) > 0) return;
            if (Window != IntPtr.Zero)
            {
                look = rnd.Next(5) < 2 ? Look.Front : (Look)rnd.Next(3);
                if (doing == Doing.Stand && rnd.Next(2) == 0) FacesLeft = !FacesLeft;
                lookLeft = Between(0.6, 2.8);
                return;
            }
            look = rnd.Next(3) == 0 ? (Look)rnd.Next(5) : Look.Ahead;
            lookLeft = Between(0.4, 2);
        }

        void Fly(double dt, double scale, World world)
        {
            double top = Kind.Speed * scale, dx = goalX - X, dy = goalY - Y, far = Math.Sqrt(dx * dx + dy * dy), near = 110 * scale;
            if (far < 5 * scale || (far < 30 * scale && dy < 0 && vy > 0))
            {
                X = goalX;
                Y = goalY;
                vx = vy = 0;
                if (Window == IntPtr.Zero) Rest();
                else { doing = Doing.Settle; left = 0.3; look = Look.Front; Pose = new Pose(Act.Flutter, 0, look); }
                return;
            }
            // Comes in from above, and slows down at the end.
            double aimY = goalY - Math.Min(130 * scale, Math.Max(0, Math.Abs(dx) - near * 0.4) * 0.45), wish = top * Math.Max(0.16, Math.Min(1, far / near / 1.6));
            double ax = dx, ay = aimY - Y;
            // Not straight down or up: if the goal is too steep, it first flies on to one side.
            double steep = Math.Abs(dy) / Math.Max(1, Math.Abs(dx));
            if (Math.Abs(dy) < 60 * scale || steep < 0.9) detour = 0;
            else if (detour == 0 && steep > 1.5)
            {
                detour = Math.Abs(vx) > 20 * scale ? Math.Sign(vx) : FacesLeft ? -1 : 1;
            }
            if (detour != 0)
            {
                // Turns before the edge of the screen.
                Rectangle floor = world.FloorAt(X, Y);
                if (X < floor.Left + 170 * scale) detour = 1;
                else if (X > floor.Right - 170 * scale) detour = -1;
                ax = detour * 200;
                ay = Math.Sign(dy) * 90;
            }
            double a = Math.Max(1, Math.Sqrt(ax * ax + ay * ay));
            double grip = 1 - Math.Exp(-dt * (far < near ? 7 : 2.4));
            vx += (ax / a * wish - vx) * grip;
            vy += (ay / a * wish - vy) * grip;
            beat += dt * Kind.Beat;
            bool closed = Kind.Bounds && far > near * 1.6 && beat / BirdArt.Flaps * 1.4 % 2.6 > 1.7;
            if (closed) vy += 260 * scale * dt;
            X += vx * dt;
            Y += vy * dt;
            if (Math.Abs(vx) > 12 * scale) FacesLeft = vx < 0;
            int frame = (int)(beat * BirdArt.Flaps) % BirdArt.Flaps;
            double climb = Math.Atan2(-vy, Math.Abs(vx) + 1) * 180 / Math.PI;
            int angle = (int)Math.Round(Math.Max(-30, Math.Min(45, climb * 0.7)) / 15) * 15;
            Pose = far < near * 0.55 ? new Pose(Act.Brake, (int)(beat * 2) % 2) : closed ? new Pose(Act.Bound, 0, Look.Ahead, angle) :
                climb < -14 && far > near ? new Pose(Act.Glide, 0, Look.Ahead, angle) : new Pose(Act.Fly, frame, Look.Ahead, angle);
        }

        void Soar(double dt, double scale, World world)
        {
            const double flat = 0.16;                  // the circle is seen nearly from the side
            double radius = 260 * scale;
            turn += dt * Kind.Speed * scale / radius;
            Rectangle floor = world.FloorAt(X, Y);
            if (left <= 0 || Math.Abs(centerX - goalX) < 5 * scale)
            {
                goalX = floor.Left + floor.Width * Between(0.2, 0.8);
                goalY = floor.Top + floor.Height * Between(0.18, 0.4);
                left = Between(15, 40);
            }
            double drift = 1 - Math.Exp(-dt * 0.06);
            centerX += (goalX - centerX) * drift;
            centerY += (goalY - centerY) * drift;
            X = centerX + Math.Cos(turn) * radius;
            Y = centerY + Math.Sin(turn) * radius * flat;
            // From the side, except for a moment at both ends of the circle: turning towards the
            // viewer it shows its back, and turning away its lower side.
            const double brief = 0.45;
            double end = Math.IEEERemainder(turn, Math.PI), part = (end + brief) / (2 * brief);
            bool rightEnd = Math.Cos(turn) > 0;
            if (part >= 0 && part < 1)
            {
                const int each = 360 / BirdArt.Headings;
                int angle = (int)Math.Round((rightEnd ? 360 - 180 * part : 180 - 180 * part) / each) * each % 360;
                int roll = (rightEnd ? BirdArt.FromAbove : BirdArt.FromBelow) + (int)Math.Round(4 * part - 2);
                Pose = new Pose(Act.Soar, (roll + BirdArt.Rolls) % BirdArt.Rolls, Look.Ahead, angle);
                FacesLeft = false;
                return;
            }
            FacesLeft = Math.Sin(turn) > 0;
            // Now and then a few beats of the wings.
            Pose = clock % 9 < 1.2 ? new Pose(Act.Fly, (int)(clock * 2.5 * BirdArt.Flaps) % BirdArt.Flaps) : new Pose(Act.Glide);
        }
    }
}
