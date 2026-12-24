using System;
using System.Collections.Generic;
using System.Drawing;

namespace WindoX11Toys.XAntFarm
{
    /// <summary>
    /// In the manner of today's pixel art games: grass on top, below it dirt with gravel and some
    /// boulders, and things to find. Tunnels show the same ground as a dark back wall.
    /// </summary>
    internal sealed class ModernLook : Look
    {
        // What the ground is made of. Each has shades from 0, dark, to 3, light.
        const int Dirt = 0, Clay = 1, Stone = 2, Root = 3, Bone = 4, Gem = 5, Stem = 8, Petal = 9, Kinds = 12, Shades = 4;
        const int Deepest = 4;                       // levels of darkness further down
        static readonly float[] Light = { 0.7f, 0.86f, 1f, 1.18f };
        static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

        // Letters are shades, a dot is nothing.
        static readonly string[][] Finds =
        {
            new[] { "23......32", "3223333223", ".122222211", "11......11" },                             // a bone
            new[] { "..3333..", ".322223.", "32133212", "32311312", "32133122", ".2122221", "..11111." },  // a shell
        };
        static readonly string[] Crystal = { "...3...", ".3.32..", ".32321.", "3232213", "2212121", ".11011." };
        // s stem, p petal, c centre
        static readonly string[][] Plants =
        {
            new[] { ".p.", "pcp", ".p.", ".s.", ".ss", ".s.", ".s." },
            new[] { "p.p", "ppp", ".s.", "ss.", ".s." },
            new[] { "..s..", "s.s.s", ".sss.", "..s.." },
            new[] { "s....", ".s..s", ".s.s.", "..ss.", "..s.." },
        };

        readonly int width, height, seed;
        readonly byte[] ground;                      // kind * Shades + shade of each dot, and plants above
        readonly int[] surface;                      // the highest row of dirt in each column of cells
        readonly uint[] solid = new uint[Kinds * Shades * Deepest], wall = new uint[Kinds * Shades * Deepest * 2];
        readonly uint[] rimLight = new uint[Kinds * Deepest], rimDark = new uint[Kinds * Deepest];
        readonly uint[] sand = new uint[Shades + 1], grass = new uint[3];
        const byte Nothing = 255;

        public ModernLook(Farm farm, Options opt, int seed) : base(farm, opt)
        {
            this.seed = seed & 0xFFFF;
            width = farm.Width * Dots;
            height = farm.Height * Dots;
            MixColors();
            surface = FindSurface();
            ground = new byte[width * height];
            FillGround();
            Bury();
            Grow();
        }

        void MixColors()
        {
            Color dirt = Pick(Opt.DirtColor, 0x8B5E3C);
            var colors = new Color[Kinds];
            colors[Dirt] = dirt;
            colors[Clay] = Mix(dirt, Color.FromArgb(0xA8, 0x52, 0x38), 0.28);
            colors[Stone] = Mix(dirt, Color.FromArgb(0x78, 0x80, 0x90), 0.8);
            colors[Root] = Mix(dirt, Color.FromArgb(0xD8, 0xB0, 0x78), 0.5);
            colors[Bone] = Color.FromArgb(0xD8, 0xCC, 0xB0);
            colors[Gem] = Color.FromArgb(0x48, 0xB8, 0xC8);
            colors[Gem + 1] = Color.FromArgb(0xB0, 0x60, 0xD0);
            colors[Gem + 2] = Color.FromArgb(0xE0, 0x90, 0x30);
            colors[Stem] = Color.FromArgb(0x4E, 0x9A, 0x3A);
            colors[Petal] = Color.FromArgb(0xE8, 0x58, 0x58);
            colors[Petal + 1] = Color.FromArgb(0xF0, 0xE8, 0xF0);
            colors[Petal + 2] = Color.FromArgb(0xF4, 0xC8, 0x40);
            for (int k = 0; k < Kinds; k++)
                for (int d = 0; d < Deepest; d++)
                {
                    float dark = 1 - 0.1f * d;
                    rimLight[k * Deepest + d] = Tint(colors[k], 1.38f * dark);
                    rimDark[k * Deepest + d] = Tint(colors[k], 0.5f * dark);
                    for (int s = 0; s < Shades; s++)
                    {
                        int i = (k * Shades + s) * Deepest + d;
                        solid[i] = Tint(colors[k], Light[s] * dark);
                        // Less contrast than in front, and a little colder.
                        Color back = Opt.AirColor.IsEmpty ? Mix(colors[k], Color.FromArgb(0x50, 0x48, 0x60), 0.3) : Opt.AirColor;
                        float light = (Opt.AirColor.IsEmpty ? 0.52f : 1) * (0.55f + Light[s] * 0.45f) * dark;
                        wall[i * 2] = Tint(back, light);
                        wall[i * 2 + 1] = Tint(back, light * 0.68f);
                    }
                }
            for (int s = 0; s < Shades; s++) sand[s] = Tint(SandColor(Opt), 0.84f + 0.08f * s);
            sand[Shades] = Tint(SandColor(Opt), 1.2f);
            grass[0] = Tint(Color.FromArgb(0x86, 0xC8, 0x48), 1);
            grass[1] = Tint(Color.FromArgb(0x5A, 0xA4, 0x3A), 1);
            grass[2] = Tint(Color.FromArgb(0x3A, 0x74, 0x34), 1);
        }

