using System;
using System.Collections.Generic;
using System.Linq;

namespace WindoX11Toys.XBirds
{
    internal enum Act
    {
        Stand, Walk, Peck, Preen, Sleep, Crouch, Cling,      // from the side
        Perch, Shuffle, Groom, Doze, Flutter,                // from the front, on something thin
        Fly, Glide, Bound, Brake, Strike,                    // from the side
        Soar, Tuck, Dive                                     // from below or above, with the wings open, half closed and closed
    }

    /// <summary>Where the head points. Back means over the shoulder, and Front at the viewer.</summary>
    internal enum Look { Ahead, Up, Down, Front, Back, BackUp }

    /// <summary>One picture of a bird. All of them face to the right, or turn the head there.</summary>
    internal struct Pose : IEquatable<Pose>
    {
        public Act Act;
        /// <summary>Of a movement. Some of them go round, and then this is a part of <see cref="FullCycle"/>. From below or above: how far it has rolled, see <see cref="BirdArt.Rolls"/>.</summary>
        public int Frame;
        public Look Look;
        /// <summary>In flight: how much it climbs, in degrees. From below or above: the heading, counterclockwise from the right.</summary>
        public int Angle;

        public Pose(Act act, int frame = 0, Look look = Look.Ahead, int angle = 0) { Act = act; Frame = frame; Look = look; Angle = angle; }

        /// <summary>Can be divided by most numbers of frames.</summary>
        public const int FullCycle = 240;

        /// <summary>A movement that goes round and round.</summary>
        /// <param name="turns">How often it has gone round.</param>
        public static Pose Cycle(Act act, double turns, int angle = 0) { return new Pose(act, (int)(turns * FullCycle) % FullCycle, Look.Ahead, angle); }

        public bool IsCycle { get { return Act == Act.Walk || Act == Act.Fly || Act == Act.Preen || Act == Act.Groom; } }

        public bool Equals(Pose o) { return Act == o.Act && Frame == o.Frame && Look == o.Look && Angle == o.Angle; }
        public override bool Equals(object o) { return o is Pose && Equals((Pose)o); }
        public override int GetHashCode() { return ((int)Act * 97 + Frame) * 97 * 7 + (int)Look * 1000 + Angle; }
    }

    /// <summary>An open wing. Turns places on it into places next to the bird.</summary>
    internal sealed class WingShape
    {
        readonly double x, y, tipX, tipY, chordX, chordY;

        public WingShape(double x, double y, double tipX, double tipY, double chordX, double chordY)
        {
            this.x = x; this.y = y; this.tipX = tipX; this.tipY = tipY; this.chordX = chordX; this.chordY = chordY;
        }

        /// <param name="points">Pairs: from the shoulder to the tip, and from the front to the back.</param>
        public double[] Map(params double[] points)
        {
            var r = new double[points.Length];
            for (int i = 0; i < r.Length; i += 2)
            {
                r[i] = x + points[i] * tipX + points[i + 1] * chordX;
                r[i + 1] = y + points[i] * tipY + points[i + 1] * chordY;
            }
            return r;
        }

        public double[] Area(double u0, double v0, double u1, double v1) { return Map(u0, v0, u1, v0, u1, v1, u0, v1); }
    }

    /// <summary>A picture and where the feet of the bird are in it.</summary>
    internal sealed class Picture
    {
        public Sprite Sprite;
        public int FeetX, FeetY;

        /// <summary>Where the left edge belongs if the feet are at x.</summary>
        public int LeftOf(int x, bool mirror) { return x - (mirror ? Sprite.Width - FeetX : FeetX); }
    }

    /// <summary>Draws a kind of bird in all its poses, when they are needed.</summary>
    internal sealed class BirdArt : IBirdArt
    {
        /// <summary>The frame of <see cref="Act.Peck"/> between standing and pecking.</summary>
        public const int Bending = 2;
        public const int Flaps = 6, Steps = 4, Headings = 16;
        /// <summary>Steps of a full roll. The first shows the lower side, the one in the middle the back.</summary>
        public const int Rolls = 12, FromBelow = 0, FromAbove = 6;
        /// <summary>The nearest of the angles that are drawn for a heading in degrees.</summary>
        public static int Heading(double degrees) { return (((int)Math.Round(degrees * Headings / 360) % Headings + Headings) % Headings) * 360 / Headings; }
        // Of the wings, in degrees above level, and how far they are stretched.
        static readonly double[] flapAngle = { 62, 30, -12, -46, -22, 26 }, flapReach = { 1, 1.05, 1.05, 0.95, 0.72, 0.72 };

        readonly Figure fig;
        readonly int scale;
        readonly bool dither;
        readonly Dictionary<Pose, Picture> known = new Dictionary<Pose, Picture>();
        readonly List<double[]> neck = new List<double[]>();       // the middle of a long one, up to the head

        /// <param name="scale">Pixels per dot.</param>
        /// <param name="dither">Mixes the shades in a pattern where they meet.</param>
        public BirdArt(Figure fig, int scale, bool dither = false)
        {
            this.fig = fig;
            this.scale = scale;
            this.dither = dither;
        }

        public Picture Get(Pose pose)
        {
            if (pose.IsCycle) pose.Frame = pose.Frame * (pose.Act == Act.Fly ? Flaps : pose.Act == Act.Walk ? fig.Steps : 2) / Pose.FullCycle;
            Picture pic;
            if (known.TryGetValue(pose, out pic)) return pic;
            int room = (int)Math.Max(fig.Span * 1.3 + fig.Long * 2 + fig.Tail + 6, fig.Leg + fig.High * (2 - fig.NeckY) + fig.HeadSize * 2.5 + 6);
            var p = new Painter(-room, -room, room, room) { Dither = dither };
            if (pose.Act >= Act.Soar) DrawRolling(p, pose);
            else if (pose.Act >= Act.Perch && pose.Act <= Act.Flutter) DrawFront(p, pose);
            else DrawSide(p, pose);
            pic = new Picture();
            pic.Sprite = p.ToSprite(scale, out pic.FeetX, out pic.FeetY);
            return known[pose] = pic;
        }

        // ---- From the side ----

