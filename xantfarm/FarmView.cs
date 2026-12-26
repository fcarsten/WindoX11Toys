using System;
using System.Collections.Generic;
using System.Drawing;

namespace WindoX11Toys.XAntFarm
{
    /// <summary>Draws a farm and its ants on the lower part of a screen.</summary>
    internal sealed class FarmView : ScreenLayer
    {
        public readonly Farm Farm;
        public readonly List<Ant> Ants = new List<Ant>();
        public readonly int CellSize;

        readonly Options opt;
        Look look;
        readonly int dot;                    // the size of a dot in pixels
        readonly Dictionary<int, AntArt> arts = new Dictionary<int, AntArt>();
        readonly Dictionary<int, Sprite> sprites = new Dictionary<int, Sprite>();
        readonly List<Rectangle> drawn = new List<Rectangle>();

        /// <summary>The size of a cell in pixels, so that its dots all come out the same size.</summary>
        public static int CellOf(Options opt, uint dpi) { return Look.Dots * Math.Max(1, (int)Math.Round(4 * opt.Size * dpi / 96 / Look.Dots)); }

        public static Size GridOf(Options opt, Rectangle floor, uint dpi)
        {
            int c = CellOf(opt, dpi);
            int soil = Math.Max(20, floor.Height * opt.Soil / 100 / c);
            return new Size(Math.Max(40, (floor.Width + c - 1) / c), Math.Max(Farm.Headroom + 20, Math.Min(soil + Farm.Headroom, floor.Height / c)));
        }

        /// <summary>The part of the screen that the farm covers.</summary>
        public static Rectangle AreaOf(Rectangle floor, Farm farm, int cell)
        {
            int h = Math.Min(farm.Height * cell, floor.Height);
            return new Rectangle(floor.X, floor.Bottom - h, floor.Width, h);
        }

        public FarmView(Options opt, Rectangle floor, uint dpi, Farm farm, Color[] background, SurfaceMaker make)
            : base("xantfarm", floor, AreaOf(floor, farm, CellOf(opt, dpi)), dpi, make)
        {
            this.opt = opt;
            Farm = farm;
            CellSize = CellOf(opt, dpi);
            dot = CellSize / Look.Dots;
            look = Look.Create(farm, opt, floor.X, background);
            Paint(Back.Area);
            farm.Changed.Clear();
            Front.CopyFrom(Back, Back.Area);
            Layer.Present(Back.Area);
        }

        /// <summary>Changes the colours if they do not go with a new desktop background.</summary>
        public void Suit(Color[] background)
        {
            Look now = Look.Create(Farm, opt, Floor.X, background);
            if (now.LooksLike(look)) return;
            look = now;
            arts.Clear();
            sprites.Clear();
            Farm.Changed.Clear();
            Farm.Changed.Add(new Rectangle(0, 0, Farm.Width, Farm.Height));
        }

        /// <summary>Brings the layer up to date.</summary>
        public void Render(double passed)
        {
            var changed = new List<Rectangle>();
            if (Farm.Changed.Count > 0)
            {
                foreach (Rectangle cells in Farm.Changed)
                {
                    Rectangle r = Rectangle.Inflate(cells, Look.Reach, Look.Reach);
                    changed.Add(new Rectangle(r.X * CellSize, r.Y * CellSize, r.Width * CellSize, r.Height * CellSize));
                }
                Farm.Changed.Clear();
                changed = Patches.Join(changed, Back.Area);
                foreach (Rectangle r in changed)
                {
                    Paint(r);
                    Front.CopyFrom(Back, r);
                }
            }
            foreach (Rectangle r in drawn) Front.CopyFrom(Back, r);
            changed.AddRange(drawn);
            drawn.Clear();
            foreach (Ant a in Ants)
            {
                AntArt art;
                Sprite s = Pose(a, passed, out art);
                var r = new Rectangle(((int)Math.Round((a.X + 0.5) * Look.Dots) - art.PivotX) * dot,
                    ((int)Math.Round((a.Y + 0.5) * Look.Dots) - art.PivotY) * dot, s.Width, s.Height);
                Front.Draw(s, r.X, r.Y, Front.Area);
                drawn.Add(r);
            }
            changed.AddRange(drawn);
            changed = Patches.Join(changed, Front.Area);
            if (changed.Count > 0) Layer.Present(changed);
        }

        // ---- Ants -------------------------------------------------------------------------

        Sprite Pose(Ant a, double passed, out AntArt art)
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

            // Turns the picture only when it is well past the middle between two directions.
            const double Step = 2 * Math.PI / AntArt.Directions;
            if (Math.Abs(Math.IEEERemainder(a.Angle - a.Facing * Step, 2 * Math.PI)) > Step * 0.6)
                a.Facing = ((int)Math.Round(a.Angle / Step) % AntArt.Directions + AntArt.Directions) % AntArt.Directions;
            int pace = (int)a.Walked % AntArt.Paces;
            int key = ((a.Facing * AntArt.Paces + pace) * 2 + (a.Flipped ? 1 : 0)) * 2 + (a.Load > 0 ? 1 : 0);
            if (!arts.TryGetValue(key, out art))
            {
                arts[key] = art = AntArt.Make(a.Facing, pace, a.Flipped, a.Load > 0);
                sprites[key] = ToSprite(art);
            }
            return sprites[key];
        }

        Sprite ToSprite(AntArt art)
        {
            var s = new Sprite(art.Width * dot, art.Height * dot, g => { });
            for (int y = 0; y < s.Height; y++)
                for (int x = 0; x < s.Width; x++)
                {
                    char c = art[x / dot, y / dot];
                    if (c != '.') s.Pixels[y * s.Width + x] = look.AntColor(c);
                }
            return s;
        }

        public static Bitmap Icon(int size, Options opt)
        {
            const int Dots = 16;
            var bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            AntArt art = AntArt.Make(0, 0, false, false);
            Color sand = Look.SandColor(opt);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int dx = x * Dots / size, dy = y * Dots / size, ax = dx - 2, ay = dy - 5;
                    char c = ax >= 0 && ay >= 0 && ax < art.Width && ay < art.Height ? art[ax, ay] : '.';
                    double rx = dx - 7.5, ry = dy - 7.5;
                    if (c != '.') bmp.SetPixel(x, y, Color.FromArgb((int)Look.AntColor(opt, Look.UsualAnt(opt), c)));
                    else if (rx * rx + ry * ry < 64) bmp.SetPixel(x, y, sand);
                }
            return bmp;
        }

        // ---- Ground -----------------------------------------------------------------------

        void Paint(Rectangle r)
        {
            for (int y = r.Top / dot; y * dot < r.Bottom; y++)
                for (int x = r.Left / dot; x * dot < r.Right; x++)
                {
                    uint color = look.Dot(x, y);
                    int right = Math.Min(r.Right, (x + 1) * dot), bottom = Math.Min(r.Bottom, (y + 1) * dot);
                    for (int py = y * dot; py < bottom; py++)
                        for (int px = x * dot; px < right; px++) Back.Put(px, py, color);
                }
        }
    }
}