        // Also for a farm that is well under way: looks past the entrances.
        int[] FindSurface()
        {
            var s = new int[Farm.Width];
            for (int x = 0; x < s.Length; x++)
            {
                while (s[x] < Farm.Height && Farm[x, s[x]] != Cell.Dirt) s[x]++;
                if (s[x] > Farm.Headroom + 3 || (x > 0 && Farm.InMouth(x))) s[x] = x > 0 ? s[x - 1] : Farm.Headroom;
            }
            return s;
        }

        // ---- The ground, before anyone digs -------------------------------------------------

        void FillGround()
        {
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    int down = y - surface[x / Dots] * Dots;
                    ground[y * width + x] = down < 0 ? Nothing : (byte)Material(x + seed, y, (float)down / (height - Farm.Headroom * Dots), down);
                }
        }

        int Material(int x, int y, float depth, int down)
        {
            if (Farm[(x - seed) / Dots, y / Dots] == Cell.Rock) return Stone * Shades + Grain(x, y);
            int pebble = Pebble(x, y);
            if (pebble >= 0 && down > 5) return Stone * Shades + pebble;
            float clay = Smooth(x / 40f + 300, y / 6f + 90) + depth * 0.15f;
            // Clumps two or three dots across.
            float clump = Smooth(x / 2.6f + 20, y / 1.9f + 40), speck = Hash(x, y + 7000);
            int shade = clump < 0.24f ? 0 : clump < 0.42f ? 1 : clump > 0.83f ? 3 : 2;
            if (speck > 0.985f) shade = 3;
            return (clay > 0.72f ? Clay : Dirt) * Shades + shade;
        }

        // The inside of a boulder: large patches and a few cracks.
        static int Grain(int x, int y)
        {
            float patch = Smooth(x / 5f + 30, y / 3.5f + 60), crack = Smooth(x / 7f + 200, y / 7f + 110) - 0.5f;
            if (Math.Abs(crack) < 0.025f) return 0;
            return patch < 0.36f || Hash(x, y + 5000) < 0.04f ? 1 : patch > 0.78f ? 3 : 2;
        }

        int Pebble(int x, int y)
        {
            const int Size = 11;
            int i = x / Size, j = y / Size;
            if (Hash(i + 40, j + 60) > 0.26f) return -1;
            float rx = 0.9f + Hash(i, j) * 1.1f, ry = rx * 0.75f;
            float dx = x % Size - 3.5f - Hash(i + 11, j) * 4, dy = y % Size - 3 - Hash(i, j + 11) * 5;
            float d = dx * dx / (rx * rx) + dy * dy / (ry * ry);
            return d > 1 ? -1 : dx + dy < -0.8f ? 3 : dx + dy > 1.2f ? 0 : 2;
        }