        void DrawSide(Painter p, Pose pose)
        {
            Act act = pose.Act;
            bool air = act >= Act.Fly;
            double l = fig.Long * (air ? 1.06 : 1), h = air ? fig.High * (0.80 - 0.22 * fig.Sleek) : GroundHigh, r = fig.HeadSize * (air ? 0.94 : 1);
            bool open = act == Act.Fly || act == Act.Glide || act == Act.Brake || act == Act.Strike || act == Act.Walk && fig.Balances;
            double angle = act == Act.Peck ? (pose.Frame == Bending ? 6 : -14 - 12 * pose.Frame) : act == Act.Cling ? 74 : act == Act.Brake ? 48 : act == Act.Strike ? 30 :
                act == Act.Crouch || act == Act.Sleep ? 6 : air ? pose.Angle : act == Act.Walk ? fig.Stance - 4 : fig.Stance;
            double bend = 0;
            if ((act == Act.Stand || act == Act.Walk || act == Act.Preen) && fig.Cocked == 0) angle = OnGround(angle, l, h, out bend);
            double leg = act == Act.Crouch || act == Act.Sleep ? fig.Leg * 0.35 : fig.Leg;
            double turn = angle * Math.PI / 180;
            double below = Below(turn, l, h);
            double bx = 0, by = air ? 0 : act == Act.Cling ? 0 : -leg - below + 0.6;
            if (act == Act.Cling) bx = -leg - h;
            // Long legs are steepest in the middle of a step, so the body is highest there.
            double cycle = (double)pose.Frame / fig.Steps, swing = act == Act.Walk && fig.Pace > 0 ? Math.Cos(4 * Math.PI * (cycle - 0.05)) : 0;
            by += 0.6 * swing;
            if (act == Act.Walk && fig.Pace == 0 && pose.Frame % 2 == 1) by -= 0.8;
            double fat = act == Act.Sleep ? 1.1 : 1;

            WingShape near = null, far = null;
            if (open)
            {
                double up, reach = 1, sweep = 0.30, down = 0;
                if (act == Act.Fly) { up = flapAngle[pose.Frame]; reach = flapReach[pose.Frame]; sweep = 0.22 + (reach < 0.8 ? 0.35 : 0.1); }
                else if (act == Act.Glide) { up = 22; down = 0.66; }
                else if (act == Act.Walk) { up = pose.Frame % 2 == 0 ? 52 : 46; reach = 0.68; sweep = 0.36; }
                else if (act == Act.Brake) { up = pose.Frame == 0 ? 58 : 34; sweep = -0.05; }
                else { up = 56; sweep = 0.05; }
                double rise = Math.Sin(up * Math.PI / 180) * fig.Span * reach, side = Math.Cos(up * Math.PI / 180) * fig.Span * reach;
                // Seen a little from above. The near wing shows its upper side, also when it is level.
                double tip = -rise * 0.95 + side * (0.30 + down), flat = Math.Max(0, 1 - Math.Abs(tip) / (0.45 * fig.Span));
                near = new WingShape(0.42 * l, -0.45 * h, -sweep * fig.Span, tip, -fig.Chord, (0.10 + 0.4 * flat) * fig.Chord);
                far = new WingShape(0.62 * l, (up > 20 ? -0.50 : -0.1) * h, -sweep * fig.Span + fig.Span * 0.34, -rise * 0.88 - side * 0.20, -fig.Chord * 0.85, 0);
            }

            p.SetFrame(bx, by, angle);
            if (far != null) OpenWing(p, far, true);

            if (fig.Tail > 0)
            {
                // Seen from its edge in level flight.
                double thin = air ? 1 - 0.4 * fig.Sleek : 1, wide = fig.TailWidth * thin;
                double end = act == Act.Brake || act == Act.Strike ? fig.TailEnd * 2 : fig.TailEnd * thin, lift = act == Act.Cling ? -h * 0.35 : 0;
                double a = (act == Act.Brake ? -25 : act == Act.Cling ? -14 : fig.TailAngle) * Math.PI / 180, x0 = -0.72 * l, y0 = -0.18 * h, x1 = -0.8 * l - fig.Tail;
                double drop = -Math.Tan(a) * fig.Tail - lift * 0;
                if (bend > 0)
                {
                    double[] root = p.At(x0, y0);
                    double less = (angle - bend) * Math.PI / 180;
                    p.SetFrame(root[0] - x0 * Math.Cos(less) - y0 * Math.Sin(less), root[1] + x0 * Math.Sin(less) - y0 * Math.Cos(less), angle - bend);
                }
                if (fig.Cocked > 0 && !air && act != Act.Cling)
                {
                    double[] root = p.At(-0.78 * l, -0.25 * h);
                    p.SetFrame(root[0] - x0 * Math.Cos(turn - fig.Cocked * Math.PI / 180), root[1] + x0 * Math.Sin(turn - fig.Cocked * Math.PI / 180), angle - fig.Cocked);
                    y0 = drop = 0;
                }
                int tail = p.Add(fig.TailColor, new[] { x0, y0 - wide / 2, x1 + (fig.Wedge ? fig.Tail * 0.3 : 0), y0 + drop - end / 2, x1 - 0.7, y0 + drop, x1 + (fig.Wedge ? fig.Tail * 0.3 : 0), y0 + drop + end / 2, x0, y0 + wide / 2 }, false);
                fig.MarkTail(p, tail);
                p.SetFrame(bx, by, angle);
            }

            // Where the head goes.
            double[] n = p.At(fig.NeckX * l, fig.NeckY * h);
            double hx = n[0], hy = n[1], tilt = 0, f = 1;
            Look look = pose.Look;
            if (air) { double[] q = p.At((0.98 + fig.NeckOut) * l, -0.32 * h); hx = q[0]; hy = q[1]; tilt = act == Act.Brake || act == Act.Strike ? -10 : angle * 0.7; }
            else if (act == Act.Peck && pose.Frame == Bending)
            {
                double[] q = p.At(l, 0);
                hx = (hx + q[0] + r * (fig.NeckBent ? 3.3 : 1.1)) / 2;
                hy = (hy + (fig.NeckBent ? q[1] * 0.55 : Math.Min(q[1] - r * 0.3, -r * 1.9))) / 2;
                tilt = -15;
            }
            else if (act == Act.Peck)
            {
                double[] q = p.At(l, 0);
                hx = q[0] + r * (pose.Frame == 0 ? 1.15 : 0.95);
                hy = pose.Frame == 0 ? Math.Min(q[1] - r * 0.3, -r * 1.9) : -r * 0.8 - fig.Beak * 0.75;
                tilt = pose.Frame == 0 ? -30 : -58;
                // A long neck reaches out.
                if (fig.NeckBent) { hx += r * (pose.Frame == 0 ? 2.2 : 1.2); if (pose.Frame == 0) hy = q[1] * 0.55; }
            }
            else if (act == Act.Preen)
            {
                double[] q = pose.Frame == 0 ? p.At(0.42 * l, -1.12 * h) : p.At(0.30 * l, -0.98 * h);
                if (fig.LongNeck != null) q = pose.Frame == 0 ? p.At(0.30 * l, -1.30 * h - r) : p.At(0.22 * l, -1.05 * h - r);
                hx = q[0]; hy = q[1]; f = -1; tilt = pose.Frame == 0 ? -38 : -62;
            }
            else if (act == Act.Sleep) { double[] q = fig.LongNeck != null ? p.At(0.25 * l, -0.85 * h - 0.6 * r) : p.At(0.45 * l, -0.95 * h); hx = q[0]; hy = q[1]; f = -1; tilt = -24; }
            else if (act == Act.Cling)
            {
                double[] q = p.At(0.98 * l, 0.05 * h);
                hx = q[0] + (pose.Frame == 1 ? 1.2 : -1.4); hy = q[1] - r * 0.4;
                tilt = pose.Frame == 1 ? 4 : 10;
            }
            else if (act == Act.Walk && fig.Pace > 0) hx -= swing;
            else if (act == Act.Walk) hx += pose.Frame == 0 || pose.Frame == 3 ? 1.2 : -0.8;
            else if (act == Act.Crouch) { hx += 0.6; hy += 1; }
            if (!air && (act == Act.Stand || act == Act.Crouch || act == Act.Walk || act == Act.Cling))
            {
                if (look == Look.Up) tilt += fig.LookUp;
                if (look == Look.Down) { tilt -= 34; hx += 0.4; hy += 0.6; }
                if (look == Look.Back || look == Look.BackUp) { f = -1; hx -= 0.5; if (look == Look.BackUp) tilt += 28; }
            }
            else look = Look.Ahead;

            if (act == Act.Walk)
            {
                // Whole dots away from where it is when the bird stands, or the beak and the eyes would change with every step.
                double[] still = HeadAtRest(p);
                hx = still[0] + Math.Round(hx - still[0]);
                hy = still[1] + Math.Round(hy - still[1]);
                p.SetFrame(bx, by, angle);
            }

            if (fig.Trousers && act != Act.Cling && leg > 2 && (!air || act == Act.Brake || act == Act.Strike))
                for (int i = 0; i < 2; i++) Trouser(p, air ? LegInAir(p, act, bx, by, angle, h, i) : LegOnGround(pose, leg, i), air, i == 0);
            p.SetFrame(bx, by, angle);
            int body = p.Add(fig.Body, BodyShape(l, h * fat, fig.Shoulders * (1 - (air ? fig.Sleek : fig.Lean))));
            // The neck belongs to the body, so that they share their marks.
            double[] c = Local(p, hx, hy, bx, by, angle);
            if (!(act == Act.Preen || act == Act.Sleep)) { if (fig.NeckBent) BentNeck(p, c[0], c[1], l, h, r, angle); else NeckShape(p, c[0], c[1], l, h, r); }
            // Bent back from the breast to the head.
            else if (fig.LongNeck == null) p.Extend(fig.Body, new[] { 0.98 * l, -0.05 * h, 0.90 * l, -0.75 * h, c[0] + 0.95 * r, c[1] - 0.45 * r, c[0], c[1] - 0.3 * r, 0.2 * l, -0.5 * h });
            else p.Patch(body, fig.Body, new double[] { 0, 0, 0, 0, 0, 0 }, false);
            fig.Bowed = act == Act.Peck;
            fig.MarkBody(p, body);
            if (fig.LongNeck != null && (act == Act.Preen || act == Act.Sleep)) NeckLaidBack(p, body, c[0], c[1], l, h, r);

            int wing = 0;
            if (!open)
            {
                wing = p.Add(fig.Wing, new[] { 0.52 * l, -0.45 * h, 0.15 * l, -0.78 * h, -0.5 * l, -0.62 * h, -1.12 * l - fig.Tail * 0.22, -0.10 * h, -0.75 * l, 0.28 * h, -0.1 * l, 0.52 * h, 0.38 * l, 0.22 * h }, true, true);
                fig.MarkWing(p, wing);
            }

            fig.Alert = look == Look.Up || look == Look.Front || act == Act.Crouch || act == Act.Brake;
            int head = AddHead(p, hx, hy, tilt, f, r, look, act == Act.Peck && pose.Frame != Bending || act == Act.Preen || act == Act.Sleep || f < 0);

            if (near != null)
            {
                p.SetFrame(bx, by, angle);
                wing = OpenWing(p, near, false);
            }

            p.Reduce(body, head);
            p.SetFrame(bx, by, angle);
            if (!open) fig.Feathers(p, wing);
            else WingFeathers(p, near, wing);
            if (fig.Skin != null) BareSkin(p, body, head, hx, hy, r, f, look == Look.Front);
            p.Surround();
            DrawEyes(p, hx, hy, tilt * f, r, f, look, act == Act.Sleep, head);
            DrawLegs(p, pose, bx, by, angle, leg, h);
        }

