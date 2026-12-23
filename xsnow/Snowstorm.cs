using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WindoX11Toys.XSnow
{
    /// <summary>Runs one <see cref="Scene"/> per screen, each in a layer just above the desktop.</summary>
    internal sealed class Snowstorm : Toy
    {
        const int FrameMs = 30, IdleMs = 200, WaitMs = 1000, ScanMs = 100;

        sealed class ScreenSnow : IDisposable
        {
            public readonly Layer Layer;
            public readonly Scene Scene;
            public readonly uint Dpi;
            public bool Covered;
            readonly IntPtr buffer;

            public ScreenSnow(Rectangle area, uint dpi, Options opt, Random rnd)
            {
                Dpi = dpi;
                Layer = new Layer("xsnow", area);
                buffer = Marshal.AllocHGlobal((IntPtr)((long)area.Width * area.Height * 4));
                Scene = new Scene(opt, new Canvas(Layer.Pixels, area.Width, area.Height),
                    new Canvas(buffer, area.Width, area.Height), opt.Size * dpi / 96, rnd);
                Layer.Present(area);
            }

            public void Dispose()
            {
                Layer.Dispose();
                Marshal.FreeHGlobal(buffer);
            }
        }

        readonly Options opt;
        readonly Random rnd = new Random();
        readonly Desktop desk = new Desktop();
        readonly List<ScreenSnow> screens = new List<ScreenSnow>();
        readonly HashSet<IntPtr> handles = new HashSet<IntPtr>();
        readonly Timer timer = new Timer();
        readonly Stopwatch clock = Stopwatch.StartNew();
        double last, lastScan = -1e9, delayLeft, santaIn;
        bool paused;

        public Snowstorm(Options opt)
        {
            this.opt = opt;
            delayLeft = opt.DelayMinutes * 60;
            santaIn = 8 + rnd.NextDouble() * 15;
            timer.Interval = FrameMs;
            timer.Tick += delegate { Frame(); };
            timer.Start();
        }

        void Frame()
        {
            double now = clock.Elapsed.TotalMilliseconds, passed = (now - last) / 1000;
            last = now;
            if (delayLeft > 0)
            {
                delayLeft -= Math.Min(passed, 3);     // time asleep does not count
                if (delayLeft > 0) { SetInterval(WaitMs); return; }
            }

            if (now - lastScan >= ScanMs) Scan(now); else TrackWindows();

            double dt = Math.Min(passed, 0.1);
            bool visible = false;
            foreach (ScreenSnow s in screens)
            {
                if (s.Covered) continue;
                visible = true;
                if (!paused) s.Scene.Step(dt);
                s.Layer.Present(s.Scene.Render());
            }
            if (visible && !paused) ScheduleSanta(dt);
            SetInterval(visible ? FrameMs : IdleMs);
        }

        void SetInterval(int ms) { if (timer.Interval != ms) timer.Interval = ms; }

        void ScheduleSanta(double dt)
        {
            if (!opt.Santa || screens.Any(s => s.Scene.SantaFlying) || (santaIn -= dt) > 0) return;
            List<ScreenSnow> open = screens.Where(s => !s.Covered).ToList();
            open[rnd.Next(open.Count)].Scene.LaunchSanta();
            santaIn = 20 + rnd.NextDouble() * 50;
        }

        void Scan(double now)
        {
            lastScan = now;
            desk.Scan(handles);
            if (ScreensChanged()) SetUpScreens();
            desk.KeepPlace(now);
            foreach (ScreenSnow s in screens)
            {
                s.Covered = Desktop.Contains(desk.Covers, s.Layer.Area);
                Tell(s);
            }
            desk.Log(opt.LogFile, now, () => string.Join(" ", screens.Select(s => string.Format(
                "[{0} covered={1} flakes={2} piles={3} wind={4:0} santa={5}]", s.Layer.Area.Location, s.Covered,
                s.Scene.FlakeCount, s.Scene.PileCount, s.Scene.Wind, s.Scene.SantaFlying))));
        }

        // Between scans, look up only the known windows, so snow keeps up with one being dragged.
        void TrackWindows()
        {
            for (int i = 0; i < desk.Apps.Count; i++)
            {
                AppWindow w = desk.Apps[i];
                if (Native.IsIconic(w.Handle) || !Desktop.TryGetBounds(w.Handle, out w.Bounds)) continue;
                desk.Apps[i] = w;
            }
            foreach (ScreenSnow s in screens) Tell(s);
        }

        void Tell(ScreenSnow s)
        {
            var local = new List<AppWindow>(desk.Apps.Count);
            foreach (AppWindow w in desk.Apps)
            {
                AppWindow v = w;
                v.Bounds.Offset(-s.Layer.Area.X, -s.Layer.Area.Y);
                local.Add(v);
            }
            s.Scene.SetWindows(local);
        }

        static uint DpiOf(Rectangle area) { return Native.DpiAt(area.X + area.Width / 2, area.Y + area.Height / 2); }

        bool ScreensChanged()
        {
            if (!desk.Found) return false;      // Explorer is restarting; wait for the desktop
            return screens.Count != desk.Floor.Count ||
                screens.Where((s, i) => s.Layer.Area != desk.Floor[i] || s.Dpi != DpiOf(desk.Floor[i])).Any();
        }

        void SetUpScreens()
        {
            foreach (ScreenSnow s in screens) s.Dispose();
            screens.Clear();
            handles.Clear();
            foreach (Rectangle area in desk.Floor)
            {
                var s = new ScreenSnow(area, DpiOf(area), opt, rnd);
                screens.Add(s);
                handles.Add(s.Layer.Handle);
            }
            desk.Place(handles);       // before showing, so they never flash over a window
            foreach (ScreenSnow s in screens) s.Layer.Show();
        }

        void EachScene(Action<Scene> action) { foreach (ScreenSnow s in screens) action(s.Scene); }

        public override string Status
        {
            get
            {
                if (delayLeft > 0) return "Snow starts in " + Math.Ceiling(delayLeft / 60) + " min";
                return paused ? "Paused" : screens.All(s => s.Covered) ? "Snowing behind your windows" : "Snowing";
            }
        }

        public override void BuildMenu(ToyMenu menu)
        {
            menu.Toggle("&Pause", () => paused, on => paused = on);
            menu.Submenu("&Snowfall", Amount("&Light", 50), Amount("&Normal", 150), Amount("&Heavy", 400), Amount("&Blizzard", 1000));
            menu.Toggle("&Wind", () => opt.Wind, on => opt.Wind = on);
            menu.Toggle("&Trees", () => opt.ShowTrees, on => { opt.ShowTrees = on; EachScene(s => s.PlantTrees()); });
            menu.Toggle("S&anta", () => opt.Santa, on =>
            {
                opt.Santa = on;
                santaIn = 1;
                if (!on) EachScene(s => s.DismissSanta());
            });
            menu.Command("&Clear the snow", () => EachScene(s => { s.ClearSnow(); s.PlantTrees(); }));
        }

        Tuple<string, Func<bool>, Action> Amount(string text, int flakes)
        {
            return Tuple.Create<string, Func<bool>, Action>(text, () => opt.Snowflakes == flakes, () => opt.Snowflakes = flakes);
        }

        public override Bitmap IconImage() { return Art.Icon(32, opt.SnowColor); }

        public override void Dispose()
        {
            timer.Dispose();
            foreach (ScreenSnow s in screens) s.Dispose();
        }
    }
}