        void Bury()
        {
            // Roots hang down from the surface.
            for (int x = 6; x < width - 6; x += 5 + (int)(Hash(x, 71) * 26))
            {
                int length = 4 + (int)(Hash(x, 72) * 12), at = x;
                for (int i = 0; i < length; i++)
                {
                    int y = surface[x / Dots] * Dots + 3 + i;
                    float h = Hash(x + i * 31, 73);
                    if (h < 0.25f) at--; else if (h > 0.75f) at++;
                    Place(at, y, Root * Shades + (i < length / 2 ? 2 : 1));
                    if (i == length / 3) Place(at + (h < 0.5f ? 1 : -1), y + 1, Root * Shades + 1);
                }
            }
            const int Plot = 46;
            for (int py = 0; py < height / Plot + 1; py++)
                for (int px = 0; px < width / Plot + 1; px++)
                {
                    float what = Hash(px + seed, py + 310);
                    int x = px * Plot + (int)(Hash(px, py + 320) * (Plot - 10)), y = py * Plot + (int)(Hash(px, py + 330) * (Plot - 8));
                    if (y < (Farm.Headroom + 12) * Dots) continue;
                    if (what < 0.1f) Stamp(Finds[what < 0.055f ? 0 : 1], x, y, Bone);
                }
            // Crystals sit in the middle of large boulders.
            for (int y = Farm.Headroom * Dots; y < height - Crystal.Length; y += 3)
                for (int x = 0; x < width - Crystal[0].Length; x += 5)
                    if (Hash(x + seed, y + 340) < 0.12f && InRock(x, y)) Stamp(Crystal, x, y, Gem + (int)(Hash(x, y + 350) * 3));
        }

        bool InRock(int left, int top)
        {
            for (int y = top - 2; y < top + Crystal.Length + 2; y += 2)
                for (int x = left - 2; x < left + Crystal[0].Length + 2; x += 2)
                    if (x < 0 || x >= width || y >= height || Farm[x / Dots, y / Dots] != Cell.Rock || ground[y * width + x] / Shades != Stone) return false;
            return true;
        }

        void Stamp(string[] rows, int left, int top, int kind)
        {
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                    if (rows[y][x] != '.') Place(left + x, top + y, kind * Shades + rows[y][x] - '0');
        }

        void Place(int x, int y, int what)
        {
            if (x >= 0 && y >= 0 && x < width && y < height && ground[y * width + x] != Nothing) ground[y * width + x] = (byte)what;
        }

        // Blades and flowers stand in the air above the ground, until sand buries them.
        void Grow()
        {
            for (int x = 0; x < width; x++)
            {
                float h = Hash(x + seed, 81);
                int tall = h < 0.45f ? 0 : h < 0.8f ? 1 : h < 0.95f ? 2 : 3;
                for (int i = 1; i <= tall; i++) Sprout(x, surface[x / Dots] * Dots - i, Stem * Shades + (i == tall ? 3 : 2));
            }
            for (int x = 8; x < width - 8; x += 12 + (int)(Hash(x + seed, 82) * 50))
            {
                string[] plant = Plants[(int)(Hash(x, 83) * Plants.Length)];
                int petal = Petal + (int)(Hash(x, 84) * 3), foot = surface[x / Dots] * Dots, left = x - plant[0].Length / 2;
                for (int r = 0; r < plant.Length; r++)
                    for (int c = 0; c < plant[r].Length; c++)
                    {
                        char p = plant[r][c];
                        if (p != '.') Sprout(left + c, foot - plant.Length + r, p == 's' ? Stem * Shades + 1 + (r & 1) : p == 'p' ? petal * Shades + 2 : (Petal + 2) * Shades + (petal == Petal + 2 ? 0 : 2));
                    }
            }
        }

        void Sprout(int x, int y, int what) { if (x >= 0 && y >= 0 && x < width) ground[y * width + x] = (byte)what; }