        double GroundHigh { get { return fig.High * (1 - 0.18 * fig.Lean); } }

        // From the middle of the body down to its lower side.
        static double Below(double turn, double l, double h) { return Math.Sqrt(Math.Pow(h * Math.Cos(turn), 2) + Math.Pow(l * 0.55 * Math.Sin(turn), 2)); }

        double[] HeadAtRest(Painter p)
        {
            double angle = fig.Stance, bend;
            if (fig.Cocked == 0) angle = OnGround(angle, fig.Long, GroundHigh, out bend);
            p.SetFrame(0, -fig.Leg - Below(angle * Math.PI / 180, fig.Long, GroundHigh) + 0.6, angle);
            return p.At(fig.NeckX * fig.Long, fig.NeckY * GroundHigh);
        }

        // Leans forward, and bends the tail up a little, until that does not reach into the ground.
        double OnGround(double angle, double l, double h, out double bend)
        {
            for (bend = 0; angle > 8; angle--)
            {
                double a = angle * Math.PI / 180, by = -fig.Leg - Below(a, l, h) + 0.6;
                double root = by + 0.72 * l * Math.Sin(a) - 0.18 * h * Math.Cos(a);
                for (bend = 0; bend <= Math.Min(16, angle); bend += 4)
                {
                    double b = (angle - bend) * Math.PI / 180;
                    if (root + (0.08 * l + fig.Tail) * Math.Sin(b) + fig.TailEnd / 2 * Math.Cos(b) < 0) return angle;
                }
            }
            bend = 0;
            return angle;
        }

        int AddHead(Painter p, double hx, double hy, double tilt, double f, double r, Look look, bool edge)
        {
            p.SetFrame(hx, hy, tilt * f);
            fig.Crest(p, r, f);
            int head;
            if (look == Look.Front)
            {
                head = p.Add(fig.Head, Painter.Oval(0, 0, r, r * 0.96), true, true);
                fig.MarkFace(p, head, r);
                fig.BillFront(p, r);
            }
            else
            {
                double beak = fig.Beak;
                if (look == Look.Up) fig.Beak += fig.BeakUp;
                fig.Bill(p, r, f);
                fig.Beak = beak;
                head = p.Add(fig.Head, Painter.Oval(0, 0, r * 1.02 * fig.HeadLong, r * 0.95 * fig.HeadFlat), true, edge);
                fig.MarkHead(p, head, r, f);
            }
            return head;
        }

        static double[] Local(Painter p, double x, double y, double bx, double by, double degrees)
        {
            double a = degrees * Math.PI / 180, dx = x - bx, dy = y - by;
            return new[] { dx * Math.Cos(a) - dy * Math.Sin(a), dx * Math.Sin(a) + dy * Math.Cos(a) };
        }

