// Copyright (c) 2026 Carsten Friedrich
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WindoX11Toys.XSnow
{
    /// <summary>All pictures, drawn from scratch at the size that is needed.</summary>
    internal static class Art
    {
        public const int Phases = 4;     // sub-pixel positions in each direction, for smooth slow movement
        public const int FlakeSizes = 6;

        public static double FlakeDiameter(int size, double scale) { return (2.2 + size * 1.25) * scale; }

        /// <summary>One flake at every sub-pixel offset, indexed by phaseY * Phases + phaseX.</summary>
        public static Sprite[] Flake(int size, double scale, Color color)
        {
            float d = (float)FlakeDiameter(size, scale);
            int box = (int)Math.Ceiling(d) + 3;
            var result = new Sprite[Phases * Phases];
            for (int i = 0; i < result.Length; i++)
            {
                float fx = i % Phases / (float)Phases, fy = i / Phases / (float)Phases;
                result[i] = new Sprite(box, box, g =>
                {
                    g.TranslateTransform(1 + d / 2 + fx, 1 + d / 2 + fy);
                    DrawFlake(g, d, color, size);
                });
            }
            return result;
        }

        static void DrawFlake(Graphics g, float d, Color color, int size)
        {
            float r = d / 2;
            if (size < 3)
            {
                using (var b = new SolidBrush(Color.FromArgb(150 + size * 35, color))) g.FillEllipse(b, -r, -r, d, d);
                return;
            }
            using (var glow = new SolidBrush(Color.FromArgb(90, color))) g.FillEllipse(glow, -r * 0.7f, -r * 0.7f, d * 0.7f, d * 0.7f);
            using (var pen = new Pen(Color.FromArgb(235, color), Math.Max(0.9f, d / 9)))
                for (int i = 0; i < 6; i++)
                {
                    g.DrawLine(pen, 0, 0, r, 0);
                    g.DrawLine(pen, r * 0.55f, 0, r * 0.82f, r * 0.27f);
                    g.DrawLine(pen, r * 0.55f, 0, r * 0.82f, -r * 0.27f);
                    g.RotateTransform(60);
                }
        }

        public static Bitmap Icon(int size, Color color)
        {
            var bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                // The blue disc keeps the white flake visible on a light taskbar.
                using (var b = new SolidBrush(Color.FromArgb(0x2B, 0x6C, 0xB8))) g.FillEllipse(b, 0, 0, size - 1, size - 1);
                g.TranslateTransform(size / 2f - 0.5f, size / 2f - 0.5f);
                DrawFlake(g, size * 0.8f, color, FlakeSizes);
            }
            return bmp;
        }

        public static Sprite Tree(int height, Random rnd)
        {
            int width = (int)(height * (0.52 + rnd.NextDouble() * 0.14));
            int shade = rnd.Next(30);
            int seed = rnd.Next();
            return new Sprite(width, height, g =>
            {
                var r = new Random(seed);
                float w = width, h = height, mid = w / 2;
                using (var trunk = new SolidBrush(Color.FromArgb(0x5A, 0x3A, 0x22)))
                    g.FillRectangle(trunk, mid - w * 0.05f, h * 0.86f, w * 0.1f, h * 0.14f);
                int tiers = 5;
                for (int t = tiers - 1; t >= 0; t--)
                {
                    float top = h * 0.17f * t, bottom = h * (0.24f + 0.165f * t), half = w * (0.17f + 0.082f * t);
                    const int points = 10;
                    var p = new PointF[points + 2];
                    p[0] = new PointF(mid, top);
                    for (int i = 0; i <= points; i++)
                    {
                        // Ragged lower edge, drooping towards the outside.
                        float x = 1 - 2f * i / points;
                        float y = bottom - (i % 2) * h * 0.035f + Math.Abs(x) * h * 0.012f + (float)r.NextDouble() * h * 0.012f;
                        p[i + 1] = new PointF(mid + x * half, y);
                    }
                    var box = new RectangleF(mid - half - 1, top - 1, 2 * half + 2, bottom - top + h * 0.05f);
                    using (var b = new LinearGradientBrush(box, Color.FromArgb(0x2E + shade, 0x7A + shade, 0x3E + shade / 2),
                        Color.FromArgb(0x0E + shade / 2, 0x3E + shade, 0x22), LinearGradientMode.Vertical))
                        g.FillPolygon(b, p);
                }
            });
        }

        public const int SantaFrames = 4;

        public static Sprite Santa(double scale, int frame, bool rudolph)
        {
            float s = (float)scale;
            return new Sprite((int)(372 * s), (int)(92 * s), g =>
            {
                g.ScaleTransform(s, s);
                double phase = frame * 2 * Math.PI / SantaFrames;
                using (var rein = new Pen(Color.FromArgb(0xA0, 0x6A, 0x30), 1.4f))
                {
                    g.DrawBezier(rein, 82, 42, 130, 62, 260, 42, 342, 37);
                    for (int i = 0; i < 5; i++)
                    {
                        if (i == 4 && !rudolph) break;
                        GraphicsState st = g.Save();
                        g.TranslateTransform(128 + i * 48, 46 + (float)Math.Sin(phase + i * 1.3) * 1.8f);
                        DrawReindeer(g, phase + i * 1.3, i == 4);
                        g.Restore(st);
                    }
                }
                g.TranslateTransform(0, (float)Math.Sin(phase) * 1.2f);
                DrawSleigh(g);
            });
        }

        // Faces right, with the middle of the body at the origin.
        static void DrawReindeer(Graphics g, double phase, bool rudolph)
        {
            Color coat = Color.FromArgb(0x9A, 0x65, 0x38), dark = Color.FromArgb(0x6E, 0x45, 0x25);
            using (var leg = new Pen(dark, 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            using (var body = new SolidBrush(coat))
            using (var neck = new Pen(coat, 6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (var antler = new Pen(Color.FromArgb(0xD8, 0xBE, 0x8A), 1.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                for (int i = 0; i < 4; i++)
                {
                    bool front = i < 2;
                    float swing = (float)Math.Sin(phase + (front ? 0 : Math.PI * 0.8) + (i % 2) * 0.7);
                    float hip = front ? 9 : -10;
                    var knee = new PointF(hip + swing * 6 + (front ? 2 : -2), 12);
                    g.DrawLines(leg, new[] { new PointF(hip, 4), knee, new PointF(knee.X + swing * 6 - 3, 21) });
                }
                g.FillEllipse(body, -15, -7, 30, 14);
                g.FillEllipse(Brushes.White, -18, -7, 6, 5);                       // tail
                g.DrawLine(neck, 11, -2, 18, -13);
                g.FillEllipse(body, 14, -19, 13, 8);                               // head
                g.FillPolygon(body, new[] { new PointF(15, -17), new PointF(10, -20), new PointF(16, -20) });   // ear
                for (int side = 0; side < 2; side++)
                {
                    float x = 17 + side * 2.5f;
                    g.DrawLines(antler, new[] { new PointF(x, -19), new PointF(x - 3, -26), new PointF(x - 1 + side * 3, -34) });
                    g.DrawLine(antler, x - 3, -26, x - 8, -30);
                    g.DrawLine(antler, x - 2.4f, -28, x + 3, -31);
                }
                g.FillEllipse(Brushes.Black, 20.5f, -17.2f, 1.8f, 1.8f);
                using (var strap = new Pen(Color.FromArgb(0xC8, 0x20, 0x28), 1.8f)) g.DrawLine(strap, 6, -7, 6, 7);
                if (rudolph)
                {
                    using (var glow = new SolidBrush(Color.FromArgb(70, 255, 40, 30))) g.FillEllipse(glow, 20, -21, 13, 13);
                    using (var nose = new SolidBrush(Color.FromArgb(255, 40, 30))) g.FillEllipse(nose, 24, -17, 5, 5);
                }
                else g.FillEllipse(Brushes.Black, 25, -16, 2.6f, 2.6f);
            }
        }

        static void DrawSleigh(Graphics g)
        {
            Color red = Color.FromArgb(0xC4, 0x1E, 0x2A), gold = Color.FromArgb(0xE8, 0xB8, 0x3A);
            using (var sack = new SolidBrush(Color.FromArgb(0x8A, 0x5E, 0x34)))
            using (var redBrush = new SolidBrush(red))
            using (var skin = new SolidBrush(Color.FromArgb(0xF3, 0xC6, 0xA5)))
            using (var goldPen = new Pen(gold, 2.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.FillEllipse(sack, 9, 20, 30, 34);
                g.FillEllipse(sack, 17, 14, 11, 11);
                // Santa
                g.FillEllipse(redBrush, 38, 28, 26, 30);
                using (var arm = new Pen(red, 7) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(arm, 54, 38, 70, 42);
                g.FillEllipse(Brushes.White, 67, 38, 6, 7);
                g.FillEllipse(skin, 44, 14, 17, 17);
                g.FillPolygon(redBrush, new[] { new PointF(43, 17), new PointF(61, 16), new PointF(50, 4), new PointF(38, 7) });
                g.FillEllipse(Brushes.White, 34, 4, 7, 7);
                g.FillEllipse(Brushes.White, 42, 14, 20, 5);
                g.FillPie(Brushes.White, 43, 16, 20, 22, 5, 150);
                g.FillEllipse(Brushes.Black, 56, 20.5f, 2, 2);
                // Sleigh
                using (var path = new GraphicsPath())
                {
                    path.AddBezier(4, 30, 4, 50, 8, 66, 22, 68);
                    path.AddLine(22, 68, 72, 68);
                    path.AddBezier(72, 68, 86, 66, 88, 50, 82, 40);
                    path.AddBezier(82, 40, 80, 52, 70, 52, 62, 52);
                    path.AddLine(62, 52, 22, 52);
                    path.AddBezier(22, 52, 14, 50, 12, 38, 4, 30);
                    path.CloseFigure();
                    g.FillPath(redBrush, path);
                    using (var trim = new Pen(gold, 1.6f)) g.DrawPath(trim, path);
                }
                g.DrawLine(goldPen, 26, 68, 26, 78);
                g.DrawLine(goldPen, 66, 68, 66, 78);
                g.DrawLine(goldPen, 8, 78, 84, 78);
                g.DrawArc(goldPen, 74, 62, 18, 16, -60, 150);
            }
        }
    }
}
