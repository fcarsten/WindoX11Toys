using System;

namespace WindoX11Toys.XBirds
{
    /// <summary>
    /// The build and the colours of a kind of bird. Lengths are in dots. The marks are drawn in the
    /// frame of the part: x points to the front and y down.
    /// </summary>
    internal abstract class Figure
    {
        protected static readonly Ramp Black = new Ramp(0x15131C, 0x1E1C28, 0x2E2C3A, 0x464556, 0x686A80);
        protected static readonly Ramp White = new Ramp(0x4C4A5E, 0xB4B8CC, 0xE4E6EC, 0xF7F6F0, 0xFFFFFF);
        public const int Eye = 0x120E14, Glint = 0xFFFFFF;

        /// <summary>Half the length and half the height of the body, and how steep it stands.</summary>
        public double Long, High, Stance = 22;
        public double HeadSize, NeckX = 0.86, NeckY = -0.95, Neck = 0.8;       // in halves of the body; the last is the width
        public double Tail, TailWidth = 2, TailEnd = 3, TailAngle;
        public double Leg = 3, Beak = 3, BeakHigh = 2, Hook;
        public double Span = 14, Chord = 7;
        public Ramp Body, Belly, Head, Wing, Flight, TailColor, BeakColor;
        public int LegColor = 0x8A5A44, EyeColor = -1;
        public bool Fingers;                 // at the tip of the wing
        /// <summary>How far the tail points up on the ground, in degrees from the line of the body.</summary>
        public double Cocked;
        public bool Wedge, LegWide;          // the end of the tail; thick legs
        public double HeadLong = 1, HeadFlat = 1;      // how long and how high the head is from the side, 1 for nearly round
        /// <summary>From 0 to 1: broad shoulders and a deep chest, and narrow further back.</summary>
        public double Shoulders;
        /// <summary>From 0 to 1: how much slimmer than others it is in the air, without its deep chest.</summary>
        public double Sleek;
        /// <summary>From 0 to 1: how much slimmer than from the front it is when it stands on the ground.</summary>
        public double Lean;
        /// <summary>The back goes on to the head in a straight line, without a bend at the neck.</summary>
        public bool Straight;
        /// <summary>A heavy bird that holds its wings half open when it walks.</summary>
        public bool Balances;
        /// <summary>Of a bird with long legs that bend when it walks: how far it gets with a full cycle, in dots. 0 for simple legs.</summary>
        public double Pace;
        /// <summary>How many pictures there are of a full cycle of walking.</summary>
        public int Steps = BirdArt.Steps;
        /// <summary>Bare skin on the upper neck and the cheeks, that shines through thin feathers.</summary>
        public Ramp Skin;
        /// <summary>Of a long neck that it lays back to preen and to sleep: the upper part.</summary>
        public Ramp LongNeck;
        /// <summary>Of a bird of prey from above, if it differs from the head.</summary>
        public Ramp Nape;
        public bool Trousers;                // feathers down to the feet
        public bool Brow;                    // over the eye, for a stern look
        public bool SmallEye;                // with its colour only in one corner
        /// <summary>A long neck that first goes forward and then bends up or down to the head.</summary>
        public bool NeckBent;
        /// <summary>How far the neck is stretched out in flight, in halves of the body.</summary>
        public double NeckOut;
        /// <summary>Of a bird of prey from above and below.</summary>
        public Ramp Back = Buzzard.Brown, Tips = Buzzard.Dark, Under = Buzzard.Pale, Bars = Buzzard.Bar, Edge = Buzzard.Tan;
        public int TailBands = 1;            // from above and below
        /// <summary>How far the head turns to look up, in degrees.</summary>
        public double LookUp = 32;
        /// <summary>How much longer the beak is drawn when it looks up. A thin one can lose a dot at a slant.</summary>
        public double BeakUp;

        /// <summary>Whether it raises its crest in the picture that is drawn now.</summary>
        public bool Alert;
        /// <summary>Set before the body is drawn: its head is low, to peck.</summary>
        public bool Bowed;

        /// <summary>On the body, before the wing.</summary>
        public virtual void MarkBody(Painter p, int body) { }
        /// <summary>On the folded wing.</summary>
        public virtual void MarkWing(Painter p, int wing) { }
        /// <summary>On the folded wing, dot by dot.</summary>
        public virtual void Feathers(Painter p, int wing)
        {
            p.Crease(wing, Long * 0.1, High * 0.28, -Long * 0.95, High * 0.1, -1);
            p.Crease(wing, -Long * 0.1, -High * 0.05, -Long * 1.05, -High * 0.1, -1);
        }
        /// <summary>On the head, with a size of 1 and f = -1 if it looks back.</summary>
        public virtual void MarkHead(Painter p, int head, double r, double f) { }
        /// <summary>On the head seen from the front.</summary>
        public virtual void MarkFace(Painter p, int head, double r) { }
        /// <summary>What sticks out of the head. The head hides its lower end.</summary>
        public virtual void Crest(Painter p, double r, double f) { }
        /// <summary>The beak from the side. The head hides its root. f = -1 if it looks back.</summary>
        public virtual void Bill(Painter p, double r, double f)
        {
            double b = Beak, w = BeakHigh / 2, at = 0.88 * r;
            p.Add(BeakColor, new[] { at * f, -w, (at + b * 0.6) * f, -w * 0.6 + 0.1, (at + b + 0.3) * f, 0.2 + Hook, (at + b * 0.55) * f, w * 0.7 + Hook * 0.15, at * f, w }, false, false, false);
        }
        /// <summary>The beak from the front.</summary>
        public virtual void BillFront(Painter p, double r)
        {
            // Higher than wide, or it would look like a mouth.
            double w = Math.Max(1, BeakHigh * 0.45), y = Math.Round(0.05 * r), end = y + Math.Max(2, Math.Min(3.6, Beak)) + Hook * 0.3;
            p.Add(BeakColor, new[] { -w, y, w, y, w, y + 1, 1, end, -1, end, -w, y + 1.0 }, false, false, false);
        }
        // A small dark beak is hard to see. So this one is light below, and shows on the breast and on any background.
        protected static readonly Ramp billAbove = new Ramp(0x2A2024, 0x2A2024, 0x2A2024, 0x2A2024, 0x2A2024), billBelow = new Ramp(0x9C8A84, 0x9C8A84, 0x9C8A84, 0x9C8A84, 0x9C8A84), billShine = new Ramp(0xC4B4AC, 0xC4B4AC, 0xC4B4AC, 0xC4B4AC, 0xC4B4AC);