        static float Smooth(float x, float y)
        {
            int ix = (int)x, iy = (int)y;
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3 - 2 * fx);
            fy = fy * fy * (3 - 2 * fy);
            float a = Hash(ix, iy), b = Hash(ix + 1, iy), c = Hash(ix, iy + 1), d = Hash(ix + 1, iy + 1);
            return (a + (b - a) * fx) * (1 - fy) + (c + (d - c) * fx) * fy;
        }

        // ---- What it looks like now ---------------------------------------------------------

        public override uint Dot(int x, int y)
        {
            Cell cell = At(x, y);
            byte what = ground[y * width + x];
            if (cell == Cell.Rock) return RockDot(x, y, what);
            if (cell == Cell.Dirt && Farm[x / Dots, y / Dots] == Cell.Rock) what = Dirt * Shades + 2;      // a corner of the rock
            if (cell == Cell.Sky)
            {
                if (what == Nothing) return 0;
                int row = surface[x / Dots];         // nothing grows where the ground is gone
                return row * Dots > y && row < Farm.Height && Farm[x / Dots, row] >= Cell.Dirt ? solid[what * Deepest] : 0;
            }
            if (cell == Cell.Sand) return SandDot(x, y);
            if (what == Nothing || what >= Stem * Shades) what = Dirt * Shades + 2;      // the air between hills of sand
            int deep = Darkness(x, y);
            if (cell == Cell.Tunnel)
            {
                // The ceiling and the left wall throw a shadow.
                bool shadow = IsSolid(x, y - 1) || IsSolid(x, y - 2) || IsSolid(x - 1, y);
                return wall[(what * Deepest + deep) * 2 + (shadow ? 1 : 0)];
            }
            for (int up = 1; up <= 3; up++)
            {
                Cell above = At(x, y - up);
                if (above == Cell.Dirt) continue;
                if (above == Cell.Sky && (up < 3 || Hash(x + seed, 91) < 0.5f)) return grass[up - 1];
                break;
            }
            if (!IsSolid(x, y - 1)) return rimLight[what / Shades * Deepest + deep];
            if (!IsSolid(x, y + 1) || !IsSolid(x - 1, y) || !IsSolid(x + 1, y)) return rimDark[what / Shades * Deepest + deep];
            return solid[what * Deepest + deep];
        }

        // Lit from the top left, like everything else.
        uint RockDot(int x, int y, byte what)
        {
            if (what == Nothing || (what / Shades != Stone && what / Shades != Gem && what / Shades != Gem + 1 && what / Shades != Gem + 2)) what = Stone * Shades + 2;
            int deep = Darkness(x, y);
            if (!IsRock(x, y + 1) || !IsRock(x + 1, y)) return rimDark[Stone * Deepest + deep];
            if (!IsRock(x, y - 1) || !IsRock(x - 1, y)) return rimLight[Stone * Deepest + deep];
            if (what / Shades == Stone)
            {
                if (!IsRock(x + 1, y + 2) || !IsRock(x + 2, y + 1)) what = Stone * Shades;
                else if (!IsRock(x - 1, y - 2) || !IsRock(x - 2, y - 1)) what = Stone * Shades + 3;
            }
            return solid[what * Deepest + deep];
        }

        bool IsRock(int x, int y) { return y >= height || x < 0 || x >= width || At(x, y) == Cell.Rock; }

        uint SandDot(int x, int y)
        {
            if (!IsSolid(x, y - 1)) return sand[Shades];
            if (!IsSolid(x, y + 1) || !IsSolid(x - 1, y) || !IsSolid(x + 1, y)) return sand[0];
            float ripple = Smooth((x + seed) / 9f, y / 2.2f + 40), h = Hash(x, y);
            return sand[h > 0.96f ? 3 : h < 0.05f ? 0 : ripple < 0.33f ? 1 : ripple > 0.74f ? 3 : 2];
        }

        // Fades from one level to the next in a pattern of dots.
        int Darkness(int x, int y)
        {
            float d = (float)(y - Farm.Headroom * Dots) / (height - Farm.Headroom * Dots) * (Deepest - 1);
            int level = (int)Math.Max(0, d);
            if ((d - level - 0.5f) * 5 + 0.5f > (Bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16) level++;
            return Math.Min(Deepest - 1, level);
        }

        bool IsSolid(int x, int y) { return At(x, y) >= Cell.Dirt; }

        // The cell at a dot, with the corners of the cells taken off.
        Cell At(int x, int y)
        {
            x = Math.Max(0, Math.Min(width - 1, x));
            y = Math.Max(0, Math.Min(height - 1, y));
            int cx = x / Dots, cy = y / Dots, sx = x % Dots * 2 - 1, sy = y % Dots * 2 - 1;
            Cell own = Farm[cx, cy];
            if (cx == 0 || cy == 0 || cx == Farm.Width - 1 || cy == Farm.Height - 1) return own;
            Cell beside = Farm[cx + sx, cy], over = Farm[cx, cy + sy];
            bool there = beside >= Cell.Dirt;
            if (there != over >= Cell.Dirt) return own;
            if (there == own >= Cell.Dirt)
            {
                // The same between rock and dirt.
                bool rock = beside == Cell.Rock;
                if (rock == (own == Cell.Rock) || rock != (over == Cell.Rock) || rock == (Farm[cx - sx, cy] == Cell.Rock) ||
                    rock == (Farm[cx, cy - sy] == Cell.Rock)) return own;
                return there ? beside : own;
            }
            // Not if that would cut through something thin.
            if (there == Farm[cx - sx, cy] >= Cell.Dirt || there == Farm[cx, cy - sy] >= Cell.Dirt) return own;
            return beside < over ? beside : over;
        }
    }
}
