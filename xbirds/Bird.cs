using System;
using System.Drawing;

namespace WindoX11Toys.XBirds
{
    /// <summary>One bird: what it does, where it is and how it looks. Its place is that of its feet.</summary>
    internal sealed class Bird
    {
        enum Doing { Stand, Walk, Peck, Preen, Sleep, Stretch, Settle, Climb, Drum, Freeze, Alert, Leap, Fly, Soar, Flock, Away }

        public readonly Kind Kind;
        public readonly Bird Leader;         // that it follows on foot, or null
        public double X, Y;
        public bool FacesLeft;
        public Pose Pose { get; private set; }
        /// <summary>The window or icon that it is on or flies to, or zero for the ground.</summary>
        public IntPtr Window { get; private set; }
        /// <summary>The side of the window that it clings or flies to: -1 for left, 1 for right, or 0.</summary>
        public int Side { get; private set; }
        /// <summary>Where it is or will be when it has arrived.</summary>
        public double PlaceX { get { return Leaving || doing == Doing.Walk ? goalX : X; } }
        public double PlaceY { get { return Leaving ? goalY : Y; } }
        bool Leaving { get { return doing == Doing.Leap || doing == Doing.Fly; } }
        public bool InAir { get { return doing == Doing.Fly || doing == Doing.Soar || doing == Doing.Flock; } }

        /// <summary>Flies it, if it is a bird of prey or swoops at the pointer now. Otherwise null.</summary>
        public Hunter Hunter;
        /// <summary>Drawn in front of the windows.</summary>
        public bool InFront { get { return Hunter != null && Hunter.InFront; } }
        public bool Carries { get { return Hunter != null && Hunter.Carries; } }

        /// <summary>One of the large flock of starlings, also while it rests.</summary>
        public bool OfFlock;
        /// <summary>Flies with it now.</summary>
        public bool Flocking { get { return doing == Doing.Flock; } }
        /// <summary>How large it looks: less than 1 if it is further away.</summary>
        public double Near = 1;

        /// <summary>Those with the same number come and go together.</summary>
        public int Group;
        /// <summary>Only matters for how it looks.</summary>
        public bool Female;
        /// <summary>On its way out, for good.</summary>
        public bool Departing { get; private set; }
        /// <summary>Has left and can be forgotten.</summary>
        public bool Gone;
        public bool IsEscaping { get { return escaping; } }
        /// <summary>Has fled from the screen and comes back.</summary>
        public bool IsAway { get { return doing == Doing.Away; } }
        /// <summary>Neither flying nor about to.</summary>
        public bool Settled { get { return doing < Doing.Alert && !Departing; } }
        /// <summary>Seconds for which it minds neither the pointer nor what its neighbours do.</summary>
        public double Unmoved;
        /// <summary>Above 0 while its window moves. Then it does not mind the pointer, which drags the window.</summary>
        public double Riding { get; private set; }
        /// <summary>Runs away already.</summary>
        public bool Runs { get { return doing == Doing.Walk && rush > 1; } }
        /// <summary>Where it was before it fled.</summary>
        public Spot Home { get; private set; }

        readonly Random rnd;
        readonly double place;               // behind the leader
        Doing doing = Doing.Stand;
        double left, clock, vx, vy, goalX, goalY, beat, lookLeft;
        Look look;
        bool fromPerch, joining, escaping, approached;
        double rush = 1, homeLeft, causeX, causeY;      // hurry, seconds until it returns, what it fled from
        int step;                                       // of a wave of alarm
        int detour;                          // the side to which it flies first, or 0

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
            bool perched = Window != IntPtr.Zero && Side == 0;
            Window = to.Window;
            Side = to.Side;
            approached = false;
            escaping = false;
            joining = false;
            if (doing == Doing.Flock) doing = Doing.Fly;
            if (InAir || doing == Doing.Leap) return;
            FacesLeft = to.X < X;
            fromPerch = perched;
            doing = Doing.Leap;
            left = 0.12;
        }

        // ---- Birds of prey ----