        protected void FineBill(Painter p, double r, double f)
        {
            double at = 0.8 * r, end = 0.88 * r + Beak;
            p.Add(billBelow, new[] { at * f, 0, end * f, 0.3, (end - 1.4) * f, 1.6, at * f, 1.9 }, false, false, false);
            p.Add(billAbove, new[] { at * f, -1.2, (end - 1.4) * f, -0.8, (end + 0.4) * f, 0.6, at * f, 0.8 }, false, false, false);
        }

        protected static void FineBillFront(Painter p, double y)
        {
            // With light on top. All dark it would look like an open mouth.
            p.Add(billAbove, new[] { -1, y, 1, y, 1, y + 3, -1, y + 3.0 }, false, false, false);
            p.Add(billShine, new[] { -1, y, 1, y, 1, y + 1, 0, y + 1, 0, y + 2, -1, y + 2.0 }, false, false, false);
        }

        /// <summary>The high beak of a parrot from the side, with the tip bent down.</summary>
        protected void ParrotBill(Painter p, double r, double f, double length, double high)
        {
            double at = 0.72 * r, l = length + 0.28 * r, y = 0.1 * r, h = high / 2;
            p.Add(BeakColor, new[] { at * f, y - h, (at + 0.6 * l) * f, y - 0.85 * h, (at + l) * f, y - 0.1 * h, (at + l) * f, y + 0.75 * h, (at + 0.8 * l) * f, y + 1.4 * h, (at + 0.6 * l) * f, y + 0.85 * h, at * f, y + h }, false, false, false);
        }

        /// <summary>The high, round beak of a parrot from the front.</summary>
        /// <param name="w">Half its width.</param>
        protected void ParrotBillFront(Painter p, double r, double w, double length)
        {
            double y = -0.02 * r;
            p.Add(BeakColor, new[] { -0.7 * w, y, 0.7 * w, y, w, y + 0.35 * length, 0.75 * w, y + 0.7 * length, 0.25 * w, y + length, -0.25 * w, y + length, -0.75 * w, y + 0.7 * length, -w, y + 0.35 * length }, false, true, false);
        }

        /// <summary>On the open wing. The numbers run from the shoulder to the tip and from the front to the back.</summary>
        public virtual void MarkOpen(Painter p, int wing, WingShape w) { }
        public virtual void MarkTail(Painter p, int tail) { }
        /// <summary>On the tail seen from the front, that ends at this height.</summary>
        public virtual void MarkTailFront(Painter p, int tail, double end) { }

        /// <summary>On the body seen from the front, with half its width and height.</summary>
        public virtual void MarkFront(Painter p, int body, double w, double v) { p.Patch(body, Belly, Painter.Oval(0, 0.35 * v, 0.7 * w, 0.75 * v)); }
        /// <summary>On a folded wing seen from the front, with side = -1 for the left one.</summary>
        public virtual void MarkFlank(Painter p, int wing, int side, double w, double v) { }
        /// <summary>On the body seen from the front, dot by dot.</summary>
        public virtual void FrontFeathers(Painter p, int body, double w, double v) { }

        protected double[] Belt(double x0, double x1) { return new[] { x0 * Long, -2 * High, x1 * Long, -2 * High, x1 * Long, 2 * High, x0 * Long, 2 * High }; }
    }

    internal sealed class Sparrow : Figure
    {
        static readonly Ramp chestnut = new Ramp(0x8E4E2C), buff = new Ramp(0xD8C6A8), grey = new Ramp(0x8E8C92), dun = new Ramp(0x8C6E50), drab = new Ramp(0x8A7864);

        /// <summary>Whether this is the female one.</summary>
        readonly bool female;

        public Sparrow(bool female = false)
        {
            Long = 7; High = 5; HeadSize = 4.1; Tail = 6.5; Leg = 3; Beak = 3; BeakHigh = 2.8; Span = 16; Chord = 7.5;
            Body = buff; Belly = new Ramp(0xEADDC6); Head = grey; Wing = chestnut; Flight = new Ramp(0x5E4034); TailColor = new Ramp(0x5A4438);
            BeakColor = new Ramp(0x4E464C);
            this.female = female;
            if (!female) return;
            Head = drab; Wing = dun; Belly = new Ramp(0xDCCEB6); Body = new Ramp(0xCABAA0);
            BeakColor = new Ramp(0xB09060);
        }

        public override void MarkBody(Painter p, int body)
        {
            p.Patch(body, Wing, new[] { -1.2 * Long, -2 * High, 0.8 * Long, -2 * High, 0.8 * Long, -0.55 * High, -1.2 * Long, -0.3 * High }, false);
            p.Patch(body, Belly, Painter.Oval(-0.1 * Long, High, 0.9 * Long, 0.75 * High));
        }

        public override void MarkWing(Painter p, int wing)
        {
            p.Patch(wing, Flight, new[] { -0.35 * Long, -High, -0.1 * Long, High, -2 * Long, High, -2 * Long, -High }, false);
            p.Patch(wing, White, new[] { 0.02 * Long, -0.5 * High, 0.2 * Long, -0.4 * High, -0.02 * Long, 0.62 * High, -0.2 * Long, 0.5 * High }, false);
        }