        double[] BodyShape(double l, double h, double s)
        {
            double nape = fig.Straight ? 0.6 : 0.78 + 0.14 * s, top = fig.Straight ? 0.86 : 0.98;
            return new[] { 1.0 * l, -0.12 * h, 0.72 * l, -nape * h, 0.15 * l, -top * h, -0.45 * l, -(0.76 - 0.1 * s) * h, -0.98 * l, -0.32 * h, -1.02 * l, 0.02 * h,
                -0.55 * l, (0.66 - 0.2 * s) * h, 0.08 * l, (1 - 0.08 * s) * h, 0.62 * l, (0.84 + 0.2 * s) * h, 0.95 * l, (0.36 + 0.2 * s) * h };
        }

        void NeckShape(Painter p, double cx, double cy, double l, double h, double r)
        {
            // From the shoulders to the head.
            double w = fig.Neck * r * (cy > -0.6 * h ? 0.78 : 1), sx = 0.52 * l, sy = -0.28 * h, dx = cx - sx, dy = cy - sy, d = Math.Max(0.1, Math.Sqrt(dx * dx + dy * dy));
            double nx = -dy / d, ny = dx / d;
            if (fig.Straight)
            {
                // From the top of the back to where that line touches the back of the head.
                double x0 = -0.3 * l, y0 = -0.8 * h, ex = cx - x0, ey = cy - y0, e = Math.Sqrt(ex * ex + ey * ey), round = 0.93 * r;
                double way = Math.Atan2(ey, ex) - Math.Asin(Math.Min(1, round / e)), far = Math.Sqrt(Math.Max(0, e * e - round * round));
                p.Extend(fig.Body, new[] { 0.1 * l, 0, 0.82 * l, 0.1 * h, cx + nx * w * 0.8, cy + ny * w * 0.8, cx, cy, x0 + Math.Cos(way) * far, y0 + Math.Sin(way) * far, x0, y0 });
                return;
            }
            p.Extend(fig.Body, new[] { sx + nx * w * 1.35, sy + ny * w * 1.35, cx + nx * w, cy + ny * w, cx + dx / d * r * 0.3, cy + dy / d * r * 0.3, cx - nx * w, cy - ny * w, sx - nx * w * 1.35, sy - ny * w * 1.35 });
        }

        // Along a curve that starts level at the breast and ends upright at the head.
        void BentNeck(Painter p, double cx, double cy, double l, double h, double r, double degrees)
        {
            const int parts = 8;
            neck.Clear();
            double a = degrees * Math.PI / 180, x0 = 0.5 * l, y0 = -0.15 * h, dx = cx - x0, dy = cy - y0;
            // The same way without the slant of the body.
            double ahead = dx * Math.Cos(a) + dy * Math.Sin(a) + 0.5 * r, bendX = x0 + ahead * Math.Cos(a), bendY = y0 + ahead * Math.Sin(a);
            var shape = new double[4 * parts + 4];
            for (int i = 0; i <= parts; i++)
            {
                double t = (double)i / parts, u = 1 - t, x = u * u * x0 + 2 * u * t * bendX + t * t * cx, y = u * u * y0 + 2 * u * t * bendY + t * t * cy;
                double sx = u * (bendX - x0) + t * (cx - bendX), sy = u * (bendY - y0) + t * (cy - bendY), d = Math.Max(0.1, Math.Sqrt(sx * sx + sy * sy));
                double w = fig.Neck * r * (1 + 1.5 * u * u);
                neck.Add(p.At(x, y));
                shape[2 * i] = x - sy / d * w;
                shape[2 * i + 1] = y + sx / d * w;
                shape[4 * parts + 2 - 2 * i] = x + sy / d * w;
                shape[4 * parts + 3 - 2 * i] = y - sx / d * w;
            }
            // Its light would end where the body starts.
            p.Extend(fig.Body, shape, cy > 0 ? -0.2 : 0);
        }

        // Up from the breast, and in a bow back to the head.
        void NeckLaidBack(Painter p, int body, double cx, double cy, double l, double h, double r)
        {
            const int parts = 12;
            neck.Clear();
            double x0 = 0.62 * l, y0 = -0.2 * h, x1 = 1.35 * l, y1 = -1.0 * h, x2 = 0.95 * l, y2 = cy - 2.6 * r;
            var shape = new double[4 * parts + 4];
            for (int i = 0; i <= parts; i++)
            {
                double t = (double)i / parts, u = 1 - t, a = u * u * u, b = 3 * u * u * t, c = 3 * u * t * t, d = t * t * t;
                double sx = u * u * (x1 - x0) + 2 * u * t * (x2 - x1) + t * t * (cx - x2), sy = u * u * (y1 - y0) + 2 * u * t * (y2 - y1) + t * t * (cy - y2), s = Math.Max(0.1, Math.Sqrt(sx * sx + sy * sy));
                double x = a * x0 + b * x1 + c * x2 + d * cx, y = a * y0 + b * y1 + c * y2 + d * cy, w = fig.Neck * r * (0.92 + 1.3 * u * u);
                neck.Add(p.At(x, y));
                shape[2 * i] = x - sy / s * w;
                shape[2 * i + 1] = y + sx / s * w;
                shape[4 * parts + 2 - 2 * i] = x + sy / s * w;
                shape[4 * parts + 3 - 2 * i] = y - sx / s * w;
            }
            p.Extend(fig.Body, shape);
            if (fig.Skin != null) return;
            // The part next to the head.
            int from = 7;
            var upper = new double[4 * (parts - from) + 4];
            Array.Copy(shape, 2 * from, upper, 0, upper.Length);
            p.Patch(body, fig.LongNeck, upper);
        }

        // Thin, hairy feathers on the upper neck, with more and more skin between them. It ends nowhere sharply.
        void BareSkin(Painter p, int body, int head, double hx, double hy, double r, double f, bool front)
        {
            var way = new double[neck.Count];          // to the head
            for (int i = neck.Count - 2; i >= 0; i--) way[i] = way[i + 1] + Distance(neck[i], neck[i + 1]);
            p.Each(body, (x, y, tone, color) =>
            {
                double best = double.MaxValue, along = 0, across = 0;
                for (int i = 0; i + 1 < neck.Count; i++)
                {
                    double dx = neck[i + 1][0] - neck[i][0], dy = neck[i + 1][1] - neck[i][1], length = Math.Max(0.01, dx * dx + dy * dy);
                    double t = Math.Max(0, Math.Min(1, ((x - neck[i][0]) * dx + (y - neck[i][1]) * dy) / length)), ax = x - neck[i][0] - t * dx, ay = y - neck[i][1] - t * dy, d = ax * ax + ay * ay;
                    if (d >= best) continue;
                    best = d;
                    along = way[i] + t * (way[i + 1] - way[i]);
                    across = (ax * dy - ay * dx) / Math.Sqrt(length);
                }
                double bare = 1 - (along - 3) / (0.62 * way[0]);
                return best > r * r ? color : Through(color, tone, Math.Min(1, bare), across, along);
            });
            double cx = front ? 0 : -0.25 * r * f, cy = (front ? 0.75 : 0.45) * r;
            p.Each(head, (x, y, tone, color) =>
            {
                double dx = (x - hx - cx) / (0.85 * r), dy = (y - hy - cy) / (0.6 * r);
                return Through(color, tone, 1.1 - dx * dx - dy * dy, x - hx, y - hy);
            });
        }

