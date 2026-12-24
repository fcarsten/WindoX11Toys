using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WindoX11Toys.XNeko
{
    internal enum Pose
    {
        Sit, Wash, Scratch, Yawn, Sleep, Awake,
        // Running, clockwise from right.
        Right, DownRight, Down, DownLeft, Left, UpLeft, Up, UpRight,
        ClawRight, ClawDown, ClawLeft, ClawUp,
        CrouchRight, CrouchLeft, LeapRight, LeapLeft, FallRight, FallLeft, PawDown
    }

    /// <summary>Draws the cat on a grid of 32 by 32 units. Every pose has two frames.</summary>
    internal sealed class Cat
    {
        enum Eyes { Open, Closed, Wide }

        readonly Graphics g;
        readonly Pen line, thin;
        readonly Brush fur, pink = new SolidBrush(Color.FromArgb(0xF0, 0x8C, 0x96));
        readonly Color stripe;
        readonly bool tabby, b;
        float paw;
        public const float UsualPaw = 15;

        /// <summary>The part below the ground it is on, as a share of the size.</summary>
        public static double RoomBelow(Pose pose) 
        {
            return pose == Pose.Right || pose == Pose.Left ? 0.1 : pose == Pose.PawDown ? 1 - EdgeAt / 32 : 0;
        }

        /// <summary>Where the edge is that it lies on when it paws down.</summary>
        public const float EdgeAt = 20;

        Cat(Graphics g, Options opt, bool second)
        {
            this.g = g;
            b = second;
            tabby = opt.Tora;
            line = new Pen(opt.LineColor, 1.3f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
            thin = new Pen(opt.LineColor, 0.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            fur = new SolidBrush(opt.FurColor);
            stripe = Color.FromArgb(opt.FurColor.R * 6 / 10, opt.FurColor.G * 5 / 10, opt.FurColor.B * 4 / 10);
        }

        /// <param name="paw">How far down the paws are when it claws to the side or down, from 0 to 32.</param>
        public static void Draw(Graphics g, float size, Pose pose, bool second, Options opt, float paw = UsualPaw)
        {
            g.ScaleTransform(size / 32, size / 32);
            var cat = new Cat(g, opt, second) { paw = paw };
            cat.Draw(pose);
            cat.line.Dispose();
            cat.thin.Dispose();
            cat.fur.Dispose();
            cat.pink.Dispose();
        }

        void Draw(Pose pose)
        {
            switch (pose)
            {
                case Pose.Sit: Seated(); Head(16, 12, Eyes.Open, false); break;
                case Pose.Wash: Wash(); break;
                case Pose.Scratch: Scratch(); break;
                case Pose.Yawn: Seated(); Head(16, 12, Eyes.Closed, true); break;
                case Pose.Sleep: Sleep(); break;
                case Pose.Awake: Awake(); break;
                case Pose.Right: Side(0, false); break;
                case Pose.UpRight: Side(-38, false); break;
                case Pose.DownRight: Side(38, false); break;
                case Pose.Left: Side(0, true); break;
                case Pose.UpLeft: Side(-38, true); break;
                case Pose.DownLeft: Side(38, true); break;
                case Pose.Up: Back(false); break;
                case Pose.Down: Front(false); break;
                case Pose.ClawRight: Claw(false); break;
                case Pose.ClawLeft: Claw(true); break;
                case Pose.ClawUp: Back(true); break;
                case Pose.ClawDown: Front(true); break;
                case Pose.CrouchRight: Crouch(false); break;
                case Pose.CrouchLeft: Crouch(true); break;
                case Pose.LeapRight: Leap(false, -34); break;
                case Pose.LeapLeft: Leap(true, -34); break;
                case Pose.PawDown: PawDown(); break;
                case Pose.FallRight: Leap(false, 20); break;
                case Pose.FallLeft: Leap(true, 20); break;
            }
        }

        void Oval(float cx, float cy, float rx, float ry)
        {
            g.FillEllipse(fur, cx - rx, cy - ry, 2 * rx, 2 * ry);
            g.DrawEllipse(line, cx - rx, cy - ry, 2 * rx, 2 * ry);
        }

        // An outlined limb or tail along a curve.
        void Limb(float width, params PointF[] p)
        {
            using (var outer = new Pen(line.Color, width + 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (var inner = new Pen(fur, width) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawCurve(outer, p);
                g.DrawCurve(inner, p);
            }
        }

        static PointF P(float x, float y) { return new PointF(x, y); }

        void Stripes(params PointF[] pairs)
        {
            if (!tabby) return;
            using (var pen = new Pen(stripe, 1.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                for (int i = 0; i + 1 < pairs.Length; i += 2) g.DrawLine(pen, pairs[i], pairs[i + 1]);
        }

        void Ear(float x, float y, int side)
        {
            var p = new[] { P(x - side * 2.8f, y + 1.5f), P(x + side * 1.6f, y - 5.4f), P(x + side * 3.4f, y + 3.4f) };
            g.FillPolygon(fur, p);
            g.DrawLines(line, p);
            g.FillPolygon(pink, new[] { P(x - side * 0.8f, y + 0.6f), P(x + side * 1.4f, y - 3f), P(x + side * 2.3f, y + 1.6f) });
        }

        void Head(float x, float y, Eyes eyes, bool yawn)
        {
            Ear(x - 4.6f, y - 4.6f, -1);
            Ear(x + 4.6f, y - 4.6f, 1);
            Oval(x, y, 8.2f, 6.9f);
            Stripes(P(x, y - 6), P(x, y - 3.6f), P(x - 2.4f, y - 5.6f), P(x - 2f, y - 3.8f), P(x + 2.4f, y - 5.6f), P(x + 2f, y - 3.8f));
            using (var ink = new SolidBrush(line.Color))
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    float ex = x + s * 3.4f, ey = y - 0.4f;
                    if (eyes == Eyes.Closed) g.DrawArc(thin, ex - 1.6f, ey - 1.2f, 3.2f, 2.6f, 20, 140);
                    else if (eyes == Eyes.Open) g.FillEllipse(ink, ex - 1, ey - 1.6f, 2, 3.2f);
                    else
                    {
                        g.FillEllipse(Brushes.White, ex - 2, ey - 2.4f, 4, 4.8f);
                        g.DrawEllipse(thin, ex - 2, ey - 2.4f, 4, 4.8f);
                        g.FillEllipse(ink, ex - 0.9f, ey - 1f, 1.8f, 2.2f);
                    }
                    g.DrawLine(thin, x + s * 5.6f, y + 2.2f, x + s * 10.4f, y + 1.2f);
                    g.DrawLine(thin, x + s * 5.6f, y + 3.3f, x + s * 10.2f, y + 4.2f);
                }
                g.FillEllipse(pink, x - 1, y + 1.5f, 2, 1.5f);
                if (yawn)
                {
                    float open = b ? 2.6f : 1.7f;
                    g.FillEllipse(ink, x - 2.1f, y + 3f, 4.2f, open * 1.5f);
                    g.FillEllipse(pink, x - 1.3f, y + 3f + open * 0.7f, 2.6f, open * 0.7f);
                }
                else
                {
                    g.DrawArc(thin, x - 2.2f, y + 2f, 2.2f, 2.2f, 10, 150);
                    g.DrawArc(thin, x, y + 2f, 2.2f, 2.2f, 20, 150);
                }
            }
        }

        void SeatedBody()
        {
            Limb(2.2f, P(22, 28), P(27.5f, 27.5f), P(28.6f, 23), P(26.6f, 19.6f));
            Oval(16, 23.4f, 7.8f, 7.2f);
            Stripes(P(8.8f, 22), P(11.4f, 22.6f), P(8.8f, 25), P(11.4f, 25.2f), P(23.2f, 22), P(20.6f, 22.6f), P(23.2f, 25), P(20.6f, 25.2f));
        }

        void Seated()
        {
            SeatedBody();
            Oval(12.8f, 29.4f, 2.7f, 1.7f);
            Oval(19.2f, 29.4f, 2.7f, 1.7f);
        }

        void Wash()
        {
            SeatedBody();
            Oval(12.8f, 29.4f, 2.7f, 1.7f);
            Head(16, 12, Eyes.Closed, false);
            if (b) Limb(2.8f, P(21, 24), P(23.4f, 20), P(19.6f, 16.4f));
            else Limb(2.8f, P(21, 24), P(25, 18.6f), P(22.8f, 13));
        }

        void Scratch()
        {
            SeatedBody();
            Oval(12.8f, 29.4f, 2.7f, 1.7f);
            GraphicsState st = g.Save();
            g.TranslateTransform(15, 13);
            g.RotateTransform(b ? 13 : 9);
            Head(0, 0, Eyes.Closed, false);
            g.Restore(st);
            if (b) Limb(2.8f, P(19, 28), P(27, 24), P(24.6f, 12));
            else Limb(2.8f, P(19, 28), P(28.6f, 21), P(26, 8.6f));
        }

        void Sleep()
        {
            float breath = b ? 0.7f : 0;
            Oval(18.4f, 24.4f - breath / 2, 11.2f, 6.2f + breath / 2);
            Stripes(P(19, 18.9f), P(19, 21.6f), P(23, 19.6f), P(22.6f, 22), P(26.4f, 21.4f), P(25.4f, 23.2f));
            Limb(2.2f, P(28, 27), P(22, 30.2f), P(13, 29.8f));
            GraphicsState st = g.Save();
            g.TranslateTransform(9.4f, 23.4f);
            g.ScaleTransform(0.82f, 0.82f);
            Head(0, 0, Eyes.Closed, false);
            g.Restore(st);
            // Zzz
            Zed(b ? 17 : 15.6f, b ? 11.5f : 13, 2.6f);
            Zed(b ? 21.4f : 20, b ? 5.4f : 7, 3.8f);
        }

        void Zed(float x, float y, float s)
        {
            // Pale edge, so that it also shows on a dark background.
            using (var edge = new Pen(Color.FromArgb(190, fur == null ? Color.White : ((SolidBrush)fur).Color), 2.6f) { LineJoin = LineJoin.Round })
            {
                var p = new[] { P(x, y), P(x + s, y), P(x, y + s), P(x + s, y + s) };
                g.DrawLines(edge, p);
                g.DrawLines(line, p);
            }
        }

        void Awake()
        {
            Seated();
            Head(16, 13, Eyes.Wide, false);
            using (var mark = new Pen(Color.FromArgb(0xE8, 0x5A, 0x3C), 1.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                float up = b ? 0.8f : 0;
                g.DrawLine(mark, 16, 4 - up, 16, 1.6f - up);
                g.DrawLine(mark, 5.4f - up, 6, 3.4f - up, 4.2f);
                g.DrawLine(mark, 26.6f + up, 6, 28.6f + up, 4.2f);
            }
        }

        // Seen from the side, tilted for the diagonal directions.
        void Side(float tilt, bool left)
        {
            Flip(left);
            g.TranslateTransform(16, 17);
            g.RotateTransform(tilt);
            g.ScaleTransform(0.92f, 0.92f);
            g.TranslateTransform(-16, -17);
            Limb(2.2f, P(5, 17), P(1.6f, 13), P(b ? 3.6f : 1.2f, 8));
            if (b)
            {
                Limb(2.4f, P(8, 20), P(3.4f, 25));
                Limb(2.4f, P(18, 21), P(24.6f, 25.4f));
                Oval(12, 18, 9, 5.2f);
                Limb(2.4f, P(9, 21), P(6, 27));
                Limb(2.4f, P(17, 21.4f), P(21.4f, 27.4f));
            }
            else
            {
                Limb(2.4f, P(8, 21), P(12.4f, 26.4f));
                Limb(2.4f, P(18, 21), P(13.6f, 26.4f));
                Oval(12, 17.4f, 8.6f, 5.4f);
                Limb(2.4f, P(7, 21), P(9.4f, 27.4f));
                Limb(2.4f, P(17, 21.4f), P(16.6f, 27.4f));
            }
            Stripes(P(8, 13.4f), P(8.6f, 17), P(11.6f, 12.8f), P(12, 16.6f));
            g.TranslateTransform(22.4f, 13.4f);
            g.ScaleTransform(0.84f, 0.84f);
            Head(0, 0, Eyes.Open, false);
        }

        // Low on bent legs, about to jump.
        void Crouch(bool left)
        {
            Flip(left);
            Limb(2.2f, P(5, 24), P(1.8f, 21), P(b ? 3.4f : 1.4f, 16.6f));
            Limb(2.4f, P(7, 25), P(3.6f, 27.4f), P(8, 29.6f));
            Oval(12, 23.8f, 8.8f, 5.2f);
            Limb(2.4f, P(9, 26), P(6, 28), P(11, 29.6f));
            Limb(2.4f, P(18, 26.4f), P(20, 29.6f));
            Stripes(P(8, 19.6f), P(8.6f, 23), P(11.6f, 19), P(12, 22.6f));
            g.TranslateTransform(22, 20);
            g.ScaleTransform(0.84f, 0.84f);
            Head(0, 0, Eyes.Wide, false);
        }

        // Lying on an edge, looking over it, with a paw reaching down in turns.
        void PawDown()
        {
            Limb(2.2f, P(24, 16), P(28.6f, 14), P(28, 8), P(b ? 30 : 26.4f, 4.4f));
            Oval(17.4f, 13.2f, 10, 5.6f);
            Stripes(P(21, 8.4f), P(20.6f, 11.6f), P(24.2f, 9.6f), P(23.4f, 12.4f));
            float up = EdgeAt + 1.6f;
            Limb(2.8f, P(11, 16.6f), P(10.4f, 20), P(10.6f, b ? up : paw));
            Limb(2.8f, P(21, 16.6f), P(21.6f, 20), P(21.4f, b ? paw : up));
            Head(16, 13.6f, Eyes.Open, false);
        }

        // In the air with stretched legs, tilted up or down.
        void Leap(bool left, float tilt)
        {
            Flip(left);
            g.TranslateTransform(16, 17);
            g.RotateTransform(tilt);
            g.ScaleTransform(0.74f, 0.74f);
            g.TranslateTransform(-16, -17);
            float d = b ? 0.8f : -0.8f;
            Limb(2.2f, P(4, 17), P(0.4f, 15), P(-1.6f, 11 + d));
            Limb(2.4f, P(7, 19.6f), P(2, 22), P(-1.6f, 24.6f + d));
            Limb(2.4f, P(19, 20), P(25, 22.4f), P(29.6f, 21.4f - d));
            Oval(12, 17.4f, 9.6f, 4.8f);
            Limb(2.4f, P(8, 20.6f), P(4, 24), P(1.4f, 27.4f - d));
            Limb(2.4f, P(17, 21), P(22, 25), P(27.4f, 25.4f + d));
            Stripes(P(8, 13.8f), P(8.6f, 17), P(11.6f, 13.2f), P(12, 16.6f));
            g.TranslateTransform(22.8f, 13.2f);
            g.ScaleTransform(0.84f, 0.84f);
            Head(0, 0, Eyes.Wide, false);
        }

        void Flip(bool left)
        {
            if (!left) return;
            g.TranslateTransform(32, 0);
            g.ScaleTransform(-1, 1);
        }

        // Running away from the viewer, or clawing at something above.
        void Back(bool claw)
        {
            float d = b ? 2.2f : -2.2f;
            if (claw)
            {
                Limb(2.8f, P(11.6f, 17), P(9, 5 - d));
                Limb(2.8f, P(20.4f, 17), P(23, 5 + d));
            }
            else
            {
                Limb(2.6f, P(11, 14), P(9.4f, 7.6f - d));
                Limb(2.6f, P(21, 14), P(22.6f, 7.6f + d));
            }
            Limb(2.6f, P(12, 26), P(10.6f, 29 + d / 2));
            Limb(2.6f, P(20, 26), P(21.4f, 29 - d / 2));
            Oval(16, 21, 6.6f, 7.8f);
            Stripes(P(13, 19), P(19, 19), P(12.6f, 22), P(19.4f, 22));
            Ear(11.4f, 8.4f, -1);
            Ear(20.6f, 8.4f, 1);
            Oval(16, 12.6f, 7.6f, 6);
            Stripes(P(16, 7.6f), P(16, 11), P(13, 8.2f), P(13.4f, 11), P(19, 8.2f), P(18.6f, 11));
            Limb(2, P(16, 26), P(b ? 18.4f : 13.6f, 23), P(16, 18.6f));
        }

        // Running towards the viewer, or clawing at something below.
        void Front(bool claw)
        {
            float d = b ? 2.2f : -2.2f;
            Limb(2.2f, P(18, 12), P(b ? 24 : 21, 6), P(b ? 23 : 25, 2.4f));
            Oval(16, 18, 6.4f, 7);
            if (claw)
            {
                Limb(2.8f, P(12, 22), P(10.6f, 28 + d));
                Limb(2.8f, P(20, 22), P(21.4f, 28 - d));
            }
            else
            {
                Limb(2.6f, P(12.6f, 23), P(12, 27.2f + d));
                Limb(2.6f, P(19.4f, 23), P(20, 27.2f - d));
            }
            Head(16, claw ? 15.6f : 14.6f, claw ? Eyes.Closed : Eyes.Open, false);
        }

        // Standing up against a wall.
        void Claw(bool left)
        {
            Flip(left);
            float d = b ? 2.4f : -2.4f;
            Limb(2.2f, P(8, 27), P(3, 26), P(2, 20));
            Limb(2.8f, P(18, 20), P(28.8f, paw - 2 + d));
            GraphicsState st = g.Save();
            g.TranslateTransform(12.6f, 22);
            g.RotateTransform(18);
            Oval(0, 0, 5.8f, 8);
            Stripes(P(-5, -2), P(-2, -2), P(-5.4f, 1), P(-2.2f, 1));
            g.Restore(st);
            Limb(2.8f, P(17, 22), P(28.6f, paw + 2 - d));
            Oval(10, 29.4f, 3, 1.7f);
            Oval(16, 29.4f, 3, 1.7f);
            g.TranslateTransform(16.4f, 11.4f);
            g.ScaleTransform(0.86f, 0.86f);
            Head(0, 0, Eyes.Open, false);
        }
    }
}