        public override void MarkHead(Painter p, int head, double r, double f)
        {
            if (female)
            {
                // A pale line over the eye, and a plain throat.
                p.Patch(head, Body, new[] { 1.3 * r * f, 0.4 * r, 0.2 * r * f, 0.5 * r, -0.7 * r * f, 0.6 * r, -0.7 * r * f, 1.4 * r, 1.3 * r * f, 1.4 * r }, false);
                p.Patch(head, buff, new[] { 0.4 * r * f, -0.6 * r, -1.0 * r * f, -0.45 * r, -1.0 * r * f, -0.1 * r, 0.1 * r * f, -0.2 * r }, false);
                return;
            }
            p.Patch(head, White, Painter.Oval(-0.05 * r * f, 0.45 * r, 0.75 * r, 0.5 * r));
            p.Patch(head, chestnut, new[] { 0.35 * r * f, -0.45 * r, -0.2 * r * f, -0.6 * r, -1.2 * r * f, -0.4 * r, -1.2 * r * f, 0.7 * r, -0.65 * r * f, 0.5 * r, -0.3 * r * f, 0 });
            p.Patch(head, Black, new[] { 1.3 * r * f, 0.0 * r, 0.62 * r * f, 0.0 * r, 0.62 * r * f, 0.45 * r, 0.25 * r * f, 1.2 * r, 1.3 * r * f, 1.2 * r }, false);
        }

        public override void MarkFace(Painter p, int head, double r)
        {
            if (female)
            {
                for (int side = -1; side <= 1; side += 2) p.Patch(head, buff, new[] { side * 0.35 * r, -0.6 * r, side * 1.1 * r, -0.45 * r, side * 1.1 * r, -0.15 * r, side * 0.35 * r, -0.3 * r }, false);
                p.Patch(head, Body, Painter.Oval(0, 0.95 * r, 0.8 * r, 0.6 * r));
                return;
            }
            p.Patch(head, chestnut, new[] { -1.2 * r, -0.6 * r, -0.6 * r, -0.6 * r, -0.7 * r, 0, -1.2 * r, 0.4 * r }, false);
            p.Patch(head, chestnut, new[] { 1.2 * r, -0.6 * r, 0.6 * r, -0.6 * r, 0.7 * r, 0, 1.2 * r, 0.4 * r }, false);
            p.Patch(head, White, Painter.Oval(-0.7 * r, 0.5 * r, 0.4 * r, 0.45 * r));
            p.Patch(head, White, Painter.Oval(0.7 * r, 0.5 * r, 0.4 * r, 0.45 * r));
            p.Patch(head, Black, Painter.Oval(0, 0.8 * r, 0.45 * r, 0.7 * r));
        }

        public override void MarkOpen(Painter p, int wing, WingShape w) { p.Patch(wing, White, w.Area(0, 0.40, 0.75, 0.52), false); }

        public override void MarkFront(Painter p, int body, double w, double v)
        {
            p.Patch(body, Belly, Painter.Oval(0, 0.45 * v, 0.72 * w, 0.75 * v));
            if (!female) p.Patch(body, Black, Painter.Oval(0, -0.82 * v, 0.42 * w, 0.42 * v));        // the bib
        }

        public override void MarkFlank(Painter p, int wing, int side, double w, double v)
        {
            p.Patch(wing, White, new[] { -2 * w, -0.12 * v, 2 * w, -0.12 * v, 2 * w, 0.1 * v, -2 * w, 0.1 * v }, false);
        }
    }

    internal sealed class Robin : Figure
    {
        static readonly Ramp brown = new Ramp(0x80694E), orange = new Ramp(0x7A2E14, 0xC2501C, 0xE8722A, 0xF7944A, 0xFFB87A), grey = new Ramp(0xA4B0BC);

        public Robin()
        {
            Long = 6.6; High = 5.6; HeadSize = 4.3; NeckX = 0.92; Neck = 0.7; LookUp = 20; Tail = 5.5; TailAngle = 8; Leg = 4; Beak = 3.8; Span = 15.5; Chord = 7;
            Body = brown; Belly = new Ramp(0xEEE8DC); Head = brown; Wing = new Ramp(0x745E46); Flight = new Ramp(0x5C4A3A); TailColor = Flight;
            BeakColor = billAbove; LegColor = 0x9A6048;
        }

        public override void Bill(Painter p, double r, double f) { FineBill(p, r, f); }

        public override void BillFront(Painter p, double r) { FineBillFront(p, 0); }

        public override void MarkBody(Painter p, int body)
        {
            p.Patch(body, Belly, new[] { -1.2 * Long, 0.35 * High, 0.3 * Long, 0.25 * High, 0.5 * Long, 2 * High, -1.2 * Long, 2 * High }, false);
            p.Patch(body, orange, new[] { 0.62 * Long, 0.95 * High, 0.38 * Long, 0.6 * High, 0.42 * Long, 0.15 * High, 0.62 * Long, -0.2 * High, 0.86 * Long, -0.55 * High, 0.9 * Long, -4 * High, 3 * Long, -4 * High, 3 * Long, 0.95 * High }, false);
        }

        public override void MarkHead(Painter p, int head, double r, double f)
        {
            p.Patch(head, grey, Painter.Oval(0.25 * r * f, 0.45 * r, 0.85 * r, 0.95 * r));
            p.Patch(head, orange, Painter.Oval(0.55 * r * f, 0.45 * r, 0.78 * r, 0.95 * r));
        }

        public override void MarkFace(Painter p, int head, double r)
        {
            p.Patch(head, grey, Painter.Oval(0, 0.5 * r, 0.95 * r, 0.95 * r));
            p.Patch(head, orange, Painter.Oval(0, 0.5 * r, 0.72 * r, 0.85 * r));
        }

        public override void MarkFront(Painter p, int body, double w, double v)
        {
            p.Patch(body, Belly, Painter.Oval(0, 0.55 * v, 0.85 * w, 0.75 * v));
            p.Patch(body, grey, Painter.Oval(0, -0.42 * v, 0.98 * w, 0.72 * v));
            p.Patch(body, orange, Painter.Oval(0, -0.42 * v, 0.80 * w, 0.68 * v));
        }
    }