        int Through(int color, int tone, double bare, double across, double along)
        {
            if (bare <= 0) return color;
            // Every feather covers a few dots along the neck.
            int column = (int)Math.Floor(across + 50), place = (int)Math.Floor((along + 60 + column * 1.7) / 3), mix = (column * 7 + place * 5) % 8;
            double feather = mix < 2 ? 0.15 : mix < 5 ? 0.55 : 0.9;
            return Ramp.Mix(color, fig.Skin.Colors[Math.Min(Ramp.Light, tone)], Math.Min(0.8, bare * 1.1) * feather);
        }

        static double Distance(double[] a, double[] b) { return Math.Sqrt((a[0] - b[0]) * (a[0] - b[0]) + (a[1] - b[1]) * (a[1] - b[1])); }

        int OpenWing(Painter p, WingShape w, bool behind)
        {
            double[] shape = fig.Fingers ?
                w.Map(0, 0, 0.36, -0.10, 0.62, -0.02, 0.90, 0.10, 1.08, 0.24, 0.93, 0.27, 1.06, 0.42, 0.88, 0.40, 0.98, 0.60, 0.80, 0.55, 0.84, 0.76, 0.64, 0.78, 0.35, 0.92, 0, 1.0) :
                w.Map(0, 0, 0.36, -0.10, 0.66, 0.0, 0.90, 0.20, 1.04, 0.48, 0.90, 0.56, 0.86, 0.68, 0.72, 0.70, 0.66, 0.84, 0.50, 0.82, 0.36, 0.98, 0.18, 0.92, 0, 1.0);
            int part = p.Add(fig.Flight, shape, false, !behind, true, behind ? -0.16 : 0);
            p.Patch(part, fig.Wing, w.Map(-0.1, -0.3, 0.7, -0.3, 0.66, 0.22, 0.42, 0.42, 0, 0.55, -0.1, 0.6), false);
            fig.MarkOpen(p, part, w);
            return part;
        }

        void WingFeathers(Painter p, WingShape w, int part)
        {
            int count = fig.Span > 18 ? 6 : 4;
            for (int i = 1; i <= count; i++)
            {
                double u = 0.12 + 0.72 * i / count;
                double[] a = w.Map(u - 0.10, 0.52, u, 0.9);
                p.Crease(part, a[0], a[1], a[2], a[3], -1);
            }
        }

        void DrawEyes(Painter p, double hx, double hy, double tilt, double r, double f, Look look, bool closed, int head)
        {
            p.SetFrame(hx, hy, tilt);
            if (look == Look.Front)
            {
                double x = Math.Max(1.4, 0.5 * r);
                if (closed)
                {
                    int light = fig.Head.Colors[Ramp.Middle], lid = (light >> 16 & 255) + (light >> 8 & 255) + (light & 255) > 600 ? fig.Head.Colors[Ramp.Outline] : Figure.Eye;
                    // High enough to stay clear of the beak.
                    for (int side = -1; side <= 1; side += 2) p.Line(side * x - 0.8, -0.12 * r - 1, side * x + 0.8, -0.12 * r - 1, lid);
                    return;
                }
                Eye(p, -x, -0.12 * r, r, false);
                Eye(p, x, -0.12 * r, r, false);
                if (fig.Brow) for (int side = -1; side <= 1; side += 2) p.Line(side * (x + 1), -0.12 * r - 2, side * (x - 1), -0.12 * r - 1, Figure.Eye);
                return;
            }
            double ex = 0.34 * r * f, ey = -0.16 * r;
            if (closed) { p.Line(ex - 1, ey + 0.5, ex + 1, ey + 0.5, Figure.Eye); return; }
            Eye(p, ex, ey, r, true, f);
        }

        void Eye(Painter p, double x, double y, double r, bool large, double f = 1)
        {
            if (!large)
            {
                p.Dot(x, y, Figure.Eye);
                p.Dot(x, y - 1, fig.EyeColor >= 0 ? fig.EyeColor : Figure.Glint);
                return;
            }
            double[] c = p.At(x, y);
            double ex = Math.Floor(c[0]) + 0.5, ey = Math.Floor(c[1]) + 0.5;
            p.SetFrame(0, 0, 0);
            if (fig.HeadSize >= 4)
            {
                if (fig.Brow || fig.SmallEye)
                {
                    int to = f < 0 ? -1 : 1;
                    p.Dot(ex, ey, Figure.Eye);
                    p.Dot(ex - to, ey, fig.EyeColor);
                    if (fig.Brow) p.Line(ex - 2 * to, ey - 1, ex + 2 * to, ey - 1, Figure.Eye); else p.Dot(ex, ey - 1, fig.EyeColor);
                }
                else if (fig.EyeColor >= 0)
                {
                    p.Line(ex - 1, ey, ex + 1, ey, fig.EyeColor);
                    p.Line(ex, ey - 1, ex, ey + 1, fig.EyeColor);
                    p.Dot(ex, ey, Figure.Eye);
                    // Without the corners it would look like a flower.
                    for (int i = 0; i < 4; i++) p.Tint(ex + (i % 2 * 2 - 1), ey + (i / 2 * 2 - 1), fig.EyeColor, 0.45);
                }
                else
                {
                    p.Line(ex, ey, ex + 1, ey, Figure.Eye);
                    p.Line(ex, ey + 1, ex + 1, ey + 1, Figure.Eye);
                    p.Dot(ex, ey, Figure.Glint);
                }
            }
            else
            {
                p.Dot(ex, ey, Figure.Eye);
                if (large) p.Dot(ex, ey - 1, Figure.Glint);
            }
        }

