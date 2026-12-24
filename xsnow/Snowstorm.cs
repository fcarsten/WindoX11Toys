// Copyright (c) 2026 Carsten Friedrich
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace WindoX11Toys.XSnow
{
    internal sealed class ScreenSnow : ScreenLayer
    {
        public readonly Scene Scene;
        readonly Foreground foreground;
        readonly Rectangle screen;
        readonly Options opt;
        Bitmap bitmap;
        bool busy;
        double checkIn;
        /// <summary>Seconds since the last step of the scene.</summary>
        public double Due;

        public ScreenSnow(Rectangle floor, uint dpi, Options opt, Random rnd, SurfaceMaker make) : base("xsnow", floor, floor, dpi, make)
        {
            Scene = new Scene(opt, Front, Back, opt.Size * dpi / 96, rnd, () =>
            {
                bitmap = new Bitmap(floor.Width, floor.Height, floor.Width * 4, System.Drawing.Imaging.PixelFormat.Format32bppPArgb, Layer.Pixels);
                return Graphics.FromImage(bitmap);
            });
            this.opt = opt;
            foreground = new Foreground(floor);
            screen = System.Windows.Forms.Screen.FromRectangle(floor).Bounds;
            Layer.Present(floor);
        }

        /// <summary>Shows the snow that comes off windows, if it is to fall in front of them.</summary>
        public void RenderFalling(double seconds)
        {
            if (!Scene.Falling.Active) { checkIn = 0; foreground.Rest(seconds); return; }
            // Not in front of a game, a video or a presentation.
            if ((checkIn -= seconds) <= 0) { busy = FullScreen.BusyScreens().Contains(screen); checkIn = 0.5; }
            Scene.FallsInFront = opt.FallInFront && !busy;
            if (Scene.FallsInFront) foreground.Render(Scene.Falling); else foreground.Rest(seconds);
        }

        public override void Dispose()
        {
            foreground.Dispose();
            if (bitmap != null) bitmap.Dispose();
            base.Dispose();
        }
    }

    /// <summary>Runs one <see cref="Scene"/> per screen, each in a layer just above the desktop or behind its icons.</summary>
    internal sealed class Snowstorm : LayerToy<ScreenSnow>
    {
        readonly Options opt;
        readonly Random rnd = new Random();
        double santaIn;
        readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        readonly DesktopIcons icons = new DesktopIcons();
        List<DesktopIcon> knownIcons;

        public Snowstorm(Options opt) : base(opt, 30)
        {
            this.opt = opt;
            santaIn = 8 + rnd.NextDouble() * 15;
        }

        protected override ScreenSnow CreateScreen(int index, Rectangle floor, uint dpi, SurfaceMaker make)
        {
            knownIcons = null;       // it has yet to be told
            return new ScreenSnow(floor, dpi, opt, rnd, make);
        }

        protected override void Update(double passed)
        {
            double dt = Math.Min(passed, 0.1);
            bool visible = false;
            foreach (ScreenSnow s in Screens)
            {
                s.Scene.WindowsAside = Desk.Watch.Previewing;
                if (Still || (s.Covered && !s.Scene.Falling.Active)) s.Scene.Calm();
                else s.Scene.StepFalling(dt);
                s.RenderFalling(passed);
                if (s.Covered) continue;
                visible = true;
                s.Due += dt;
                if (s.Due < 0.025 && Hurries) continue;      // the ordinary snow keeps its pace
                if (!Still) s.Scene.Step(Math.Min(s.Due, 0.1));
                s.Due = 0;
                s.Layer.Present(s.Scene.Render());
            }
            if (visible && !Still) ScheduleSanta(dt);
            if (visible && opt.KeepSnow && opt.SnowOnIcons) icons.Refresh(clock.Elapsed.TotalMilliseconds);
            if (knownIcons != icons.Found) TellIcons();
        }

        void TellIcons()
        {
            knownIcons = icons.Found;
            foreach (ScreenSnow s in Screens)
            {
                Point at = s.Layer.Area.Location;
                s.Scene.SetIcons(knownIcons.Select(i => { i.Picture.Offset(-at.X, -at.Y); return i; }));
            }
        }

        protected override bool Hurries { get { return Screens.Any(s => s.Scene.Falling.Active); } }

        void ScheduleSanta(double dt)
        {
            if (!opt.Santa || Screens.Any(s => s.Scene.SantaFlying) || (santaIn -= dt) > 0) return;
            List<ScreenSnow> open = Screens.Where(s => !s.Covered).ToList();
            open[rnd.Next(open.Count)].Scene.LaunchSanta();
            santaIn = 20 + rnd.NextDouble() * 50;
        }

        protected override void Scanned() { foreach (ScreenSnow s in Screens) Tell(s); }

        // Between scans, look up only the known windows, so snow keeps up with one being dragged.
        protected override void WindowsMoved()
        {
            for (int i = 0; i < Desk.Apps.Count; i++)
            {
                AppWindow w = Desk.Apps[i];
                if (Native.IsIconic(w.Handle) || !Desktop.TryGetBounds(w.Handle, out w.Bounds)) continue;
                Desk.Apps[i] = w;
            }
            Scanned();
        }

        void Tell(ScreenSnow s)
        {
            var local = new List<AppWindow>(Desk.Apps.Count);
            foreach (AppWindow w in Desk.Apps)
            {
                AppWindow v = w;
                v.Bounds.Offset(-s.Layer.Area.X, -s.Layer.Area.Y);
                local.Add(v);
            }
            s.Scene.SetWindows(local);
        }

        protected override string LogLine
        {
            get
            {
                return (Desk.Watch.Previewing ? "preview " : "") + string.Join(" ", Screens.Select(s => string.Format(
                    "[{0} covered={1} flakes={2} piles={3} wind={4:0} santa={5} falling={6}]", s.Layer.Area.Location, s.Covered,
                    s.Scene.FlakeCount, s.Scene.PileCount, s.Scene.Wind, s.Scene.SantaFlying, s.Scene.Falling.Count)));
            }
        }

        void EachScene(Action<Scene> action) { foreach (ScreenSnow s in Screens) action(s.Scene); }

        public override string Status
        {
            get
            {
                if (DelayLeft > 0) return "Snow starts in " + Math.Ceiling(DelayLeft / 60) + " min";
                return Paused ? "Paused" : Screens.All(s => s.Covered) ? "Snowing behind your windows" : "Snowing";
            }
        }

        public override void BuildMenu(ToyMenu menu)
        {
            menu.Toggle("&Pause", () => Paused, on => Paused = on);
            menu.Submenu("&Snowfall", Amount("&Light", 50), Amount("&Normal", 150), Amount("&Heavy", 400), Amount("&Blizzard", 1000));
            menu.Toggle("Snow on desktop &icons", () => opt.SnowOnIcons, on => { opt.SnowOnIcons = on; TellIcons(); });
            menu.Toggle("Snow falls in &front of windows", () => opt.FallInFront, on => opt.FallInFront = on);
            menu.Toggle("&Wind", () => opt.Wind, on => opt.Wind = on);
            menu.Toggle("&Trees", () => opt.ShowTrees, on => { opt.ShowTrees = on; EachScene(s => s.PlantTrees()); });
            menu.Toggle("S&anta", () => opt.Santa, on =>
            {
                opt.Santa = on;
                santaIn = 1;
                if (!on) EachScene(s => s.DismissSanta());
            });
            menu.Command("&Clear the snow", () => { EachScene(s => { s.ClearSnow(); s.PlantTrees(); }); TellIcons(); });
            AddBehindIcons(menu);
        }

        Tuple<string, Func<bool>, Action> Amount(string text, int flakes)
        {
            return Tuple.Create<string, Func<bool>, Action>(text, () => opt.Snowflakes == flakes, () => opt.Snowflakes = flakes);
        }

        public override Bitmap IconImage() { return Art.Icon(32, opt.SnowColor); }
    }
}