    internal sealed class Pigeon : Figure
    {
        static readonly Ramp grey = new Ramp(0x9AA2B4), dark = new Ramp(0x5E6880), green = new Ramp(0x1C3A44, 0x2A6A60, 0x3C9A7C, 0x6CC8A0, 0xA8E8C8),
            purple = new Ramp(0x3A2450, 0x6A3E7E, 0x9458A0, 0xC084C0, 0xE4B8E0);

        public Pigeon()
        {
            Long = 11; High = 7; Stance = 14; HeadSize = 4.2; NeckX = 0.95; NeckY = -1.4; Neck = 0.72; LookUp = 26; BeakUp = 0.4; Tail = 9; TailWidth = 4; TailEnd = 5; Leg = 4.2; Beak = 3.8; BeakHigh = 2;
            Span = 26; Chord = 11;
            Body = grey; Belly = new Ramp(0xB4BAC8); Head = dark; Wing = new Ramp(0xAEB6C6); Flight = dark; TailColor = new Ramp(0x7C869C);
            BeakColor = new Ramp(0xC8B4AC); LegColor = 0xD0545E; EyeColor = 0xF08030;
        }

        public override void MarkBody(Painter p, int body)
        {
            p.Patch(body, purple, new[] { 0.72 * Long, -3 * High, 2 * Long, -3 * High, 2 * Long, 0.2 * High, 0.8 * Long, 0.1 * High, 0.5 * Long, -0.5 * High }, false);
            p.Patch(body, green, new[] { 0.6 * Long, -3 * High, 2 * Long, -3 * High, 2 * Long, -0.45 * High, 0.85 * Long, -0.4 * High, 0.5 * Long, -0.75 * High }, false);
        }

        public override void MarkWing(Painter p, int wing)
        {
            p.Patch(wing, Black, new[] { -0.22 * Long, -High, -0.06 * Long, -High, -0.12 * Long, High, -0.30 * Long, High }, false);
            p.Patch(wing, Black, new[] { -0.52 * Long, -High, -0.36 * Long, -High, -0.42 * Long, High, -0.60 * Long, High }, false);
            p.Patch(wing, Flight, new[] { -0.80 * Long, -High, -0.74 * Long, High, -3 * Long, High, -3 * Long, -High }, false);
        }

        public override void Feathers(Painter p, int wing) { p.Crease(wing, -Long * 0.75, High * 0.0, -Long * 1.2, 0, -1); }

        public override void MarkHead(Painter p, int head, double r, double f)
        {
            p.Patch(head, green, new[] { 1.2 * r * f, 0.75 * r, -0.4 * r * f, 0.55 * r, -1.3 * r * f, 0.2 * r, -1.3 * r * f, 1.5 * r, 1.2 * r * f, 1.5 * r }, false);
        }

        public override void MarkOpen(Painter p, int wing, WingShape w)
        {
            p.Patch(wing, Black, w.Area(0, 0.38, 0.62, 0.50), false);
            p.Patch(wing, Black, w.Area(0, 0.60, 0.50, 0.71), false);
        }

        public override void MarkTail(Painter p, int tail) { p.Patch(tail, Black, new[] { -Long * 0.8 - Tail * 0.7, -9, -Long * 0.8 - Tail * 0.95, -9, -Long * 0.8 - Tail * 0.95, 9, -Long * 0.8 - Tail * 0.7, 9.0 }, false); }

        public override void MarkTailFront(Painter p, int tail, double end) { p.Patch(tail, Black, new[] { -9, end - 2.4, 9, end - 2.4, 9, end + 2, -9, end + 2 }, false); }

        public override void MarkFront(Painter p, int body, double w, double v)
        {
            p.Patch(body, Belly, Painter.Oval(0, 0.5 * v, 0.7 * w, 0.6 * v));
            p.Patch(body, purple, new[] { -2 * w, -3 * v, 2 * w, -3 * v, 0.9 * w, -0.45 * v, 0, -0.12 * v, -0.9 * w, -0.45 * v });
            p.Patch(body, green, new[] { -2 * w, -3 * v, 2 * w, -3 * v, 2 * w, -0.72 * v, 0, -0.55 * v, -2 * w, -0.72 * v }, false);
        }

        public override void MarkFlank(Painter p, int wing, int side, double w, double v)
        {
            p.Patch(wing, Wing, new[] { -2 * w, -2 * v, 2 * w, -2 * v, 2 * w, 0.6 * v, -2 * w, 0.6 * v }, false);
            p.Patch(wing, Black, new[] { side * 0.6 * w, 0.22 * v, side * 1.3 * w, 0.02 * v, side * 1.3 * w, 0.24 * v, side * 0.6 * w, 0.44 * v }, false);
        }
    }

    /// <summary>The grey partridge.</summary>
    internal sealed class Partridge : Figure
    {
        static readonly Ramp grey = new Ramp(0x8E969E), brown = new Ramp(0x85694A), cream = new Ramp(0xDCCBA4), rust = new Ramp(0x96502C), face = new Ramp(0xCC7A3C), crown = new Ramp(0x6A5440), dun = new Ramp(0xB88C5C);

        /// <summary>Whether this is the female one.</summary>
        readonly bool female;

        public Partridge(bool female = false)
        {
            Long = 9.2; High = 6; Stance = 24; HeadSize = 3.9; NeckX = 0.84; NeckY = -1.1; Neck = 0.74; Tail = 3.8; TailWidth = 3.6; TailEnd = 2.4; Leg = 3.6; Beak = 2.4; BeakHigh = 2.2; Hook = 0.6;
            Span = 16; Chord = 9;
            Body = grey; Belly = cream; Head = face; Wing = brown; Flight = new Ramp(0x5E4C3C); TailColor = rust; BeakColor = new Ramp(0x4E565A, 0x7A8488, 0xA8B0AC, 0xC4CAC4, 0xE0E4DE); LegColor = 0x8A8480;
            this.female = female;
            if (female) { Body = new Ramp(0x988E80); Head = dun; }
        }

