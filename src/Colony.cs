using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace WinRoach
{
    /// <summary>
    /// The simulation. As in xroach, a roach runs until it is completely covered by
    /// windows, then sits still until something exposes it. Unlike in xroach, roaches
    /// only appear underneath windows, and wait to appear until there is one.
    /// </summary>
    internal sealed partial class Colony : IDisposable
    {
        const double TicksPerSecond = 25;   // -speed is pixels per tick
        const int FrameMs = 15, IdleMs = 100, EmptyMs = 1000, ScanMs = 80;
        public const int MaxRoaches = 500;
        const int MaxRemains = 200, MaxSpritePixels = 512, MaxLogBytes = 10000000;
        const int Founders = 3;             // roaches at the start with -gradual

        readonly Options opt;
        readonly Random rnd = new Random();
        readonly Desktop desk = new Desktop();
        readonly SpriteCache sprites;
        readonly List<Roach> roaches = new List<Roach>();
        readonly List<Roach> remains = new List<Roach>();
        readonly HashSet<IntPtr> handles = new HashSet<IntPtr>();
        readonly Timer timer = new Timer();
        readonly Stopwatch clock = Stopwatch.StartNew();
        double delayLeft;    // milliseconds, for -delay
        double sinceBirth;   // milliseconds, for -gradual
        double last, lastScan = -1e9, lastLog = -1e9, tickPart;
        bool paused;
        int placeStrikes;     // rises while another program contests our place in the z-order
        double lastPlace;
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
        }

        public int Alive { get { return roaches.Count; } }

        void Begin() { Add(Gradual ? Math.Min(Founders, opt.Roaches) : opt.Roaches); }

        /// <summary>Whole minutes, rounded up, until -delay is over.</summary>
        public int DelayLeft { get { return (int)Math.Ceiling(Math.Max(0, delayLeft) / 60000); } }

        bool Gradual { get { return opt.GradualMinutes > 0; } }

        /// <summary>The number -gradual is still growing towards, or 0.</summary>
        public int GrowingTo { get { return Gradual && roaches.Count + waiting < opt.Roaches ? opt.Roaches : 0; } }

        public int Waiting { get { return waiting; } }

        public bool Paused { get { return paused; } set { paused = value; } }

        public bool Squish
        {
            get { return opt.Squish; }
            set
            {
                opt.Squish = value;
                sprites.SetClickable(value);
                foreach (Roach r in roaches.Concat(remains)) UpdateSprites(r);
                foreach (Roach r in roaches) { r.SetClickable(value); r.Draw(); }
            }
        }

        public void Add(int count)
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
                var r = new Roach(opt.Squish) { X = p.X, Y = p.Y, Hidden = true };
                r.Clicked += OnClicked;
                r.Heading = r.Target = rnd.Next(SpriteSet.Headings);
                r.TurnLeft = rnd.Next(2) == 0;
                r.Steps = rnd.Next(200);
                r.Walked = rnd.Next(1000);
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
            foreach (Rectangle n in desk.Nests)
                foreach (Rectangle f in desk.Floor)
                {
                    Rectangle a = Rectangle.Intersect(n, f);
                    int s = SizeFor(DpiAt(a.X + a.Width / 2, a.Y + a.Height / 2));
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

        public void CleanUp()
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

        static uint DpiAt(int x, int y)
        {
            uint dx, dy;
            var p = new Native.POINT { X = x, Y = y };
            return Native.GetDpiForMonitor(Native.MonitorFromPoint(p, 2), 0, out dx, out dy) == 0 ? dx : 96;
        }

        void UpdateSprites(Roach r) { r.Sprites = sprites.Get(SizeFor(DpiAt((int)r.X, (int)r.Y))); }

        // Nothing to watch the other windows for, so use next to no CPU.
        bool Empty { get { return roaches.Count + remains.Count + waiting == 0 && opt.LogFile == null; } }

        void Frame()
        {
            double now = clock.Elapsed.TotalMilliseconds;
            double dt = Math.Min(now - last, 100) / 1000;
            if (!paused) Breed(Math.Min(now - last, 3 * EmptyMs));   // time asleep does not count
            last = now;
            if (!Empty && now - lastScan >= ScanMs) Rescan();

            bool running = false;
            if (!paused)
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
                    if (opt.Classic) Move(r, i, ticks, whole);
                    else Scurry(r, dt, whole > 0);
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
            int want = running ? FrameMs : Empty ? EmptyMs : IdleMs;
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
                r.Walked += dist;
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
            lastScan = clock.Elapsed.TotalMilliseconds;
            desk.Scan(handles);
            KeepPlace();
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
            if (opt.LogFile != null && lastScan - lastLog >= 1000) { lastLog = lastScan; Log(); }
        }

        // If another program also insists on being at the bottom, retry only now and then
        // instead of swapping places, and flickering, many times a second.
        void KeepPlace()
        {
            if (!desk.Misplaced) { placeStrikes = Math.Max(0, placeStrikes - 1); return; }
            placeStrikes = Math.Min(60, placeStrikes + 3);
            if (placeStrikes > 30 && lastScan - lastPlace < 2000) return;
            lastPlace = lastScan;
            desk.Place(handles);
        }

        void Log()
        {
            var c = CultureInfo.InvariantCulture;
            string s = string.Format(c, "{0:HH:mm:ss.fff} alive={1} running={2} remains={3} misplaced={4} waiting={7}\r\n  roaches: {5}\r\n  under: {6}\r\n",
                DateTime.Now, roaches.Count, roaches.Count(r => !r.Hidden), remains.Count, desk.Misplaced,
                string.Join(" ", roaches.Select(r => string.Format(c, "{0:0},{1:0}{2}", r.X, r.Y, r.Hidden ? "h" : ""))),
                string.Join("; ", desk.CoverNames), waiting);
            try
            {
                var file = new FileInfo(opt.LogFile);
                if (!file.Exists || file.Length < MaxLogBytes) File.AppendAllText(opt.LogFile, s);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        void OnClicked(Roach r)
        {
            if (!opt.Squish || r.Squished) return;
            r.Squished = true;
            r.SplatIndex = rnd.Next(SpriteSet.Splats);
            roaches.Remove(r);
            remains.Add(r);
            if (remains.Count > MaxRemains) { Remove(remains[0]); remains.RemoveAt(0); }
            r.SetClickable(false);
            r.Draw();
        }

        public void Dispose()
        {
            timer.Dispose();
            foreach (Roach r in roaches.Concat(remains)) r.DestroyHandle();
            sprites.Dispose();
        }
    }
}