        /// <summary>Takes off to soar, or gives up landing.</summary>
        public void Soar()
        {
            bool perched = Window != IntPtr.Zero;
            Window = IntPtr.Zero;
            if (doing == Doing.Leap || doing == Doing.Soar || doing == Doing.Away) return;
            if (doing == Doing.Fly) { StartSoaring(); return; }
            fromPerch = perched;
            doing = Doing.Leap;
            left = 0.16;
        }

        /// <summary>Whether it could swoop at the pointer now.</summary>
        public bool CanRaid { get { return !Departing && !OfFlock && Leader == null && Kind.Flies && (Settled || (doing == Doing.Fly && !escaping && Near >= 1)); } }

        /// <summary>Takes off to swoop at the pointer.</summary>
        public void Raid()
        {
            if (homeLeft <= 0 && Settled) Home = new Spot { X = X, Y = Y, Window = Window, Side = Side };
            homeLeft = 0;
            joining = false;
            rush = 1;
            Side = 0;
            Soar();
        }

        void StartSoaring()
        {
            doing = Doing.Soar;
            Hunter.Begin(vx, vy);
        }

        /// <summary>Ends soaring to land.</summary>
        public void FlyFrom(Spot to, double speedX, double speedY)
        {
            vx = speedX;
            vy = speedY;
            doing = Doing.Fly;
            FlyTo(to);
        }

        public void Show(Pose pose, bool left)
        {
            Pose = pose;
            FacesLeft = left;
        }

        /// <summary>Out of sight, it stays there for a while or forever.</summary>
        public void StayAway(double seconds)
        {
            if (Departing) { Gone = true; return; }
            doing = Doing.Away;
            homeLeft = seconds;
        }

        /// <summary>Seconds since it last came onto the screens.</summary>
        public double Here { get; private set; }

        public void HurryBack() { if (IsAway) homeLeft = 0; }

        /// <summary>On its way out already.</summary>
        public void LeaveForGood() { Departing = true; }

        /// <summary>Stays completely still, so that a bird of prey does not see it.</summary>
        public void Freeze(double seconds)
        {
            if (!Settled) return;
            doing = Doing.Freeze;
            left = seconds;
        }

        // ---- In the flock ----

        /// <summary>Takes off to fly with the flock.</summary>
        public void JoinFlock()
        {
            bool perched = Window != IntPtr.Zero;
            Window = IntPtr.Zero;
            goalX = X;
            goalY = Y;
            joining = true;
            homeLeft = 0;
            if (doing == Doing.Fly) { doing = Doing.Flock; return; }
            fromPerch = perched;
            doing = Doing.Leap;
            left = 0.12;
        }

        /// <summary>Starts it in the flock.</summary>
        public void StartInFlock()
        {
            OfFlock = true;
            Near = Flock.Afar;
            doing = Doing.Flock;
            beat = rnd.NextDouble() * 10;
        }

        /// <summary>The flock has moved it.</summary>
        public void InFlock(double x, double y, double speedX, double speedY, double speedZ, double dt, double scale)
        {
            X = x;
            Y = y;
            vx = speedX;
            vy = speedY;
            Near = Math.Max(Flock.Afar, Near - dt * 0.35);
            if (Math.Abs(vx) > 25 * scale) FacesLeft = vx < 0;
            // It beats faster on the way up, and glides at times on the way down.
            beat += dt * Kind.Beat * (vy < 0 ? 1.25 : 0.9);
            double climb = Math.Atan2(-vy, Math.Sqrt(vx * vx + speedZ * speedZ * 0.3) + 1) * 180 / Math.PI;
            int angle = (int)Math.Round(Math.Max(-45, Math.Min(45, climb * 0.8)) / 15) * 15;
            Pose = climb < -25 && beat / BirdArt.Flaps % 1 < 0.35 ? new Pose(Act.Glide, 0, Look.Ahead, angle) : Pose.Cycle(Act.Fly, beat, angle);
        }