        public override void MarkBody(Painter p, int body)
        {
            p.Patch(body, brown, new[] { -1.3 * Long, -2 * High, 0.35 * Long, -2 * High, 0.3 * Long, -0.45 * High, -1.3 * Long, 0.1 * High }, false);
            p.Patch(body, cream, new[] { -1.3 * Long, 0.45 * High, 0.35 * Long, 0.6 * High, 0.45 * Long, 2 * High, -1.3 * Long, 2 * High }, false);
            // A horseshoe on the belly.
            p.Patch(body, rust, Painter.Oval(0.22 * Long, 0.92 * High, (female ? 0.14 : 0.3) * Long, (female ? 0.2 : 0.38) * High));
        }

        public override void MarkWing(Painter p, int wing)
        {
            for (int i = 0; i < 3; i++)      // bars along the flank
                p.Patch(wing, rust, new[] { (0.16 - 0.36 * i) * Long, 0.1 * High, (0.26 - 0.36 * i) * Long, 0.12 * High, (0.06 - 0.36 * i) * Long, 0.9 * High, (-0.06 - 0.36 * i) * Long, 0.85 * High }, false);
            for (int i = 0; i < 2; i++) p.Patch(wing, cream, new[] { (0.2 - 0.5 * i) * Long, -0.42 * High, (-0.2 - 0.5 * i) * Long, -0.34 * High, (-0.2 - 0.5 * i) * Long, -0.2 * High, (0.2 - 0.5 * i) * Long, -0.28 * High }, false);
        }

        public override void MarkHead(Painter p, int head, double r, double f)
        {
            p.Patch(head, crown, new[] { 0.7 * r * f, -0.6 * r, -0.2 * r * f, -0.45 * r, -0.6 * r * f, 0.3 * r, -0.7 * r * f, 1.4 * r, -1.4 * r * f, 1.4 * r, -1.4 * r * f, -1.4 * r, 0.7 * r * f, -1.4 * r }, false);
        }

        public override void MarkFace(Painter p, int head, double r) { p.Patch(head, crown, Painter.Oval(0, -0.95 * r, 0.85 * r, 0.42 * r)); }

        public override void MarkFront(Painter p, int body, double w, double v)
        {
            p.Patch(body, cream, Painter.Oval(0, 0.75 * v, 0.7 * w, 0.4 * v));
            p.Patch(body, rust, Painter.Oval(0, 0.45 * v, (female ? 0.25 : 0.5) * w, (female ? 0.16 : 0.3) * v));
        }
    }

    internal sealed class Chick : Figure
    {
        static readonly Ramp down = new Ramp(0xD8A85C), stripe = new Ramp(0x7A4E2C);

        public Chick()
        {
            Long = 4.2; High = 3.6; Stance = 18; HeadSize = 3; NeckX = 0.65; NeckY = -0.95; Neck = 0.9; Tail = 0; Leg = 2.4; Beak = 1.6; BeakHigh = 1.2; Span = 4; Chord = 3;
            Body = down; Belly = new Ramp(0xF0D8A0); Head = down; Wing = new Ramp(0xB88444); Flight = Wing; TailColor = down; BeakColor = new Ramp(0x6A5040); LegColor = 0xB07850;
        }

        public override void MarkBody(Painter p, int body)
        {
            p.Patch(body, stripe, new[] { -1.2 * Long, -0.75 * High, 0.6 * Long, -1.1 * High, 0.6 * Long, -0.55 * High, -1.2 * Long, -0.2 * High }, false);
            p.Patch(body, Belly, Painter.Oval(0.1 * Long, High, 0.8 * Long, 0.7 * High));
        }

        public override void MarkHead(Painter p, int head, double r, double f)
        {
            p.Patch(head, stripe, new[] { 0.5 * r * f, -1.3 * r, 0.5 * r * f, -0.6 * r, -1.2 * r * f, -0.25 * r, -1.2 * r * f, -1.3 * r }, false);
        }
    }

    internal sealed class Woodpecker : Figure
    {
        static readonly Ramp red = new Ramp(0x64141E, 0xA81E2C, 0xD8303A, 0xF05A54, 0xFF9484), cream = new Ramp(0xE8DCC8), horn = new Ramp(0x9A98A6);

        /// <summary>Whether this is the female one.</summary>
        readonly bool female;

        public Woodpecker(bool female = false)
        {
            Long = 9; High = 4.5; Stance = 30; HeadSize = 4.4; NeckX = 0.95; NeckY = -0.55; Neck = 0.85; Tail = 7.5; TailWidth = 3.5; TailEnd = 1.5; Leg = 2.6; Beak = 5.2; BeakHigh = 1.7;
            Span = 20; Chord = 9.5;
            Body = Black; Belly = cream; Head = Black; Wing = Black; Flight = Black; TailColor = Black; BeakColor = new Ramp(0x4E4C5A); LegColor = 0x8C868A;
            this.female = female;
        }

        public override void MarkBody(Painter p, int body)
        {
            p.Patch(body, cream, new[] { -1.3 * Long, 0.15 * High, 0.4 * Long, -0.1 * High, 1.4 * Long, -0.4 * High, 1.4 * Long, 2 * High, -1.3 * Long, 2 * High }, false);
            p.Patch(body, red, new[] { -1.3 * Long, 0.05 * High, -0.55 * Long, 0.15 * High, -0.45 * Long, 2 * High, -1.3 * Long, 2 * High }, false);
        }

        public override void MarkWing(Painter p, int wing)
        {
            p.Patch(wing, White, Painter.Oval(0.02 * Long, 0.05 * High, 0.32 * Long, 0.3 * High));
            for (int i = 0; i < 3; i++)
                p.Patch(wing, White, new[] { (-0.52 - 0.22 * i) * Long, -High, (-0.44 - 0.22 * i) * Long, -High, (-0.44 - 0.22 * i) * Long, High, (-0.52 - 0.22 * i) * Long, High }, false);
        }

