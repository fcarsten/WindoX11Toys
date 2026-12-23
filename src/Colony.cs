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
    /// windows, then sits still until something exposes it.
    /// </summary>
    internal sealed class Colony : IDisposable
    {
        const double TicksPerSecond = 25;   // -speed is pixels per tick
        const int FrameMs = 15, IdleMs = 100, ScanMs = 80;
        public const int MaxRoaches = 500;

        readonly Options opt;
        readonly Random rnd = new Random();
        readonly Desktop desk = new Desktop();
        readonly SpriteCache sprites;
        readonly List<Roach> roaches = new List<Roach>();
        readonly List<Roach> remains = new List<Roach>();
        readonly HashSet<IntPtr> handles = new HashSet<IntPtr>();
        readonly Timer timer = new Timer();
        readonly Stopwatch clock = Stopwatch.StartNew();
        double last, lastScan = -1e9, lastLog = -1e9, tickPart;
        bool paused;

        public Colony(Options opt)
        {
            this.opt = opt;
            sprites = new SpriteCache(opt);
            desk.Scan(handles);
            Add(opt.Roaches);
            timer.Tick += delegate { Frame(); };
            timer.Interval = FrameMs;
            timer.Start();
        }

        public int Alive { get { return roaches.Count; } }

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
            count = Math.Min(count, MaxRoaches - roaches.Count);
            for (int i = 0; i < count; i++)
            {
                var r = new Roach(opt.Squish);
                r.Clicked += OnClicked;
                r.Heading = r.Target = rnd.Next(SpriteSet.Headings);
                r.TurnLeft = rnd.Next(2) == 0;
                r.Steps = rnd.Next(200);
                r.Walked = rnd.Next(1000);
                Drop(r);
                roaches.Add(r);
                handles.Add(r.Handle);
                r.Draw();
            }
            Rescan();
            desk.Place(handles);     // before showing, so they never flash over a window
            foreach (Roach r in roaches) r.Show();
        }

        public void CleanUp()
        {
            foreach (Roach r in remains) Remove(r);
            remains.Clear();
        }

        void Remove(Roach r) { handles.Remove(r.Handle); r.DestroyHandle(); }

        // Puts a roach at a random spot, choosing screens in proportion to their area.
        void Drop(Roach r)
        {
            if (desk.Floor.Count == 0) { r.Sprites = sprites.Get(SizeFor(96)); return; }
            double pick = rnd.NextDouble() * desk.Floor.Sum(f => (double)f.Width * f.Height);
            Rectangle area = desk.Floor[desk.Floor.Count - 1];
            foreach (Rectangle f in desk.Floor)
            {
                pick -= (double)f.Width * f.Height;
                if (pick < 0) { area = f; break; }
            }
            r.X = area.X + area.Width / 2;
            r.Y = area.Y + area.Height / 2;
            UpdateSprites(r);
            int s = r.Sprites.Size;
            r.X = area.X + s / 2 + rnd.Next(Math.Max(1, area.Width - s));
            r.Y = area.Y + s / 2 + rnd.Next(Math.Max(1, area.Height - s));
        }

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

        int SizeFor(uint dpi) { return Math.Max(12, (int)Math.Round(48 * opt.Size * dpi / 96.0)); }

        void UpdateSprites(Roach r)
        {
            uint dx = 96, dy;
            var p = new Native.POINT { X = (int)r.X, Y = (int)r.Y };
            if (Native.GetDpiForMonitor(Native.MonitorFromPoint(p, 2), 0, out dx, out dy) != 0) dx = 96;
            r.Sprites = sprites.Get(SizeFor(dx));
        }

        void Frame()
        {
            double now = clock.Elapsed.TotalMilliseconds;
            double dt = Math.Min(now - last, 100) / 1000;
            last = now;
            if (now - lastScan >= ScanMs) Rescan();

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
                    Move(r, i, ticks, whole);
                    r.Draw();
                }
            }
            int want = running ? FrameMs : IdleMs;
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
                if (!Desktop.Contains(desk.Floor, r.Bounds) && !Nudge(r)) Drop(r);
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
            if (desk.Misplaced) desk.Place(handles);
            foreach (Roach r in roaches)
            {
                UpdateSprites(r);
                r.Hidden = Desktop.Contains(desk.Covers, r.Bounds);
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

        void Log()
        {
            var c = CultureInfo.InvariantCulture;
            string s = string.Format(c, "{0:HH:mm:ss.fff} alive={1} running={2} remains={3} misplaced={4}\r\n  roaches: {5}\r\n  under: {6}\r\n",
                DateTime.Now, roaches.Count, roaches.Count(r => !r.Hidden), remains.Count, desk.Misplaced,
                string.Join(" ", roaches.Select(r => string.Format(c, "{0:0},{1:0}{2}", r.X, r.Y, r.Hidden ? "h" : ""))),
                string.Join("; ", desk.CoverNames));
            try { File.AppendAllText(opt.LogFile, s); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }

        void OnClicked(Roach r)
        {
            if (!opt.Squish || r.Squished) return;
            r.Squished = true;
            r.SplatIndex = rnd.Next(SpriteSet.Splats);
            roaches.Remove(r);
            remains.Add(r);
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