        void DrawLegs(Painter p, Pose pose, double bx, double by, double angle, double leg, double h)
        {
            Act act = pose.Act;
            int dark = Ramp.Mix(fig.LegColor, 0x201828, 0.4);
            p.SetFrame(0, 0, 0);
            if (act == Act.Cling)
            {
                for (int i = 0; i < 2; i++)
                {
                    double y = by + (i == 0 ? -1.5 : 3);
                    p.Line(bx + h * 0.4, y + 1, -1, y, i == 0 ? fig.LegColor : dark, 0);
                    p.Line(-0.5, y - 1.5, -0.5, y + 1, i == 0 ? fig.LegColor : dark);
                }
                return;
            }
            if (act == Act.Strike || act == Act.Brake)
            {
                for (int i = 0; i < 2; i++)
                {
                    double[] at = LegInAir(p, act, bx, by, angle, h, i);
                    double fx = at[2], fy = at[3];
                    p.SetFrame(0, 0, 0);
                    p.Line(at[0], at[1], fx, fy, i == 0 ? dark : fig.LegColor, 0);
                    p.Line(fx - 1, fy + 1, fx - 1, fy, i == 0 ? dark : fig.LegColor);
                    p.Line(fx + 1, fy, fx + 2, fy + 1, i == 0 ? dark : fig.LegColor);
                }
                return;
            }
            if (act >= Act.Fly && fig.Leg > 7)
            {
                // Long legs trail behind the tail.
                p.SetFrame(bx, by, angle);
                p.Line(-0.8 * fig.Long, 0.25 * h, -0.85 * fig.Long - fig.Tail - 4, 0.3 * h, fig.LegColor, 0);
                p.Line(-0.85 * fig.Long - fig.Tail - 4, 0.3 * h, -0.85 * fig.Long - fig.Tail - 7, 0.3 * h + 1, dark, 0);
                return;
            }
            if (act < Act.Fly && fig.Pace > 0) { LongLegs(p, act, (double)pose.Frame / fig.Steps, leg); return; }
            if (act >= Act.Fly || leg < 1.2) { if (act < Act.Fly) p.Line(-1, -0.5, 3, -0.5, fig.LegColor, 0); return; }
            for (int i = 0; i < 2; i++)
            {
                int color = i == 0 ? dark : fig.LegColor;
                double[] at = LegOnGround(pose, leg, i);
                double x = at[0], foot = at[2], end = at[3];
                p.Line(x, at[1], foot, end, color, 0);
                if (fig.LegWide) p.Line(x + 1, at[1], foot + 1, end, color, 0);
                p.Line(foot - 1, end + 0.5, foot + 2, end + 0.5, color);
            }
        }

        // From the hip to the foot. The first leg is the far one.
        double[] LegOnGround(Pose pose, double leg, int i)
        {
            double x = -0.1 * fig.Long + (i == 0 ? 1.6 : -0.8), foot = x + 0.8, lift = 0;
            if (pose.Act == Act.Walk)
            {
                double stride = fig.Leg * 0.8 + 1;
                int step = (pose.Frame + 2 * i) % Steps;
                foot = x + (step == 0 ? stride : step == 1 ? 0.3 : step == 2 ? -stride : 0);
                lift = step == 3 ? 1.6 : 0;
            }
            return new[] { x, -leg - 2, foot, -1 - lift };
        }

        // The same with the legs stretched out, to land or to grab.
        double[] LegInAir(Painter p, Act act, double bx, double by, double angle, double h, int i)
        {
            p.SetFrame(bx, by, angle);
            double[] a = p.At(0.1 * fig.Long, 0.75 * h);
            double reach = act == Act.Strike ? fig.Leg * 1.6 : fig.Leg * 1.1, x = a[0] + i * 3;
            return new[] { x, a[1], x + reach * 0.7, a[1] + reach };
        }

        // The feathers around a leg, wide at the hip and narrow at the foot.
        void Trouser(Painter p, double[] leg, bool air, bool far)
        {
            double dx = leg[2] - leg[0], dy = leg[3] - leg[1], d = Math.Sqrt(dx * dx + dy * dy), nx = dy / d, ny = -dx / d;
            double end = air ? 0.8 : 1 - 0.4 / d, start = air ? -0.3 : -0.2;
            Func<double, double, double[]> at = (t, w) => new[] { leg[0] + dx * t + nx * w, leg[1] + dy * t + ny * w };
            p.SetFrame(0, 0, 0);
            p.Add(fig.Wing, new[] { at(start, -3), at(start, 3.2), at(0.45, 2.3), at(end, 1.2), at(end, -1.1), at(0.45, -2) }.SelectMany(q => q).ToArray(), true, !far, true, far ? -0.16 : 0);
        }

        // What looks like a knee that bends backwards is the ankle. The knee is hidden in the feathers.
        void LongLegs(Painter p, Act act, double cycle, double leg)
        {
            const double ground = 0.6;                 // part of the cycle in which a foot stands
            double inside = 0.32 * fig.Leg, shin = 0.74 * fig.Leg, foot = 0.55 * fig.Leg, hipX = -0.1 * fig.Long, hipY = -leg - inside;
            if (act == Act.Walk) hipY += 0.6 * Math.Cos(4 * Math.PI * (cycle - 0.05));
            int dark = Ramp.Mix(fig.LegColor, 0x201828, 0.4);
            for (int i = 0; i < 2; i++)
            {
                int color = i == 0 ? dark : fig.LegColor;
                double x = hipX + (i == 0 ? 1.8 : -0.8), toeX = x + 0.6, toeY = -1, bent = 0, down = 0;     // how much the toes hang
                if (act == Act.Walk)
                {
                    double t = (cycle + 0.5 * i) % 1, reach = 0.5 * ground * fig.Pace;
                    if (t < ground)
                    {
                        toeX = x + 1 + reach * (1 - 2 * t / ground);
                        // The heel comes up first.
                        bent = Math.Max(0, t / ground - 0.8) * 5;
                        toeY -= bent * 0.09 * fig.Leg;
                    }
                    else
                    {
                        // Pulled up behind, and stretched out in front.
                        double u = (t - ground) / (1 - ground), s = u * u * (3 - 2 * u);
                        toeX = x + 1 + reach * (2 * s - 1);
                        toeY -= fig.Leg * (0.09 * (1 - u) + 0.40 * Math.Sin(Math.PI * Math.Pow(u, 0.8)) * (1 - 0.45 * u));
                        down = Math.Max(0, 1 - 1.5 * u);
                    }
                }
                double dx = toeX - x, dy = toeY - hipY, d = Math.Sqrt(dx * dx + dy * dy), most = shin + foot - 0.05;
                double part = d >= most ? shin / (shin + foot) * d : (d * d + shin * shin - foot * foot) / (2 * d), off = d >= most ? 0 : Math.Sqrt(Math.Max(0, shin * shin - part * part));
                double ankleX = x + (dx * part - dy * off) / d, ankleY = Math.Min(-1.5, hipY + (dy * part + dx * off) / d);
                p.Line(x, hipY, ankleX, ankleY, color, 0);
                p.Line(ankleX, ankleY, toeX, toeY, color, 0);
                if (fig.LegWide)
                {
                    // Feathers on the upper part.
                    int feathers = fig.Body.Colors[i == 0 ? Ramp.Outline : Ramp.Shadow];
                    double midX = x + 0.66 * (ankleX - x), midY = hipY + 0.66 * (ankleY - hipY);
                    p.Line(x + 1, hipY, ankleX + 1, ankleY, color, 0);
                    p.Line(ankleX + 1, ankleY, toeX + 1, toeY, color, 0);
                    for (int k = -1; k <= 2; k++) p.Line(x + k, hipY, midX + (k < 0 ? 0 : k > 1 ? 1 : k), midY - (k < 0 || k > 1 ? 1.5 : 0), feathers, 0);
                }
                double toes = Math.Max(2, 0.2 * fig.Leg), tipX = toeX + toes * (1 - 0.7 * down), tipY = Math.Min(-0.5, bent > 0 ? -0.5 : toeY + 0.5 + toes * 0.9 * down);
                if (bent == 0 && down == 0 && toeY > -1.6) p.Line(toeX - 1, -0.5, toeX + toes, -0.5, color);
                else p.Line(toeX, toeY, tipX, tipY, color);
            }
        }

