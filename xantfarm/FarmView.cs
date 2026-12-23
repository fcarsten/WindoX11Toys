using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WindoX11Toys.XAntFarm
{
    /// <summary>Draws a farm and its ants on the lower part of a screen.</summary>
    internal sealed class FarmView : ScreenLayer
    {
        const int Angles = 32, Paces = 4;

        public readonly Farm Farm;
        public readonly List<Ant> Ants = new List<Ant>();
        public readonly int CellSize;

        readonly Options opt;
        readonly Dictionary<int, Sprite> sprites = new Dictionary<int, Sprite>();
        readonly List<Rectangle> drawn = new List<Rectangle>();

        /// <summary>The size of a cell in pixels.</summary>
        public static int CellOf(Options opt, uint dpi) { return Math.Max(2, (int)Math.Round(4 * opt.Size * dpi / 96)); }

        public static Size GridOf(Options opt, Rectangle floor, uint dpi)
        {
            int c = CellOf(opt, dpi);
            int soil = Math.Max(20, floor.Height * opt.Soil / 100 / c);
            return new Size(Math.Max(40, (floor.Width + c - 1) / c), Math.Max(Farm.Headroom + 20, Math.Min(soil + Farm.Headroom, floor.Height / c)));
        }

        static Rectangle AreaOf(Rectangle floor, Farm farm, int cell)
        {
            int h = Math.Min(farm.Height * cell, floor.Height);
            return new Rectangle(floor.X, floor.Bottom - h, floor.Width, h);
        }

        public FarmView(Options opt, Rectangle floor, uint dpi, Farm farm, SurfaceMaker make)
            : base("xantfarm", floor, AreaOf(floor, farm, CellOf(opt, dpi)), dpi, make)
        {
            this.opt = opt;
            Farm = farm;
            CellSize = CellOf(opt, dpi);
            Paint(Back.Area);
            farm.Changed = Rectangle.Empty;
            Front.CopyFrom(Back, Back.Area);
            Layer.Present(Back.Area);
        }

        /// <summary>Brings the layer up to date.</summary>
        public void Render(double passed)
        {
            Rectangle dirty = Rectangle.Empty;
            if (!Farm.Changed.IsEmpty)
            {
                Rectangle r = Farm.Changed;
                Farm.Changed = Rectangle.Empty;
                // A cell also shapes the edges of the ones around it.
                r = new Rectangle((r.X - 1) * CellSize, (r.Y - 1) * CellSize, (r.Width + 2) * CellSize, (r.Height + 2) * CellSize);
                r.Intersect(Back.Area);
                Paint(r);
                Front.CopyFrom(Back, r);
                dirty = r;
            }
            foreach (Rectangle r in drawn) { Front.CopyFrom(Back, r); dirty = Join(dirty, r); }
            drawn.Clear();
            foreach (Ant a in Ants)
            {
                Sprite s = Pose(a, passed);
                var r = new Rectangle((int)Math.Round((a.X + 0.5) * CellSize) - s.Width / 2,
                    (int)Math.Round((a.Y + 0.5) * CellSize) - s.Height / 2, s.Width, s.Height);
                Front.Draw(s, r.X, r.Y, Front.Area);
                drawn.Add(r);
                dirty = Join(dirty, r);
            }
            if (!dirty.IsEmpty) Layer.Present(dirty);
        }

        static Rectangle Join(Rectangle a, Rectangle b) { return a.IsEmpty ? b : Rectangle.Union(a, b); }

        // ---- Ants -------------------------------------------------------------------------

        Sprite Pose(Ant a, double passed)
        {
            if (a.Moving) a.Walked += passed * opt.Cycles * (a.Panicking ? 1.6 : 0.8);
            else if (a.Biting) a.Walked += passed * 5;

            // The feet go on the side where the ground is.
            int x = (int)Math.Round(a.X), y = (int)Math.Round(a.Y);
            double gx = 0, gy = 0;
            for (int dy = -2; dy <= 2; dy++)
                for (int dx = -2; dx <= 2; dx++)
                    if ((dx != 0 || dy != 0) && Farm.IsSolid(x + dx, y + dy))
                    {
                        double w = 1.0 / (dx * dx + dy * dy);
                        gx += dx * w;
                        gy += dy * w;
                    }
            double heading = a.Heading;
            if (gx * gx + gy * gy > 1)
            {
                // Along the ground, in the direction it is going or else the one it is facing.
                double along = Math.Atan2(-gx, gy), sense = Math.Cos(along - heading);
                if (Math.Abs(sense) < 0.3) sense = Math.Cos(along - a.Angle);
                heading = sense < 0 ? along + Math.PI : along;
            }
            a.Angle += Math.IEEERemainder(heading - a.Angle, 2 * Math.PI) * Math.Min(1, passed * 12);
            double feet = gy * Math.Cos(a.Angle) - gx * Math.Sin(a.Angle);
            if (Math.Abs(feet) > 0.4) a.Flipped = feet < 0;

            int angle = (int)Math.Round(a.Angle / (2 * Math.PI) * Angles) % Angles;
            if (angle < 0) angle += Angles;
            int pace = (int)a.Walked % Paces;
            int key = ((angle * Paces + pace) * 2 + (a.Flipped ? 1 : 0)) * 2 + (a.Load > 0 ? 1 : 0);
            Sprite s;
            if (!sprites.TryGetValue(key, out s))
            {
                int box = (int)Math.Ceiling(CellSize * 6.0);
                bool flipped = a.Flipped, load = a.Load > 0;
                sprites[key] = s = new Sprite(box, box, g =>
                {
                    g.TranslateTransform(box / 2f, box / 2f);
                    g.RotateTransform(angle * 360f / Angles);
                    g.ScaleTransform(CellSize, flipped ? -CellSize : CellSize);
                    DrawAnt(g, opt.AntColor, load ? opt.SandColor : Color.Empty, pace * Math.PI * 2 / Paces);
                });
            }
            return s;
        }

        // Faces right, with the feet half a unit below the origin.
        static void DrawAnt(Graphics g, Color color, Color load, double phase)
        {
            using (var body = new SolidBrush(color))
            using (var leg = new Pen(color, 0.22f) { LineJoin = LineJoin.Round })
            using (var shine = new SolidBrush(Color.FromArgb(70, 255, 230, 210)))
            {
                for (int i = 0; i < 6; i++)
                {
                    float swing = (float)Math.Sin(phase + (i % 2) * Math.PI) * 0.35f;
                    float hip = -0.25f + (i / 2) * 0.35f, spread = (i / 2 - 1) * 0.75f;
                    g.DrawLines(leg, new[] { new PointF(hip, -0.25f), new PointF(hip + spread * 0.7f + swing * 0.4f, -0.45f),
                        new PointF(hip + spread + swing, 0.6f) });
                }
                g.DrawLines(leg, new[] { new PointF(1.3f, -0.75f), new PointF(1.75f, -1.25f), new PointF(2.2f, -0.95f) });
                g.FillEllipse(body, -2.0f, -0.95f, 1.6f, 1.05f);
                g.FillEllipse(body, -0.6f, -0.65f, 1.3f, 0.6f);
                g.FillEllipse(body, 0.6f, -0.9f, 0.95f, 0.8f);
                g.FillEllipse(shine, -1.7f, -0.85f, 0.8f, 0.35f);
                if (!load.IsEmpty)
                    using (var grain = new SolidBrush(load))
                    using (var rim = new Pen(Color.FromArgb(120, color), 0.12f))
                    {
                        g.FillEllipse(grain, 1.4f, -0.75f, 0.95f, 0.95f);
                        g.DrawEllipse(rim, 1.4f, -0.75f, 0.95f, 0.95f);
                    }
            }
        }

        public static Bitmap Icon(int size, Options opt)
        {
            var bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            using (var disc = new SolidBrush(opt.SandColor))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.FillEllipse(disc, 0, 0, size - 1, size - 1);
                g.TranslateTransform(size * 0.48f, size * 0.58f);
                g.ScaleTransform(size / 5f, size / 5f);
                DrawAnt(g, opt.AntColor, Color.Empty, 1);
            }
            return bmp;
        }

        // ---- Ground -----------------------------------------------------------------------

        // The cells blend into each other, which rounds off the tunnels.
        void Paint(Rectangle r)
        {
            float c = CellSize;
            for (int py = r.Top; py < r.Bottom; py++)
            {
                float fy = (py + 0.5f) / c - 0.5f;
                int y = (int)Math.Floor(fy);
                fy -= y;
                for (int px = r.Left; px < r.Right; px++)
                {
                    float fx = (px + 0.5f) / c - 0.5f;
                    int x = (int)Math.Floor(fx);
                    fx -= x;
                    float dirt = 0, sand = 0, tunnel = 0;
                    for (int i = 0; i < 4; i++)
                    {
                        float w = ((i & 1) == 0 ? 1 - fx : fx) * ((i & 2) == 0 ? 1 - fy : fy);
                        Cell cell = Farm[Math.Max(0, Math.Min(Farm.Width - 1, x + (i & 1))), Math.Max(0, Math.Min(Farm.Height - 1, y + (i >> 1)))];
                        if (cell == Cell.Dirt) dirt += w; else if (cell == Cell.Sand) sand += w; else if (cell == Cell.Tunnel) tunnel += w;
                    }
                    Back.Put(px, py, dirt + sand + tunnel == 0 ? 0 : Shade(px, py, dirt, sand, tunnel));
                }
            }
        }

        uint Shade(int px, int py, float dirt, float sand, float tunnel)
        {
            float solid = dirt + sand, open = 1 - solid, sky = open - tunnel;
            float cover = Sharp(solid);
            float back = open <= 0 ? 1 : Sharp(tunnel / open);
            float alpha = cover + (1 - cover) * back;
            if (alpha <= 0) return 0;

            float grain = Hash(px, py) - 0.5f, unit = CellSize;
            float blot = Smooth(px / (unit * 9), py / (unit * 5)) - 0.5f, lump = Smooth(px / (unit * 1.6f) + 50, py / (unit * 1.3f)) - 0.5f;
            float r = 0, g = 0, b = 0;
            if (cover > 0)
            {
                float s = solid <= 0 ? 0 : Sharp(sand / solid);
                float deep = Math.Max(0, (float)py / Back.Height - 0.3f);
                float light = 1 + grain * 0.14f + blot * 0.22f + lump * 0.16f - deep * 0.3f;
                float pebble = Smooth(px / (unit * 1.1f) + 900, py / (unit * 0.9f) + 300);
                if (pebble > 0.86f) light += 0.1f;
                float sandLight = 1 + grain * 0.32f + lump * 0.12f;
                Add(ref r, ref g, ref b, opt.DirtColor, cover * (1 - s), light);
                Add(ref r, ref g, ref b, opt.SandColor, cover * s, sandLight);
            }
            // A soft shadow along the walls gives the tunnels some depth.
            if (cover < 1) Add(ref r, ref g, ref b, opt.AirColor, (1 - cover) * back, 1 + grain * 0.05f + blot * 0.1f - solid * 0.5f);
            uint a = (uint)(alpha * 255 + 0.5f);
            return a << 24 | Channel(r, a) << 16 | Channel(g, a) << 8 | Channel(b, a);
        }

        static void Add(ref float r, ref float g, ref float b, Color c, float weight, float light)
        {
            r += Math.Min(255, c.R * light) * weight;
            g += Math.Min(255, c.G * light) * weight;
            b += Math.Min(255, c.B * light) * weight;
        }

        static uint Channel(float v, uint alpha) { return (uint)Math.Max(0, Math.Min(alpha, v + 0.5f)); }

        float Sharp(float share) { return Math.Max(0, Math.Min(1, (share - 0.5f) * CellSize * 0.9f + 0.5f)); }

        static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)y * 668265263u;
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }

        static float Smooth(float x, float y)
        {
            int ix = (int)x, iy = (int)y;
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3 - 2 * fx);
            fy = fy * fy * (3 - 2 * fy);
            float a = Hash(ix, iy), b = Hash(ix + 1, iy), c = Hash(ix, iy + 1), d = Hash(ix + 1, iy + 1);
            return (a + (b - a) * fx) * (1 - fy) + (c + (d - c) * fx) * fy;
        }
    }
}
