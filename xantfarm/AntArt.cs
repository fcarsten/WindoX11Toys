using System;
using System.Collections.Generic;

namespace WindoX11Toys.XAntFarm
{
    /// <summary>The ants, drawn dot by dot.</summary>
    internal sealed class AntArt
    {
        public const int Directions = 8, Paces = 4;

        // b body, L light, d dark, l leg, e eye, a feeler; s and S are a grain of sand. One ant
        // walks to the right, the other up a slope to the right. The rest are turned and mirrored.
        static readonly string[] Level =
        {
            "...........a.",
            ".bbb......a..",
            "bLLbd.bb.bLb.",
            "bbbbdbbbdbbe.",
            ".ddd.l.l.db..",
        };
        static readonly string[] LevelFeet = { "...l..l..l...", "....l.l.l....", ".....l.ll....", "....l.l.l...." };
        static readonly string[] Slope =
        {
            "......aa..",
            ".....a....",
            ".....bLb..",
            "....dbbe..",
            "...bbdbd..",
            ".bbbbb.l..",
            "bLLdb.l...",
            "bLbbd.....",
            "bbbd......",
            ".dd.......",
        };
        // Pairs of x and y.
        static readonly int[][] SlopeFeet =
        {
            new[] { 8, 6, 6, 7, 5, 9 }, new[] { 8, 6, 7, 7, 5, 8 }, new[] { 9, 5, 7, 7, 6, 8 }, new[] { 8, 6, 7, 7, 5, 8 },
        };

        public readonly int Width, Height;
        /// <summary>The dot of the drawing that goes to the middle of the ant's cell.</summary>
        public readonly int PivotX, PivotY;
        readonly char[] dots;

        public char this[int x, int y] { get { return dots[y * Width + x]; } }

        AntArt(int width, int height, int pivotX, int pivotY)
        {
            Width = width;
            Height = height;
            PivotX = pivotX;
            PivotY = pivotY;
            dots = new string('.', width * height).ToCharArray();
        }

        /// <param name="direction">Clockwise from the right, in steps of 45 degrees.</param>
        /// <param name="flipped">With the feet on the left side instead of the right.</param>
        public static AntArt Make(int direction, int pace, bool flipped, bool load)
        {
            AntArt a = direction % 2 == 0 ? MakeLevel(pace, load) : MakeSlope(pace, load);
            // Mirrored along the way it is going, which leaves the direction alone.
            if (flipped) a = direction % 2 == 0 ? a.Turn((x, y) => new[] { x, -y - 1 }) : a.Turn((x, y) => new[] { -y - 1, -x - 1 });
            // The slope leads up to the right, which is direction 7.
            for (int i = direction % 2 == 0 ? 0 : -1; i < direction; i += 2) a = a.Turn((x, y) => new[] { -y - 1, x });
            return a;
        }

        static AntArt MakeLevel(int pace, bool load)
        {
            var a = new AntArt(14, 6, 6, 5);
            for (int y = 0; y < Level.Length; y++) a.Row(Level[y], y);
            a.Row(LevelFeet[pace], 5);
            if (load) a.Grain(12, 2);
            return a;
        }

        static AntArt MakeSlope(int pace, bool load)
        {
            var a = new AntArt(11, 11, 5, 6);
            for (int y = 0; y < Slope.Length; y++) a.Row(Slope[y], y + 1);
            int[] feet = SlopeFeet[pace];
            for (int i = 0; i < feet.Length; i += 2) a.dots[(feet[i + 1] + 1) * a.Width + feet[i]] = 'l';
            if (load) a.Grain(8, 1);
            return a;
        }

        void Row(string row, int y) { for (int x = 0; x < row.Length; x++) dots[y * Width + x] = row[x]; }

        void Grain(int x, int y)
        {
            dots[y * Width + x] = dots[y * Width + x + 1] = dots[(y + 1) * Width + x] = 's';
            dots[(y + 1) * Width + x + 1] = 'S';
        }

        // The function says where a dot goes, both counted from the pivot.
        AntArt Turn(Func<int, int, int[]> to)
        {
            int[] a = to(-PivotX, -PivotY), b = to(Width - 1 - PivotX, Height - 1 - PivotY);
            int left = Math.Min(a[0], b[0]), top = Math.Min(a[1], b[1]);
            var t = new AntArt(Math.Abs(a[0] - b[0]) + 1, Math.Abs(a[1] - b[1]) + 1, -left, -top);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int[] p = to(x - PivotX, y - PivotY);
                    t.dots[(p[1] - top) * t.Width + p[0] - left] = this[x, y];
                }
            return t;
        }
    }
}