        public override void Feathers(Painter p, int wing) { }

        public override void MarkHead(Painter p, int head, double r, double f)
        {
            p.Patch(head, White, new[] { 1.3 * r * f, -0.35 * r, 0.3 * r * f, -0.35 * r, -0.55 * r * f, -0.15 * r, -0.6 * r * f, 0.45 * r, 0.2 * r * f, 0.55 * r, 1.3 * r * f, 0.35 * r }, false);
            p.Patch(head, cream, new[] { 1.3 * r * f, 0.8 * r, 0.1 * r * f, 0.85 * r, -0.1 * r * f, 1.4 * r, 1.3 * r * f, 1.4 * r }, false);
            if (!female) p.Patch(head, red, new[] { -0.45 * r * f, -1.3 * r, -1.3 * r * f, -1.3 * r, -1.3 * r * f, 0.25 * r, -0.75 * r * f, 0.1 * r, -0.65 * r * f, -0.4 * r }, false);
        }

        public override void MarkFace(Painter p, int head, double r)
        {
            p.Patch(head, White, Painter.Oval(-0.65 * r, 0.15 * r, 0.4 * r, 0.45 * r));
            p.Patch(head, White, Painter.Oval(0.65 * r, 0.15 * r, 0.4 * r, 0.45 * r));
            if (!female) p.Patch(head, red, Painter.Oval(0, -r, 0.6 * r, 0.4 * r));
        }

        // Lighter than the black face.
        public override void BillFront(Painter p, double r) { p.Add(horn, new[] { -1, 0, 1, 0, 1, 4, -1, 4.0 }, false, false, false); }

        public override void MarkOpen(Painter p, int wing, WingShape w)
        {
            p.Patch(wing, White, w.Area(0.05, 0.12, 0.3, 0.45), false);
            for (int i = 0; i < 3; i++) p.Patch(wing, White, w.Area(0.42 + 0.17 * i, 0.35, 0.49 + 0.17 * i, 1.1), false);
        }

        public override void MarkFront(Painter p, int body, double w, double v)
        {
            p.Patch(body, cream, Painter.Oval(0, 0, 0.8 * w, 1.1 * v));
            p.Patch(body, red, Painter.Oval(0, 0.95 * v, 0.7 * w, 0.42 * v));
        }

        public override void MarkFlank(Painter p, int wing, int side, double w, double v)
        {
            p.Patch(wing, White, new[] { -2 * w, -0.35 * v, 2 * w, -0.35 * v, 2 * w, 0.05 * v, -2 * w, 0.05 * v }, false);
        }
    }

    internal sealed class Starling : Figure
    {
        static readonly Ramp gloss = new Ramp(0x14121E, 0x221F34, 0x342F50, 0x4E5C86, 0x7EA0B4), green = new Ramp(0x10201E, 0x1C3A38, 0x28564E, 0x3E8270, 0x7CC0A0),
            violet = new Ramp(0x1C1028, 0x34204A, 0x52326E, 0x7C529A, 0xB48CCC);

        public Starling()
        {
            Long = 7.6; High = 4.8; Stance = 32; HeadSize = 3.8; NeckX = 0.92; NeckY = -0.8; Tail = 4.5; TailWidth = 3; TailEnd = 3; Leg = 3.6; Beak = 4; BeakHigh = 1.5; Span = 16; Chord = 6.5;
            Body = gloss; Belly = gloss; Head = violet; Wing = new Ramp(0x3C3648); Flight = new Ramp(0x30293A); TailColor = Flight;
            BeakColor = new Ramp(0x8A5A14, 0xD89A20, 0xF4C030, 0xFFDC70, 0xFFF0B0); LegColor = 0xB0604A;
        }

        public override void MarkBody(Painter p, int body)
        {
            p.Patch(body, violet, new[] { 0.55 * Long, -2 * High, 2 * Long, -2 * High, 2 * Long, 0.3 * High, 0.7 * Long, 0.1 * High }, false);
            p.Patch(body, green, Painter.Oval(0.4 * Long, 0.6 * High, 0.45 * Long, 0.45 * High));
        }

        public override void Feathers(Painter p, int wing)
        {
            base.Feathers(p, wing);
            for (int i = 0; i < 4; i++) p.Crease(wing, (0.3 - 0.28 * i) * Long, (-0.25 + 0.3 * (i % 2)) * High, (0.3 - 0.28 * i) * Long, (-0.25 + 0.3 * (i % 2)) * High, 3);
        }

        public override void MarkFront(Painter p, int body, double w, double v)
        {
            p.Patch(body, violet, new[] { -2 * w, -3 * v, 2 * w, -3 * v, 2 * w, -0.5 * v, 0, -0.2 * v, -2 * w, -0.5 * v }, false);
            p.Patch(body, green, Painter.Oval(0, 0.05 * v, 0.6 * w, 0.4 * v));
        }

        public override void FrontFeathers(Painter p, int body, double w, double v)
        {
            for (int i = 0; i < 8; i++)
            {
                double x = (-0.5 + 0.5 * (i % 3)) * w + (i / 3 % 2) * 0.25 * w, y = (-0.35 + 0.42 * (i / 3)) * v;
                p.Crease(body, x, y, x, y, 3);
            }
        }
    }

    internal sealed class Blackbird : Figure
    {
        static readonly Ramp yellow = new Ramp(0x8A4A10, 0xD88418, 0xF4A828, 0xFFC850, 0xFFE498), brown = new Ramp(0x6E5444), dark = new Ramp(0x57433A), pale = new Ramp(0x9A7C64);

        /// <summary>Whether this is the female one.</summary>
        readonly bool female;

