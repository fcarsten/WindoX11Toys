using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace WindoX11Toys.XNeko
{
    /// <summary>
    /// A cat that runs after the mouse pointer. When it has caught it, it goes through the
    /// original's routine: sit, wash or claw at the screen edge, scratch, yawn and sleep.
    /// Unless -classic is given, a <see cref="GroundCat"/> decides where it goes.
    /// </summary>
    internal sealed class Neko : PointerToy
    {
        const double StepsPerSecond = 8;
        const double Reach = 0.95;      // how close it gets to the pointer, in cat sizes

        readonly Options opt;
        double x, y;                    // centre
        double scale;
        Pose pose = Pose.Awake;
        Point seen;                     // where the pointer was when the cat settled down
        bool running;
        double stepLeft;
        int steps;                      // since the pose began
        int lasts;                      // steps the pose takes
        bool redraw = true;

        public Neko(Options opt) : base(opt) { this.opt = opt; }

        int CatSize { get { return Math.Max(16, (int)Math.Round(32 * opt.Size * scale)); } }

        protected override void Begin(Point pointer)
        {
            // It comes running from the bottom corner that is further away.
            Rectangle s = Screen.FromPoint(pointer).Bounds;
            scale = ScaleAt(pointer);
            x = pointer.X < s.X + s.Width / 2 ? s.Right - CatSize : s.Left + CatSize;
            y = s.Bottom - 2 * CatSize;
            seen = pointer;
            Window = new Layer("xneko", Area());
            Window.SetTopmost(true);
            Become(Pose.Awake, 4);
        }

        Rectangle Area()
        {
            int s = CatSize;
            return new Rectangle((int)Math.Round(x) - s / 2, (int)Math.Round(y) - s / 2, s, s);
        }

        void Become(Pose p, int forSteps)
        {
            pose = p;
            steps = 0;
            lasts = forSteps;
            redraw = true;
        }

        protected override bool Roams { get { return true; } }

        protected override int Update(Point pointer, double dt)
        {
            if (opt.Ground != (ground != null)) SwitchMode(pointer);
            if (ground != null)
            {
                if (!Still) UpdateGround(pointer, dt);
            }
            else if (!Still)
            {
                if (running) Run(pointer, dt);
                stepLeft -= dt * StepsPerSecond;
                if (stepLeft <= 0)
                {
                    stepLeft = Math.Max(0, stepLeft + 1);
                    steps++;
                    Decide(pointer);
                    redraw = true;
                }
            }
            double now = ScaleAt(new Point((int)x, (int)y));
            if (now != scale) { scale = now; redraw = true; }

            Rectangle area = Area();
            if (area != Window.Area || redraw)
            {
                if (area.Size != Window.Area.Size) redraw = true;
                Window.SetArea(area);
                if (redraw) Window.Draw(g => Cat.Draw(g, area.Width, pose, Second(), opt, ground == null ? Cat.UsualPaw : ground.Paw));
                redraw = false;
                Window.Present(new Rectangle(0, 0, area.Width, area.Height));
            }
            return Still ? 200 : ground != null && ground.InAir ? 15 : running ? 30 : 60;
        }

        // ---- On the ground ------------------------------------------------------------------

        const int ScanMs = 100;
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly Random rnd = new Random();
        static readonly HashSet<IntPtr> none = new HashSet<IntPtr>();
        GroundCat ground;
        Desktop desk;                   // only while on the ground
        DesktopIcons icons;
        List<DesktopIcon> knownIcons;

        void SwitchMode(Point pointer)
        {
            running = false;
            if (opt.Ground)
            {
                desk = new Desktop();
                icons = new DesktopIcons();
                ground = new GroundCat(x, y + CatSize / 2.0, CatSize, pointer, rnd);
                return;
            }
            ground = null;
            desk.Dispose();
            desk = null;
            seen = pointer;
            Become(Pose.Awake, 4);
        }

        void UpdateGround(Point pointer, double dt)
        {
            double now = clock.Elapsed.TotalMilliseconds;
            icons.Refresh(now);
            if (desk.IsDue(now, ScanMs) || lastSize != CatSize || knownIcons != icons.Found)
            {
                lastSize = CatSize;
                knownIcons = icons.Found;
                desk.Scan(none, now);
                ground.SetLedges(Ledge.Find(desk, knownIcons.ConvertAll(i => i.Picture), CatSize), CatSize);
            }
            else if (desk.Watch.Moved)
            {
                // Between the looks, keep up with the window under its feet.
                desk.Watch.Moved = false;
                Rectangle b;
                if (!ground.InAir && !ground.Ground.IsFloor && !ground.Ground.IsIcon && Desktop.TryGetBounds(ground.Ground.Window, out b)) ground.Ride(b.Location);
            }
            ground.Speed = opt.Speed * StepsPerSecond * scale;
            ground.Idle = opt.Idle * scale;
            ground.Update(pointer, dt);
            running = ground.Walking || ground.InAir;
            if (pose != ground.Pose || steps != ground.Steps) redraw = true;
            pose = ground.Pose;
            steps = ground.Steps;
            x = ground.X;
            y = ground.Feet - CatSize / 2.0 + CatSize * Cat.RoomBelow(pose);
        }

        int lastSize;

        public override void Dispose()
        {
            if (desk != null) desk.Dispose();
            base.Dispose();
        }

        // ---- Anywhere -----------------------------------------------------------------------

        // Which of the two frames. A sleeping cat breathes slowly.
        bool Second() { return (pose == Pose.Sleep ? steps / 6 : pose == Pose.Sit ? 0 : pose == Pose.Yawn ? steps / 2 : steps) % 2 == 1; }

        double DistanceTo(Point p) { return Math.Sqrt((p.X - x) * (p.X - x) + (p.Y - y) * (p.Y - y)); }

        void Run(Point pointer, double dt)
        {
            double d = DistanceTo(pointer), stop = CatSize * Reach;
            if (d <= stop) return;
            double go = Math.Min(opt.Speed * StepsPerSecond * scale * dt, d - stop);
            x += (pointer.X - x) / d * go;
            y += (pointer.Y - y) / d * go;
        }

        void Decide(Point pointer)
        {
            double d = DistanceTo(pointer);
            if (running)
            {
                if (d > CatSize * Reach + 1) { pose = Heading(pointer); return; }
                running = false;
                seen = pointer;
                Become(Pose.Sit, 4);
                return;
            }

            double moved = Math.Sqrt((pointer.X - seen.X) * (double)(pointer.X - seen.X) + (pointer.Y - seen.Y) * (double)(pointer.Y - seen.Y));
            if (pose != Pose.Awake && moved > opt.Idle * scale && d > CatSize * (Reach + 0.15))
            {
                // A dozing cat needs longer to get going.
                Become(Pose.Awake, pose == Pose.Sleep || pose == Pose.Yawn ? 5 : 2);
                return;
            }
            if (steps < lasts) return;
            switch (pose)
            {
                case Pose.Awake:
                    if (d > CatSize * (Reach + 0.15)) { running = true; pose = Heading(pointer); }
                    else { seen = pointer; Become(Pose.Sit, 4); }
                    break;
                case Pose.Sit:
                    Pose claw;
                    if (AtEdge(out claw)) Become(claw, 10); else Become(Pose.Wash, 10);
                    break;
                case Pose.Sleep: lasts = int.MaxValue; break;
                case Pose.Scratch: Become(Pose.Yawn, 6); break;
                case Pose.Yawn: Become(Pose.Sleep, int.MaxValue); break;
                default: Become(Pose.Scratch, 6); break;       // after washing or clawing
            }
        }

        Pose Heading(Point pointer)
        {
            int eighth = (int)Math.Round(Math.Atan2(pointer.Y - y, pointer.X - x) / (Math.PI / 4));
            return Pose.Right + (eighth + 8) % 8;
        }

        // Is there an outer edge of the desktop close enough to claw at?
        bool AtEdge(out Pose claw)
        {
            int px = (int)x, py = (int)y, near = (int)(CatSize * (Reach + 0.25));
            claw = Pose.ClawRight;
            if (!OnAnyScreen(new Point(px, py))) return false;
            if (!OnAnyScreen(new Point(px + near, py))) return true;
            claw = Pose.ClawLeft;
            if (!OnAnyScreen(new Point(px - near, py))) return true;
            claw = Pose.ClawUp;
            if (!OnAnyScreen(new Point(px, py - near))) return true;
            claw = Pose.ClawDown;
            return !OnAnyScreen(new Point(px, py + near));
        }

        protected override void CheckScreens()
        {
            if (ground != null) return;       // it falls and lands somewhere
            // A cat left on a screen that has gone would never be seen again if it slept there.
            if (running || OnAnyScreen(new Point((int)x, (int)y))) return;
            Rectangle s = Screen.FromPoint(new Point((int)x, (int)y)).Bounds;
            x = Math.Max(s.Left + CatSize, Math.Min(s.Right - CatSize, x));
            y = Math.Max(s.Top + CatSize, Math.Min(s.Bottom - CatSize, y));
        }

        public override string Status
        {
            get
            {
                if (DelayStatus != null) return DelayStatus;
                if (Paused) return "Paused";
                return ground != null && ground.InAir ? "Jumping" : running ? "Chasing the pointer" : pose == Pose.Sleep ? "Sleeping" : "Awake";
            }
        }

        public override void BuildMenu(ToyMenu menu)
        {
            menu.Toggle("&Pause", () => Paused, on => Paused = on);
            menu.Toggle("Stay on the &ground", () => opt.Ground, on => opt.Ground = on);
            menu.Toggle("&Tabby cat", () => opt.Tora, on => { opt.Tora = on; redraw = true; });
            menu.Submenu("&Size", Size("&Original", 1), Size("&Normal", 1.5), Size("&Large", 2.5), Size("&Huge", 4));
            menu.Submenu("Sp&eed", Speed("&Original", 13), Speed("&Normal", 32), Speed("&Fast", 64));
        }

        Tuple<string, Func<bool>, Action> Size(string text, double size)
        {
            return Tuple.Create<string, Func<bool>, Action>(text, () => opt.Size == size, () => opt.Size = size);
        }

        Tuple<string, Func<bool>, Action> Speed(string text, double speed)
        {
            return Tuple.Create<string, Func<bool>, Action>(text, () => opt.Speed == speed, () => opt.Speed = speed);
        }

        public override Bitmap IconImage()
        {
            var bmp = new Bitmap(32, 32, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                Cat.Draw(g, 32, Pose.Sit, false, opt);
            }
            return bmp;
        }
    }
}
