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
    /// usable area. Of the windows it only knows where they are.
    /// </summary>
    internal sealed class Scene
    {
        sealed class Flake
        {
            public double X, Y, Fall, Sway, SwaySpeed, Phase, Vx, Vy;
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
        readonly Func<Graphics> makeGraphics;       // for drawing on front
        // still holds what rarely changes (trees and lying snow), front is what is shown.
        readonly Canvas front, still;
        readonly Sprite[][] flakeSprites = new Sprite[Art.FlakeSizes][];
        readonly List<Flake> flakes = new List<Flake>();
        readonly List<Tree> trees = new List<Tree>();
        readonly List<Pile> piles = new List<Pile>();
        readonly List<Rectangle> stale = new List<Rectangle>();    // parts of still to redraw
        readonly List<Rectangle> drawn = new List<Rectangle>();    // moving things now in front
        Pile ground;
        IList<AppWindow> windows = new AppWindow[0];
        /// <summary>Snow that has come off the windows.</summary>
        public readonly Avalanche Falling;
        /// <summary>True if someone else draws it.</summary>
        public bool FallsInFront;
        Graphics graphics;
        int extras;
        double settleIn;

        readonly Sky sky;
        readonly Point origin;               // of the scene, in screen pixels
        int groundTop;
        Sprite[] santa;

        public Scene(Options opt, Canvas front, Canvas still, double scale, Random rnd, Func<Graphics> makeGraphics, Sky sky, Point origin)
        {
            this.opt = opt;
            this.front = front;
            this.still = still;
            this.scale = scale;
            this.rnd = rnd;
            this.sky = sky;
            this.origin = origin;
            groundTop = front.Height;
            this.makeGraphics = makeGraphics;
            for (int i = 0; i < flakeSprites.Length; i++) flakeSprites[i] = Art.Flake(i, scale, opt.SnowColor);
            Falling = new Avalanche(front.Area.Size, scale, opt.SnowColor, rnd, Catch);
            still.Clear(still.Area);
            front.Clear(front.Area);
            ClearSnow();
            PlantTrees();
        }

        public int FlakeCount { get { return flakes.Count; } }
        public int PileCount { get { return piles.Count - 1; } }

        // In pixels per second at a place in the scene.
        double WindAt(double x) { return sky.WindAt(origin.X + x) * scale; }

        /// <summary>In pictures, the first of them flying to the right.</summary>
        Sprite[] Santa
        {
            get
            {
                if (santa == null)
                {
                    santa = new Sprite[Art.SantaFrames];
                    for (int i = 0; i < santa.Length; i++) santa[i] = Art.Santa(scale * 0.8, i, opt.Rudolph);
                }
                return santa;
            }
        }

        public Size SantaSize { get { return new Size(Santa[0].Width, Santa[0].Height); } }

        double Between(double lo, double hi) { return lo + rnd.NextDouble() * (hi - lo); }

        // ---- Things to stand on ----

        /// <summary>Removes all lying snow.</summary>
        public void ClearSnow()
        {
            foreach (Pile p in piles) stale.Add(p.Bounds);
            piles.Clear();
            ground = new Pile(IntPtr.Zero, 0, groundTop, front.Width, opt.ScreenDepth * scale, scale, rnd.Next(1000));
            piles.Add(ground);
            foreach (Tree t in trees) t.Caught = 0;
        }

        /// <summary>Raises the snow on the ground onto the taskbar, or lowers it again.</summary>
        public void SetGround(int top)
        {
            if (top == groundTop) return;
            groundTop = top;
            stale.Add(ground.MoveTo(0, top, ground.Width));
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
        /// Tells the scene where the windows are now, from top to bottom. When one goes away its
        /// snow drops. Otherwise see <see cref="Shake"/>.
        /// </summary>
        public void SetWindows(IList<AppWindow> now)
        {
            if (!opt.KeepSnow || opt.WindowDepth == 0) now = new AppWindow[0];
            for (int i = piles.Count - 1; i >= 0; i--)
            {
                Pile p = piles[i];
                if (!p.IsWindow || now.Any(w => w.Handle == p.Window && CanHoldSnow(w.Bounds))) continue;
                Break(p, 0, p.Width, 1, p.Vx, p.Vy, p.Left, p.Top);
                stale.Add(p.Bounds);
                piles.RemoveAt(i);
            }
            foreach (AppWindow w in now)
            {
                Rectangle b = w.Bounds;
                if (!CanHoldSnow(b)) continue;
                Pile p = piles.Find(q => q.Window == w.Handle);
                if (p == null)
                    piles.Add(new Pile(w.Handle, b.Left, b.Top, b.Width, opt.WindowDepth * scale, scale, w.Handle.GetHashCode() & 0xFFFF));
                else if (p.Left != b.Left || p.Top != b.Top || p.Width != b.Width)
                {
                    if (p.Width != b.Width)
                    {
                        // What is no longer on the window falls. The rest stays where it is on the screen.
                        int first = Math.Max(0, Math.Min(p.Width, b.Left - p.Left)), last = Math.Max(first, Math.Min(p.Width, b.Right - p.Left));
                        Break(p, 0, first, 1, 0, 0, p.Left, p.Top);
                        Break(p, last, p.Width, 1, 0, 0, p.Left, p.Top);
                        p.FromLeft = b.Left;
                    }
                    stale.Add(p.MoveTo(b.Left, b.Top, b.Width));
                }
            }
            windows = now;
        }

        /// <summary>
        /// Tells the scene where the desktop icons are now. The snow on one that has gone drops.
        /// Windows moves icons in one jump, which some of the snow survives.
        /// </summary>
        public void SetIcons(IEnumerable<DesktopIcon> now)
        {
            var places = new Dictionary<IntPtr, Rectangle>();
            if (opt.KeepSnow && opt.SnowOnIcons)
                foreach (DesktopIcon icon in now)
                {
                    // Most pictures leave some room at the edges. What is too low is behind the picture.
                    Rectangle r = icon.Picture;
                    int inset = r.Width / 8;
                    if (r.Width - 2 * inset >= 8 && front.Area.Contains(r.Left + r.Width / 2, r.Top + r.Height / 2))
                        places[icon.Id] = new Rectangle(r.Left + inset, r.Top + r.Height / 8, r.Width - 2 * inset, r.Height);
                }
            var lost = new List<Pile>();
            foreach (Pile p in piles)
            {
                if (!p.IsIcon) continue;
                Rectangle r;
                if (!places.TryGetValue(p.Window, out r) || r.Width != p.Width) { lost.Add(p); continue; }
                places.Remove(p.Window);
                if (p.Left == r.Left && p.Top == r.Top) continue;
                float[] kept = p.Take(0, p.Width, 0.5);
                Break(p, 0, p.Width, 1, 0, 0, p.Left, p.Top);
                stale.Add(p.MoveTo(r.Left, r.Top, r.Width));
                p.Height = kept;
            }
            foreach (Pile p in lost)
            {
                // Still there, but it goes by another name since the file has changed.
                IntPtr same = places.Where(i => i.Value.Left == p.Left && i.Value.Top == p.Top && i.Value.Width == p.Width).Select(i => i.Key).FirstOrDefault();
                if (same != IntPtr.Zero) { p.Window = same; places.Remove(same); continue; }
                Break(p, 0, p.Width, 1, 0, 0, p.Left, p.Top);
                stale.Add(p.Bounds);
                piles.Remove(p);
            }
            foreach (var place in places)
            {
                Rectangle r = place.Value;
                piles.Add(new Pile(place.Key, r.Left, r.Top, r.Width, r.Height * 0.24, scale, r.Left * 7 + r.Top, true));
            }
        }

        void Break(Pile p, int from, int to, double share, double vx, double vy, int left, int top)
        {
            double most = 1100 * scale;
            Falling.Break(p, from, to, share, Math.Max(-most, Math.Min(most, vx)), Math.Max(-most, Math.Min(most, vy)), left, top, (x, y) => IsHidden(p.Window, x, y));
        }

        /// <summary>
        /// While Windows shows the desktop through all windows for a moment, their snow is not
        /// drawn and nothing lands on it.
        /// </summary>
        public bool WindowsAside
        {
            get { return aside; }
            set
            {
                if (aside == value) return;
                aside = value;
                foreach (Pile p in piles) if (p.IsWindow) stale.Add(p.Bounds);
            }
        }
        bool aside;

        // True if a window further up hides this place on the edge of another one.
        bool IsHidden(IntPtr window, int x, int y)
        {
            if (aside) return false;
            foreach (AppWindow w in windows)
            {
                if (w.Handle == window) return false;
                if (w.Bounds.Contains(x, y)) return true;
            }
            return false;
        }

        /// <summary>
        /// Snow is slow to follow its window. If the two get too far apart in speed, some of it
        /// breaks off and goes on as before, so it stays behind a window that starts to move and
        /// flies on from one that stops.
        /// </summary>
        void Shake(Pile p, double dt)
        {
            double most = 3000 * scale, x = (p.Left - p.FromLeft) / dt, y = (p.Top - p.FromTop) / dt;
            if (Math.Abs(p.Left - p.FromLeft) + Math.Abs(p.Top - p.FromTop) > 250 * scale)
            {
                // Snapped to another place, which leaves the snow hanging in the air.
                Break(p, 0, p.Width, 0.65, 0, 0, p.FromLeft, p.FromTop);
                x = y = 0;
            }
            // Windows move in small jumps that do not match our steps.
            double even = Math.Min(1, dt / 0.04);
            p.PushX += (Math.Max(-most, Math.Min(most, x)) - p.PushX) * even;
            p.PushY += (Math.Max(-most, Math.Min(most, y)) - p.PushY) * even;
            double dx = p.PushX - p.Vx, dy = p.PushY - p.Vy;
            // Pulling the window away downwards takes the least, pushing it up under the snow the most.
            double jolt = Math.Max(Math.Abs(dx) - 500 * scale, Math.Max((dy - 350 * scale) * 1.5, (-dy - 1500 * scale) * 0.5)) / (3500 * scale);
            if (jolt > 0)
            {
                bool starts = Math.Abs(p.PushX) + Math.Abs(p.PushY) > Math.Abs(p.Vx) + Math.Abs(p.Vy);
                Break(p, 0, p.Width, Math.Min(0.5, jolt * dt * 30), p.Vx, p.Vy, starts ? p.FromLeft : p.Left, starts ? p.FromTop : p.Top);
            }
            double follow = Math.Min(1, dt / 0.1);
            p.Vx += dx * follow;
            p.Vy += dy * follow;
            p.FromLeft = p.Left;
            p.FromTop = p.Top;

            // Even at a steady pace some powder blows off.
            double speed = Math.Sqrt(p.PushX * p.PushX + p.PushY * p.PushY) / scale;
            int from = Math.Max(0, p.Left), to = Math.Min(front.Width, p.Left + p.Width);
            if (speed < 60 || to <= from) return;
            for (double due = Math.Min(3, speed / 1000 * 70 * dt); due > 0; due--)
            {
                if (due < 1 && rnd.NextDouble() > due) break;
                int at = rnd.Next(from, to);
                if (IsHidden(p.Window, at, p.Top - 2) || !p.Scrape(at, 7 * scale * scale)) continue;
                Falling.Dust(at, p.SurfaceAt(at) - 2 * scale, p.Vx * 0.6, Math.Min(0, p.Vy * 0.4) - Between(10, 70) * scale, 7 * scale * scale, p.Window);
            }
        }

        // Maximized windows have no visible top edge to collect snow on.
        bool CanHoldSnow(Rectangle b)
        {
            return b.Width >= 60 * scale && b.Top > 6 * scale && b.Top < front.Height && b.Right > 0 && b.Left < front.Width;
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
            f.Vx = WindAt(f.X);
            f.Vy = 0;
        }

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
                double follow = Math.Min(1, dt * (2.5 - 0.25 * f.Size));
                f.Vx += (WindAt(f.X) - f.Vx) * follow;
                f.Vy -= f.Vy * follow;
                double y0 = f.Y;
                f.X += (f.Vx + Math.Cos(f.Phase) * f.Sway) * speed * dt;
                f.Y += (f.Fall + f.Vy) * speed * dt;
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
        }

        /// <summary>Moves the snow that comes off windows. It is faster than the rest, and so needs more steps.</summary>
        public void StepFalling(double dt)
        {
            if (dt <= 0) return;
            foreach (Pile p in piles) if (p.IsWindow) Shake(p, dt);
            Falling.Step(dt, WindAt);
        }

        /// <summary>Takes the present state for granted, after a time without steps.</summary>
        public void Calm()
        {
            foreach (Pile p in piles)
            {
                p.FromLeft = p.Left;
                p.FromTop = p.Top;
                p.PushX = p.PushY = p.Vx = p.Vy = 0;
            }
            if (Falling.Active) Falling.Finish(ground);
        }

        // What falling snow lands on: the ground, or the edge of a window that can be seen.
        Pile Catch(double x, double y0, double y1, IntPtr except)
        {
            if (!opt.KeepSnow || y1 <= y0) return null;
            int column = (int)x;
            foreach (Pile p in piles)
            {
                if (aside && p.IsWindow) continue;
                if (column < p.Left || column >= p.Left + p.Width || (p.IsGround ? opt.ScreenDepth == 0 : p.Window == except)) continue;
                float surface = p.SurfaceAt(column);
                if (y0 > surface || y1 <= surface) continue;
                if (p.IsGround || (!IsHidden(p.Window, column, p.Top - 2) && rnd.NextDouble() < 0.85)) return p;
            }
            return null;
        }

        bool Lands(Flake f, double y0)
        {
            if (!opt.KeepSnow) return false;
            int x = (int)f.X;
            foreach (Pile p in piles)
            {
                if (aside && p.IsWindow) continue;
                if (x < p.Left || x >= p.Left + p.Width) continue;
                if (p.IsGround && opt.ScreenDepth == 0) continue;
                float surface = p.SurfaceAt(x);
                if (y0 > surface || f.Y <= surface) continue;
                if (!p.IsGround && (rnd.NextDouble() > LandOnWindow || IsHidden(p.Window, x, p.Top - 2))) continue;
                double d = Art.FlakeDiameter(f.Size, scale);
                p.Deposit(x, d * d * 0.9, 0);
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
            double wind = WindAt(front.Width / 2);
            // Strong wind takes some snow with it.
            if (Math.Abs(wind) < 110 * scale || piles.Count == 0) return;
            double chance = Math.Abs(wind) / scale / 330 * 25 * dt;
            for (; chance > 0; chance--)
            {
                if (rnd.NextDouble() > chance) continue;
                Pile p = piles[rnd.Next(piles.Count)];
                if (aside && p.IsWindow) continue;
                if (p.IsIcon && rnd.NextDouble() < 0.8) continue;       // there is so little of it
                int from = Math.Max(0, p.Left), to = Math.Min(front.Width, p.Left + p.Width);
                if (to <= from) continue;
                int x = rnd.Next(from, to);
                if (!p.Scrape(x, 8 * scale * scale)) continue;
                AddExtra(x, p.SurfaceAt(x) - 4 * scale, wind / scale);
                flakes[flakes.Count - 1].Fall *= 0.4;
            }
        }

        /// <summary>
        /// The mouse pointer stirs the air on its way. Flakes nearby go along for a moment and
        /// get out of its way, and it takes some powder off the snow that it passes.
        /// </summary>
        public void Stir(double x0, double y0, double x1, double y1, double seconds)
        {
            double reach = 75 * scale, dx = x1 - x0, dy = y1 - y0, length = Math.Sqrt(dx * dx + dy * dy), pace = length / seconds;
            if (pace < 40 * scale || Math.Max(x0, x1) < -reach || Math.Min(x0, x1) > front.Width + reach ||
                Math.Max(y0, y1) < -reach || Math.Min(y0, y1) > front.Height + reach) return;
            // Gentler on what is in the air than on the powder that it takes off lying snow.
            double push = Math.Min(pace, 2200 * scale) * 0.3, air = push * 0.5, wide = reach * 0.8, most = 1 - Math.Exp(-2 * length / reach);
            dx /= length;
            dy /= length;
            Avalanche.Draught at = (double x, double y, out double vx, out double vy) =>
            {
                double along = Math.Max(0, Math.Min(length, (x - x0) * dx + (y - y0) * dy));
                double ox = x - x0 - along * dx, oy = y - y0 - along * dy, away = Math.Sqrt(ox * ox + oy * oy);
                vx = vy = 0;
                if (away >= wide) return 0;
                double aside = away < 1 ? 0 : 0.35 / away;
                vx = air * (dx + ox * aside);
                vy = air * (dy + oy * aside);
                return (1 - away * away / (wide * wide)) * most;
            };
            foreach (Flake f in flakes)
            {
                double vx, vy, part = at(f.X, f.Y, out vx, out vy);
                if (part == 0) continue;
                f.Vx += (vx - f.Vx) * part;
                f.Vy += (vy - f.Vy) * part;
            }
            if (Falling.Active) Falling.Stir(at);

            foreach (Pile p in piles)
            {
                if (aside && p.IsWindow) continue;
                // While it drags a window, it does not move past the snow on it.
                double rx = dx * pace - p.PushX, ry = dy * pace - p.PushY, past = Math.Sqrt(rx * rx + ry * ry) / scale;
                if (past < 500) continue;
                for (double due = Math.Min(3, past / 1000 * 40 * seconds); due > 0; due--)
                {
                    if (due < 1 && rnd.NextDouble() > due) break;
                    double way = rnd.NextDouble() * length;
                    int x = (int)(x0 + way * dx);
                    if (x < Math.Max(0, p.Left) || x >= Math.Min(front.Width, p.Left + p.Width)) continue;
                    double y = p.SurfaceAt(x);
                    if (Math.Abs(y0 + way * dy - y) > reach * 0.5 || IsHidden(p.Window, x, p.Top - 2) || extras >= MaxExtra || !p.Scrape(x, 7 * scale * scale)) continue;
                    AddExtra(x, y - 4 * scale, push * dx * 0.6 / scale);
                    Flake f = flakes[flakes.Count - 1];
                    f.Fall *= 0.5;
                    f.Vy = -Between(30, 110) * scale;
                }
            }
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
                    if (!(aside && p.IsWindow) && p.Bounds.IntersectsWith(r)) p.Draw(still, r, opt.SnowColor);
            }

            Rectangle changed = Rectangle.Empty;
            foreach (Rectangle r in drawn.Concat(stale))
            {
                front.CopyFrom(still, r);
                changed = Union(changed, r);
            }
            drawn.Clear();
            stale.Clear();

            // Behind the lying snow and the trees. The flakes come later, so they are in front of him too.
            if (sky.SantaFlying)
            {
                Sprite s = Santa[sky.SantaFrame];
                var at = new Rectangle((int)(sky.SantaX - origin.X - s.Width / 2.0), (int)(sky.SantaY - origin.Y - s.Height / 2.0), s.Width, s.Height);
                if (at.IntersectsWith(front.Area)) Put(s, at.X, at.Y, sky.SantaGoesLeft, true);
            }
            foreach (Flake f in flakes)
            {
                Sprite[] set = flakeSprites[f.Size];
                double x = f.X - set[0].Width / 2.0, y = f.Y - set[0].Height / 2.0;
                int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
                if (iy + set[0].Height < 0) continue;
                int phase = (int)((y - iy) * Art.Phases) * Art.Phases + (int)((x - ix) * Art.Phases);
                Put(set[phase], ix, iy);
            }
            if (!FallsInFront && Falling.Active)
            {
                Falling.Draw(graphics ?? (graphics = makeGraphics()), drawn);
                graphics.Flush(System.Drawing.Drawing2D.FlushIntention.Sync);
            }
            foreach (Rectangle r in drawn) changed = Union(changed, r);
            changed.Intersect(front.Area);
            return changed;
        }

        void Put(Sprite s, int x, int y, bool mirror = false, bool under = false)
        {
            front.Draw(s, x, y, front.Area, mirror, under);
            drawn.Add(new Rectangle(x, y, s.Width, s.Height));
        }

        static Rectangle Union(Rectangle a, Rectangle b) { return a.IsEmpty ? b : Rectangle.Union(a, b); }
    }
}
