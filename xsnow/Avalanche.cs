// Copyright (c) 2026 Carsten Friedrich
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WindoX11Toys.XSnow
{
    /// <summary>
    /// Snow that has come loose from a window: clumps, which tumble and crumble, grains, and puffs
    /// of powder. Volumes are areas in the picture, in pixels, and none gets lost on the way.
    /// </summary>
    internal sealed class Avalanche
    {
        class Grain
        {
            public double X, Y, Vx, Vy, Radius, Age;
            public IntPtr Source;            // the window it comes from, which it does not land on at first
        }

        sealed class Clump : Grain
        {
            public double Volume, Angle, Spin, CrumbleIn, TrailIn;
            public double HoldsFor;          // seconds until it lets go
            public PointF[] Shape;           // around its middle
        }

        sealed class Puff { public double X, Y, Vx, Vy, Radius, Age, Life; }

        /// <summary>Finds what something lands on that falls from one height to another, or null.</summary>
        public delegate Pile Catcher(double x, double from, double to, IntPtr except);

        /// <summary>The speed of the air at a place, and how much it takes light things along, up to 1.</summary>
        public delegate double Draught(double x, double y, out double vx, out double vy);

        const int MostClumps = 220, MostGrains = 450, MostPuffs = 120;
        const double Gravity = 1500;         // pixels per second per second
        const double Clear = 0.2;            // seconds until it can land on the window it comes from

        readonly double scale;
        readonly Random rnd;
        readonly Catcher find;
        readonly Size area;
        readonly List<Clump> clumps = new List<Clump>();
        readonly List<Grain> grains = new List<Grain>();
        readonly List<Puff> puffs = new List<Puff>();
        readonly Color light, shade;
        static readonly Color Rim = Color.FromArgb(125, 70, 92, 135);       // shows it in front of a white window

        public Avalanche(Size area, double scale, Color snow, Random rnd, Catcher find)
        {
            this.area = area;
            this.scale = scale;
            this.rnd = rnd;
            this.find = find;
            light = snow;
            shade = Color.FromArgb((int)(snow.R * 0.80), (int)(snow.G * 0.87), (int)(snow.B * 0.96));
        }

        public bool Active { get { return clumps.Count + grains.Count + puffs.Count > 0; } }
        public int Count { get { return clumps.Count + grains.Count; } }
        /// <summary>Of all the snow in the air.</summary>
        public double Volume
        {
            get
            {
                double v = 0;
                foreach (Clump c in clumps) v += c.Volume;
                foreach (Grain g in grains) v += Math.PI * g.Radius * g.Radius;
                return v;
            }
        }

        double Between(double lo, double hi) { return lo + rnd.NextDouble() * (hi - lo); }

        // ---- Breaking off -------------------------------------------------------------------

        /// <summary>Breaks snow off a pile, in pieces that look just like it at first.</summary>
        /// <param name="from">The first column, counted from the left end of the pile.</param>
        /// <param name="share">How much of the snow, up to 1 for all of it.</param>
        /// <param name="left">Where the pile is, or was when the snow came loose.</param>
        /// <param name="isHidden">Tells whether another window hides a place. No clumps come from there.</param>
        public void Break(Pile p, int from, int to, double share, double vx, double vy, int left, int top, Func<int, int, bool> isHidden)
        {
            from = Math.Max(from, -left);
            to = Math.Min(to, area.Width - left);
            for (int i = from; i < to; )
            {
                int end = Math.Min(to, i + Math.Max(3, (int)(Between(13, 36) * scale)));
                if (to - end < 6 * scale) end = to;
                if (share >= 1 || rnd.NextDouble() < share * 1.4)
                {
                    double take = share >= 1 ? 1 : Between(0.5, 0.95);
                    float[] slab = p.Take(i, end, take);
                    double volume = 0, rest = 0;
                    foreach (float h in slab) volume += h;
                    for (int k = i; k < end; k++) rest += p.Height[k];
                    if (!isHidden(left + (i + end) / 2, top - 2)) Release(slab, volume, left + i, top - rest / (end - i), vx, vy, p.Window);
                }
                i = end;
            }
        }

        void Release(float[] slab, double volume, double x, double bottom, double vx, double vy, IntPtr source)
        {
            if (volume < 0.5) return;
            int n = slab.Length;
            vx += Between(-22, 22) * scale;
            vy += Between(-10, 60) * scale;
            if (volume < 14 * scale * scale || clumps.Count >= MostClumps)
            {
                Scatter(volume, 4, () => x + rnd.NextDouble() * n, () => bottom - rnd.NextDouble() * volume / n, vx, vy, 25, source);
                return;
            }
            double middle = volume / n / 2;
            const int Points = 5;
            var shape = new List<PointF>();
            for (int k = 0; k < Points; k++)          // the surface from left to right, then back along the bottom
            {
                double at = (double)k / (Points - 1);
                shape.Add(new PointF((float)((at - 0.5) * n), (float)(middle - Math.Max(slab[(int)(at * (n - 1))], 0.6 * volume / n))));
            }
            for (int k = Points - 1; k >= 0; k -= 2)
                shape.Add(new PointF((float)(((double)k / (Points - 1) - 0.5) * n * 0.92), (float)(middle + (k == 2 ? 0.1 : -0.12) * volume / n)));
            Add(new Clump { X = x + n / 2.0, Y = bottom - middle, Vx = vx, Vy = vy, Volume = volume, Shape = shape.ToArray(), Source = source,
                HoldsFor = vx * vx + vy * vy < 14400 * scale * scale ? 0.16 * rnd.NextDouble() * rnd.NextDouble() : 0 }, 1);
        }

        void Add(Clump c, double lively)
        {
            c.Radius = Math.Sqrt(c.Volume / Math.PI);
            c.Spin = Between(-3.2, 3.2) * lively;
            c.CrumbleIn = Between(0.12, 0.7);
            c.TrailIn = Between(0, 0.2);
            clumps.Add(c);
        }

        /// <summary>A few loose grains, for example off a window that moves.</summary>
        public void Dust(double x, double y, double vx, double vy, double volume, IntPtr source)
        {
            Scatter(volume, 3, () => x + Between(-3, 3) * scale, () => y, vx, vy, 20, source);
        }

        void Scatter(double volume, int most, Func<double> x, Func<double> y, double vx, double vy, double spread, IntPtr source)
        {
            double each = Math.PI * 1.7 * 1.7 * scale * scale;
            int n = Math.Max(1, Math.Min(most, (int)Math.Round(volume / each)));
            for (int i = 0; i < n; i++)
                grains.Add(new Grain { X = x(), Y = y(), Vx = vx + Between(-spread, spread) * scale, Vy = vy + Between(-spread, spread) * scale,
                    Radius = Math.Sqrt(volume / n / Math.PI), Source = source });
        }

        void Powder(double x, double y, double vx, double vy, double radius)
        {
            if (puffs.Count < MostPuffs)
                puffs.Add(new Puff { X = x, Y = y, Vx = vx, Vy = vy, Radius = radius, Life = Between(0.35, 0.8) });
        }

        PointF[] Lump(double radius)
        {
            var p = new PointF[7];
            for (int i = 0; i < p.Length; i++)
            {
                double a = (i + Between(-0.25, 0.25)) * 2 * Math.PI / p.Length, r = radius * Between(0.8, 1.2);
                p[i] = new PointF((float)(Math.Cos(a) * r), (float)(Math.Sin(a) * r));
            }
            return p;
        }

        // ---- Falling ------------------------------------------------------------------------

        public void Step(double dt, Func<double, double> wind)
        {
            for (int i = clumps.Count - 1; i >= 0; i--)
            {
                Clump c = clumps[i];
                if ((c.HoldsFor -= dt) > 0) continue;
                double y0 = c.Y;
                Fall(c, dt, wind(c.X));
                c.Angle += c.Spin * dt;
                if (IsGone(c)) { clumps.RemoveAt(i); continue; }
                double under = Math.Min(c.Radius, 5 * scale);
                Pile p = find(c.X, y0 + under, c.Y + under, c.Age < Clear ? c.Source : IntPtr.Zero);
                if (p != null || c.Y >= area.Height)
                {
                    clumps.RemoveAt(i);
                    Burst(c, p);
                    continue;
                }
                if ((c.TrailIn -= dt) <= 0) Shed(c);
                if ((c.CrumbleIn -= dt) <= 0 && c.Volume > 110 * scale * scale && clumps.Count < MostClumps)
                {
                    clumps.RemoveAt(i);
                    Crumble(c);
                }
            }
            for (int i = grains.Count - 1; i >= 0; i--)
            {
                Grain g = grains[i];
                double y0 = g.Y;
                Fall(g, dt, wind(g.X));
                Pile p = IsGone(g) ? null : find(g.X, y0, g.Y, g.Age < Clear ? g.Source : IntPtr.Zero);
                if (p != null) p.Deposit((int)g.X, Math.PI * g.Radius * g.Radius, 0);
                if (p != null || IsGone(g) || g.Y >= area.Height) grains.RemoveAt(i);
            }
            for (int i = puffs.Count - 1; i >= 0; i--)
            {
                Puff u = puffs[i];
                u.Age += dt;
                double slow = Math.Min(1, dt * 5);
                u.Vx += (wind(u.X) * 0.6 - u.Vx) * slow;
                u.Vy += (12 * scale - u.Vy) * slow;
                u.X += u.Vx * dt;
                u.Y += u.Vy * dt;
                u.Radius += 16 * scale * dt;
                if (u.Age >= u.Life) puffs.RemoveAt(i);
            }
        }

        /// <summary>Takes powder and grains along. Clumps are too heavy.</summary>
        public void Stir(Draught at)
        {
            double vx, vy;
            foreach (Puff u in puffs)
            {
                double part = at(u.X, u.Y, out vx, out vy);
                u.Vx += (vx - u.Vx) * part;
                u.Vy += (vy - u.Vy) * part;
            }
            foreach (Grain g in grains)
            {
                double part = at(g.X, g.Y, out vx, out vy) * 0.5;
                g.Vx += (vx - g.Vx) * part;
                g.Vy += (vy - g.Vy) * part;
            }
        }

        // Air resistance grows with the square of the speed, and matters more for small pieces.
        void Fall(Grain g, double dt, double wind)
        {
            double fastest = (180 + 70 * Math.Min(12, g.Radius / scale)) * scale, k = Gravity * scale / (fastest * fastest);
            double rx = g.Vx - wind, speed = Math.Sqrt(rx * rx + g.Vy * g.Vy), slow = 1 / (1 + k * speed * dt);
            g.Vx = wind + rx * slow;
            g.Vy = (g.Vy + Gravity * scale * dt) * slow;
            g.X += g.Vx * dt;
            g.Y += g.Vy * dt;
            g.Age += dt;
        }

        bool IsGone(Grain g) { return g.X < 0 || g.X >= area.Width; }

        // Loses a little on the way.
        void Shed(Clump c)
        {
            c.TrailIn = Between(0.05, 0.2) * (1 + clumps.Count / 40.0);
            if (grains.Count >= MostGrains) return;
            double part = Math.Min(c.Volume * 0.06, 9 * scale * scale);
            c.Volume -= part;
            double x = c.X + Between(-0.8, 0.8) * c.Radius, y = c.Y - c.Radius * 0.5;
            Scatter(part, 1, () => x, () => y, c.Vx * 0.7, c.Vy * 0.6, 35, c.Source);
            if (rnd.Next(3) == 0) Powder(x, y, c.Vx * 0.5, c.Vy * 0.4, 3 * scale);
        }

        void Crumble(Clump c)
        {
            double share = Between(0.35, 0.65), apart = Between(25, 70) * scale;
            for (int i = 0; i < 2; i++)
            {
                double volume = c.Volume * (i == 0 ? share : 1 - share), r = Math.Sqrt(volume / Math.PI), side = i == 0 ? -1 : 1;
                double dx = side * r * 0.8 * Math.Cos(c.Angle), dy = side * r * 0.8 * Math.Sin(c.Angle);
                Add(new Clump { X = c.X + dx, Y = c.Y + dy, Vx = c.Vx + side * apart, Vy = c.Vy + Between(-25, 25) * scale, Volume = volume,
                    Shape = Lump(r), Source = c.Source, Age = c.Age }, 1.6);
            }
            Powder(c.X, c.Y, c.Vx * 0.6, c.Vy * 0.5, c.Radius * 0.8);
        }

        void Burst(Clump c, Pile p)
        {
            double y = p != null ? p.SurfaceAt((int)c.X) : area.Height, hit = Math.Min(1, c.Vy / (700 * scale));
            IntPtr on = p == null ? IntPtr.Zero : p.Window;
            double loose = p == null ? 0 : c.Volume * 0.22 * hit;
            // Some of it jumps up again.
            if (c.Volume > 170 * scale * scale && loose > 0 && clumps.Count < MostClumps)
                for (int side = -1; side <= 1; side += 2)
                {
                    double v = c.Volume * 0.1;
                    c.Volume -= v;
                    Add(new Clump { X = c.X + side * c.Radius * 0.6, Y = y - 4 * scale, Vx = c.Vx * 0.35 + side * Between(50, 150) * scale,
                        Vy = -Between(90, 230) * scale * hit, Volume = v, Shape = Lump(Math.Sqrt(v / Math.PI)), Source = on }, 2.5);
                }
            for (int i = 0; i < 6 && loose > 0 && grains.Count < MostGrains; i++)
            {
                double x = c.X + Between(-0.8, 0.8) * c.Radius;
                Scatter(loose / 6, 1, () => x, () => y - 2 * scale, c.Vx * 0.3 + Between(-130, 130) * scale, -Between(60, 260) * scale * hit, 10, on);
                c.Volume -= loose / 6;
            }
            for (int side = -1; side <= 1; side++)
                Powder(c.X + side * c.Radius * 0.7, y - c.Radius * 0.3, side * Between(30, 80) * scale + c.Vx * 0.2, -Between(10, 45) * scale, c.Radius * 0.7);
            if (p != null) p.Deposit((int)c.X, c.Volume, 2.2 * Math.Sqrt(c.Volume));
        }

        /// <summary>Puts all of it on the ground at once.</summary>
        public void Finish(Pile ground)
        {
            foreach (Clump c in clumps) if (!IsGone(c)) ground.Deposit((int)c.X, c.Volume, 2.2 * Math.Sqrt(c.Volume));
            foreach (Grain g in grains) if (!IsGone(g)) ground.Deposit((int)g.X, Math.PI * g.Radius * g.Radius, 0);
            clumps.Clear();
            grains.Clear();
            puffs.Clear();
        }

        // ---- Drawing ------------------------------------------------------------------------

        /// <summary>Draws all of it and adds the areas where to the list.</summary>
        public void Draw(Graphics g, List<Rectangle> drawn)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            using (var bright = new SolidBrush(light))
            using (var dark = new SolidBrush(shade))
            using (var middle = new SolidBrush(Color.FromArgb((light.R * 2 + shade.R) / 3, (light.G * 2 + shade.G) / 3, (light.B * 2 + shade.B) / 3)))
            using (var rim = new Pen(Rim, (float)Math.Max(1, scale)))
            {
                foreach (Puff u in puffs)
                    using (var mist = new SolidBrush(Color.FromArgb((int)(50 * (1 - u.Age / u.Life)), light)))
                        for (int i = 0; i < 4; i++)
                        {
                            float r = (float)(u.Radius * (1 - 0.21 * i));
                            g.FillEllipse(mist, (float)u.X - r, (float)u.Y - r, 2 * r, 2 * r);
                            if (i == 0) Note(drawn, u.X, u.Y, r);
                        }
                foreach (Grain q in grains)
                {
                    Bitmap b = PictureOf(q);
                    int x = (int)Math.Round(q.X) - b.Width / 2, y = (int)Math.Round(q.Y) - b.Height / 2;
                    g.DrawImage(b, x, y, b.Width, b.Height);
                    drawn.Add(new Rectangle(x, y, b.Width, b.Height));
                }
                foreach (Clump c in clumps)
                {
                    double size;
                    PointF[] outside = Placed(c, 1, 0, out size), inside = Placed(c, 0.8, -0.12 * c.Radius, out size), top = Placed(c, 0.5, -0.2 * c.Radius, out size);
                    Placed(c, 1, 0, out size);
                    g.DrawClosedCurve(rim, outside, 0.5f, FillMode.Winding);
                    g.FillClosedCurve(dark, outside, FillMode.Winding, 0.5f);
                    g.FillClosedCurve(middle, inside, FillMode.Winding, 0.5f);        // lit from above
                    g.FillClosedCurve(bright, top, FillMode.Winding, 0.5f);
                    Note(drawn, c.X, c.Y, size * 1.15);
                }
            }
        }

        readonly Dictionary<int, Bitmap> pictures = new Dictionary<int, Bitmap>();

        // There can be hundreds of grains, so each size is painted only once.
        Bitmap PictureOf(Grain q)
        {
            int size = (int)Math.Round(2 * Math.Max(0.8 * scale, q.Radius));      // in half pixels
            Bitmap b;
            if (pictures.TryGetValue(size, out b)) return b;
            float r = size / 2f, middle = (float)Math.Ceiling(r + 2 * scale);
            pictures[size] = b = new Bitmap(2 * (int)middle, 2 * (int)middle, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(b))
            using (var bright = new SolidBrush(light))
            using (var rim = new Pen(Rim, (float)Math.Max(1, scale)))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.DrawEllipse(rim, middle - r, middle - r, 2 * r, 2 * r);
                g.FillEllipse(bright, middle - r, middle - r, 2 * r, 2 * r);
            }
            return b;
        }

        static PointF[] Placed(Clump c, double by, double down, out double size)
        {
            double cos = Math.Cos(c.Angle) * by, sin = Math.Sin(c.Angle) * by, most = 0;
            PointF[] p = Array.ConvertAll(c.Shape, q =>
            {
                most = Math.Max(most, q.X * q.X + q.Y * q.Y);
                return new PointF((float)(c.X + q.X * cos - q.Y * sin), (float)(c.Y + down + q.X * sin + q.Y * cos));
            });
            size = Math.Sqrt(most);
            return p;
        }

        void Note(List<Rectangle> drawn, double x, double y, double r)
        {
            r += 2 * scale + 1;
            drawn.Add(Rectangle.FromLTRB((int)Math.Floor(x - r), (int)Math.Floor(y - r), (int)Math.Ceiling(x + r), (int)Math.Ceiling(y + r)));
        }
    }
}
