using System.Collections.Generic;
using System.Drawing;

namespace WindoX11Toys.XBirds
{
    /// <summary>The lure that hangs from the claws of the hawk: a striped ball with ribbons, like a
    /// toy, so that nobody takes it for an animal. Its place is the middle of the bird.</summary>
    internal static class Lure
    {
        static readonly string[] dots =
        {
            ".....y....y......",
            ".....y....y......",
            "....yyy..yyy.....",
            "....yoyooyoy.....",
            "...orrwwwwrro....",
            "..orhrwwwwrrso...",
            ".orhrrwwwwrrrso..",
            ".orrrrwwwwrrrso..",
            ".orrrrwwwwrrrso..",
            ".orrrrwwwvrrsso..",
            "..orrrwwvvrsso...",
            "...orrwvvvsso....",
            "..obbooooooo.....",
            ".obbo.occo.......",
            "obbo...occo......",
            "obo....occo......",
            ".obo....occo.....",
            ".obbo..occo......",
            "..oo...oo........",
        };
        const int Left = -13, Top = 5;             // of the first dot, from the middle of the bird

        static readonly Dictionary<int, Picture> known = new Dictionary<int, Picture>();       // by size, twice

        /// <param name="scale">Pixels per dot.</param>
        /// <param name="act">What the bird does. When it strikes, its claws are in front of it.</param>
        public static Picture Get(int scale, Act act)
        {
            bool strikes = act == Act.Strike;
            int key = strikes ? -scale : scale;
            Picture p;
            if (known.TryGetValue(key, out p)) return p;
            p = new Picture { FeetX = -(Left + (strikes ? 15 : 0)) * scale, FeetY = -(Top + (strikes ? 5 : 0)) * scale };
            p.Sprite = new Sprite(dots[0].Length * scale, dots.Length * scale, g =>
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;
                for (int y = 0; y < dots.Length; y++)
                    for (int x = 0; x < dots[y].Length; x++)
                        if (dots[y][x] != '.') using (var b = new SolidBrush(ColorOf(dots[y][x]))) g.FillRectangle(b, x * scale, y * scale, scale, scale);
            });
            return known[key] = p;
        }

        static Color ColorOf(char c)
        {
            switch (c)
            {
                case 'o': return Color.FromArgb(44, 36, 48);          // outline
                case 'r': return Color.FromArgb(222, 48, 56);
                case 'h': return Color.FromArgb(255, 132, 128);
                case 's': return Color.FromArgb(164, 28, 48);
                case 'w': return Color.FromArgb(250, 246, 236);
                case 'v': return Color.FromArgb(206, 200, 204);
                case 'b': return Color.FromArgb(48, 176, 232);        // ribbons
                case 'c': return Color.FromArgb(255, 208, 48);
                default: return Color.FromArgb(222, 172, 40);         // claws
            }
        }
    }
}
