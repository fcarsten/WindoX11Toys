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

        public ScreenSnow(Rectangle floor, uint dpi, Options opt, Random rnd, Sky sky, SurfaceMaker make) : base("xsnow", floor, floor, dpi, make)
        {
            Scene = new Scene(opt, Front, Back, opt.Size * dpi / 96, rnd, () =>
            {
                bitmap = new Bitmap(floor.Width, floor.Height, floor.Width * 4, System.Drawing.Imaging.PixelFormat.Format32bppPArgb, Layer.Pixels);
                return Graphics.FromImage(bitmap);
            }, sky, floor.Location);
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

        /// <summary>Puts the snow on the ground on top of a taskbar that hides itself, while it is there.</summary>
        public void FollowTaskbar()
        {
            if (Floor.Bottom == screen.Bottom) Scene.SetGround(Taskbar.TopOn(Floor, 4 * (int)Dpi / 96) - Floor.Top);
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
        readonly Sky sky;
        double santaIn;
        Native.POINT pointer;
        double pointerFor;           // seconds since it was there
        readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        readonly DesktopIcons icons = new DesktopIcons();
        List<DesktopIcon> knownIcons;

        public Snowstorm(Options opt) : base(opt, 30)
        {
            this.opt = opt;
            sky = new Sky(opt, rnd);
            santaIn = 8 + rnd.NextDouble() * 15;
        }

        protected override ScreenSnow CreateScreen(int index, Rectangle floor, uint dpi, SurfaceMaker make)
        {
            knownIcons = null;       // it has yet to be told
            return new ScreenSnow(floor, dpi, opt, rnd, sky, make);
        }

        protected override void Update(double passed)
        {
            double dt = Math.Min(passed, 0.1);
            bool visible = false;
            if (!Still) sky.Step(dt);
            Stir(passed);
            foreach (ScreenSnow s in Screens)
            {
                s.Scene.WindowsAside = Desk.Watch.Previewing;
                if (Still || (s.Covered && !s.Scene.Falling.Active)) s.Scene.Calm();
                else s.Scene.StepFalling(dt);
                s.RenderFalling(passed);
                if (s.Covered) continue;
                visible = true;
                s.FollowTaskbar();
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

        void Stir(double passed)
        {
            pointerFor += passed;
            Native.POINT now;
            if (pointerFor < 0.01 || !Native.GetCursorPos(out now)) return;
            Native.POINT then = pointer;
            double seconds = pointerFor;
            pointer = now;
            pointerFor = 0;
            // After a rest, nobody knows which way it went.
            if (!opt.Stir || Still || seconds > 0.2 || (now.X == then.X && now.Y == then.Y)) return;
            foreach (ScreenSnow s in Screens)
            {
                Point at = s.Layer.Area.Location;
                if (!s.Covered) s.Scene.Stir(then.X - at.X, then.Y - at.Y, now.X - at.X, now.Y - at.Y, seconds);
            }
        }

        protected override bool Hurries { get { return Screens.Any(s => s.Scene.Falling.Active); } }

        void ScheduleSanta(double dt)
        {
            if (!opt.Santa || sky.SantaFlying || (santaIn -= dt) > 0) return;
            List<ScreenSnow> open = Screens.Where(s => !s.Covered).ToList();
            // He crosses all screens that are at his height.
            ScreenSnow first = open[rnd.Next(open.Count)];
            double y = first.Floor.Top + (0.06 + 0.3 * rnd.NextDouble()) * first.Floor.Height, scale = opt.Size * first.Dpi / 96;
            if (first.Floor.Height < 200 * scale) return;
            open.RemoveAll(s => y < s.Floor.Top || y >= s.Floor.Bottom);
            int half = open.Max(s => s.Scene.SantaSize.Width) / 2 + 1;
            sky.LaunchSanta(open.Min(s => s.Floor.Left) - half, open.Max(s => s.Floor.Right) + half, y, scale);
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
                return (Desk.Watch.Previewing ? "preview " : "") + string.Format("wind={0:0} santa={1} ", sky.WindAt(0), sky.SantaFlying ? sky.SantaX.ToString("0") : "no") + string.Join(" ", Screens.Select(s => string.Format(
                    "[{0} covered={1} flakes={2} piles={3} falling={4}]", s.Layer.Area.Location, s.Covered,
                    s.Scene.FlakeCount, s.Scene.PileCount, s.Scene.Falling.Count)));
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
            menu.Command("&Clear the snow", () => { EachScene(s => { s.ClearSnow(); s.PlantTrees(); }); TellIcons(); });
        }

        public override void AddSettings(SettingsDialog dialog)
        {
            dialog.Group("Snow", false);
            dialog.Number("Snowflakes per screen", "", 0, 2000, 50, () => opt.Snowflakes, n => opt.Snowflakes = n);
            dialog.Percent("Speed", 10, 500, 10, 100, () => opt.SpeedFactor, x => opt.SpeedFactor = x);
            dialog.Percent("Size", 50, 400, 50, 1, () => opt.Size, x => { opt.Size = x; RebuildScreens(); });
            dialog.Colour("Colour", () => opt.SnowColor, c => { opt.SnowColor = c ?? new Options().SnowColor; RebuildScreens(); });
            dialog.Toggle(() => "Snow on desktop icons", () => opt.SnowOnIcons, on => { opt.SnowOnIcons = on; TellIcons(); });
            dialog.Toggle(() => "Snow falls in front of windows", () => opt.FallInFront, on => opt.FallInFront = on);
            dialog.Group("Scenery", true);
            dialog.Number("Trees per screen", "", 0, 50, 1, () => opt.ShowTrees ? opt.Trees : 0, n =>
            {
                opt.ShowTrees = true;
                opt.Trees = n;
                EachScene(s => s.PlantTrees());
            });
            dialog.Toggle(() => "Santa flies by", () => opt.Santa, on =>
            {
                opt.Santa = on;
                santaIn = 1;
                if (!on) sky.DismissSanta();
            });
            dialog.Toggle(() => "Gusts of wind", () => opt.Wind, on => opt.Wind = on);
            dialog.Toggle(() => "Mouse stirs the snow", () => opt.Stir, on => opt.Stir = on);
            dialog.Group("Display", true);
            AddBehindIcons(dialog, "Snow stays");
        }

        Tuple<string, Func<bool>, Action> Amount(string text, int flakes)
        {
            return Tuple.Create<string, Func<bool>, Action>(text, () => opt.Snowflakes == flakes, () => opt.Snowflakes = flakes);
        }

        public override Bitmap IconImage() { return Art.Icon(32, opt.SnowColor); }
    }
}
