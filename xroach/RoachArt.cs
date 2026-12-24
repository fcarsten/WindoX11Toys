using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WindoX11Toys.XRoach
{
    /// <summary>
    /// Paints the parts of a roach, as seen from above and facing right (+x). The picture spans
    /// -24 to 24 in both directions, and nothing is further than that from the middle, so that a
    /// roach can turn on the spot.
    /// </summary>
    internal sealed class RoachArt
    {
        public const int Strides = 12;       // positions of the legs in a full step
        public const int Sweeps = 9;         // positions of a feeler, from straight ahead to the side
        public const int Twitches = 3, Splats = 4, Spreads = 3;

        // Front, middle and hind leg: where it starts, where the foot is on average, how far
        // that swings to the front and back, the lengths of its two long parts, and whether the
        // knee points forward.
        static readonly PointF[] Hip = { new PointF(8f, 3f), new PointF(5f, 3.8f), new PointF(-1.5f, 4f) };
        static readonly PointF[] Foot = { new PointF(13.5f, 10f), new PointF(4f, 15.8f), new PointF(-12.5f, 12.8f) };
        static readonly float[] Swing = { 4.6f, 5.8f, 5.6f }, Thigh = { 5.8f, 7.8f, 7.8f }, Shin = { 6.6f, 8.6f, 12.4f };

        readonly Color body, dark, wing, rim, light, guts;

        public RoachArt(Color body, Color guts)
        {
            this.body = body;
            this.guts = guts;
            dark = Mix(body, Color.Black, 0.5);
            wing = Mix(body, Color.FromArgb(206, 104, 40), 0.62);
            rim = Mix(body, Color.FromArgb(236, 176, 104), 0.62);
            light = Mix(body, Color.FromArgb(255, 214, 160), 0.8);
        }

        static Color Mix(Color a, Color b, double t)
        {
            return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        static Pen Round(Color c, float width)
        {
            return new Pen(c, width) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        }

        // Pale outlines keep the dark parts visible on a dark wallpaper.
        static Pen Halo(float width) { return Round(Color.FromArgb(70, 255, 232, 208), width); }

        /// <summary>Turns a direction on the screen into one of the drawing.</summary>
        /// <param name="angle">How far the drawing is turned, in degrees, clockwise.</param>
        static PointF Local(float x, float y, float angle)
        {
            double a = -angle * Math.PI / 180, c = Math.Cos(a), s = Math.Sin(a);
            return new PointF((float)(x * c - y * s), (float)(x * s + y * c));
        }

        // ---- Shadow and legs ----------------------------------------------------------------

        /// <param name="stride">Position in the step. Its three legs at a time stay on the ground while the body moves on.</param>
        public void Legs(Graphics g, float angle, int stride)
        {
            Shadow(g, angle);
            using (Pen halo = Halo(2.6f)) g.DrawPath(halo, Outline());
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 3; i++)
                {
                    bool first = (i % 2 == 0) == (side > 0);
                    double p = ((double)stride / Strides + (first ? 0 : 0.5)) % 1;
                    double reach, lift = 0;
                    if (p < 0.5) reach = 1 - 4 * p;                    // on the ground, so at the speed of the body
                    else
                    {
                        double t = (p - 0.5) * 2;
                        reach = -Math.Cos(t * Math.PI);
                        lift = Math.Sin(t * Math.PI);
                    }
                    Leg(g, i, side, Foot[i].X + (float)reach * Swing[i], Foot[i].Y * (float)(1 - 0.12 * lift));
                }
        }

        void Shadow(Graphics g, float angle)
        {
            PointF to = Local(1.1f, 1.9f, angle);
            using (var shade = new SolidBrush(Color.FromArgb(26, 0, 0, 0)))
                for (int i = 0; i < 4; i++)
                {
                    float w = 14.6f - i * 1.1f, h = 7.2f - i * 0.9f;
                    g.FillEllipse(shade, to.X - 2.6f - w, to.Y - h, 2 * w, 2 * h);
                }
        }

        void Leg(Graphics g, int i, int side, float footX, float footY)
        {
            // Bends the knee so that both parts keep their length.
            double dx = footX - Hip[i].X, dy = footY - Hip[i].Y, d = Math.Sqrt(dx * dx + dy * dy);
            double a = Thigh[i], b = Shin[i], reach = Math.Min(d, a + b - 0.05);
            double along = (a * a - b * b + reach * reach) / (2 * reach), off = Math.Sqrt(Math.Max(0, a * a - along * along));
            double ux = dx / d, uy = dy / d;
            // The knee is ahead of the line from hip to foot, for the front legs on the outside of it.
            var hip = new PointF(Hip[i].X, side * Hip[i].Y);
            double s = i == 0 ? -1 : 1;
            var knee = new PointF((float)(Hip[i].X + ux * along + s * uy * off), side * (float)(Hip[i].Y + uy * along - s * ux * off));
            var foot = new PointF(footX, side * footY);
            var toe = new PointF(footX + (i == 0 ? 1.4f : i == 1 ? -0.9f : -1.9f), side * (footY + (i == 0 ? 1.1f : i == 1 ? 1.9f : 1f)));
            using (Pen halo = Halo(2.7f)) g.DrawLines(halo, new[] { hip, knee, foot, toe });
            using (Pen thick = Round(Mix(body, wing, 0.35), 2f), thin = Round(Mix(body, wing, 0.12), 1.25f), claw = Round(body, 0.8f))
            using (Pen shine = Round(Color.FromArgb(110, light), 0.5f))
            {
                g.DrawLines(claw, new[] { foot, toe });
                g.DrawLine(thin, knee, foot);
                g.DrawLine(thick, hip, knee);
                g.DrawLine(shine, hip, knee);
                // Spines on the shin.
                float sx = foot.X - knee.X, sy = foot.Y - knee.Y, n = (float)Math.Sqrt(sx * sx + sy * sy);
                using (Pen spine = Round(dark, 0.45f))
                    for (int k = 1; k <= 3; k++)
                    {
                        float t = k * 0.25f, px = knee.X + sx * t, py = knee.Y + sy * t;
                        for (int w = -1; w <= 1; w += 2)
                            g.DrawLine(spine, px, py, px + (sx * 0.9f - w * sy) / n * 1.3f, py + (sy * 0.9f + w * sx) / n * 1.3f);
                    }
            }
        }

        // ---- Feelers ------------------------------------------------------------------------

        public void Feeler(Graphics g, int side, int sweep)
        {
            double a = -0.02 + 1.3 * sweep / (Sweeps - 1), length = 17;
            double x = 13.4, y = 1.4, tx, ty;
            do
            {
                length -= 0.25;
                tx = x + Math.Cos(a) * length;
                ty = y + Math.Sin(a) * length;
            }
            while (tx * tx + ty * ty > 23.2 * 23.2);
            // Leaves the head sideways and then curves to the front.
            double start = a + 0.35, end = a - 0.45;
            var p = new[] {
                new PointF((float)x, side * (float)y),
                new PointF((float)(x + Math.Cos(start) * length * 0.4), side * (float)(y + Math.Sin(start) * length * 0.4)),
                new PointF((float)(tx - Math.Cos(end) * length * 0.35), side * (float)(ty - Math.Sin(end) * length * 0.35)),
                new PointF((float)tx, side * (float)ty) };
            using (Pen halo = Halo(1.7f), hair = Round(dark, 0.65f), root = Round(dark, 1.1f))
            {
                g.DrawBezier(halo, p[0], p[1], p[2], p[3]);
                g.DrawBezier(hair, p[0], p[1], p[2], p[3]);
                g.DrawLine(root, p[0].X, p[0].Y, p[0].X + (p[1].X - p[0].X) * 0.45f, p[0].Y + (p[1].Y - p[0].Y) * 0.45f);
            }
        }

        // ---- Body ---------------------------------------------------------------------------

        static GraphicsPath Outline()
        {
            var p = new GraphicsPath(FillMode.Winding);
            p.AddEllipse(-17.5f, -5.9f, 24, 11.8f);
            p.AddEllipse(2.4f, -5.7f, 9.2f, 11.4f);
            p.AddEllipse(9.6f, -2.7f, 4.8f, 5.4f);
            return p;
        }

        // One wing case, on the side where y is positive.
        static GraphicsPath Wing()
        {
            var p = new GraphicsPath();
            p.AddBezier(5.5f, -0.6f, 5.6f, 3.4f, 4f, 5.5f, 0.5f, 5.7f);
            p.AddBezier(0.5f, 5.7f, -7f, 6.1f, -14.5f, 4.6f, -17.6f, 0.9f);
            p.AddBezier(-17.6f, 0.9f, -17.9f, 0f, -17f, -0.7f, -15f, -0.8f);
            p.CloseFigure();
            return p;
        }

        public void Body(Graphics g, float angle)
        {
            PointF sun = Local(-0.55f, -0.83f, angle);                 // always from the top left of the screen
            using (Pen tail = Round(dark, 1.1f))
                for (int side = -1; side <= 1; side += 2) g.DrawLine(tail, -15.5f, side * 2f, -20.3f, side * 4.4f);
            using (var under = new SolidBrush(dark)) g.FillEllipse(under, -17.2f, -5.6f, 22, 11.2f);
            WingCase(g, -1, sun);
            WingCase(g, 1, sun);
            Head(g, sun);
            Shield(g, sun);
        }

        void WingCase(Graphics g, int side, PointF sun)
        {
            GraphicsState state = g.Save();
            g.ScaleTransform(1, side);
            using (GraphicsPath path = Wing())
            using (var fill = new PathGradientBrush(path))
            using (Pen edge = Round(dark, 0.55f), vein = Round(Color.FromArgb(95, dark), 0.4f))
            {
                fill.CenterPoint = new PointF(-3f + sun.X * 4, 2.6f + side * sun.Y * 1.8f);
                fill.CenterColor = Mix(wing, light, 0.3 + 0.18 * side * sun.Y);
                fill.SurroundColors = new[] { Mix(body, wing, 0.3) };
                fill.FocusScales = new PointF(0.45f, 0.1f);
                g.FillPath(fill, path);
                g.DrawBezier(vein, 4.4f, 1.6f, -2f, 2.2f, -9f, 2f, -15.5f, 0.6f);
                g.DrawBezier(vein, 4f, 3f, -2f, 4f, -8f, 3.8f, -13.5f, 2.4f);
                g.DrawPath(edge, path);
            }
            g.Restore(state);
            using (var gloss = new SolidBrush(Color.FromArgb(58, 255, 240, 220)))
                if (side * sun.Y > -0.35f)
                {
                    g.FillEllipse(gloss, -10f + sun.X * 2, side * 2.9f + sun.Y * 0.7f - 0.8f, 11f, 1.6f);
                    g.FillEllipse(gloss, -6f + sun.X * 2, side * 2.9f + sun.Y * 0.7f - 0.5f, 6f, 1f);
                }
        }

        void Head(Graphics g, PointF sun)
        {
            using (var skull = new SolidBrush(Mix(body, dark, 0.6)))
            using (var eye = new SolidBrush(Color.FromArgb(16, 10, 8)))
            using (var glint = new SolidBrush(Color.FromArgb(190, 255, 250, 240)))
            {
                g.FillEllipse(skull, 9.6f, -2.8f, 5f, 5.6f);
                for (int side = -1; side <= 1; side += 2)
                {
                    g.FillEllipse(eye, 11.3f, side * 2.3f - 0.9f, 2f, 1.8f);
                    g.FillEllipse(glint, 12f + sun.X * 0.4f, side * 2.3f - 0.3f + sun.Y * 0.4f, 0.7f, 0.7f);
                }
            }
        }

        // Pale at the edge, with a dark blotch in the middle, like that of a real American cockroach.
        void Shield(Graphics g, PointF sun)
        {
            using (var edge = new SolidBrush(rim))
            using (Pen line = Round(dark, 0.6f))
            using (var blotch = new GraphicsPath(FillMode.Winding))
            {
                g.FillEllipse(edge, 2.4f, -5.6f, 9f, 11.2f);
                g.DrawEllipse(line, 2.4f, -5.6f, 9f, 11.2f);
                blotch.AddEllipse(3.7f, -4.3f, 5.6f, 4.9f);
                blotch.AddEllipse(3.7f, -0.6f, 5.6f, 4.9f);
                blotch.AddEllipse(3.3f, -1.6f, 6.8f, 3.2f);
                using (var fill = new SolidBrush(Mix(body, dark, 0.25))) g.FillPath(fill, blotch);
            }
            using (var gloss = new SolidBrush(Color.FromArgb(80, 255, 244, 228)))
            {
                g.FillEllipse(gloss, 6.9f + sun.X * 2.2f - 1.5f, sun.Y * 2.9f - 1.3f, 3f, 2.6f);
                g.FillEllipse(gloss, 6.9f + sun.X * 2.4f - 0.8f, sun.Y * 3.2f - 0.7f, 1.6f, 1.4f);
            }
        }

        // ---- Remains ------------------------------------------------------------------------

        /// <summary>A puddle that spreads from 0 to Spreads - 1.</summary>
        public void Guts(Graphics g, int splat, int spread)
        {
            float grown = spread == 0 ? 0.55f : spread == 1 ? 0.85f : 1;
            g.ScaleTransform(grown, grown);
            var rnd = new Random(splat * 7919 + 17);
            const int N = 18;
            var puddle = new PointF[N];
            for (int i = 0; i < N; i++)
            {
                double a = i * 2 * Math.PI / N, r = i % 3 == 0 ? 15.5 + rnd.NextDouble() * 5.5 : 11 + rnd.NextDouble() * 3;
                puddle[i] = new PointF((float)(Math.Cos(a) * r), (float)(Math.Sin(a) * r));
            }
            using (var edge = new SolidBrush(Mix(guts, Color.Black, 0.42)))
            using (var wet = new SolidBrush(guts))
            using (var pale = new SolidBrush(Mix(guts, Color.White, 0.35)))
            using (var gloss = new SolidBrush(Color.FromArgb(170, 255, 255, 245)))
            {
                g.FillClosedCurve(edge, puddle, FillMode.Winding, 0.6f);
                g.FillClosedCurve(wet, Shrunk(puddle, 0.88f, 0.3f), FillMode.Winding, 0.6f);
                g.FillClosedCurve(pale, Shrunk(puddle, 0.5f, -0.6f), FillMode.Winding, 0.6f);
                for (int i = 0; i < 11; i++)
                {
                    double a = rnd.NextDouble() * 2 * Math.PI, r = 17.5 + rnd.NextDouble() * 4;
                    float s = 0.9f + (float)rnd.NextDouble() * 2.1f, x = (float)(Math.Cos(a) * r), y = (float)(Math.Sin(a) * r);
                    g.FillEllipse(edge, x - s / 2 - 0.3f, y - s / 2 - 0.3f, s + 0.7f, s + 0.7f);
                    g.FillEllipse(wet, x - s / 2, y - s / 2, s, s);
                }
                for (int i = 0; i < 5; i++)
                {
                    double a = rnd.NextDouble() * 2 * Math.PI, r = 7 + rnd.NextDouble() * 4;
                    g.FillEllipse(gloss, (float)(Math.Cos(a) * r), (float)(Math.Sin(a) * r), 1.9f, 1.1f);
                }
            }
        }

        static PointF[] Shrunk(PointF[] points, float by, float up)
        {
            return Array.ConvertAll(points, p => new PointF(p.X * by, p.Y * by - up));
        }

        /// <summary>What is left of the roach, on top of the puddle. Its legs twitch.</summary>
        public void Crushed(Graphics g, float angle, int splat, int twitch)
        {
            var rnd = new Random(splat * 104729 + 5);
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 3; i++)
                {
                    float x = Foot[i].X + (float)(rnd.NextDouble() - 0.5) * 8, y = Foot[i].Y * (float)(0.75 + rnd.NextDouble() * 0.3);
                    if (twitch > 0 && (i + side + twitch) % 2 == 0) { x += twitch == 1 ? 1.6f : -1.3f; y -= 1.8f; }
                    Leg(g, i, side, x, y);
                }
            Feeler(g, 1, 2 + twitch);
            Feeler(g, -1, 6 - twitch);
            PointF sun = Local(-0.55f, -0.83f, angle);
            using (var under = new SolidBrush(dark)) g.FillEllipse(under, -16f, -5.8f, 21, 11.6f);
            using (var wet = new SolidBrush(guts)) g.FillEllipse(wet, -14f, -3.2f, 17, 6.4f);
            for (int side = -1; side <= 1; side += 2)                  // the wing cases have sprung apart
            {
                GraphicsState state = g.Save();
                g.TranslateTransform(4, side * 1.4f);
                g.RotateTransform(-side * (13 + (float)rnd.NextDouble() * 12));
                g.TranslateTransform(-4, 0);
                WingCase(g, side, sun);
                g.Restore(state);
            }
            GraphicsState before = g.Save();
            g.TranslateTransform(1.6f, (float)rnd.NextDouble() * 2 - 1);
            g.RotateTransform((float)rnd.NextDouble() * 24 - 12);
            Head(g, sun);
            Shield(g, sun);
            g.Restore(before);
            using (Pen crack = Round(Mix(guts, Color.White, 0.2), 0.9f))
                g.DrawLines(crack, new[] { new PointF(9.4f, -2.6f), new PointF(7.4f, -0.4f), new PointF(8f, 1f), new PointF(5.4f, 3.4f) });
        }
    }
}
