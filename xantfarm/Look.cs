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

        protected Look(Farm farm, Options opt) { Farm = farm; Opt = opt; }

        public static Look Create(Farm farm, Options opt, int seed)
        {
            return opt.Classic ? (Look)new ClassicLook(farm, opt) : new ModernLook(farm, opt, seed);
        }

        /// <summary>The colour of a dot of the farm without its ants, premultiplied. 0 for the open air.</summary>
        public abstract uint Dot(int x, int y);

        /// <summary>The colours for the letters in <see cref="AntArt"/>.</summary>
        public static uint AntColor(Options opt, char part)
        {
            Color ant = Pick(opt.AntColor, opt.Classic ? 0x000000 : 0xC8482A), sand = SandColor(opt);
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
    /// Like the original of 1991: black soil with a green honeycomb, chequered sand, sky in the
    /// tunnels, and nothing rounded off.
    /// </summary>
    internal sealed class ClassicLook : Look
    {
        const int CombWidth = 12, CombHeight = 10;
        readonly uint dirt, line, air, sand, sand2;

        public ClassicLook(Farm farm, Options opt) : base(farm, opt)
        {
            dirt = Tint(Pick(opt.DirtColor, 0x000000), 1);
            line = Tint(Color.LimeGreen, 1);
            air = Tint(Pick(opt.AirColor, 0x87CEFF), 1);
            sand = Tint(SandColor(opt), 1);
            sand2 = Tint(Color.White, 1);
        }

        public override uint Dot(int x, int y)
        {
            switch (Farm[x / Dots, y / Dots])
            {
                case Cell.Dirt: return OnComb(x, y) ? line : dirt;
                case Cell.Sand: return ((x + y) & 1) == 0 ? sand : sand2;
                case Cell.Tunnel: return air;
                default: return 0;
            }
        }

        // A honeycomb with some of its walls left out.
        static bool OnComb(int x, int y)
        {
            int row = y / CombHeight, dy = y % CombHeight;
            x += CombWidth + (row & 1) * CombWidth / 2;
            int column = x / CombWidth, dx = x % CombWidth, half = CombWidth / 2;
            if (dy >= half / 2 && dx == 0) return Hash(column * 3, row) < 0.75f;
            int off = Math.Abs(dx - half);
            return dy == (off + 1) / 2 && Hash(column * 3 + (dx < half ? 1 : 2), row) < 0.8f;
        }
    }
}
