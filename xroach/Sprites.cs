using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace WindoX11Toys.XRoach
{
    /// <summary>Pre-rendered roach and splat bitmaps for one pixel size.</summary>
    internal sealed class SpriteSet : IDisposable
    {
        public const int Headings = 24;   // 15 degree steps, as in the original
        public const int Gaits = 4;
        public const int Splats = 4;
        const float Unit = 48f;           // drawing coordinates span -24..24

        public readonly int Size;
        readonly IntPtr[,] roach = new IntPtr[Headings, Gaits];
        readonly IntPtr[] splat = new IntPtr[Splats];

        public SpriteSet(int size, Color body, Color guts, bool clickable)
        {
            Size = size;
            for (int h = 0; h < Headings; h++)
                for (int g = 0; g < Gaits; g++)
                {
                    int gait = g;
                    roach[h, g] = Render(-360f * h / Headings, clickable, gr => DrawRoach(gr, body, gait));
                }
            for (int s = 0; s < Splats; s++)
            {
                int seed = s;
                splat[s] = Render(0, false, gr => DrawSplat(gr, body, guts, seed));
            }
        }

        public IntPtr Roach(int heading, int gait) { return roach[heading, gait]; }
        public IntPtr Splat(int i) { return splat[i]; }

        public void Dispose()
        {
            foreach (IntPtr b in roach) Native.DeleteObject(b);
            foreach (IntPtr b in splat) Native.DeleteObject(b);
        }

        /// <summary>A roach as an ordinary bitmap, for the tray icon.</summary>
        public static Bitmap RoachImage(int size, Color body, int heading)
        {
            return Paint(size, -360f * heading / Headings, false, g => DrawRoach(g, body, 0));
        }

        IntPtr Render(float angle, bool clickable, Action<Graphics> draw)
        {
            using (Bitmap bmp = Paint(Size, angle, clickable, draw)) return bmp.GetHbitmap(Color.FromArgb(0));
        }

        static Bitmap Paint(int size, float angle, bool clickable, Action<Graphics> draw)
        {
            var bmp = new Bitmap(size, size, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                // Alpha 1 is invisible but still receives clicks, so the whole
                // square can be hit and not just the thin body.
                g.Clear(clickable ? Color.FromArgb(1, 0, 0, 0) : Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TranslateTransform(size / 2f, size / 2f);
                g.ScaleTransform(size / Unit, size / Unit);
                g.RotateTransform(angle);
                draw(g);
            }
            return bmp;
        }

        static Color Mix(Color a, Color b, double t)
        {
            return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        // The roach faces right (+x).
        static void DrawRoach(Graphics g, Color body, int gait)
        {
            Color light = Mix(body, Color.FromArgb(255, 200, 140), 0.35);
            Color dark = Mix(body, Color.Black, 0.45);
            // Pale outlines keep the dark parts visible on dark wallpaper.
            using (var halo = new Pen(Color.FromArgb(90, 255, 235, 215), 2.8f))
            using (var thinHalo = new Pen(Color.FromArgb(90, 255, 235, 215), 1.9f))
            using (var leg = new Pen(dark, 1.4f))
            using (var feeler = new Pen(dark, 0.8f))
            using (var bodyBrush = new SolidBrush(body))
            using (var shellBrush = new SolidBrush(Mix(body, light, 0.5)))
            using (var darkBrush = new SolidBrush(dark))
            using (var seam = new Pen(dark, 0.7f))
            {
                halo.LineJoin = leg.LineJoin = LineJoin.Round;
                float[] hipX = { 6f, 1f, -4f }, footX = { 13f, -1f, -15f }, footY = { 12f, 14.5f, 13f };
                double phase = gait * 2 * Math.PI / Gaits;
                using (var legs = new GraphicsPath())
                {
                    for (int side = -1; side <= 1; side += 2)
                        for (int i = 0; i < 3; i++)
                        {
                            // Alternating tripod gait.
                            bool tripod = (i % 2 == 0) == (side > 0);
                            float swing = (float)Math.Sin(phase + (tripod ? 0 : Math.PI)) * 3f;
                            float kneeX = (hipX[i] + footX[i]) / 2 + swing * 0.5f;
                            legs.StartFigure();
                            legs.AddLines(new[] {
                                new PointF(hipX[i], side * 3f),
                                new PointF(kneeX, side * (footY[i] * 0.68f)),
                                new PointF(footX[i] + swing, side * footY[i]) });
                        }
                    g.DrawPath(halo, legs);
                    g.DrawPath(leg, legs);
                }
                g.DrawEllipse(halo, -16f, -6f, 29f, 12f);
                float wave = (gait == 1 ? 1.2f : gait == 3 ? -1.2f : 0f);
                foreach (Pen p in new[] { thinHalo, feeler })
                {
                    g.DrawBezier(p, 14, -1.5f, 18, -5, 20, -7 + wave, 23, -8 + wave);
                    g.DrawBezier(p, 14, 1.5f, 18, 5, 20, 7 + wave, 23, 8 + wave);
                    g.DrawLine(p, -14, -2, -20, -5);
                    g.DrawLine(p, -14, 2, -20, 5);
                }
                g.FillEllipse(darkBrush, 9.5f, -3.2f, 6.5f, 6.4f);   // head
                g.FillEllipse(bodyBrush, -16, -6, 27, 12);           // abdomen
                g.FillEllipse(shellBrush, -14, -4.6f, 20, 9.2f);     // wings
                g.DrawLine(seam, -14, 0, 4, 0);
                g.FillEllipse(bodyBrush, 3, -5.4f, 9, 10.8f);        // shield
                using (var shine = new Pen(light, 0.9f)) g.DrawArc(shine, 4.2f, -4f, 6.5f, 8f, 200, 110);
            }
        }

        static void DrawSplat(Graphics g, Color body, Color guts, int seed)
        {
            var rnd = new Random(seed * 7919 + 17);
            using (var gutBrush = new SolidBrush(guts))
            using (var rim = new SolidBrush(Mix(guts, Color.Black, 0.35)))
            using (var bit = new SolidBrush(body))
            using (var leg = new Pen(Mix(body, Color.Black, 0.45), 1.4f))
            {
                const int n = 14;
                var pts = new PointF[n];
                for (int i = 0; i < n; i++)
                {
                    double a = i * 2 * Math.PI / n, r = (i % 2 == 0 ? 13 : 7) + rnd.NextDouble() * 4;
                    pts[i] = new PointF((float)(Math.Cos(a) * r), (float)(Math.Sin(a) * r));
                }
                g.FillClosedCurve(rim, pts);
                for (int i = 0; i < n; i++) pts[i] = new PointF(pts[i].X * 0.86f, pts[i].Y * 0.86f);
                g.FillClosedCurve(gutBrush, pts);
                for (int i = 0; i < 9; i++)
                {
                    double a = rnd.NextDouble() * 2 * Math.PI, r = 14 + rnd.NextDouble() * 6;
                    float s = 1f + (float)rnd.NextDouble() * 2.2f;
                    g.FillEllipse(gutBrush, (float)(Math.Cos(a) * r) - s / 2, (float)(Math.Sin(a) * r) - s / 2, s, s);
                }
                for (int i = 0; i < 5; i++)
                {
                    GraphicsState st = g.Save();
                    g.RotateTransform((float)rnd.NextDouble() * 360);
                    g.DrawLines(leg, new[] { new PointF(4, 0), new PointF(10, 3), new PointF(16, 0) });
                    g.FillEllipse(bit, 1, -2.5f, 8, 5);
                    g.Restore(st);
                }
            }
        }
    }

    internal sealed class SpriteCache : IDisposable
    {
        readonly Dictionary<int, SpriteSet> sets = new Dictionary<int, SpriteSet>();
        readonly Options opt;
        bool clickable;

        public SpriteCache(Options opt) { this.opt = opt; clickable = opt.Squish; }

        public SpriteSet Get(int size)
        {
            SpriteSet s;
            if (!sets.TryGetValue(size, out s))
                sets[size] = s = new SpriteSet(size, opt.RoachColor, opt.GutsColor, clickable);
            return s;
        }

        public void SetClickable(bool on) { Dispose(); clickable = on; }

        public void Dispose()
        {
            foreach (SpriteSet s in sets.Values) s.Dispose();
            sets.Clear();
        }
    }
}