        /// <summary>Its window has moved, and it goes along.</summary>
        public void Ride(double dx, double dy)
        {
            if (Leaving) { goalX += dx; goalY += dy; }
            else { X += dx; Y += dy; goalX += dx; climbTo += dy; }
            Riding = 0.7;
        }

        // ---- Alarm ----

        /// <summary>Makes it look up, and flee a moment later.</summary>
        /// <param name="wave">How many birds have passed on the alarm.</param>
        public void Startle(double fromX, double fromY, double delay, int wave)
        {
            if (Leader != null) { Leader.Startle(fromX, fromY, delay, wave); return; }
            if (!Settled) return;
            if (homeLeft <= 0) Home = new Spot { X = X, Y = Y, Window = Window, Side = Side };
            causeX = fromX;
            causeY = fromY;
            step = wave;
            doing = Doing.Alert;
            left = delay;
        }

        /// <summary>Takes off at once, or changes its course, and comes back when it is calm.</summary>
        /// <param name="outside">Whether the goal is off the screen.</param>
        public void Flee(Spot to, bool outside)
        {
            if (homeLeft <= 0 && Settled) Home = new Spot { X = X, Y = Y, Window = Window, Side = Side };
            FlyTo(to);
            escaping = outside;
            rush = 1.35;
            // The boldest return first.
            homeLeft = Between(4, 9) + Kind.Shy / 170 * Between(0, 11);
        }

        /// <summary>Runs or hops to one side.</summary>
        public void RunFrom(double fromX, double far, World world)
        {
            double scale = world.ScaleAt(X, Y), side = X < fromX ? -1 : 1, to = world.KeepOnFloor(X + side * far, X, Y);
            if (Math.Abs(to - X) < far * 0.3) to = world.KeepOnFloor(X - side * far, X, Y);
            doing = Doing.Walk;
            goalX = to;
            rush = Kind.Flies ? 1.8 : 3.2;
            left = 10;
        }

        // ---- Coming and going ----

        /// <summary>Leaves for good.</summary>
        /// <param name="exit">Beyond the edge of the screen.</param>
        public void Depart(Spot exit)
        {
            Departing = true;
            if (IsAway) { Gone = true; return; }
            if (Leader != null) return;                // goes with it
            if (Kind.Soars || Hunter != null) { Soar(); return; }       // the hunter finds the way
            if (Kind.Flies) { FlyTo(exit); return; }
            goalX = exit.X;
            doing = Doing.Walk;
            left = 1000;
        }

        /// <summary>Starts it on foot.</summary>
        public void WalkIn(double to)
        {
            doing = Doing.Walk;
            goalX = to;
            left = 60;
        }

        /// <summary>Starts it in the air.</summary>
        public void Enter(Spot to, World world)
        {
            goalX = to.X;
            goalY = to.Y;
            Window = to.Window;
            Side = to.Side;
            doing = Doing.Fly;
            homeLeft = 0;
            Here = 0;
            FacesLeft = goalX < X;
            vx = (FacesLeft ? -1 : 1) * Kind.Speed * world.ScaleAt(X, Y);
            vy = 0;
            left = 30;
            if (!Kind.Soars) return;
            Hunter.Arrive();
            StartSoaring();
        }

