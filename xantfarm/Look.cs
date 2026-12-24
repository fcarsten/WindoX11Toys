using System;
using System.Drawing;

namespace WindoX11Toys.XAntFarm
{
    /// <summary>
    /// A style of drawing. Everything, ants included, is made of the same square dots, two by two
    /// in each cell of the farm, and has few colours. That is what holds the picture together.
    /// </summary>
    internal abstract class Look
    {
        public const int Dots = 2;                   // per cell, in each direction
        /// <summary>How far away, in cells, a change in the farm can alter the picture.</summary>
        public const int Reach = 3;

        protected readonly Farm Farm;
        protected readonly Options Opt;

        protected Color Ant;

        protected Look(Farm farm, Options opt)
        {
            Farm = farm;
            Opt = opt;
            Ant = UsualAnt(opt);
        }

        /// <param name="background">Some of the colours of the desktop there.</param>
        public static Look Create(Farm farm, Options opt, int seed, Color[] background)
        {
            return opt.Classic ? (Look)new ClassicLook(farm, opt, background) : new ModernLook(farm, opt, seed);
        }

        /// <summary>True if there is no need to change to the other one.</summary>
        public virtual bool LooksLike(Look other) { return other.GetType() == GetType(); }

        /// <summary>The colour of a dot of the farm without its ants, premultiplied. 0 for the open air.</summary>
        public abstract uint Dot(int x, int y);

        /// <summary>The colours for the letters in <see cref="AntArt"/>.</summary>
        public uint AntColor(char part) { return AntColor(Opt, Ant, part); }

        public static Color UsualAnt(Options opt) { return Pick(opt.AntColor, opt.Classic ? 0x000000 : 0xC8482A); }

        public static uint AntColor(Options opt, Color ant, char part)
        {
            Color sand = SandColor(opt);
            if (part == 's') return Tint(sand, 1);
            if (part == 'S') return opt.Classic ? Tint(Color.White, 1) : Tint(sand, 0.75f);
            if (opt.Classic) return Tint(ant, 1);
            return Tint(ant, part == 'L' ? 1.45f : part == 'd' ? 0.72f : part == 'l' ? 0.6f : part == 'e' ? 0.2f : 1);
        }

        public static Color SandColor(Options opt) { return Pick(opt.SandColor, opt.Classic ? 0xFFFF00 : 0xDDB667); }

        /// <summary>The colour the user has chosen, or else the one of the style.</summary>
        protected static Color Pick(Color chosen, int usual)
        {
            return chosen.IsEmpty ? Color.FromArgb(255, Color.FromArgb(usual)) : chosen;
        }

        protected static uint Tint(Color c, float light)
        {
            return Canvas.Color(Math.Min(255, (int)(c.R * light)), Math.Min(255, (int)(c.G * light)), Math.Min(255, (int)(c.B * light)), 1);
        }

        protected static Color Mix(Color a, Color b, double share)
        {
            return Color.FromArgb((int)(a.R + (b.R - a.R) * share), (int)(a.G + (b.G - a.G) * share), (int)(a.B + (b.B - a.B) * share));
        }

        /// <summary>A number from 0 to 1 that looks random, but is always the same for the same place.</summary>
        protected static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)y * 668265263u;
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65536f;
            }
        }
    }

    /// <summary>
    /// Plain and blocky, in the spirit of the original of 1991: brown soil below a line of grass,
    /// and chequered sand. The desktop shows through the tunnels, so the colours of the soil and
    /// the ants depend on it.
    /// </summary>
    internal sealed class ClassicLook : Look
    {
        // In order of preference.
        static readonly int[] Soils = { 0x7A4A22, 0xC08C58, 0x3E220E }, AntColors = { 0x000000, 0xC8763A, 0x5A2A10 };
        // Black and white are 765 apart. The ants are small, so they have to stand out more.
        const double SoilApart = 100, AntsApart = 200, AntsFromSoil = 120;
        const double Tolerable = 0.2;                            // share of the background that may be close

        readonly uint dirt, grass, air, sand, sand2;

        public ClassicLook(Farm farm, Options opt, Color[] background) : base(farm, opt)
        {
            Color soil = opt.DirtColor.IsEmpty ? Choose(Soils, background, SoilApart, Color.Empty) : opt.DirtColor;
            Ant = opt.AntColor.IsEmpty ? Choose(AntColors, background, AntsApart, soil) : opt.AntColor;
            dirt = Tint(soil, 1);
            grass = Tint(Color.LimeGreen, 1);
            air = opt.AirColor.IsEmpty ? 0 : Tint(opt.AirColor, 1);
            sand = Tint(SandColor(opt), 1);
            sand2 = Tint(Color.White, 1);
        }

        public override bool LooksLike(Look other)
        {
            var o = other as ClassicLook;
            return o != null && o.dirt == dirt && o.Ant.ToArgb() == Ant.ToArgb();
        }

        public override uint Dot(int x, int y)
        {
            int cx = x / Dots, cy = y / Dots;
            switch (Farm[cx, cy])
            {
                case Cell.Dirt:
                case Cell.Rock: return cy > 0 && Farm[cx, cy - 1] == Cell.Sky ? grass : dirt;
                case Cell.Sand: return ((x + y) & 1) == 0 ? sand : sand2;
                case Cell.Tunnel: return air;
                default: return 0;
            }
        }

        // The first colour that stands out from the background, or else the one that does so best.
        static Color Choose(int[] colors, Color[] background, double apart, Color soil)
        {
            Color best = Color.Empty;
            double least = 2;
            foreach (int c in colors)
            {
                Color color = Pick(Color.Empty, c);
                if (!soil.IsEmpty && Distance(color, soil) < AntsFromSoil) continue;
                int close = 0;
                foreach (Color b in background) if (Distance(color, b) < apart) close++;
                double share = background.Length == 0 ? 0 : (double)close / background.Length;
                if (share < Tolerable) return color;
                if (share < least) { least = share; best = color; }
            }
            return best;
        }

        // How different two colours look, roughly: the eye is best at green, and at red in light colours.
        static double Distance(Color a, Color b)
        {
            double red = (a.R + b.R) / 512.0, dr = a.R - b.R, dg = a.G - b.G, db = a.B - b.B;
            return Math.Sqrt((2 + red) * dr * dr + 4 * dg * dg + (3 - red) * db * db);
        }
    }
}