        // ---- From the front, on something thin like a wire ----

        void DrawFront(Painter p, Pose pose)
        {
            Act act = pose.Act;
            bool doze = act == Act.Doze, odd = pose.Frame % 2 == 1;
            double r = fig.HeadSize, w = fig.High * (doze ? 1.08 : 0.98), v = fig.Long * 0.62 + fig.High * 0.25, leg = doze ? 0.4 : Math.Min(2, fig.Leg * 0.45);
            if (leg > 0.5 && leg < 1.4) leg++;             // or its feet would not show
            double cx = act == Act.Shuffle && odd ? 0.8 : 0, cy = -leg - v;

            // The tail hangs down behind the wire.
            p.SetFrame(cx, cy, 0);
            if (fig.Tail > 0)
            {
                double end = v + leg + fig.Tail * 0.62;
                int tail = p.Add(fig.TailColor, new[] { -fig.TailWidth * 0.6, 0.4 * v, fig.TailWidth * 0.6, 0.4 * v, fig.TailEnd * 0.55, end, -fig.TailEnd * 0.55, end }, false);
                fig.MarkTailFront(p, tail, end);
                for (int i = 0; i < fig.TailBands && fig.TailBands > 1; i++) p.Patch(tail, fig.Tips, new[] { -12, end - 1.8 - 2.2 * i, 12, end - 1.8 - 2.2 * i, 12, end - 0.8 - 2.2 * i, -12, end - 0.8 - 2.2 * i }, false);
            }
            var wings = new WingShape[2];
            int[] parts = new int[2], folded = new int[2];
            double s = fig.Shoulders, top = 0.6 + 0.24 * s, broad = 0.94 + 0.1 * s, low = 0.96 - 0.1 * s, foot = 0.62 - 0.12 * s;
            bool open = act == Act.Flutter;
            if (open)
                for (int i = 0; i < 2; i++)
                {
                    int side = i == 0 ? 1 : -1;
                    double up = (odd ? -4 : 44) * Math.PI / 180, reach = fig.Span * (odd ? 0.72 : 0.8);
                    wings[i] = new WingShape(side * 0.45 * w, -0.62 * v, side * Math.Cos(up) * reach, -Math.Sin(up) * reach, -side * 0.12 * fig.Chord, fig.Chord * 0.86);
                    parts[i] = OpenWing(p, wings[i], true);
                }

            int body = p.Add(fig.Body, new[] { 0, -v, top * w, -0.76 * v, broad * w, -0.15 * v, low * w, 0.32 * v, foot * w, 0.86 * v, 0, v,
                -foot * w, 0.86 * v, -low * w, 0.32 * v, -broad * w, -0.15 * v, -top * w, -0.76 * v });
            // Where the head goes.
            double hx = 0, hy = -0.98 * v - r * (0.22 - (fig.NeckY + 0.95) * 0.6), tilt = 0;
            Look look = doze ? Look.Front : pose.Look;
            if (doze) hy += 0.4 * r;
            if (act == Act.Groom) { hx = odd ? 0.62 * w : 0.42 * w; hy += odd ? 0.62 * r : 0.4 * r; tilt = odd ? -72 : -48; look = Look.Ahead; }
            else if (look == Look.Up) { tilt = fig.LookUp; hx = 0.3; }
            else if (look == Look.Down) { tilt = -36; hx = 0.8; hy += 0.5; }
            else if (look != Look.Front) hx = 0.4;
            double n = fig.Neck * r;
            p.Extend(fig.Body, new[] { -n * 1.15, -0.55 * v, hx - n * 0.95, hy, hx + n * 0.95, hy, n * 1.15, -0.55 * v });
            fig.MarkFront(p, body, w, v);
            if (!open)
                for (int side = -1; side <= 1; side += 2)
                {
                    int wing = p.Add(fig.Wing, new[] { side * 0.52 * w, -0.78 * v, side * (0.98 + 0.18 * s) * w, -(0.52 + 0.14 * s) * v, side * 1.14 * w, 0.08 * v, side * (1 - 0.1 * s) * w, 0.62 * v, side * 0.66 * w, (1 + 0.12 * s) * v, side * 0.74 * w, 0.3 * v, side * 0.72 * w, -0.3 * v }, true, true);
                    p.Patch(wing, fig.Flight, new[] { -2 * w, 0.42 * v, 2 * w, 0.42 * v, 2 * w, 2 * v, -2 * w, 2 * v }, false);
                    fig.MarkFlank(p, wing, side, w, v);
                    folded[(side + 1) / 2] = wing;
                }
            hx += cx;
            hy += cy;
            fig.Alert = !doze && (open || look == Look.Up || look == Look.Front);
            int head = AddHead(p, hx, hy, tilt, 1, r, look, true);

            p.Reduce(body, head, folded);
            p.SetFrame(cx, cy, 0);
            fig.FrontFeathers(p, body, w, v);
            if (open) for (int i = 0; i < 2; i++) WingFeathers(p, wings[i], parts[i]);
            p.Surround();
            DrawEyes(p, hx, hy, tilt, r, 1, look, doze, head);
            p.SetFrame(0, 0, 0);
            // The feet are in front of the tail, so they need another brightness.
            int feet = fig.LegColor;
            if (Math.Abs(Brightness(feet) - Brightness(fig.TailColor.Colors[Ramp.Middle])) < 45) feet = Ramp.Mix(feet, 0xF0DCC4, 0.45);
            for (int side = -1; side <= 1; side += 2)
            {
                double x = side * Math.Max(1.6, 0.36 * w) + (act != Act.Shuffle ? 0 : odd ? (side > 0 ? 1.4 : 0) : (side < 0 ? 0.6 : 0));
                if (leg > 1) p.Line(x, -leg - 0.5, x, -1, feet);
                p.Line(x - 1, -0.5, x + 1, -0.5, feet);
                p.Dot(x, 0.5, Ramp.Mix(feet, 0x201828, 0.4));       // the toes around the wire
            }
        }

        static double Brightness(int c) { return (c >> 16 & 255) * 0.3 + (c >> 8 & 255) * 0.59 + (c & 255) * 0.11; }

        // ---- From below or above, and anything in between while it rolls ----