        public void Update(double dt, World world)
        {
            double scale = world.ScaleAt(X, Y);
            clock += dt;
            Here += dt;
            left -= dt;
            Unmoved -= dt;
            Riding -= dt;
            if (doing == Doing.Away)
            {
                if ((homeLeft -= dt) <= 0) world.SendHome(this);
                return;
            }
            if (doing == Doing.Flock) return;
            if (doing == Doing.Soar) { Hunter.Update(dt); return; }
            if (doing == Doing.Fly) { Fly(dt, scale, world); return; }
            if (doing == Doing.Leap)
            {
                Pose = fromPerch ? new Pose(Act.Flutter, left > 0.06 ? 1 : 0, Look.Front) : new Pose(Act.Crouch);
                if (left > 0) return;
                if (joining) { joining = false; doing = Doing.Flock; return; }
                double speed = Kind.Speed * scale;
                vx = (FacesLeft ? -1 : 1) * speed * 0.35;
                vy = -speed * 0.55;
                beat = 0;
                if (Hunter != null) StartSoaring(); else doing = Doing.Fly;
                return;
            }
            if (doing == Doing.Alert)
            {
                LookAt(causeX, causeY, scale);
                Pose = new Pose(Still, 0, look);
                if (left > 0) return;
                doing = Doing.Stand;
                world.Scatter(this, causeX, causeY, step);
                return;
            }
            if (homeLeft > 0 && !Departing && (homeLeft -= dt) <= 0) world.SendHome(this);
            if (doing == Doing.Leap) return;
            if (Side != 0) { Cling(dt, scale, world); return; }
            if (Window != IntPtr.Zero) { Perch(dt, scale, world); return; }
            // The taskbar may come and go.
            double ground = world.GroundAt(X, Y), lift = 500 * scale * dt;
            Y = Math.Abs(ground - Y) < lift || Math.Abs(ground - Y) > 120 * scale ? ground : Y + Math.Sign(ground - Y) * lift;
            if (doing == Doing.Freeze && left > 0) { Pose = new Pose(Act.Crouch); return; }
            if (Leader != null) Follow(scale, world);
            else if (left <= 0) Choose(world, scale);
            Glance(dt, scale, world);
            switch (doing)
            {
                case Doing.Walk:
                    double way = goalX - X, pace = Kind.Pace * (Leader != null ? Leader.rush : rush), step = pace * scale * dt;
                    FacesLeft = way < 0;
                    if (Math.Abs(way) <= step)
                    {
                        X = goalX;
                        // Its young vanish together with it, so it walks on until they are out of sight, too.
                        if (Departing && Leader == null && world.IsFollowed(this)) { goalX += (FacesLeft ? -60 : 60) * scale; break; }
                        Gone = Departing && Leader == null;
                        Rest();
                        break;
                    }
                    // Pigeons and hopping birds do not move evenly.
                    if (Kind.Hops)
                    {
                        double part = clock * 3.2 % 1;
                        if (part < 0.5) { X += Math.Sign(way) * step * 2; Y -= Math.Sin(part * 2 * Math.PI) * 7 * scale; }
                        Pose = new Pose(part < 0.5 ? Act.Crouch : Act.Stand);
                        break;
                    }
                    X += Math.Sign(way) * step;
                    Pose = Pose.Cycle(Act.Walk, clock * pace / Kind.Stride);
                    break;
                case Doing.Peck: Pose = new Pose(Act.Peck, (clock - pecking) * 2.6 % 1 < 0.55 ? 0 : 1); break;
                case Doing.Preen: Pose = Pose.Cycle(Act.Preen, clock * 2.2); break;
                default: Pose = new Pose(Act.Stand, 0, look); break;
            }
            Ease(dt);
        }

        Doing posture;                       // that it stood in last: Peck, Preen, or Stand for all others
        double postureAt, easing, pecking;           // the last one: since when
        Pose between;

        // Bends down to peck, and looks back before it preens, rather than all at once.
        void Ease(double dt)
        {
            Doing now = doing == Doing.Peck || doing == Doing.Preen ? doing : Doing.Stand;
            if (clock - postureAt > dt * 1.5) easing = 0;        // it was elsewhere, or alarmed
            else if (now != posture)
            {
                easing = 0.1;
                pecking = clock + easing;
                between = now == Doing.Peck || posture == Doing.Peck ? new Pose(Act.Peck, BirdArt.Bending) : new Pose(Act.Stand, 0, Look.Back);
            }
            else easing -= dt;
            posture = now;
            postureAt = clock;
            if (easing > 0 && doing != Doing.Walk) Pose = between;
        }

        void Rest()
        {
            doing = Doing.Stand;
            rush = 1;
            left = Window != IntPtr.Zero ? Between(1.5, 7) : Between(0.8, 4);
            Pose = new Pose(Still, 0, look);
        }

        Act Still { get { return Side != 0 ? Act.Cling : Window != IntPtr.Zero ? Act.Perch : Act.Stand; } }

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
                case Doing.Preen: Pose = Pose.Cycle(Act.Groom, clock * 2.2); break;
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

