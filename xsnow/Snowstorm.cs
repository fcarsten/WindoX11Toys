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

        public ScreenSnow(Rectangle floor, uint dpi, Options opt, Random rnd, SurfaceMaker make) : base("xsnow", floor, floor, dpi, make)
        {
            Scene = new Scene(opt, Front, Back, opt.Size * dpi / 96, rnd);
            Layer.Present(floor);
        }
    }

    /// <summary>Runs one <see cref="Scene"/> per screen, each in a layer just above the desktop or behind its icons.</summary>
    internal sealed class Snowstorm : LayerToy<ScreenSnow>
    {
        readonly Options opt;
        readonly Random rnd = new Random();
        double santaIn;

        public Snowstorm(Options opt) : base(opt, 30)
        {
            this.opt = opt;
            santaIn = 8 + rnd.NextDouble() * 15;
        }

        protected override ScreenSnow CreateScreen(int index, Rectangle floor, uint dpi, SurfaceMaker make)
        {
            return new ScreenSnow(floor, dpi, opt, rnd, make);
        }

        protected override void Update(double passed)
        {
            double dt = Math.Min(passed, 0.1);
            bool visible = false;
            foreach (ScreenSnow s in Screens)
            {
                if (s.Covered) continue;
                visible = true;
                if (!Still) s.Scene.Step(dt);
                s.Layer.Present(s.Scene.Render());
            }
            if (visible && !Still) ScheduleSanta(dt);
        }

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
                return string.Join(" ", Screens.Select(s => string.Format(
                    "[{0} covered={1} flakes={2} piles={3} wind={4:0} santa={5}]", s.Layer.Area.Location, s.Covered,
                    s.Scene.FlakeCount, s.Scene.PileCount, s.Scene.Wind, s.Scene.SantaFlying)));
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
            menu.Toggle("&Wind", () => opt.Wind, on => opt.Wind = on);
            menu.Toggle("&Trees", () => opt.ShowTrees, on => { opt.ShowTrees = on; EachScene(s => s.PlantTrees()); });
            menu.Toggle("S&anta", () => opt.Santa, on =>
            {
                opt.Santa = on;
                santaIn = 1;
                if (!on) EachScene(s => s.DismissSanta());
            });
            menu.Command("&Clear the snow", () => EachScene(s => { s.ClearSnow(); s.PlantTrees(); }));
            AddBehindIcons(menu);
        }

        Tuple<string, Func<bool>, Action> Amount(string text, int flakes)
        {
            return Tuple.Create<string, Func<bool>, Action>(text, () => opt.Snowflakes == flakes, () => opt.Snowflakes = flakes);
        }

        public override Bitmap IconImage() { return Art.Icon(32, opt.SnowColor); }
    }
}
