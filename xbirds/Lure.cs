using System;
using System.Collections.Generic;
using System.Drawing;

namespace WindoX11Toys.XBirds
{
    /// <summary>What birds carry off after a swoop. The buzzard has a lure in its claws: a striped ball with ribbons, like a
    /// toy, so that nobody takes it for an animal. The kookaburra has a sausage from the barbecue in its beak.
    /// The place is the middle of the bird.</summary>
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
        static readonly string[] sausage =
        {
            "...oooo...",
            "..olllmo..",
            ".ollllmmo.",
            ".olhllmko.",
            ".ollllkmo.",
            ".ollkkmmo.",
            ".olkllmmo.",
            ".olllmmko.",
            ".ollmkkno.",
            ".ollkmmno.",
            ".olkllmno.",
            ".ollllmkno",
            ".oollmkkno",
            "..olkkmmno",
            "..oklllmno",
            "...ollmnno",
            "...oommno.",
            ".....ooo..",
        };
        const int Left = -13, Top = 5;             // of the first dot, from the middle of the bird

        static readonly Dictionary<Tuple<int, int>, Picture> known = new Dictionary<Tuple<int, int>, Picture>();       // by size, and by place

        /// <summary>What the bird holds now.</summary>
        /// <param name="scale">Pixels per dot.</param>
        public static Picture Get(int scale, Bird bird)
        {
            if (bird.Kind.Takes == Prize.Sausage) return InBeak(scale, bird);
            // When it strikes, its claws are in front of it.
            bool strikes = bird.Pose.Act == Act.Strike;
            return Get(scale, strikes ? 1000 : 1001, dots, Left + (strikes ? 15 : 0), Top + (strikes ? 5 : 0));
        }

        // Across the beak, which holds it in the middle. The beak goes up and down with the bird.
        static Picture InBeak(int scale, Bird bird)
        {
            double turn = bird.Pose.Angle * 0.87 * Math.PI / 180, x = bird.Kind.GrabX / 2 - 2, y = bird.Kind.GrabY / 2;
            return Get(scale, bird.Pose.Angle, sausage, (int)Math.Round(x * Math.Cos(turn) + y * Math.Sin(turn)) - sausage[0].Length / 2, (int)Math.Round(y * Math.Cos(turn) - x * Math.Sin(turn)) - sausage.Length / 2 + 1);
        }

        static Picture Get(int scale, int place, string[] dots, int left, int top)
        {
            Tuple<int, int> key = Tuple.Create(scale, place);
            Picture p;
            if (known.TryGetValue(key, out p)) return p;
            p = new Picture { FeetX = -left * scale, FeetY = -top * scale };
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
                case 'm': return Color.FromArgb(176, 84, 44);         // the sausage
                case 'l': return Color.FromArgb(214, 120, 66);
                case 'n': return Color.FromArgb(128, 54, 34);
                case 'k': return Color.FromArgb(84, 40, 30);          // from the grill
                case 'b': return Color.FromArgb(48, 176, 232);        // ribbons
                case 'c': return Color.FromArgb(255, 208, 48);
                default: return Color.FromArgb(222, 172, 40);         // claws
            }
        }
    }
}