        // ---- On the side of a window, like on a tree trunk ----

        double climbTo, pause;

        void Cling(double dt, double scale, World world)
        {
            FacesLeft = Side > 0;
            if (left <= 0) ChooseClinging(world, scale);
            if (doing == Doing.Leap) return;
            Glance(dt, scale, world);
            switch (doing)
            {
                case Doing.Climb:
                    // In small hitches, with a moment in between.
                    if (pause > 0) { pause -= dt; Pose = new Pose(Act.Cling, 0, look); break; }
                    double way = climbTo - Y, step = 90 * scale * dt;
                    if (Math.Abs(way) <= step) { Y = climbTo; Rest(); break; }
                    double before = Y;
                    Y += Math.Sign(way) * step;
                    Pose = new Pose(Act.Cling, 1);
                    if (Math.Floor(before / (9 * scale)) != Math.Floor(Y / (9 * scale))) { pause = Between(0.12, 0.45); look = rnd.Next(4) == 0 ? Look.Front : Look.Ahead; }
                    break;
                case Doing.Drum:
                    // Quick bursts, and between them it listens.
                    double beat = left % 1.9;
                    Pose = beat < 0.75 ? new Pose(Act.Cling, (int)(clock * Kind.Taps) % 2) : new Pose(Act.Cling, 0, beat < 1.3 ? Look.Ahead : Look.Front);
                    break;
                default: Pose = new Pose(Act.Cling, 0, look); break;
            }
        }

        void ChooseClinging(World world, double scale)
        {
            if (doing != Doing.Stand) { Rest(); left *= 0.5; return; }
            double dice = rnd.NextDouble(), top, bottom;
            world.ClimbRange(this, out top, out bottom);
            bool atTop = Y - top < 12 * scale;
            if (dice < (atTop ? 0.5 : 0.05)) { world.Move(this); return; }
            if (dice < 0.62)
            {
                doing = Doing.Climb;
                pause = 0;
                left = 20;
                climbTo = !atTop && rnd.Next(5) > 0 ? Math.Max(top, Y - Between(20, 90) * scale) : Math.Min(bottom, Y + Between(10, 35) * scale);
            }
            else if (dice < 0.92) { doing = Doing.Drum; left = 1.9 * rnd.Next(2, 6) - 0.01; }
            else Rest();
        }

        void Follow(double scale, World world)
        {
            double behind = (Leader.FacesLeft ? 1 : -1) * place * scale, to = Leader.X + behind;
            // Near the edge of the screen they gather on the other side of it, unless the family comes or goes.
            if (!Leader.Departing && !world.IsOutside(Leader.X, Leader.Y - 40 * scale, -20 * scale) && world.IsOutside(to, Leader.Y - 40 * scale, 0)) to = Leader.X - behind;
            double way = Math.Abs(to - X);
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
            if (near && doing == Doing.Stand) { LookAt(world.Pointer.X, world.Pointer.Y, scale); return; }
            if ((lookLeft -= dt) > 0) return;
            if (Window != IntPtr.Zero && Side == 0)
            {
                look = rnd.Next(5) < 2 ? Look.Front : (Look)rnd.Next(3);
                if (doing == Doing.Stand && rnd.Next(2) == 0) FacesLeft = !FacesLeft;
                lookLeft = Between(0.6, 2.8);
                return;
            }
            look = rnd.Next(3) == 0 ? (Look)rnd.Next(5) : Look.Ahead;
            lookLeft = Between(0.4, 2);
        }