        public Blackbird(bool female = false)
        {
            Long = 8.4; High = 5.2; Stance = 24; HeadSize = 4.2; NeckX = 0.9; NeckY = -1; Neck = 0.85; Tail = 8.5; TailWidth = 3.5; TailEnd = 4; TailAngle = 4; Leg = 4.2; Beak = 4; BeakHigh = 2.2;
            Span = 18; Chord = 8;
            Body = Black; Belly = Black; Head = Black; Wing = new Ramp(0x2C2A34); Flight = new Ramp(0x24222C); TailColor = Flight;
            BeakColor = yellow; LegColor = 0x6A5048; EyeColor = 0xF4A828;
            this.female = female;
            if (!female) return;
            Body = brown; Belly = new Ramp(0x86684E); Head = brown; Wing = dark; Flight = new Ramp(0x4A3830); TailColor = Flight;
            BeakColor = new Ramp(0xA88048); EyeColor = -1;
        }

        public override void MarkBody(Painter p, int body)
        {
            if (!female) return;
            p.Patch(body, Belly, new[] { -1.2 * Long, 0.3 * High, 2 * Long, -0.1 * High, 2 * Long, 2 * High, -1.2 * Long, 2 * High }, false);
            for (int i = 0; i < 4; i++)      // a spotted breast
                p.Patch(body, dark, Painter.Oval((0.78 - 0.2 * i) * Long, (0.3 + 0.3 * (i % 2)) * High, 0.06 * Long, 0.12 * High));
        }

        public override void MarkHead(Painter p, int head, double r, double f)
        {
            if (female) p.Patch(head, pale, new[] { 1.3 * r * f, 0.5 * r, 0.2 * r * f, 0.6 * r, 0.1 * r * f, 1.4 * r, 1.3 * r * f, 1.4 * r }, false);
        }

        public override void MarkFace(Painter p, int head, double r) { if (female) p.Patch(head, pale, Painter.Oval(0, 1.05 * r, 0.6 * r, 0.4 * r)); }

        public override void MarkFront(Painter p, int body, double w, double v)
        {
            if (!female) return;
            p.Patch(body, Belly, Painter.Oval(0, 0.2 * v, 0.8 * w, 0.95 * v));
            for (int i = 0; i < 5; i++) p.Patch(body, dark, Painter.Oval((-0.48 + 0.24 * i) * w, (-0.4 + 0.25 * (i % 2)) * v, 0.07 * w, 0.1 * v));
        }
    }

    internal sealed class BlueTit : Figure
    {
        static readonly Ramp yellow = new Ramp(0x8A7420, 0xD4B030, 0xF2D648, 0xFBE678, 0xFFF4B4), green = new Ramp(0x7C9A5C), blue = new Ramp(0x1C3C74, 0x2C62AC, 0x4488D8, 0x70AEF0, 0xACD4FC), line = new Ramp(0x1C2850);

        public BlueTit()
        {
            Long = 5.9; High = 4.7; Stance = 24; HeadSize = 4; NeckX = 0.78; Neck = 0.85; Tail = 5; TailWidth = 2; TailEnd = 2.6; Leg = 3; Beak = 3; Span = 14; Chord = 6.6;
            Body = yellow; Belly = yellow; Head = White; Wing = blue; Flight = new Ramp(0x3A629C); TailColor = blue;
            BeakColor = billAbove; LegColor = 0x5A6A88;
        }

        public override void Bill(Painter p, double r, double f) { FineBill(p, r, f); }

        public override void BillFront(Painter p, double r) { FineBillFront(p, 1); }

        public override void MarkBody(Painter p, int body)
        {
            p.Patch(body, green, new[] { -1.2 * Long, -3 * High, 0.8 * Long, -3 * High, 0.75 * Long, -0.6 * High, -1.2 * Long, -0.25 * High }, false);
        }

        public override void MarkWing(Painter p, int wing)
        {
            p.Patch(wing, green, new[] { 2 * Long, -2 * High, 2 * Long, -0.2 * High, 0.1 * Long, -0.35 * High, -0.5 * Long, -2 * High }, false);
            p.Patch(wing, White, new[] { -0.02 * Long, -0.35 * High, 0.16 * Long, -0.3 * High, 0.0 * Long, 0.6 * High, -0.18 * Long, 0.55 * High }, false);
        }

        public override void MarkHead(Painter p, int head, double r, double f)
        {
            p.Patch(head, blue, new[] { 0.75 * r * f, -0.75 * r, -0.3 * r * f, -0.6 * r, -1.3 * r * f, -0.45 * r, -1.3 * r * f, -2 * r, 0.75 * r * f, -2 * r }, false);
            // Through the eye to the nape, and down behind the white cheek to the chin.
            p.Patch(head, line, new[] { 1.3 * r * f, -0.2 * r, 0.2 * r * f, -0.3 * r, -0.7 * r * f, -0.25 * r, -1.3 * r * f, -0.3 * r, -1.3 * r * f, 0.9 * r, -0.75 * r * f, 0.7 * r, -0.7 * r * f, 0.05 * r, 0.2 * r * f, 0.02 * r, 1.3 * r * f, 0.08 * r }, false);
            p.Patch(head, line, new[] { 1.3 * r * f, 0.5 * r, 0.65 * r * f, 0.55 * r, 0.35 * r * f, 1.4 * r, 1.3 * r * f, 1.4 * r }, false);
        }

        public override void MarkFace(Painter p, int head, double r)
        {
            p.Patch(head, blue, Painter.Oval(0, -0.95 * r, 0.72 * r, 0.42 * r));
            p.Patch(head, line, new[] { -1.2 * r, -0.25 * r, 1.2 * r, -0.25 * r, 1.2 * r, 0.02 * r, -1.2 * r, 0.02 * r }, false);
            p.Patch(head, line, Painter.Oval(0, 0.9 * r, 0.35 * r, 0.42 * r));
        }

        public override void MarkOpen(Painter p, int wing, WingShape w) { p.Patch(wing, White, w.Area(0, 0.42, 0.7, 0.53), false); }