        void DrawRolling(Painter p, Pose pose)
        {
            const double raised = 14 * Math.PI / 180;          // the wings, which form a flat V
            double l = fig.Long, s = fig.Span, heading = pose.Angle * Math.PI / 180, roll = pose.Frame * 2 * Math.PI / Rolls, cos = Math.Cos(roll);
            bool dive = pose.Act == Act.Dive, tuck = pose.Act == Act.Tuck;
            p.SetFrame(0, 0, pose.Angle);
            // Seen at a slant, so the wings are shorter when it flies sideways.
            double lean = 0.80 + 0.20 * Math.Abs(Math.Sin(heading)), end = l * 0.85 + fig.Tail, fan = (dive ? 2.6 : tuck ? 4 : 6.5) * lean * Math.Max(0.3, Math.Abs(cos));
            p.Depth = 0.35;
            double wedge = fig.Wedge ? fig.Tail * 0.7 : 0;
            int tail = p.Add(fig.TailColor, new[] { -0.6 * l, -2.2, -end + wedge, -fan, -end - 1.3, 0, -end + wedge, fan, -0.6 * l, 2.2 }, false);
            for (int i = 0; i < fig.TailBands && !fig.Wedge; i++) p.Patch(tail, cos < 0 ? fig.Tips : fig.Bars, new[] { -end + 0.8 + 2.4 * i, -12, -end + 2.2 + 2.2 * i, -12, -end + 2.2 + 2.2 * i, 12, -end + 0.8 + 2.4 * i, 12.0 }, false);
            var wings = new List<KeyValuePair<WingShape, int>>();
            for (int side = -1; side <= 1; side += 2)
            {
                double across = Math.Cos(roll - side * raised);
                if (Math.Abs(across) < 0.06) across = 0.06;
                bool above = across < 0;
                double reach = side * across * lean * (dive ? 0.30 : tuck ? 0.66 : 1), root = side * 2.5 * cos;
                WingShape w = dive ? new WingShape(0.72 * l, root, -0.98 * s, reach * s * 0.35, -fig.Chord * 0.2, side * across * 6.5) :
                    new WingShape(0.55 * l, root, tuck ? -0.46 * s : -0.04 * s, reach * s, -fig.Chord * (tuck ? 0.85 : 1.05), 0);
                double[] shape = dive ? w.Map(0, 0, 0.10, 0.75, 0.24, 1.1, 0.45, 1.05, 0.75, 0.6, 1.0, 0.1, 0.8, -0.1, 0.4, -0.1) :
                    w.Map(0, 0, 0.30, -0.16, 0.52, -0.16, 0.80, 0.0, 1.02, 0.12, 0.90, 0.20, 1.06, 0.32, 0.90, 0.35, 1.02, 0.52, 0.86, 0.50, 0.92, 0.68, 0.74, 0.66, 0.52, 0.86, 0.25, 0.98, 0, 0.92);
                int wing = p.Add(above ? fig.Back : fig.Under, shape, dive, above, true, side < 0 ? 0.05 : -0.08);
                wings.Add(new KeyValuePair<WingShape, int>(w, above ? wing : 0));
                if (dive) p.Patch(wing, above ? fig.Tips : fig.Back, w.Map(0.46, -0.3, 0.42, 1.4, 1.2, 1.4, 1.2, -0.3), false);
                else if (above) MarkAbove(p, wing, w);
                else MarkBelow(p, wing, w);
            }
            p.Depth = 1;
            double half = dive ? 4.2 : 4.6;
            int body = p.Add(fig.Body, new[] { 1.0 * l, 0, 0.72 * l, -0.83 * half, 0.1 * l, -half, -0.6 * l, -0.6 * half, -0.85 * l, 0, -0.6 * l, 0.6 * half, 0.1 * l, half, 0.72 * l, 0.83 * half });
            for (int i = 0; i < 4; i++) p.Patch(body, fig.Back, Painter.Oval(-0.05 * l + (i % 2) * 2, -3 + 2 * i, 1.6, 0.7));
            double from = (half + 1) * cos, to = Math.Sin(roll) >= 0 ? 20 : -20;       // the back, as far as it shows
            if (to < 0) from = -from;
            if (pose.Frame % Rolls != FromBelow) p.Patch(body, fig.Back, new[] { -2 * l, from, 2 * l, from, 2 * l, to, -2 * l, to }, false);
            p.Add(fig.BeakColor, new[] { 1.25 * l, -1.6, 1.35 * l + 1, -1.3, 1.35 * l + Math.Max(2.6, fig.Beak * 0.7), -0.5, 1.35 * l + Math.Max(2.6, fig.Beak * 0.7), 0.5, 1.35 * l + 1, 1.3, 1.25 * l, 1.6 }, false, false, false);
            int head = p.Add(fig.Head, Painter.Oval(1.1 * l, 0, fig.HeadSize * 0.85, fig.HeadSize * 0.75), true, cos < 0);
            if (fig.Nape != null && cos < -0.4)
            {
                p.Patch(body, fig.Nape, new[] { 0.62 * l, -9, 2 * l, -9, 2 * l, 9, 0.62 * l, 9.0 }, false);
                p.Patch(head, fig.Nape, new[] { 0.5 * l, -9, 1.1 * l, -9, 1.02 * l, 0, 1.1 * l, 9, 0.5 * l, 9.0 }, false);
            }
            p.Reduce();
            p.SetFrame(0, 0, pose.Angle);
            foreach (KeyValuePair<WingShape, int> w in wings) if (w.Value > 0 && !dive) WingFeathers(p, w.Key, w.Value);
            if (cos < -0.4)
                for (int i = 0; i < 5; i++) p.Crease(body, (0.55 - 0.25 * i) * l, i % 2 == 0 ? -1.5 : 1.5, (0.45 - 0.25 * i) * l, i % 2 == 0 ? -1.5 : 1.5, 1);
            p.Surround();
        }

        void MarkBelow(Painter p, int wing, WingShape w)
        {
            p.Patch(wing, fig.Back, w.Map(-0.1, -0.4, 0.5, -0.4, 0.46, 0.06, 0.1, 0.16, -0.1, 0.16), false);        // the dark front edge
            p.Patch(wing, fig.Tips, w.Map(0.88, -0.2, 1.2, -0.2, 1.2, 0.9, 0.84, 0.9), false);                      // the finger tips
            p.Patch(wing, fig.Back, w.Map(-0.1, 0.84, 0.3, 0.86, 0.55, 0.74, 0.78, 0.56, 0.9, 0.7, 0.5, 1.2, -0.1, 1.2), false);
            p.Patch(wing, fig.Tips, w.Area(0.56, 0.02, 0.62, 0.28), false);
            for (int i = 0; i < 2; i++) p.Patch(wing, fig.Bars, w.Map(0.08, 0.42 + 0.2 * i, 0.55, 0.36 + 0.18 * i, 0.84, 0.30 + 0.14 * i, 0.84, 0.36 + 0.14 * i, 0.55, 0.43 + 0.18 * i, 0.08, 0.50 + 0.2 * i), false);
        }

        void MarkAbove(Painter p, int wing, WingShape w)
        {
            // Dark flight feathers behind brown ones, and a lighter row where they meet.
            p.Patch(wing, fig.Tips, w.Map(-0.1, 0.52, 0.45, 0.40, 0.72, 0.16, 0.80, -0.2, 1.2, -0.2, 1.2, 1.2, -0.1, 1.2), false);
            p.Patch(wing, fig.Edge, w.Map(-0.1, 0.44, 0.44, 0.33, 0.70, 0.11, 0.74, 0.18, 0.48, 0.43, -0.1, 0.55), false);
        }
    }
}
