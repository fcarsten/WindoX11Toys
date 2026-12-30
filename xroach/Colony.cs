using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace WindoX11Toys.XRoach
{
    /// <summary>
    /// The simulation. As in xroach, a roach runs until it is completely covered by
    /// windows, then sits still until something exposes it. Unlike in xroach, roaches
    /// only appear underneath windows, and wait to appear until there is one.
    /// </summary>
    internal sealed partial class Colony : Toy
    {
        const double TicksPerSecond = 25;   // -speed is pixels per tick
        const int FrameMs = 15, IdleMs = 100, SlowMs = 2000, EmptyMs = 1000, AwayMs = 5000, ScanMs = 80;
        public const int MaxRoaches = 500;
        const int MaxRemains = 200, MaxSpritePixels = 512;
        const int Founders = 3;             // roaches at the start with -gradual

        readonly Options opt;
        readonly Random rnd = new Random();
        readonly Desktop desk = new Desktop();
        SpriteCache sprites;
        readonly List<Roach> roaches = new List<Roach>();
        readonly List<Roach> remains = new List<Roach>();
        readonly HashSet<IntPtr> handles = new HashSet<IntPtr>();
        readonly Timer timer = new Timer();
        readonly Stopwatch clock = Stopwatch.StartNew();
        double delayLeft;    // milliseconds, for -delay
        double sinceBirth;   // milliseconds, for -gradual
        double last, tickPart;
        bool paused;
        int waiting;   // roaches to spawn once there is a window to spawn under

        public Colony(Options opt)
        {
            this.opt = opt;
            sprites = new SpriteCache(opt);
            delayLeft = opt.DelayMinutes * 60000;
            if (delayLeft <= 0) Begin();
            timer.Tick += delegate { Frame(); };
            timer.Interval = FrameMs;
            timer.Start();
            Rest.Changed += Wake;
            desk.Watch.Stirred += Wake;
        }

        // Must not start the timer again if it is running fast already, or many events in a row
        // would keep it from ever firing.
        void Wake() { if (!Rest.Away && !Empty && timer.Interval > FrameMs) timer.Interval = FrameMs; }

        public override string Problem { get { return desk.Problem; } }

        void Begin() { Add(Gradual ? Math.Min(Founders, opt.Roaches) : opt.Roaches); }

        bool Gradual { get { return opt.GradualMinutes > 0; } }

        /// <summary>The number -gradual is still growing towards, or 0.</summary>
        int GrowingTo { get { return Gradual && roaches.Count + waiting < opt.Roaches ? opt.Roaches : 0; } }

        bool Squish
        {
            get { return opt.Squish; }
            set
            {
                opt.Squish = value;
                foreach (Roach r in roaches) { r.MakeClickable(value); r.Draw(); }
            }
        }

        /// <summary>After a change of size or colours.</summary>
        void PaintAgain()
        {
            SpriteCache old = sprites;
            sprites = new SpriteCache(opt);
            foreach (Roach r in roaches.Concat(remains))
            {
                r.Use(sprites.Get(SizeFor(Native.DpiAt((int)r.X, (int)r.Y))));
                r.Draw();
            }
            old.Dispose();
        }

        void SetCount(int count)
        {
            opt.Roaches = count;
            if (delayLeft > 0) return;       // they come later
            int more = count - roaches.Count - waiting;
            if (more > 0 && !Gradual) Add(more);
            for (; more < 0 && waiting > 0; more++) waiting--;
            // Those that nobody sees go first.
            foreach (Roach r in roaches.OrderByDescending(r => r.Hidden).Take(-more).ToList())
            {
                roaches.Remove(r);
                Remove(r);
            }
        }

        void SetGradual(bool on)
        {
            opt.GradualMinutes = on ? Options.UsualMinutes : 0;
            SetCount(opt.Roaches);           // the rest come at once now
        }

        void Add(int count)
        {
            waiting += Math.Min(count, MaxRoaches - roaches.Count - waiting);
            Rescan();
        }

        // With -gradual, one roach is due every interval while there are too few. Squished
        // roaches leave a gap that is filled the same way.
        void Breed(double ms)
        {
            if (delayLeft > 0)
            {
                delayLeft -= ms;
                if (delayLeft <= 0) Begin();
                return;
            }
            if (GrowingTo == 0) { sinceBirth = 0; return; }
            double interval = opt.GradualMinutes * 60000 / Math.Max(1, opt.Roaches - Founders);
            sinceBirth += ms;
            if (sinceBirth < interval) return;
            sinceBirth -= interval;
            waiting++;           // Spawn takes it from here once there is a window
        }

        void Spawn()
        {
            if (waiting == 0 || !desk.Found) return;
            var born = new List<Roach>();
            Point p;
            while (waiting > 0 && FindNest(out p))
            {
                int heading = rnd.Next(SpriteSet.Headings);
                var r = new Roach(opt.Squish, heading * HeadingStep, rnd) { X = p.X, Y = p.Y, Hidden = true, Heading = heading, Target = heading };
                r.Clicked += OnClicked;
                r.TurnLeft = rnd.Next(2) == 0;
                r.Steps = rnd.Next(200);
                InitGait(r);
                UpdateSprites(r);
                r.Draw();
                roaches.Add(r);
                handles.Add(r.Handle);
                born.Add(r);
                waiting--;
            }
            if (born.Count == 0) return;
            if (timer.Interval > IdleMs) timer.Interval = IdleMs;
            desk.Place(handles);     // before showing, so they never flash over a window
            foreach (Roach r in born) r.Show();
        }

        // Picks a random spot where windows hide a roach completely.
        bool FindNest(out Point spot)
        {
            spot = Point.Empty;
            var areas = new List<Rectangle>();
            foreach (AppWindow n in desk.Apps)
                foreach (Rectangle f in desk.Floor)
                {
                    Rectangle a = Rectangle.Intersect(n.Bounds, f);
                    int s = SizeFor(Native.DpiAt(a.X + a.Width / 2, a.Y + a.Height / 2));
                    // Where the centre may be for the whole roach to fit.
                    a = new Rectangle(a.X + s / 2, a.Y + s / 2, a.Width - s + 1, a.Height - s + 1);
                    if (a.Width > 0 && a.Height > 0) areas.Add(a);
                }
            if (areas.Count == 0) return false;
            double pick = rnd.NextDouble() * areas.Sum(a => (double)a.Width * a.Height);
            Rectangle area = areas[areas.Count - 1];
            foreach (Rectangle a in areas)
            {
                pick -= (double)a.Width * a.Height;
                if (pick < 0) { area = a; break; }
            }
            spot = new Point(area.X + rnd.Next(area.Width), area.Y + rnd.Next(area.Height));
            return true;
        }

        void CleanUp()
        {
            foreach (Roach r in remains) Remove(r);
            remains.Clear();
        }

        void Remove(Roach r) { handles.Remove(r.Handle); r.DestroyHandle(); }

        // Moves a roach to the nearest spot where it fits, if that is less than its own size away.
        bool Nudge(Roach r)
        {
            int s = r.Sprites.Size;
            double best = s, bestX = 0, bestY = 0;
            foreach (Rectangle f in desk.Floor)
            {
                if (f.Width < s || f.Height < s) continue;
                double x = Math.Max(f.Left + s / 2, Math.Min(f.Right - s + s / 2, r.X));
                double y = Math.Max(f.Top + s / 2, Math.Min(f.Bottom - s + s / 2, r.Y));
                double d = Math.Max(Math.Abs(x - r.X), Math.Abs(y - r.Y));
                if (d < best) { best = d; bestX = x; bestY = y; }
            }
            if (best >= s) return false;
            r.X = bestX; r.Y = bestY;
            return true;
        }

        int SizeFor(uint dpi) { return Math.Max(12, Math.Min(MaxSpritePixels, (int)Math.Round(48 * opt.Size * dpi / 96.0))); }

        void UpdateSprites(Roach r) { r.Sprites = sprites.Get(SizeFor(Native.DpiAt((int)r.X, (int)r.Y))); }

        // Nothing to watch the other windows for, so use next to no CPU.
        bool Empty { get { return roaches.Count + remains.Count + waiting == 0 && opt.LogFile == null; } }

        void Frame()
        {
            double now = clock.Elapsed.TotalMilliseconds;
            double dt = Math.Min(now - last, 100) / 1000;
            if (Rest.Away)
            {
                last = now;
                timer.Interval = AwayMs;
                return;
            }
            bool still = paused || Rest.Saving;
            if (!still) Breed(Math.Min(now - last, 1.5 * SlowMs));   // time asleep does not count
            last = now;
            if (!Empty && desk.IsDue(now, ScanMs)) Rescan();

            bool running = false;
            foreach (Roach r in remains)
                if (r.Dying) { running = true; r.Die(dt); r.Draw(); }
            if (!still)
            {
                double ticks = dt * TicksPerSecond;
                tickPart += ticks;
                int whole = (int)tickPart;
                tickPart -= whole;
                for (int i = 0; i < roaches.Count; i++)
                {
                    Roach r = roaches[i];
                    if (r.Hidden) continue;
                    running = true;
                    double x = r.X, y = r.Y;
                    if (opt.Classic) Move(r, i, ticks, whole);
                    else Scurry(r, dt, whole > 0);
                    r.Animate(opt.Classic ? r.Heading * HeadingStep : r.Gait.Angle,
                        Math.Sqrt((r.X - x) * (r.X - x) + (r.Y - y) * (r.Y - y)), dt);
                    r.Draw();
                }
                // Stranded roaches come back under a window, like new ones.
                foreach (Roach r in roaches.Where(r => r.Stranded).ToList())
                {
                    roaches.Remove(r);
                    Remove(r);
                    waiting++;
                }
            }
            int want = running ? FrameMs : Empty ? EmptyMs : desk.IdleMs(now, IdleMs);
            if (timer.Interval != want) timer.Interval = want;
        }

        void Move(Roach r, int index, double ticks, int wholeTicks)
        {
            double angle = r.Heading * 2 * Math.PI / SpriteSet.Headings;
            double dist = opt.Speed * ticks * r.Sprites.Size / (48 * opt.Size);
            double nx = r.X + Math.Cos(angle) * dist, ny = r.Y - Math.Sin(angle) * dist;
            if (Desktop.Contains(desk.Floor, r.BoundsAt(nx, ny)))
            {
                r.X = nx; r.Y = ny;
            }
            else
            {
                Turn(r);
                // A roach that grew on a higher-DPI monitor may stick out over the edge.
                // One that is far outside is stranded, e.g. its monitor was unplugged.
                if (!Desktop.Contains(desk.Floor, r.Bounds) && !Nudge(r)) r.Stranded = true;
            }

            for (int t = 0; t < wholeTicks; t++)
            {
                if (r.Heading != r.Target)
                    r.Heading = Wrap(r.Heading + (r.TurnLeft ? 1 : -1));
                if (--r.Steps <= 0) { Turn(r); r.Steps = rnd.Next(200); }
            }
            if (wholeTicks > 0)
            {
                Rectangle b = r.Bounds;
                for (int j = index + 1; j < roaches.Count; j++)
                    if (roaches[j].Bounds.IntersectsWith(b)) Turn(roaches[j]);
            }
        }

        static int Wrap(int h) { return (h + SpriteSet.Headings) % SpriteSet.Headings; }

        void Turn(Roach r)
        {
            if (r.Heading != r.Target) return;   // still finishing the previous turn
            int by = 1 + rnd.Next(3);
            r.Target = Wrap(r.Heading + (r.TurnLeft ? by : -by));
        }

        void Rescan()
        {
            double now = clock.Elapsed.TotalMilliseconds;
            desk.Scan(handles, now);
            desk.KeepPlace(now);
            Spawn();
            foreach (Roach r in roaches)
            {
                UpdateSprites(r);
                bool wasHidden = r.Hidden;
                r.Hidden = Desktop.Contains(desk.Covers, r.Bounds);
                if (wasHidden && !r.Hidden) Startle(r);
            }
            // In X a splat lasts until a window covers it and the root is repainted.
            for (int i = remains.Count - 1; i >= 0; i--)
                if (Desktop.Contains(desk.Covers, remains[i].Bounds))
                {
                    Remove(remains[i]);
                    remains.RemoveAt(i);
                }
            desk.Log(opt.LogFile, now, LogLine);
        }

        string LogLine()
        {
            return string.Format("alive={0} running={1} remains={2} waiting={3} roaches: {4}", roaches.Count,
                roaches.Count(r => !r.Hidden), remains.Count, waiting,
                string.Join(" ", roaches.Select(r => (int)r.X + "," + (int)r.Y + (r.Hidden ? "h" : ""))));
        }

        void OnClicked(Roach r)
        {
            if (!opt.Squish || r.Squished) return;
            r.Squash();
            roaches.Remove(r);
            remains.Add(r);
            if (remains.Count > MaxRemains) { Remove(remains[0]); remains.RemoveAt(0); }
            r.Draw();
        }

        public override string Status
        {
            get
            {
                return roaches.Count + (roaches.Count == 1 ? " roach" : " roaches") +
                    (waiting > 0 ? ", " + waiting + " waiting for a window" : "") +
                    (GrowingTo > 0 ? ", growing to " + GrowingTo : "") +
                    (delayLeft > 0 ? ", starting in " + Math.Ceiling(delayLeft / 60000) + " min" : "");
            }
        }

        public override void BuildMenu(ToyMenu menu)
        {
            menu.Toggle("&Pause", () => paused, on => paused = on);
            menu.Command("&Release 5 more", () => Add(5));
            menu.Command("&Clean up remains", CleanUp);
        }

        public override void AddSettings(SettingsDialog dialog)
        {
            dialog.Group("Roaches", false);
            dialog.Number("Number of roaches", "", 0, MaxRoaches, 5, () => opt.Roaches, SetCount);
            dialog.Percent("Speed", 5, 1000, 10, new Options().Speed, () => opt.Speed, x => opt.Speed = x);
            dialog.Percent("Size", 25, 800, 25, 1, () => opt.Size, x => { opt.Size = x; PaintAgain(); });
            dialog.Colour("Colour of roaches", () => opt.RoachColor, c => { opt.RoachColor = c ?? new Options().RoachColor; PaintAgain(); });
            dialog.Colour("Colour of guts", () => opt.GutsColor, c => { opt.GutsColor = c ?? new Options().GutsColor; PaintAgain(); });
            dialog.Group("Behaviour", true);
            dialog.Toggle(() => "Squish roaches by clicking them", () => Squish, on => Squish = on);
            dialog.Toggle(() => "Start with a few, others come later", () => Gradual, SetGradual);
            dialog.Toggle(() => "Move as in the original xroach", () => Classic, on => Classic = on);
        }

        public override Bitmap IconImage() { return SpriteSet.RoachImage(32, sprites.Art, -45); }

        public override void Dispose()
        {
            Rest.Changed -= Wake;
            desk.Dispose();
            timer.Dispose();
            foreach (Roach r in roaches.Concat(remains)) r.DestroyHandle();
            sprites.Dispose();
        }
    }
}