        void LookAt(double x, double y, double scale)
        {
            double dx = x - X, dy = y - (Y - 20 * scale);
            lookLeft = 0.5;
            if (Window != IntPtr.Zero && Side == 0)
            {
                look = -dy > Math.Abs(dx) * 0.6 ? Look.Up : Math.Abs(dx) < 16 * scale ? Look.Front : dy > Math.Abs(dx) * 0.6 ? Look.Down : Look.Ahead;
                FacesLeft = dx < 0;
                return;
            }
            bool behind = dx < 0 != FacesLeft, up = -dy > Math.Abs(dx) * 0.45, down = dy > Math.Abs(dx) * 0.45;
            look = Math.Abs(dx) < 12 * scale ? (up ? Look.Up : Look.Front) : behind ? (up ? Look.BackUp : Look.Back) : up ? Look.Up : down ? Look.Down : Look.Ahead;
        }

        const double Upright = 45;           // degrees, about as in the pictures of braking
        double rise;                         // of the body, in degrees

        void Fly(double dt, double scale, World world)
        {
            if ((Departing || escaping) && world.IsOutside(X, Y, 60 * scale))
            {
                if (Departing) { Gone = true; return; }
                doing = Doing.Away;
                escaping = false;
                rush = 1;
                return;
            }
            if (Near < 1) Near = Math.Min(1, Near + dt * 0.35);
            double toX = goalX, toY = goalY;
            bool direct = Side != 0 && approached;
            if (Side != 0 && !approached)
            {
                // To the free side of the window first, not through it.
                toX += Side * 85 * scale;
                toY -= 15 * scale;
                double off = (X - goalX) * Side;
                approached = off > 40 * scale && off < 190 * scale && Math.Abs(Y - toY) < 70 * scale;
            }
            double top = Kind.Speed * rush * Near * scale, dx = toX - X, dy = toY - Y, far = Math.Sqrt(dx * dx + dy * dy), near = 110 * scale;
            if (Side != 0 && !approached) near = 60 * scale;
            else if (far < (direct ? 9 : 5) * scale || (!direct && far < 30 * scale && dy < 0 && vy > 0))
            {
                X = goalX;
                Y = goalY;
                vx = vy = 0;
                rush = 1;
                Near = 1;
                Unmoved = Between(4, 8);               // it needs a rest
                if (Kind.Soars) world.Frighten(X, Y, 280 * scale);
                if (Window == IntPtr.Zero || Side != 0) Rest();
                else { doing = Doing.Settle; left = 0.3; look = Look.Front; Pose = new Pose(Act.Flutter, 0, look); }
                return;
            }
            // Comes in from above, and slows down at the end.
            double aimY = toY - (direct ? 0 : Math.Min(130 * scale, Math.Max(0, Math.Abs(dx) - near * 0.4) * 0.45)), wish = top * Math.Max(0.16, Math.Min(1, far / near / 1.6));
            double ax = dx, ay = aimY - Y;
            // Not straight down or up: if the goal is too steep, it first flies on to one side.
            double steep = Math.Abs(dy) / Math.Max(1, Math.Abs(dx));
            if (Math.Abs(dy) < 60 * scale || steep < 0.9 || direct) detour = 0;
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
            beat += dt * Kind.Beat * rush;
            bool closed = Kind.Bounds && far > near * 1.6 && beat / BirdArt.Flaps * 1.4 % 2.6 > 1.7;
            if (closed) vy += 260 * scale * dt;
            X += vx * dt;
            Y += vy * dt;
            if (Math.Abs(vx) > 12 * scale) FacesLeft = vx < 0;
            double climb = Math.Atan2(-vy, Math.Abs(vx) + 1) * 180 / Math.PI;
            int angle = (int)Math.Round(Math.Max(-30, Math.Min(45, climb * 0.7)) / 15) * 15;
            // It raises its body step by step before it brakes, rather than all at once.
            bool slows = far < near * 0.55;
            if (!slows) rise = angle;
            else if (rise < Upright) angle = (int)Math.Round((rise = Math.Min(Upright, rise + dt * 420)) / 15) * 15;
            Pose = slows && rise >= Upright ? new Pose(Act.Brake, (int)(beat * 2) % 2) : closed ? new Pose(Act.Bound, 0, Look.Ahead, angle) :
                climb < -14 && far > near ? new Pose(Act.Glide, 0, Look.Ahead, angle) : Pose.Cycle(Act.Fly, beat, angle);
        }
    }
}
