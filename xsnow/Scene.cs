// Copyright (c) 2026 Carsten Friedrich
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace WindoX11Toys.XSnow
{
    /// <summary>
    /// The weather on one screen. Coordinates are pixels from the top left of the screen's
    /// usable area. Knows nothing about windows on the desktop except their top edges.
    /// </summary>
    internal sealed class Scene
    {
        sealed class Flake
        {
            public double X, Y, Fall, Sway, SwaySpeed, Phase, Vx;
            public int Size;
            public bool Extra;      // blown or shaken off, not replaced when it lands
        }

        sealed class Tree
        {
            public Sprite Sprite;
            public int X, Y, Caught;
        }

        const int MaxExtra = 600, MaxOnTree = 250;
        const double LandOnWindow = 0.6;     // the rest falls behind the window

        readonly Options opt;
        readonly Random rnd;
        readonly double scale;
        // still holds what rarely changes (trees and lying snow), front is what is shown.
        readonly Canvas front, still;
        readonly Sprite[][] flakeSprites = new Sprite[Art.FlakeSizes][];
        readonly List<Flake> flakes = new List<Flake>();
        readonly List<Tree> trees = new List<Tree>();
        readonly List<Pile> piles = new List<Pile>();
        readonly List<Rectangle> stale = new List<Rectangle>();    // parts of still to redraw
        readonly List<Rectangle> drawn = new List<Rectangle>();    // moving things now in front
        Pile ground;
        int extras;
        double settleIn;
        double wind, windGoal, gustIn, gustLeft;

        Sprite[] santa;
        double santaX, santaY, santaSpeed, santaTime;
        public bool SantaFlying { get; private set; }

        public Scene(Options opt, Canvas front, Canvas still, double scale, Random rnd)
        {
            this.opt = opt;
            this.front = front;
            this.still = still;
            this.scale = scale;
            this.rnd = rnd;
            for (int i = 0; i < flakeSprites.Length; i++) flakeSprites[i] = Art.Flake(i, scale, opt.SnowColor);
            gustIn = NextGust();
            still.Clear(still.Area);
            front.Clear(front.Area);
            ClearSnow();
            PlantTrees();
        }

        public int FlakeCount { get { return flakes.Count; } }
        public int PileCount { get { return piles.Count - 1; } }
        public double Wind { get { return wind; } }

        double Between(double lo, double hi) { return lo + rnd.NextDouble() * (hi - lo); }

        // ---- Things to stand on ----

        /// <summary>Removes all lying snow.</summary>
        public void ClearSnow()
        {
            foreach (Pile p in piles) stale.Add(p.Bounds);
            piles.Clear();
            ground = new Pile(IntPtr.Zero, 0, front.Height, front.Width, opt.ScreenDepth * scale, scale, rnd.Next(1000));
            piles.Add(ground);
            foreach (Tree t in trees) t.Caught = 0;
        }

        public void PlantTrees()
        {
            foreach (Tree t in trees) stale.Add(BoundsOf(t));
            trees.Clear();
            if (!opt.ShowTrees) return;
            for (int i = 0; i < opt.Trees; i++)
            {
                double near = rnd.NextDouble();      // nearer trees are lower and larger
                int h = Math.Min(front.Height / 2, (int)((85 + 75 * near) * scale));
                if (h < 10) return;
                var t = new Tree { Sprite = Art.Tree(h, rnd) };
                t.X = rnd.Next(Math.Max(1, front.Width - t.Sprite.Width));
                t.Y = (int)(front.Height * (0.80 + 0.20 * near)) - h;
                trees.Add(t);
                stale.Add(BoundsOf(t));
            }
            trees.Sort((a, b) => (a.Y + a.Sprite.Height).CompareTo(b.Y + b.Sprite.Height));
        }

        static Rectangle BoundsOf(Tree t) { return new Rectangle(t.X, t.Y, t.Sprite.Width, t.Sprite.Height); }

        /// <summary>
        /// Tells the scene where the windows are now. Snow travels with its window, and some
        /// falls off on the way. When a window goes away its snow drops.
        /// </summary>
        public void SetWindows(IList<AppWindow> windows)
        {
            if (!opt.KeepSnow || opt.WindowDepth == 0) windows = new AppWindow[0];
            for (int i = piles.Count - 1; i >= 0; i--)
            {
                Pile p = piles[i];
                if (p.IsGround || windows.Any(w => w.Handle == p.Window && CanHoldSnow(w.Bounds))) continue;
                ShakeOff(p, 1, 200);
                stale.Add(p.Bounds);
                piles.RemoveAt(i);
            }
            foreach (AppWindow w in windows)
            {
                if (!CanHoldSnow(w.Bounds)) continue;
                Pile p = piles.Find(q => q.Window == w.Handle);
                if (p == null)
                    piles.Add(new Pile(w.Handle, w.Bounds.Left, w.Bounds.Top, w.Bounds.Width, opt.WindowDepth * scale, scale, w.Handle.GetHashCode() & 0xFFFF));
                else if (p.Left != w.Bounds.Left || p.Top != w.Bounds.Top || p.Width != w.Bounds.Width)
                {
                    double moved = Math.Abs(p.Left - w.Bounds.Left) + Math.Abs(p.Top - w.Bounds.Top);
                    ShakeOff(p, Math.Min(0.5, moved / (1500 * scale)), 6);
                    stale.Add(p.MoveTo(w.Bounds.Left, w.Bounds.Top, w.Bounds.Width));
                }
            }
        }

        // Maximized windows have no visible top edge to collect snow on.
        bool CanHoldSnow(Rectangle b)
        {
            return b.Width >= 60 * scale && b.Top > 6 * scale && b.Top < front.Height && b.Right > 0 && b.Left < front.Width;
        }

        void ShakeOff(Pile p, double share, int maxFlakes)
        {
            int from = Math.Max(0, p.Left), to = Math.Min(front.Width, p.Left + p.Width);
            double before = p.Shed(share);
            if (to <= from) return;
            double count = Math.Min(maxFlakes, before / (30 * scale * scale));
            int n = (int)count + (rnd.NextDouble() < count - (int)count ? 1 : 0);
            for (int i = 0; i < n; i++)
            {
                int x = rnd.Next(from, to);
                AddExtra(x, p.Top - rnd.NextDouble() * (p.Height[x - p.Left] / Math.Max(0.05, 1 - share) + 1), Between(-25, 25));
            }
        }

        void AddExtra(double x, double y, double vx)
        {
            if (extras >= MaxExtra) return;
            Flake f = NewFlake();
            f.Extra = true;
            f.X = x;
            f.Y = y;
            f.Vx = vx * scale;
            f.Fall *= 1.6;
            flakes.Add(f);
            extras++;
        }

        // ---- Movement ----

        Flake NewFlake()
        {
            var f = new Flake();
            Restart(f, 0);
            return f;
        }

        // Puts a flake above the top edge, up to a given height.
        void Restart(Flake f, double above)
        {
            f.Size = Math.Min(rnd.Next(Art.FlakeSizes), rnd.Next(Art.FlakeSizes + 1));   // more small ones
            f.X = rnd.NextDouble() * front.Width;
            f.Y = -12 * scale - rnd.NextDouble() * above;
            f.Fall = (38 + 13 * f.Size + Between(0, 18)) * scale;
            f.Sway = Between(6, 26) * scale;
            f.SwaySpeed = Between(0.7, 2);
            f.Phase = Between(0, 6.28);
            f.Vx = wind;
        }

        double NextGust() { return opt.WindTimer * Between(0.5, 1.5); }

        public void Step(double dt)
        {
            Blow(dt);

            int missing = opt.Snowflakes - (flakes.Count - extras);
            for (int i = 0; i < missing; i++)
            {
                Flake f = NewFlake();
                Restart(f, front.Height);       // so that it starts to snow gradually
                flakes.Add(f);
            }

            double speed = opt.SpeedFactor / 100;
            int spare = -missing;
            for (int i = flakes.Count - 1; i >= 0; i--)
            {
                Flake f = flakes[i];
                f.Phase += f.SwaySpeed * dt;
                // Small flakes follow the wind more quickly.
                f.Vx += (wind - f.Vx) * Math.Min(1, dt * (2.5 - 0.25 * f.Size));
                double y0 = f.Y;
                f.X += (f.Vx + Math.Cos(f.Phase) * f.Sway) * speed * dt;
                f.Y += f.Fall * speed * dt;
                if (f.X < 0) f.X += front.Width; else if (f.X >= front.Width) f.X -= front.Width;

                if (!Lands(f, y0) && f.Y < front.Height + 10 * scale) continue;
                if (f.Extra) { flakes.RemoveAt(i); extras--; }
                else if (spare > 0) { flakes.RemoveAt(i); spare--; }    // after turning the snow down
                else Restart(f, 0);
            }
            if ((settleIn -= dt) <= 0)
            {
                settleIn = 0.25;
                foreach (Pile p in piles) p.Settle();
            }
            if (SantaFlying) MoveSanta(dt);
        }

        bool Lands(Flake f, double y0)
        {
            if (!opt.KeepSnow) return false;
            int x = (int)f.X;
            foreach (Pile p in piles)
            {
                if (x < p.Left || x >= p.Left + p.Width) continue;
                if (p.IsGround && opt.ScreenDepth == 0) continue;
                float surface = p.SurfaceAt(x);
                if (y0 > surface || f.Y <= surface) continue;
                if (!p.IsGround && rnd.NextDouble() > LandOnWindow) continue;
                double d = Art.FlakeDiameter(f.Size, scale);
                p.Deposit(x, d * d * 0.9);
                return true;
            }
            foreach (Tree t in trees)
            {
                if (t.Caught >= MaxOnTree || t.Sprite.AlphaAt(x - t.X, (int)f.Y - t.Y) < 200 || rnd.NextDouble() > 0.02) continue;
                Sprite s = flakeSprites[f.Size][0];
                t.Sprite.Stick(s, x - t.X - s.Width / 2, (int)f.Y - t.Y - s.Height / 2);
                t.Caught++;
                stale.Add(new Rectangle(x - s.Width, (int)f.Y - s.Height, 2 * s.Width, 2 * s.Height));
                return true;
            }
            return false;
        }

        void Blow(double dt)
        {
            if (!opt.Wind) { windGoal = 0; gustLeft = 0; }
            else if (gustLeft > 0)
            {
                if ((gustLeft -= dt) <= 0) { windGoal = Between(-15, 15) * scale; gustIn = NextGust(); }
            }
            else if ((gustIn -= dt) <= 0)
            {
                windGoal = Between(130, 330) * (rnd.Next(2) == 0 ? -1 : 1) * scale;
                gustLeft = Between(3, 7);
            }
            wind += (windGoal - wind) * Math.Min(1, dt * 1.2);

            // Strong wind takes some snow with it.
            if (Math.Abs(wind) < 110 * scale || piles.Count == 0) return;
            double chance = Math.Abs(wind) / scale / 330 * 25 * dt;
            for (; chance > 0; chance--)
            {
                if (rnd.NextDouble() > chance) continue;
                Pile p = piles[rnd.Next(piles.Count)];
                int from = Math.Max(0, p.Left), to = Math.Min(front.Width, p.Left + p.Width);
                if (to <= from) continue;
                int x = rnd.Next(from, to);
                if (!p.Scrape(x, 8 * scale * scale)) continue;
                AddExtra(x, p.SurfaceAt(x) - 4 * scale, wind / scale);
                flakes[flakes.Count - 1].Fall *= 0.4;
            }
        }

        // ---- Santa ----

        public void LaunchSanta()
        {
            if (SantaFlying || front.Height < 200 * scale) return;
            if (santa == null)
            {
                santa = new Sprite[Art.SantaFrames];
                for (int i = 0; i < santa.Length; i++) santa[i] = Art.Santa(scale * 0.8, i, opt.Rudolph);
            }
            bool right = rnd.Next(2) == 0;
            santaSpeed = Between(110, 190) * scale * (right ? 1 : -1);
            santaX = right ? -santa[0].Width : front.Width;
            santaY = Between(0.04, 0.35) * front.Height;
            santaTime = 0;
            SantaFlying = true;
        }

        public void DismissSanta() { SantaFlying = false; }

        void MoveSanta(double dt)
        {
            santaTime += dt;
            santaX += santaSpeed * dt;
            if (santaX > front.Width || santaX < -santa[0].Width) SantaFlying = false;
        }

        // ---- Drawing ----

        /// <summary>Brings the front canvas up to date and returns the area that changed.</summary>
        public Rectangle Render()
        {
            foreach (Pile p in piles)
            {
                Rectangle r = p.TakeDirty();
                if (!r.IsEmpty) stale.Add(r);
            }
            foreach (Rectangle r in stale)
            {
                still.Clear(r);
                foreach (Tree t in trees)
                    if (BoundsOf(t).IntersectsWith(r)) still.Draw(t.Sprite, t.X, t.Y, r);
                foreach (Pile p in piles)
                    if (p.Bounds.IntersectsWith(r)) p.Draw(still, r, opt.SnowColor);
            }

            Rectangle changed = Rectangle.Empty;
            foreach (Rectangle r in drawn.Concat(stale))
            {
                front.CopyFrom(still, r);
                changed = Union(changed, r);
            }
            drawn.Clear();
            stale.Clear();

            if (SantaFlying)
            {
                Sprite s = santa[(int)(santaTime * 9) % santa.Length];
                int y = (int)(santaY + Math.Sin(santaTime * 1.1) * 14 * scale);
                Put(s, (int)santaX, y, santaSpeed < 0);
            }
            foreach (Flake f in flakes)
            {
                Sprite[] set = flakeSprites[f.Size];
                double x = f.X - set[0].Width / 2.0, y = f.Y - set[0].Height / 2.0;
                int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
                if (iy + set[0].Height < 0) continue;
                int phase = (int)((y - iy) * Art.Phases) * Art.Phases + (int)((x - ix) * Art.Phases);
                Put(set[phase], ix, iy, false);
            }
            foreach (Rectangle r in drawn) changed = Union(changed, r);
            changed.Intersect(front.Area);
            return changed;
        }

        void Put(Sprite s, int x, int y, bool mirror)
        {
            front.Draw(s, x, y, front.Area, mirror);
            drawn.Add(new Rectangle(x, y, s.Width, s.Height));
        }

        static Rectangle Union(Rectangle a, Rectangle b) { return a.IsEmpty ? b : Rectangle.Union(a, b); }
    }
}