        public override void MarkFront(Painter p, int body, double w, double v) { p.Patch(body, line, Painter.Oval(0, 0.25 * v, 0.1 * w, 0.4 * v)); }

        public override void MarkFlank(Painter p, int wing, int side, double w, double v)
        {
            p.Patch(wing, White, new[] { -2 * w, -0.2 * v, 2 * w, -0.2 * v, 2 * w, 0.0 * v, -2 * w, 0.0 * v }, false);
        }
    }

    /// <summary>The common buzzard.</summary>
    internal sealed class Buzzard : Figure
    {
        public static readonly Ramp Brown = new Ramp(0x6A4C36), Dark = new Ramp(0x46322A), Pale = new Ramp(0xD8C8AC), Bar = new Ramp(0xA8947A), Tan = new Ramp(0x8E6E50);
        static readonly Ramp cream = new Ramp(0xE4D6BA), tail = new Ramp(0xA08A6E), bill = new Ramp(0x1E1C24, 0x2E2C36, 0x484854, 0x686A78, 0x9A9CA8), cere = new Ramp(0xA87818, 0xD8A020, 0xF4C234, 0xFFD860, 0xFFECA0);

        public Buzzard()
        {
            Long = 13.5; High = 6; Stance = 28; HeadSize = 5.2; NeckX = 0.98; NeckY = -0.45; Neck = 0.92; Tail = 10; TailWidth = 5; TailEnd = 7; TailBands = 3; Leg = 4.5; Beak = 5; BeakHigh = 3.8; Hook = 2; Sleek = 0.6;
            Span = 34; Chord = 15; Fingers = true; Brow = true;
            Body = cream; Belly = cream; Head = Brown; Wing = Brown; Flight = Dark; TailColor = tail;
            BeakColor = cere; LegColor = 0xE8B030; EyeColor = 0xC88A3C;
        }

        // Yellow at the root, and dark with a sharp hook further on.
        public override void Bill(Painter p, double r, double f)
        {
            double at = 0.8 * r, y = 0.12 * r;
            int beak = p.Add(bill, new[] { at * f, y - 2.4, (at + 2.6) * f, y - 2.2, (at + 4.4) * f, y - 1.1, (at + 5.2) * f, y + 0.8, (at + 4.9) * f, y + 3.2, (at + 3.8) * f, y + 1.7, (at + 2.4) * f, y + 1.4, at * f, y + 1.7 }, false, false, false);
            p.Patch(beak, cere, new[] { (at - 2) * f, -9, (at + 2.4) * f, -9, (at + 2.4) * f, 9, (at - 2) * f, 9.0 }, false);
        }

        public override void BillFront(Painter p, double r)
        {
            int beak = p.Add(bill, new[] { -1.6, 0, 1.6, 0, 1.5, 2.2, 0.5, 4.6, -0.5, 4.6, -1.5, 2.2 }, false, false, false);
            p.Patch(beak, cere, new[] { -5, -5, 5, -5, 5, 1.2, -5, 1.2 }, false);
        }

        public override void MarkBody(Painter p, int body)
        {
            p.Patch(body, Brown, new[] { -1.4 * Long, -3 * High, 1.5 * Long, -3 * High, 1.5 * Long, -0.75 * High, 0.4 * Long, -0.35 * High, -1.4 * Long, 0 }, false);
            // A brown breast, a pale band below it, and a barred belly.
            p.Patch(body, Brown, new[] { 0.4 * Long, -0.8 * High, 2 * Long, -0.8 * High, 2 * Long, 2 * High, 0.8 * Long, 2 * High }, false);
            for (int i = 0; i < 5; i++)
                p.Patch(body, i % 2 == 0 ? Brown : Tan, new[] { (0.22 - 0.2 * i) * Long, 0.1 * High, (0.31 - 0.2 * i) * Long, 0.1 * High, (0.34 - 0.2 * i) * Long, 2 * High, (0.25 - 0.2 * i) * Long, 2 * High }, false);
        }

        public override void MarkWing(Painter p, int wing)
        {
            p.Patch(wing, Dark, new[] { -0.45 * Long, -2 * High, -0.2 * Long, 2 * High, -3 * Long, 2 * High, -3 * Long, -2 * High }, false);
        }

        public override void Feathers(Painter p, int wing)
        {
            base.Feathers(p, wing);
            for (int i = 0; i < 4; i++)
            {
                double x = (0.28 - 0.15 * i) * Long, y = (-0.25 + 0.2 * (i % 2)) * High;
                p.Crease(wing, x, y, x - 1.5, y + 1, 1);
            }
        }

        public override void MarkTail(Painter p, int part)
        {
            for (int i = 0; i < 4; i++)
            {
                double x = -Long * 0.8 - Tail + 0.6 + 2.3 * i;
                p.Patch(part, Dark, new[] { x, -12, x + (i == 0 ? 1.6 : 0.9), -12, x + (i == 0 ? 1.6 : 0.9), 12, x, 12.0 }, false);
            }
        }

        public override void MarkOpen(Painter p, int wing, WingShape w)
        {
            for (int i = 0; i < 2; i++) p.Patch(wing, Brown, w.Area(0.1, 0.55 + 0.2 * i, 0.9, 0.63 + 0.2 * i), false);
        }

        public override void MarkFront(Painter p, int body, double w, double v)
        {
            p.Patch(body, Brown, new[] { -2 * w, -3 * v, 2 * w, -3 * v, 2 * w, -0.5 * v, 0.5 * w, -0.3 * v, 0, -0.24 * v, -0.5 * w, -0.3 * v, -2 * w, -0.5 * v }, false);
            for (int i = 0; i < 3; i++) p.Patch(body, i % 2 == 0 ? Brown : Tan, new[] { -2 * w, (0.14 + 0.24 * i) * v, 2 * w, (0.14 + 0.24 * i) * v, 2 * w, (0.22 + 0.24 * i) * v, -2 * w, (0.22 + 0.24 * i) * v }, false);
        }
    }
}
