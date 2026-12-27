using System;

namespace WindoX11Toys.XBirds
{
    // The birds of the Australian theme.

    internal sealed class FairyWren : Figure
    {
        static readonly Ramp azure = new Ramp(0x10305E, 0x2068B0, 0x3C9CE4, 0x74C6F8, 0xBCE8FF), navy = new Ramp(0x0E1026, 0x181C40, 0x26305E, 0x3E4E8C, 0x6474B4), brown = new Ramp(0x82664C), rusty = new Ramp(0xB4582C);

        /// <summary>Whether this is the female one.</summary>
        readonly bool female;

        public FairyWren(bool female = false)
        {
            Long = 5.4; High = 4.6; Stance = 16; HeadSize = 3.8; NeckX = 0.72; Neck = 0.95; Tail = 7.5; TailWidth = 1.6; TailEnd = 2.2; Cocked = 62; Leg = 3.6; Beak = 2.2; BeakHigh = 1.3; Span = 12.5; Chord = 6;
            Body = navy; Belly = new Ramp(0xDCD6D0); Head = azure; Wing = brown; Flight = new Ramp(0x644E3E); TailColor = new Ramp(0x2C4478); BeakColor = Black; LegColor = 0x7A5A4A;
            this.female = female;
            if (!female) return;
            Body = Head = brown; Belly = new Ramp(0xE4D8C8); TailColor = new Ramp(0x6A6068); BeakColor = new Ramp(0xD8743C);
        }

        // The male's would be lost between its dark throat and the outline.
        public override void Bill(Painter p, double r, double f) { if (female) base.Bill(p, r, f); else FineBill(p, r, f); }
        public override void BillFront(Painter p, double r) { if (female) base.BillFront(p, r); else FineBillFront(p, 0); }

        public override void MarkBody(Painter p, int body)
        {
            p.Patch(body, Belly, new[] { -1.4 * Long, 0.1 * High, 0.35 * Long, 0.2 * High, 0.6 * Long, 2 * High, -1.4 * Long, 2 * High }, false);
            if (!female) p.Patch(body, azure, new[] { 0.1 * Long, -2 * High, 0.5 * Long, -2 * High, 0.35 * Long, -0.6 * High, 0.0 * Long, -0.6 * High }, false);
        }

        public override void MarkHead(Painter p, int head, double r, double f)
        {
            if (female)
            {
                // Rusty around the eye, and a pale throat.
                p.Patch(head, Belly, new[] { 1.3 * r * f, 0.45 * r, 0.3 * r * f, 0.55 * r, -0.5 * r * f, 0.9 * r, -0.5 * r * f, 1.4 * r, 1.3 * r * f, 1.4 * r }, false);
                p.Patch(head, rusty, new[] { 1.3 * r * f, -0.05 * r, 0.5 * r * f, -0.3 * r, 0.05 * r * f, -0.2 * r, 0.05 * r * f, 0.2 * r, 1.3 * r * f, 0.3 * r }, false);
                return;
            }
            // A dark band through the eye, and the bright cheek below it.
            p.Patch(head, navy, new[] { 1.3 * r * f, -0.3 * r, -1.3 * r * f, -0.35 * r, -1.3 * r * f, 0.12 * r, 1.3 * r * f, 0.12 * r }, false);
            p.Patch(head, navy, new[] { 1.3 * r * f, 0.1 * r, 0.75 * r * f, 0.1 * r, 0.3 * r * f, 0.8 * r, -0.9 * r * f, 0.75 * r, -0.9 * r * f, 1.4 * r, 1.3 * r * f, 1.4 * r }, false);
        }

        public override void MarkFace(Painter p, int head, double r)
        {
            if (female)
            {
                for (int side = -1; side <= 1; side += 2) p.Patch(head, rusty, Painter.Oval(side * 0.45 * r, 0.05 * r, 0.3 * r, 0.25 * r));
                p.Patch(head, Belly, Painter.Oval(0, 0.9 * r, 0.7 * r, 0.5 * r));
                return;
            }
            p.Patch(head, navy, new[] { -1.3 * r, -0.3 * r, 1.3 * r, -0.3 * r, 1.3 * r, 0.1 * r, -1.3 * r, 0.1 * r }, false);
            p.Patch(head, navy, Painter.Oval(0, 0.75 * r, 0.6 * r, 0.6 * r));
        }

        public override void MarkFront(Painter p, int body, double w, double v)
        {
            p.Patch(body, Belly, Painter.Oval(0, 0.6 * v, 0.85 * w, 0.72 * v));
        }
    }

    internal sealed class NoisyMiner : Figure
    {
        static readonly Ramp grey = new Ramp(0x9C9A9C), pale = new Ramp(0xDCDAD8), yellow = new Ramp(0x8A5E14, 0xD89C1C, 0xF6C630, 0xFFE070, 0xFFF2B4), olive = new Ramp(0xA8A048);

        public NoisyMiner()
        {
            Long = 8; High = 5.2; Stance = 28; HeadSize = 4.2; NeckX = 0.9; NeckY = -0.85; Tail = 8; TailWidth = 3; TailEnd = 4; Leg = 3.8; Beak = 3.6; BeakHigh = 1.9; Hook = 0.4; Span = 18; Chord = 8;
            Body = grey; Belly = pale; Head = grey; Wing = new Ramp(0x86827E); Flight = new Ramp(0x625C58); TailColor = new Ramp(0x7A7674); BeakColor = yellow; LegColor = 0xD8A030;
        }

        public override void MarkBody(Painter p, int body)
        {
            p.Patch(body, pale, new[] { -1.3 * Long, 0.2 * High, 0.4 * Long, 0.0, 1.4 * Long, -0.2 * High, 1.4 * Long, 2 * High, -1.3 * Long, 2 * High }, false);
            for (int i = 0; i < 4; i++) p.Patch(body, grey, Painter.Oval((0.78 - 0.18 * i) * Long, (0.3 + 0.25 * (i % 2)) * High, 0.07 * Long, 0.1 * High));
        }

        public override void MarkWing(Painter p, int wing)
        {
            p.Patch(wing, Flight, new[] { -0.55 * Long, -High, -0.35 * Long, High, -2 * Long, High, -2 * Long, -High }, false);
            p.Patch(wing, olive, new[] { -0.3 * Long, 0.05 * High, -1.2 * Long, -0.02 * High, -1.2 * Long, 0.16 * High, -0.3 * Long, 0.3 * High }, false);
        }

        public override void MarkHead(Painter p, int head, double r, double f)
        {
            p.Patch(head, Black, new[] { 0.6 * r * f, -1.3 * r, -0.5 * r * f, -1.3 * r, -0.65 * r * f, -0.35 * r, 0.5 * r * f, -0.45 * r }, false);
            p.Patch(head, Black, Painter.Oval(0.15 * r * f, 0.5 * r, 0.6 * r, 0.42 * r));
            p.Patch(head, White, new[] { 1.3 * r * f, -0.9 * r, 0.62 * r * f, -1.0 * r, 0.62 * r * f, -0.1 * r, 1.3 * r * f, -0.1 * r }, false);
            p.Patch(head, yellow, Painter.Oval(-0.25 * r * f, -0.02 * r, 0.34 * r, 0.2 * r));
        }

        public override void MarkFace(Painter p, int head, double r)
        {
            p.Patch(head, Black, Painter.Oval(0, -0.95 * r, 0.6 * r, 0.35 * r));
            for (int side = -1; side <= 1; side += 2)
            {
                p.Patch(head, Black, Painter.Oval(side * 0.65 * r, 0.5 * r, 0.4 * r, 0.42 * r));
                p.Patch(head, yellow, Painter.Oval(side * 0.9 * r, -0.05 * r, 0.22 * r, 0.2 * r));
            }
        }

        public override void MarkOpen(Painter p, int wing, WingShape w) { p.Patch(wing, olive, w.Area(0.1, 0.5, 0.7, 0.62), false); }

        public override void FrontFeathers(Painter p, int body, double w, double v)
        {
            for (int i = 0; i < 6; i++)
            {
                double x = (-0.45 + 0.45 * (i % 3)) * w, y = (-0.45 + 0.35 * (i / 3)) * v;
                p.Crease(body, x, y, x, y + 0.5, -1);
            }
        }
    }

    internal sealed class Magpie : Figure
    {
        /// <summary>Whether this is the female one.</summary>
        readonly bool female;
        readonly Ramp nape;
        static readonly Ramp slate = new Ramp(0x2A2E3A, 0x4A5464, 0x566274, 0x667284, 0x768294);

        public Magpie(bool female = false)
        {
            Long = 13; High = 6.2; Stance = 30; HeadSize = 4.7; HeadLong = 1.14; HeadFlat = 0.88; NeckX = 1.0; NeckY = -0.72; Neck = 1.0; Straight = true; SmallEye = true; Tail = 9.5; TailWidth = 4.5; TailEnd = 5; Leg = 6; Beak = 9; BeakHigh = 3.4; Span = 26; Chord = 11.5;
            Body = Black; Belly = Black; Head = Black; Wing = Black; Flight = Black; TailColor = White; BeakColor = new Ramp(0x4A5464, 0x8A98AC, 0xC0CCDA, 0xDCE4EC, 0xF4F8FA); LegColor = 0x4A4854; EyeColor = 0xC8602C;
            this.female = female;
            nape = female ? new Ramp(0x8C909C) : White;
        }

        // A long wedge with a dark tip, that goes on from the flat forehead. Its upper side bends down at the end, to the lower one.
        public override void Bill(Painter p, double r, double f)
        {
            double at = 0.85 * r, w = BeakHigh / 2, end = at + Beak;
            int bill = p.Add(BeakColor, new[] { at * f, -w - 0.3, (at + Beak * 0.6) * f, -w * 0.55, (end - 1.2) * f, 0.1, end * f, 0.9, (end - 0.3) * f, 1.35, (at + Beak * 0.7) * f, 1.5, (at + Beak * 0.4) * f, w, at * f, w }, false, false, false);
            p.Patch(bill, Black, new[] { (end - 2.4) * f, -9, (end + 2) * f, -9, (end + 2) * f, 9, (end - 2.4) * f, 9.0 }, false);
        }

        public override void BillFront(Painter p, double r)
        {
            // Broad, with a round top that stays clear of the eyes. Its dark tip is lighter than the breast, or one would not see it.
            double top = -0.45 * r;
            int bill = p.Add(BeakColor, new[] { 0.6, top + 0.4, 1.3, top + 1.4, 2.2, top + 2.9, 2, top + 4, 0.9, top + 5.4, -0.9, top + 5.4, -2, top + 4, -2.2, top + 2.9, -1.3, top + 1.4, -0.6, top + 0.4 }, true, false, false);
            p.Patch(bill, slate, new[] { -1, top + 3.1, 1, top + 3.1, 1, top + 9, -1, top + 9 }, false);
        }

        public override void MarkBody(Painter p, int body)
        {
            // The nape is white, or grey if female, and the rump is white.
            p.Patch(body, nape, new[] { 0.95 * Long, -3.2 * High, 0.62 * Long, -3 * High, 0.40 * Long, -1.15 * High, -0.04 * Long, -0.5 * High, 0.65 * Long, -0.6 * High, 0.85 * Long, -1.0 * High }, false);
            if (Bowed) p.Patch(body, nape, new[] { 0.6 * Long, -3 * High, 2 * Long, -3 * High, 2 * Long, -0.25 * High, 1.0 * Long, -0.3 * High, 0.6 * Long, -0.7 * High }, false);
            p.Patch(body, White, new[] { -1.4 * Long, -2 * High, -0.5 * Long, -2 * High, -0.6 * Long, 2 * High, -1.4 * Long, 2 * High }, false);
        }

        public override void MarkWing(Painter p, int wing)
        {
            p.Patch(wing, White, new[] { 0.6 * Long, -High, -0.02 * Long, -High, -0.62 * Long, -0.38 * High, -0.55 * Long, -0.1 * High, 0.05 * Long, -0.12 * High, 0.3 * Long, 0.1 * High }, false);
        }

        public override void Feathers(Painter p, int wing) { p.Crease(wing, 0, High * 0.2, -Long * 1.05, 0.05 * High, 1); }

        public override void MarkHead(Painter p, int head, double r, double f)
        {
            p.Patch(head, nape, new[] { -0.5 * r * f, -0.3 * r, -1.3 * r * f, -0.6 * r, -1.3 * r * f, 1.4 * r, -0.4 * r * f, 1.4 * r }, false);
        }

        public override void MarkTail(Painter p, int tail)
        {
            double x = -Long * 0.8 - Tail;
            p.Patch(tail, Black, new[] { x - 2, -14, x + 3.4, -14, x + 3.4, 14, x - 2, 14.0 }, false);
        }

        public override void MarkTailFront(Painter p, int tail, double end) { p.Patch(tail, Black, new[] { -9, end - 2.4, 9, end - 2.4, 9, end + 2, -9, end + 2 }, false); }

        public override void MarkOpen(Painter p, int wing, WingShape w) { p.Patch(wing, White, w.Map(-0.1, 0.1, 0.55, 0.04, 0.5, 0.36, -0.1, 0.5), false); }
        public override void MarkFront(Painter p, int body, double w, double v) { }

        public override void MarkFlank(Painter p, int wing, int side, double w, double v)
        {
            p.Patch(wing, White, new[] { -2 * w, -0.6 * v, 2 * w, -0.6 * v, 2 * w, -0.1 * v, -2 * w, 0.02 * v }, false);
        }
    }

    internal sealed class Kookaburra : Figure
    {
        static readonly Ramp cream = new Ramp(0x5A4A40, 0xC0AE98, 0xEEE2CC, 0xFAF4E6, 0xFFFFFF), brown = new Ramp(0x6A4C36), dark = new Ramp(0x4C382C), horn = new Ramp(0xB8A48C), blue = new Ramp(0x1C4A6E, 0x3484B4, 0x58B4DC, 0x90D4F0, 0xCCF0FC), rust = new Ramp(0xAA6236);

        public Kookaburra()
        {
            Long = 10; High = 7.4; Stance = 38; HeadSize = 6.4; NeckX = 0.82; NeckY = -0.8; Neck = 0.92; Straight = true; Tail = 9; TailWidth = 4; TailEnd = 5; Leg = 2.4; Beak = 7.6; BeakHigh = 3.8; Hook = 0.2; Span = 23; Chord = 11;
            Body = cream; Belly = cream; Head = cream; Wing = brown; Flight = dark; TailColor = rust; BeakColor = new Ramp(0x2E2A30, 0x3A363E, 0x5A5058, 0x807078, 0xA89890); LegColor = 0x8A7A68;
        }

        public override void MarkBody(Painter p, int body)
        {
            p.Patch(body, brown, new[] { -1.4 * Long, -3 * High, 0.45 * Long, -3 * High, 0.5 * Long, -0.55 * High, -1.4 * Long, 0.05 * High }, false);
        }

        public override void MarkWing(Painter p, int wing)
        {
            p.Patch(wing, dark, new[] { -0.45 * Long, -2 * High, -0.25 * Long, 2 * High, -3 * Long, 2 * High, -3 * Long, -2 * High }, false);
            for (int i = 0; i < 3; i++) p.Patch(wing, blue, Painter.Oval((0.22 - 0.2 * i) * Long, (-0.12 + 0.2 * (i % 2)) * High, 0.1 * Long, 0.13 * High));
        }

        public override void MarkHead(Painter p, int head, double r, double f)
        {
            p.Patch(head, brown, new[] { 0.95 * r * f, -0.42 * r, 0.0, -0.42 * r, -1.3 * r * f, -0.25 * r, -1.3 * r * f, 0.42 * r, -0.5 * r * f, 0.3 * r, 0.1 * r * f, 0.02 * r, 0.95 * r * f, 0.02 * r }, false);
            p.Patch(head, brown, new[] { 0.35 * r * f, -1.3 * r, -0.6 * r * f, -1.3 * r, -0.75 * r * f, -0.72 * r, 0.3 * r * f, -0.8 * r }, false);
        }

        // Broad and heavy, and pale below.
        public override void BillFront(Painter p, double r)
        {
            p.Add(horn, new[] { -2, 2, 2, 2, 1, 6, -1, 6.0 }, false, false, false);
            p.Add(BeakColor, new[] { -2, -1, 2, -1, 3, 1, 2, 3, 1, 5, -1, 5, -2, 3, -3, 1.0 }, false, false, false);
        }

        public override void MarkFace(Painter p, int head, double r)
        {
            p.Patch(head, brown, Painter.Oval(0, -0.95 * r, 0.42 * r, 0.3 * r));
            for (int side = -1; side <= 1; side += 2)
                p.Patch(head, brown, new[] { side * 0.32 * r, -0.4 * r, side * 1.3 * r, -0.3 * r, side * 1.3 * r, 0.4 * r, side * 0.32 * r, 0.1 * r }, false);
        }

        public override void MarkTail(Painter p, int tail)
        {
            double x = -Long * 0.8 - Tail;
            for (int i = 0; i < 3; i++) p.Patch(tail, dark, new[] { x + 1.4 + 2.6 * i, -14, x + 2.5 + 2.6 * i, -14, x + 2.5 + 2.6 * i, 14, x + 1.4 + 2.6 * i, 14.0 }, false);
            p.Patch(tail, cream, new[] { x - 2, -14, x + 0.8, -14, x + 0.8, 14, x - 2, 14.0 }, false);
        }

        public override void MarkTailFront(Painter p, int tail, double end)
        {
            for (int i = 0; i < 2; i++) p.Patch(tail, dark, new[] { -9, end - 3 - 2 * i, 9, end - 3 - 2 * i, 9, end - 2 - 2 * i, -9, end - 2 - 2 * i }, false);
            p.Patch(tail, cream, new[] { -9, end - 1, 9, end - 1, 9, end + 2, -9, end + 2 }, false);
        }

        public override void MarkOpen(Painter p, int wing, WingShape w)
        {
            p.Patch(wing, blue, w.Area(0.12, 0.2, 0.42, 0.34), false);
            p.Patch(wing, cream, w.Area(0.62, 0.36, 0.78, 0.52), false);
        }

        public override void MarkFlank(Painter p, int wing, int side, double w, double v) { p.Patch(wing, blue, Painter.Oval(side * 0.95 * w, -0.2 * v, 0.14 * w, 0.14 * v)); }
    }

    internal sealed class Galah : Figure
    {
        static readonly Ramp pink = new Ramp(0x6A2442, 0xB8486E, 0xE0708E, 0xF296A8, 0xFFC4CC), pale = new Ramp(0x7A4A5E, 0xD8A0B0, 0xF4CCD2, 0xFCE4E4, 0xFFF6F4), grey = new Ramp(0xACB0BC);

        /// <summary>Whether this is the female one.</summary>
        readonly bool female;

        public Galah(bool female = false)
        {
            Long = 9.6; High = 6.8; Stance = 32; HeadSize = 5; NeckX = 0.84; NeckY = -0.85; Neck = 0.92; Tail = 7; TailWidth = 4; TailEnd = 5; Leg = 2.4; Beak = 2.2; BeakHigh = 3.6; Hook = 1.6; Span = 24; Chord = 11.5;
            Body = pink; Belly = pink; Head = pink; Wing = grey; Flight = new Ramp(0x7C8090); TailColor = new Ramp(0x8C909E); BeakColor = new Ramp(0x6A6460, 0xB4AAA0, 0xDCD2C4, 0xF0E8DC, 0xFFFFFF); LegColor = 0x7A7480;
            this.female = female;
            if (female) { EyeColor = 0xC01830; SmallEye = true; }
        }

        public override void MarkBody(Painter p, int body)
        {
            p.Patch(body, grey, new[] { -1.4 * Long, -3 * High, 0.55 * Long, -3 * High, 0.45 * Long, -0.6 * High, -0.6 * Long, 0.1 * High, -1.4 * Long, 0.6 * High }, false);
            p.Patch(body, pale, new[] { 0.55 * Long, -3 * High, 0.75 * Long, -3 * High, 0.62 * Long, -0.7 * High, 0.42 * Long, -0.6 * High }, false);
        }

        public override void MarkHead(Painter p, int head, double r, double f)
        {
            p.Patch(head, pale, new[] { 1.0 * r * f, -0.45 * r, 0.6 * r * f, -1.3 * r, -1.3 * r * f, -1.3 * r, -1.3 * r * f, 0.1 * r, -0.6 * r * f, -0.45 * r }, false);
        }

        public override void Bill(Painter p, double r, double f) { ParrotBill(p, r, f, 2.8, 4.2); }
        public override void BillFront(Painter p, double r) { ParrotBillFront(p, r, 2.4, 4.8); }

        public override void MarkFace(Painter p, int head, double r) { p.Patch(head, pale, new[] { -1.3 * r, -0.45 * r, 1.3 * r, -0.45 * r, 1.3 * r, -1.3 * r, -1.3 * r, -1.3 * r }, false); }

        public override void Crest(Painter p, double r, double f)
        {
            p.Add(pale, new[] { 0.6 * r * f, -0.6 * r, 0.3 * r * f, -1.25 * r, -0.6 * r * f, -1.4 * r, -1.25 * r * f, -1.15 * r, -0.7 * r * f, -0.4 * r });
        }

        public override void MarkOpen(Painter p, int wing, WingShape w) { p.Patch(wing, pink, w.Map(-0.1, -0.3, 0.42, -0.3, 0.36, 0.22, -0.1, 0.36), false); }
    }

    internal sealed class Cockatoo : Figure
    {
        static readonly Ramp white = new Ramp(0x54566A, 0xC0C6D6, 0xEEF0F2, 0xFBFAF4, 0xFFFFFF), yellow = new Ramp(0x8A6A10, 0xDCB020, 0xFADC3C, 0xFFEC80, 0xFFF8C4), wash = new Ramp(0x7A7A5C, 0xD8D29A, 0xF6EEB4, 0xFCF8D8, 0xFFFFFF);

        /// <summary>Whether this is the female one.</summary>
        readonly bool female;

        public Cockatoo(bool female = false)
        {
            Long = 12.5; High = 6.5; Stance = 44; HeadSize = 5.4; NeckX = 0.9; NeckY = -0.72; Neck = 0.92; Shoulders = 0.4; Straight = true; Tail = 9; TailWidth = 4.5; TailEnd = 5.5; Leg = 2.8; Beak = 4.8; BeakHigh = 6.6; Hook = 2; Span = 29; Chord = 14;
            Body = white; Belly = white; Head = white; Wing = white; Flight = white; TailColor = white; BeakColor = Black; LegColor = 0x5A5864;
            this.female = female;
            if (female) { EyeColor = 0xA8482C; SmallEye = true; }
        }

        // High and round, with the tip bent down and in.
        public override void Bill(Painter p, double r, double f)
        {
            double at = 0.66 * r, y = 0.1 * r;
            p.Add(BeakColor, new[] { at * f, y - 3.2, (at + 3.4) * f, y - 2.8, (at + 5.6) * f, y - 0.6, (at + 5.8) * f, y + 1.8, (at + 4.6) * f, y + 4.4, (at + 4.0) * f, y + 2.6, (at + 2.8) * f, y + 3.4, at * f, y + 3.2 }, false, false, false);
        }

        public override void BillFront(Painter p, double r)
        {
            p.Add(BeakColor, new[] { -2, 0, 2, 0, 3, 1, 3, 3, 2, 4, 1, 6, -1, 6, -2, 4, -3, 3, -3, 1.0 }, false, false, false);
        }

        public override void MarkHead(Painter p, int head, double r, double f) { p.Patch(head, wash, Painter.Oval(-0.2 * r * f, 0.35 * r, 0.35 * r, 0.28 * r)); }

        public override void Crest(Painter p, double r, double f)
        {
            if (!Alert)
            {
                // Laid back, with the tips up.
                for (int i = 1; i >= 0; i--)
                {
                    double x = -0.3 * i * r, y = 0.42 * i * r;
                    p.Add(yellow, new[] { (x + 0.45 * r) * f, y - 0.7 * r, (x - 0.3 * r) * f, y - 1.2 * r, (x - 1.0 * r) * f, y - 1.1 * r, (x - 1.75 * r) * f, y - 1.3 * r, (x - 1.25 * r) * f, y - 0.65 * r, (x - 0.5 * r) * f, y - 0.4 * r }, true, true);
                }
                return;
            }
            // Long feathers that bend forwards at the tips.
            for (int i = 0; i < 3; i++)
            {
                double x = (0.35 - 0.42 * i) * r, h = (2.35 - 0.38 * i) * r, back = (0.55 + 0.62 * i) * r;
                p.Add(yellow, new[] { x * f, -0.5 * r, (x - back * 0.75) * f, -0.75 * h, (x - back) * f, -h, (x - back * 0.35) * f, -0.8 * h, (x + 0.42 * r) * f, -0.6 * r }, true, true);
            }
        }

        public override void MarkOpen(Painter p, int wing, WingShape w) { p.Patch(wing, wash, w.Map(0, 0.45, 0.7, 0.3, 0.66, 0.6, 0, 0.8), false); }
        public override void MarkTail(Painter p, int tail) { p.Patch(tail, wash, new[] { -Long * 0.8 - Tail * 0.75, 0, -Long * 0.5, 0, -Long * 0.5, 14, -Long * 0.8 - Tail * 0.75, 14.0 }, false); }
    }

    internal sealed class GangGang : Figure
    {
        static readonly Ramp slate = new Ramp(0x6A6E7A), light = new Ramp(0x9A9EA8), red = new Ramp(0x5E1414, 0xB42C20, 0xE4482C, 0xF87450, 0xFFB090), salmon = new Ramp(0xD09078);

        /// <summary>Whether this is the female one.</summary>
        readonly bool female;

        public GangGang(bool female = false)
        {
            Long = 10; High = 6; Stance = 42; HeadSize = 5; NeckX = 0.88; NeckY = -0.72; Neck = 0.92; Shoulders = 0.4; Straight = true; Tail = 7.5; TailWidth = 4; TailEnd = 4.5; Leg = 2.3; Beak = 3.6; BeakHigh = 5; Hook = 1.7; Span = 24; Chord = 11.5;
            Body = slate; Belly = slate; Head = red; Wing = slate; Flight = new Ramp(0x50535F); TailColor = new Ramp(0x565A66); BeakColor = new Ramp(0x5A544C, 0xA89C88, 0xCCC0A8, 0xE4DCC8, 0xFFFFFF); LegColor = 0x5C5860;
            this.female = female;
            if (female) Head = slate;
        }

        public override void Bill(Painter p, double r, double f)
        {
            double at = 0.72 * r, y = 0.12 * r;
            p.Add(BeakColor, new[] { at * f, y - 2.6, (at + 2.6) * f, y - 2.3, (at + 4.4) * f, y - 0.4, (at + 4.6) * f, y + 1.6, (at + 3.7) * f, y + 3.5, (at + 3.0) * f, y + 2.0, (at + 2.0) * f, y + 2.6, at * f, y + 2.5 }, false, false, false);
        }

        public override void BillFront(Painter p, double r) { p.Add(BeakColor, new[] { -1.5, 0.05 * r, 1.5, 0.05 * r, 2.1, 1.9, 1.4, 3.6, 0.5, 4.8, -0.5, 4.8, -1.4, 3.6, -2.1, 1.9 }, false, false, false); }

        public override void MarkBody(Painter p, int body)
        {
            for (int i = 0; i < 5; i++) p.Patch(body, female ? salmon : light, new[] { (0.95 - 0.3 * i) * Long, 0.2 * High, (1.03 - 0.3 * i) * Long, 0.2 * High, (0.95 - 0.3 * i) * Long, 1.4 * High, (0.86 - 0.3 * i) * Long, 1.4 * High }, false);
        }

        public override void Feathers(Painter p, int wing)
        {
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 4; i++)
                {
                    double x = (0.32 - 0.3 * i - 0.12 * (row % 2)) * Long, y = (-0.42 + 0.32 * row) * High;
                    p.Crease(wing, x, y, x - 1, y, 1);
                }
            p.Crease(wing, -Long * 0.1, High * 0.3, -Long * 1.0, High * 0.08, -1);
        }

        public override void Crest(Painter p, double r, double f)
        {
            // Wispy, and curled forwards.
            p.Add(Head, new[] { 0.3 * r * f, -0.6 * r, -0.35 * r * f, -1.45 * r, 0.05 * r * f, -2.05 * r, 0.55 * r * f, -1.95 * r, 0.2 * r * f, -1.65 * r, 0.35 * r * f, -1.1 * r, 0.7 * r * f, -0.7 * r });
            p.Add(Head, new[] { -0.1 * r * f, -0.6 * r, -0.95 * r * f, -1.25 * r, -0.75 * r * f, -1.85 * r, -0.3 * r * f, -1.85 * r, -0.5 * r * f, -1.4 * r, 0.1 * r * f, -0.8 * r }, true, true);
        }

        public override void FrontFeathers(Painter p, int body, double w, double v)
        {
            for (int i = 0; i < 3 && female; i++) p.Patch(body, salmon, new[] { -2 * w, (-0.3 + 0.36 * i) * v, 2 * w, (-0.3 + 0.36 * i) * v, 2 * w, (-0.18 + 0.36 * i) * v, -2 * w, (-0.18 + 0.36 * i) * v }, false);
            for (int i = 0; i < 9; i++)
            {
                double x = (-0.5 + 0.5 * (i % 3)) * w + (i / 3 % 2) * 0.2 * w, y = (-0.3 + 0.36 * (i / 3)) * v;
                p.Crease(body, x - 0.5, y, x + 0.5, y, 1);
            }
        }
    }

    internal sealed class KingParrot : Figure
    {
        static readonly Ramp red = new Ramp(0x5A1018, 0xB42020, 0xE43428, 0xF8604A, 0xFFA48C), green = new Ramp(0x123820, 0x1E6A34, 0x2E9044, 0x5CB860, 0xA4DC94), mint = new Ramp(0x9CE0A0), navy = new Ramp(0x2A3E7C);

        /// <summary>Whether this is the female one.</summary>
        readonly bool female;

        public KingParrot(bool female = false)
        {
            Long = 10.4; High = 5.2; Stance = 46; HeadSize = 4.5; HeadLong = 1.12; HeadFlat = 0.88; NeckX = 0.98; NeckY = -0.42; Neck = 0.76; Shoulders = 0.3; Tail = 11.5; TailWidth = 3.4; TailEnd = 4.4; Leg = 2.4; Beak = 3.2; BeakHigh = 4; Hook = 1.4; Span = 23; Chord = 10;
            Body = red; Belly = red; Head = red; Wing = green; Flight = new Ramp(0x1E5A34); TailColor = new Ramp(0x24303C); BeakColor = new Ramp(0x6A2418, 0xC8542C, 0xF08040, 0xFFAA70, 0xFFD8B0); LegColor = 0x5A5058; EyeColor = 0xF0D060;
            this.female = female;
            if (!female) return;
            Body = Head = green; TailColor = new Ramp(0x2C4438); BeakColor = new Ramp(0x3A3436, 0x5E5452, 0x84746C, 0xA89488, 0xD0C0B4);
        }

        public override void Bill(Painter p, double r, double f)
        {
            double at = 0.72 * r, y = 0.12 * r;
            // The upper half hangs over the small dark lower one.
            p.Add(Black, new[] { at * f, y + 0.4, (at + 2.4) * f, y + 0.6, (at + 1.9) * f, y + 2.6, at * f, y + 2.4 }, false, false, false);
            p.Add(BeakColor, new[] { at * f, y - 2.2, (at + 2.2) * f, y - 1.9, (at + 3.9) * f, y - 0.2, (at + 4.0) * f, y + 1.6, (at + 3.3) * f, y + 3.4, (at + 2.6) * f, y + 1.3, at * f, y + 0.8 }, false, false, false);
        }

        public override void BillFront(Painter p, double r) { p.Add(BeakColor, new[] { -1.3, 0.05 * r, 1.3, 0.05 * r, 1.7, 1.6, 1.1, 3, 0.5, 4.2, -0.5, 4.2, -1.1, 3, -1.7, 1.6 }, false, false, false); }

        public override void MarkBody(Painter p, int body)
        {
            // Red only from the belly on, if female.
            if (female) p.Patch(body, red, new[] { 0.55 * Long, 3 * High, 0.4 * Long, 0.2 * High, 0.1 * Long, -0.1 * High, -1.4 * Long, 0, -1.4 * Long, 3 * High }, false);
            p.Patch(body, green, new[] { -0.5 * Long, -3 * High, 0.55 * Long, -3 * High, 0.45 * Long, -0.5 * High, -0.5 * Long, 0 }, false);
            p.Patch(body, navy, new[] { -1.4 * Long, -3 * High, -0.5 * Long, -3 * High, -0.5 * Long, 0, -1.4 * Long, 0.05 * High }, false);
        }

        public override void MarkWing(Painter p, int wing) { if (!female) p.Patch(wing, mint, new[] { 0.3 * Long, -0.42 * High, 0.18 * Long, -0.5 * High, -0.62 * Long, -0.12 * High, -0.55 * Long, 0.08 * High }, false); }
        public override void MarkOpen(Painter p, int wing, WingShape w) { if (!female) p.Patch(wing, mint, w.Area(0.08, 0.3, 0.4, 0.42), false); }
        public override void MarkFront(Painter p, int body, double w, double v) { if (female) p.Patch(body, red, Painter.Oval(0, 0.85 * v, 0.95 * w, 0.8 * v)); }
    }

    internal sealed class Rosella : Figure
    {
        static readonly Ramp crimson = new Ramp(0x4E0C1C, 0xA01828, 0xD42434, 0xF05450, 0xFF988C), blue = new Ramp(0x142C6A, 0x2850A8, 0x3E78D8, 0x70A4F0, 0xB4D4FF);

        public Rosella()
        {
            Long = 9; High = 5.8; Stance = 36; HeadSize = 4.6; NeckX = 0.88; NeckY = -0.7; Neck = 0.94; Straight = true; Tail = 11; TailWidth = 3; TailEnd = 4.5; Leg = 2.6; Beak = 2; BeakHigh = 3; Hook = 1.3; Span = 21; Chord = 9.5;
            Body = crimson; Belly = crimson; Head = crimson; Wing = crimson; Flight = blue; TailColor = blue; BeakColor = new Ramp(0x5E5C60, 0xACA8A4, 0xD8D2C8, 0xEEE8E0, 0xFFFFFF); LegColor = 0x6A6468;
        }

        public override void MarkWing(Painter p, int wing)
        {
            p.Patch(wing, blue, new[] { 0.6 * Long, 0.08 * High, -0.3 * Long, 0.0, -0.62 * Long, -High, -2 * Long, -High, -2 * Long, 2 * High, 0.6 * Long, 2 * High }, false);
            p.Patch(wing, Black, new[] { -0.4 * Long, 0.05 * High, -1.3 * Long, -0.15 * High, -1.3 * Long, 0.08 * High, -0.4 * Long, 0.3 * High }, false);
        }

        public override void Feathers(Painter p, int wing)
        {
            // The dark middles of the feathers on the back.
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < 4; i++)
                {
                    double x = (0.32 - 0.24 * i - 0.1 * row) * Long, y = (-0.5 + 0.3 * row) * High;
                    p.Crease(wing, x, y, x - 0.6, y, -2);
                }
        }

        public override void MarkHead(Painter p, int head, double r, double f)
        {
            p.Patch(head, blue, new[] { 1.2 * r * f, 0.45 * r, 0.6 * r * f, 0.32 * r, -0.4 * r * f, 0.28 * r, -0.65 * r * f, 0.9 * r, 0, 1.4 * r, 1.2 * r * f, 1.4 * r }, false);
        }

        public override void Bill(Painter p, double r, double f) { ParrotBill(p, r, f, 2.4, 3.6); }
        public override void BillFront(Painter p, double r) { ParrotBillFront(p, r, 2, 3.8); }

        public override void MarkFace(Painter p, int head, double r) { p.Patch(head, blue, new[] { -1.3 * r, 0.4 * r, 1.3 * r, 0.4 * r, 1.3 * r, 1.3 * r, -1.3 * r, 1.3 * r }, false); }
        public override void MarkOpen(Painter p, int wing, WingShape w) { p.Patch(wing, Black, w.Area(0, 0.38, 0.7, 0.48), false); }
        public override void MarkFront(Painter p, int body, double w, double v) { }
        public override void MarkFlank(Painter p, int wing, int side, double w, double v) { p.Patch(wing, blue, new[] { -2 * w, -0.05 * v, 2 * w, -0.05 * v, 2 * w, 2 * v, -2 * w, 2 * v }, false); }
    }

    internal sealed class EasternRosella : Figure
    {
        static readonly Ramp red = new Ramp(0x5A0E18, 0xB01C24, 0xE0302E, 0xF85E50, 0xFF9C8C), yellow = new Ramp(0x7A6414, 0xD0AC20, 0xF4DC3C, 0xFCF080, 0xFFFCCC), lime = new Ramp(0x46661C, 0x86B030, 0xB4DC48, 0xD6F07C, 0xF0FCBC),
            blue = new Ramp(0x142C6A, 0x2850A8, 0x3E78D8, 0x70A4F0, 0xB4D4FF), cheek = new Ramp(0xC4C4D0, 0xDCDCE6, 0xF4F4F8, 0xFFFFFF, 0xFFFFFF), teal = new Ramp(0x123C54, 0x1E6488, 0x2E8CB0, 0x68BCD4, 0xB4E8F0);

        public EasternRosella()
        {
            Long = 8.4; High = 5.4; Stance = 36; HeadSize = 4.4; NeckX = 0.88; NeckY = -0.7; Neck = 0.94; Straight = true; Tail = 10.5; TailWidth = 3; TailEnd = 4; Leg = 2.5; Beak = 2; BeakHigh = 2.8; Hook = 1.2; Span = 20; Chord = 9;
            Body = yellow; Belly = lime; Head = red; Wing = yellow; Flight = blue; TailColor = teal; BeakColor = new Ramp(0x86807C, 0x9A928C, 0xB4ACA4, 0xCCC4BA, 0xE8E2DA); LegColor = 0x6A6468;
        }

        public override void MarkBody(Painter p, int body)
        {
            p.Patch(body, lime, new[] { 0.25 * Long, 3 * High, 0.02 * Long, 0.3 * High, -0.2 * Long, -0.3 * High, -0.3 * Long, -3 * High, -2 * Long, -3 * High, -2 * Long, 3 * High }, false);     // the belly and the rump
            p.Patch(body, red, new[] { -0.42 * Long, 3 * High, -0.55 * Long, 0.12 * High, -2 * Long, 0.05 * High, -2 * Long, 3 * High }, false);      // under the tail
            p.Patch(body, red, new[] { 0.45 * Long, -3 * High, 0.5 * Long, -0.55 * High, 0.62 * Long, 0.3 * High, 0.72 * Long, 3 * High, 3 * Long, 3 * High, 3 * Long, -3 * High }, false);
        }

        public override void MarkWing(Painter p, int wing)
        {
            p.Patch(wing, blue, new[] { 0.6 * Long, 0.12 * High, -0.3 * Long, 0.1 * High, -0.75 * Long, -0.2 * High, -2 * Long, -0.2 * High, -2 * Long, 2 * High, 0.6 * Long, 2 * High }, false);
            p.Patch(wing, lime, new[] { -0.55 * Long, -2 * High, -0.4 * Long, -0.35 * High, -0.8 * Long, -0.2 * High, -2 * Long, -0.2 * High, -2 * Long, -2 * High }, false);
        }

        public override void Feathers(Painter p, int wing)
        {
            // Every feather of the back is black with a yellow edge.
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 4; i++)
                {
                    double x = (0.38 - 0.27 * i - 0.13 * (row % 2)) * Long, y = (-0.62 + 0.27 * row) * High;
                    if (x > -0.6 * Long) p.Line(x, y, x - 0.7, y, 0x2A2A24, wing);
                }
        }

        public override void MarkHead(Painter p, int head, double r, double f)
        {
            p.Patch(head, White, new[] { 0.85 * r * f, 0.3 * r, 0.3 * r * f, 0.3 * r, -0.45 * r * f, 0.25 * r, -0.6 * r * f, 0.75 * r, 0, 1.3 * r, 0.85 * r * f, 1.3 * r }, false);
        }

        public override void Bill(Painter p, double r, double f) { ParrotBill(p, r, f, 2.3, 3.4); }
        public override void BillFront(Painter p, double r) { ParrotBillFront(p, r, 2, 3.6); }

        public override void MarkFace(Painter p, int head, double r) { for (int side = -1; side <= 1; side += 2) p.Patch(head, cheek, new[] { side * 0.4 * r, 0.05 * r, side * 0.9 * r, 0.05 * r, side * 0.8 * r, 0.7 * r, side * 0.4 * r, 0.62 * r }, false); }
        public override void MarkOpen(Painter p, int wing, WingShape w) { p.Patch(wing, Black, w.Area(0, 0.38, 0.62, 0.48), false); }

        public override void MarkFront(Painter p, int body, double w, double v)
        {
            p.Patch(body, lime, new[] { -2 * w, 0.4 * v, 2 * w, 0.4 * v, 2 * w, 2 * v, -2 * w, 2 * v }, false);
            p.Patch(body, red, new[] { -2 * w, 0.82 * v, 2 * w, 0.82 * v, 2 * w, 2 * v, -2 * w, 2 * v }, false);
            p.Patch(body, red, new[] { -2 * w, -3 * v, 2 * w, -3 * v, 2 * w, -0.3 * v, 0.5 * w, -0.05 * v, -0.5 * w, -0.05 * v, -2 * w, -0.3 * v }, false);
        }

        public override void MarkFlank(Painter p, int wing, int side, double w, double v) { p.Patch(wing, blue, new[] { -2 * w, -0.1 * v, 2 * w, -0.1 * v, 2 * w, 2 * v, -2 * w, 2 * v }, false); }
    }

    internal sealed class RedRumpedParrot : Figure
    {
        static readonly Ramp green = new Ramp(0x0E4634, 0x1E8850, 0x36B868, 0x70DC90, 0xBCF6C8), mint = new Ramp(0x0E4A3C, 0x1C8C68, 0x2EBE84, 0x6CE2AC, 0xBCF8DC), yellow = new Ramp(0x7A6A14, 0xD0B828, 0xF4E048, 0xFCF088, 0xFFFFD0),
            red = new Ramp(0x6A1810, 0xBC3018, 0xE84C28, 0xFC7C50, 0xFFB494), blue = new Ramp(0x3A7AD4), olive = new Ramp(0x3C4826, 0x74844A, 0x98A864, 0xBAC888, 0xDCE6B4), pale = new Ramp(0x5C5E38, 0xA8AA78, 0xD2D4A4, 0xE6E8C4, 0xF8F8E4), leaf = new Ramp(0x58B04C);

        /// <summary>Whether this is the female one.</summary>
        readonly bool female;

        public RedRumpedParrot(bool female = false)
        {
            Long = 7.5; High = 4.7; Stance = 38; HeadSize = 4.1; NeckX = 0.87; NeckY = -0.7; Neck = 0.95; Straight = true; Tail = 9.5; TailWidth = 2.6; TailEnd = 2; Leg = 2.4; Beak = 1.6; BeakHigh = 2.5; Hook = 1; Span = 18; Chord = 7.5;
            Body = green; Belly = yellow; Head = mint; Wing = new Ramp(0x4C8E70); Flight = new Ramp(0x2C4A86); TailColor = new Ramp(0x2C7484); BeakColor = new Ramp(0x4A4852, 0x6A6872, 0x8E8C96, 0xAEACB4, 0xD4D2D8); LegColor = 0x77706E;
            this.female = female;
            if (!female) return;
            Body = Head = olive; Belly = pale; Wing = new Ramp(0x34421E, 0x5C6E38, 0x7C8E50, 0x9CAE70, 0xC0CE98); Flight = new Ramp(0x4A6088); TailColor = new Ramp(0x4C7C6C); BeakColor = new Ramp(0x4A464A, 0x7A767A, 0xA09C9C, 0xC0BCB8, 0xE0DCD8);
        }

        public override void Bill(Painter p, double r, double f) { ParrotBill(p, r, f, 2.1, 3); }
        public override void BillFront(Painter p, double r) { ParrotBillFront(p, r, 1.7, 3.2); }

        public override void MarkBody(Painter p, int body)
        {
            p.Patch(body, Belly, new[] { 0.6 * Long, 3 * High, 0.42 * Long, 0.35 * High, 0, 0.1 * High, -0.6 * Long, 0.05 * High, -2 * Long, 0.1 * High, -2 * Long, 3 * High }, false);
            p.Patch(body, Wing, new[] { 0.55 * Long, -3 * High, 0.45 * Long, -0.4 * High, -0.35 * Long, -0.2 * High, -0.35 * Long, -3 * High }, false);
            p.Patch(body, female ? leaf : red, new[] { -0.3 * Long, -3 * High, -0.38 * Long, -0.15 * High, -2 * Long, 0, -2 * Long, -3 * High }, false);
        }

        public override void MarkWing(Painter p, int wing)
        {
            // The rump shows between the wings.
            p.Patch(wing, female ? leaf : red, new[] { -0.32 * Long, -3 * High, -0.36 * Long, -0.45 * High, -0.85 * Long, -0.22 * High, -1.0 * Long, -3 * High }, false);
            p.Patch(wing, Flight, new[] { -0.1 * Long, 0.05 * High, -0.75 * Long, -0.15 * High, -2 * Long, -0.2 * High, -2 * Long, 2 * High, -0.15 * Long, 2 * High }, false);
            if (female) { p.Patch(wing, blue, Painter.Oval(0.32 * Long, 0.12 * High, 0.13 * Long, 0.18 * High)); return; }
            p.Patch(wing, blue, new[] { 0.6 * Long, -0.25 * High, 0.2 * Long, -0.1 * High, -0.1 * Long, 0.15 * High, -0.1 * Long, 2 * High, 0.6 * Long, 2 * High }, false);
            p.Patch(wing, yellow, new[] { 0.3 * Long, -0.3 * High, 0.1 * Long, -0.3 * High, -0.12 * Long, 0.02 * High, 0.08 * Long, 0.05 * High }, false);
        }

        public override void MarkOpen(Painter p, int wing, WingShape w)
        {
            p.Patch(wing, blue, w.Area(0.1, -0.2, female ? 0.45 : 0.75, 0.08), false);
            if (!female) p.Patch(wing, yellow, w.Area(0.05, 0.12, 0.35, 0.28), false);
        }

        public override void MarkFront(Painter p, int body, double w, double v)
        {
            p.Patch(body, Belly, new[] { -2 * w, 0.15 * v, -0.5 * w, 0.0, 0.5 * w, 0.0, 2 * w, 0.15 * v, 2 * w, 2 * v, -2 * w, 2 * v }, false);
        }

        public override void MarkFlank(Painter p, int wing, int side, double w, double v) { p.Patch(wing, blue, new[] { -2 * w, -0.35 * v, 2 * w, -0.35 * v, 2 * w, (female ? -0.1 : 0.15) * v, -2 * w, (female ? -0.1 : 0.15) * v }, false); }
    }

    internal sealed class Lorikeet : Figure
    {
        static readonly Ramp blue = new Ramp(0x1C2060, 0x30409C, 0x4664CC, 0x7494EC, 0xB4C8FF), green = new Ramp(0x143C18, 0x2A7C28, 0x42A836, 0x78CC54, 0xBCEC90), orange = new Ramp(0x7A2210, 0xD04818, 0xF47424, 0xFFA044, 0xFFD080),
            lime = new Ramp(0xC0E048), red = new Ramp(0x7A1814, 0xC83020, 0xEE4C30, 0xFF8060, 0xFFC0A8);

        public Lorikeet()
        {
            Long = 8; High = 5.4; Stance = 36; HeadSize = 4.4; NeckX = 0.86; NeckY = -0.72; Neck = 0.94; Straight = true; Tail = 8.5; TailWidth = 3; TailEnd = 1.5; Leg = 2.4; Beak = 2.2; BeakHigh = 2.8; Hook = 1.2; Span = 18; Chord = 7.5;
            Body = orange; Belly = blue; Head = blue; Wing = green; Flight = new Ramp(0x2C7C30); TailColor = green; BeakColor = red; LegColor = 0x7A6E68; EyeColor = 0xE84830; SmallEye = true;
        }

        public override void Bill(Painter p, double r, double f) { ParrotBill(p, r, f, 2.6, 3.6); }
        public override void BillFront(Painter p, double r) { ParrotBillFront(p, r, 2, 4); }

        public override void MarkBody(Painter p, int body)
        {
            p.Patch(body, green, new[] { -1.4 * Long, -3 * High, 0.6 * Long, -3 * High, 0.5 * Long, -0.45 * High, -1.4 * Long, 0.2 * High }, false);
            p.Patch(body, blue, Painter.Oval(-0.05 * Long, 0.95 * High, 0.5 * Long, 0.62 * High));
            p.Patch(body, green, new[] { -1.4 * Long, -0.2 * High, -0.5 * Long, 0, -0.42 * Long, 2 * High, -1.4 * Long, 2 * High }, false);
            p.Patch(body, lime, new[] { 0.55 * Long, -3 * High, 0.8 * Long, -3 * High, 0.68 * Long, -0.55 * High, 0.4 * Long, -0.5 * High }, false);
        }

        public override void MarkHead(Painter p, int head, double r, double f)
        {
            p.Patch(head, lime, new[] { -0.55 * r * f, 0.25 * r, -1.3 * r * f, -0.1 * r, -1.3 * r * f, 1.4 * r, -0.35 * r * f, 1.4 * r }, false);
        }

        public override void MarkOpen(Painter p, int wing, WingShape w)
        {
            p.Patch(wing, orange, w.Map(-0.1, 0.05, 0.4, 0.0, 0.36, 0.3, -0.1, 0.42), false);
            p.Patch(wing, lime, w.Area(0.3, 0.5, 0.8, 0.62), false);
        }

        public override void MarkFront(Painter p, int body, double w, double v)
        {
            p.Patch(body, blue, Painter.Oval(0, 0.55 * v, 0.6 * w, 0.5 * v));
            p.Patch(body, green, new[] { -2 * w, 0.85 * v, 2 * w, 0.85 * v, 2 * w, 2 * v, -2 * w, 2 * v }, false);
        }
    }

    internal sealed class Budgerigar : Figure
    {
        static readonly Ramp green = new Ramp(0x1C5418, 0x44A428, 0x70D03C, 0xA0E868, 0xD4FAA8), yellow = new Ramp(0x7A6A10, 0xD0BC28, 0xF4E444, 0xFCF488, 0xFFFFD0), blue = new Ramp(0x3464C0), tan = new Ramp(0xA06C48);

        /// <summary>Whether this is the female one.</summary>
        readonly bool female;

        public Budgerigar(bool female = false)
        {
            Long = 6.4; High = 4.4; Stance = 40; HeadSize = 3.8; NeckX = 0.86; NeckY = -0.7; Neck = 0.96; Straight = true; Tail = 8; TailWidth = 2; TailEnd = 1; Leg = 2.2; Beak = 1.3; BeakHigh = 2.2; Hook = 0.8; Span = 15; Chord = 6;
            Body = green; Belly = green; Head = yellow; Wing = new Ramp(0xD8D040); Flight = new Ramp(0x5E6C38); TailColor = new Ramp(0x2C5C8C); BeakColor = new Ramp(0x8A9048); LegColor = 0x7A7C88;
            this.female = female;
        }

        public override void Bill(Painter p, double r, double f) { ParrotBill(p, r, f, 2, 2.8); }

        public override void MarkBody(Painter p, int body)
        {
            p.Patch(body, yellow, new[] { 0.62 * Long, -3 * High, 2 * Long, -3 * High, 2 * Long, -0.2 * High, 0.8 * Long, -0.35 * High }, false);
        }

        public override void Feathers(Painter p, int wing)
        {
            for (int row = 0; row < 4; row++)
                for (int i = 0; i < 4; i++)
                {
                    double x = (0.35 - 0.36 * i - 0.18 * (row % 2)) * Long, y = (-0.6 + 0.3 * row) * High;
                    p.Crease(wing, x, y, x - 0.5, y, -2);
                }
        }

        public override void MarkHead(Painter p, int head, double r, double f)
        {
            p.Patch(head, female ? tan : blue, Painter.Oval(0.95 * r * f, -0.2 * r, 0.26 * r, 0.26 * r));      // above the beak
            p.Patch(head, blue, Painter.Oval(0.35 * r * f, 0.7 * r, 0.24 * r, 0.24 * r));
            for (int i = 0; i < 2; i++) p.Patch(head, Black, new[] { (-0.45 - 0.42 * i) * r * f, -1.0 * r, (-0.3 - 0.42 * i) * r * f, -1.0 * r, (-0.42 - 0.42 * i) * r * f, 0.25 * r, (-0.6 - 0.42 * i) * r * f, 0.25 * r }, false);
        }

        public override void MarkFace(Painter p, int head, double r)
        {
            for (int side = -1; side <= 1; side += 2) p.Patch(head, blue, Painter.Oval(side * 0.6 * r, 0.7 * r, 0.24 * r, 0.24 * r));
            p.Patch(head, female ? tan : blue, Painter.Oval(0, -0.05 * r, 0.3 * r, 0.22 * r));
        }
        public override void MarkOpen(Painter p, int wing, WingShape w) { p.Patch(wing, yellow, w.Area(0.1, 0.42, 0.85, 0.56), false); }
        public override void MarkFront(Painter p, int body, double w, double v) { }
    }

    internal sealed class Treecreeper : Figure
    {
        static readonly Ramp olive = new Ramp(0x6E6048), dark = new Ramp(0x4A4236), buff = new Ramp(0xC89C68), orange = new Ramp(0xE07828);

        /// <summary>Whether this is the female one.</summary>
        readonly bool female;

        public Treecreeper(bool female = false)
        {
            Long = 7.6; High = 4.8; Stance = 30; HeadSize = 4; NeckX = 0.92; NeckY = -0.55; Neck = 0.88; Tail = 6; TailWidth = 3; TailEnd = 2.5; Leg = 2.8; Beak = 4.2; BeakHigh = 1.4; Hook = 0.9; Span = 17; Chord = 8;
            Body = olive; Belly = new Ramp(0xC8BEAC); Head = dark; Wing = olive; Flight = dark; TailColor = new Ramp(0x5C5444); BeakColor = Black; LegColor = 0x5A5450;
            this.female = female;
        }

        public override void MarkBody(Painter p, int body)
        {
            p.Patch(body, Belly, new[] { -1.3 * Long, 0.1 * High, 0.5 * Long, -0.05 * High, 1.4 * Long, -0.4 * High, 1.4 * Long, 2 * High, -1.3 * Long, 2 * High }, false);
            p.Patch(body, White, new[] { 0.5 * Long, 0, 1.6 * Long, -0.6 * High, 1.6 * Long, 1.0 * High, 0.65 * Long, 0.75 * High }, false);
            for (int i = 0; i < 4; i++) p.Patch(body, dark, new[] { (0.35 - 0.3 * i) * Long, 0.3 * High, (0.42 - 0.3 * i) * Long, 0.3 * High, (0.18 - 0.3 * i) * Long, 0.9 * High, (0.1 - 0.3 * i) * Long, 0.9 * High }, false);
        }

        public override void MarkWing(Painter p, int wing)
        {
            p.Patch(wing, buff, new[] { -0.42 * Long, -High, -0.28 * Long, -High, -0.34 * Long, High, -0.5 * Long, High }, false);
            p.Patch(wing, dark, new[] { -0.5 * Long, -High, -0.5 * Long, High, -3 * Long, High, -3 * Long, -High }, false);
        }

        public override void MarkHead(Painter p, int head, double r, double f)
        {
            p.Patch(head, White, new[] { 1.3 * r * f, 0.25 * r, 0.3 * r * f, 0.35 * r, -0.3 * r * f, 0.8 * r, -0.3 * r * f, 1.4 * r, 1.3 * r * f, 1.4 * r }, false);
            if (female) p.Patch(head, orange, Painter.Oval(-0.4 * r * f, 0.5 * r, 0.3 * r, 0.25 * r));
        }

        public override void BillFront(Painter p, double r) { FineBillFront(p, 0); }

        public override void MarkFace(Painter p, int head, double r)
        {
            p.Patch(head, White, Painter.Oval(0, 0.9 * r, 0.75 * r, 0.6 * r));
            for (int side = -1; side <= 1 && female; side += 2) p.Patch(head, orange, Painter.Oval(side * 0.8 * r, 0.45 * r, 0.25 * r, 0.25 * r));
        }
        public override void MarkOpen(Painter p, int wing, WingShape w) { p.Patch(wing, buff, w.Area(0.1, 0.42, 0.85, 0.56), false); }

        public override void MarkFront(Painter p, int body, double w, double v)
        {
            p.Patch(body, Belly, Painter.Oval(0, 0.4 * v, 0.85 * w, 0.8 * v));
            p.Patch(body, White, Painter.Oval(0, -0.6 * v, 0.6 * w, 0.5 * v));
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 2; i++) p.Patch(body, dark, Painter.Oval(side * 0.5 * w, (0.15 + 0.35 * i) * v, 0.08 * w, 0.13 * v));
        }
    }

    internal sealed class Eagle : Figure
    {
        static readonly Ramp soot = new Ramp(0x1A1214, 0x2A1E1C, 0x40302A, 0x64503F, 0x90785C), dark = new Ramp(0x120E12, 0x1E1719, 0x2E2422, 0x4A3B34, 0x6E5A4A), tawny = new Ramp(0x9A6438), bar = new Ramp(0x8E7458);
        // The hook. Black would vanish in front of the dark breast, and from the side a light one in front of the desktop.
        static readonly Ramp hook = new Ramp(0x1E2028, 0x363A44, 0x4A4E5A, 0x5C606C, 0x70747E), hookFront = new Ramp(0x2A2E3A, 0x4A5060, 0x626A7C, 0x747C8E, 0x868EA0);

        public Eagle()
        {
            Long = 15; High = 8.4; Stance = 20; HeadSize = 5.2; HeadLong = 1.2; HeadFlat = 0.84; NeckX = 1.08; NeckY = -0.72; Neck = 1.02; Shoulders = 1; Straight = true; Sleek = 0.75; Lean = 0.85; Balances = true; Trousers = true; Brow = true; Tail = 13; TailWidth = 5; TailEnd = 5; Leg = 6; Beak = 6.4; BeakHigh = 4.6; Hook = 2.6; Span = 38; Chord = 15; Fingers = true; Wedge = true;
            Body = soot; Belly = soot; Head = soot; Wing = soot; Flight = dark; TailColor = dark; BeakColor = new Ramp(0x4A443C, 0x9C8C74, 0xD0BC98, 0xE8DCC0, 0xFFFFFF); LegColor = 0xD8CCA8; EyeColor = 0xB87838;
            Back = soot; Tips = dark; Under = new Ramp(0x4C3A30); Bars = bar; Edge = tawny; Nape = tawny;
        }

        // Heavy, straight at first, and then with a sharp hook.
        public override void Bill(Painter p, double r, double f)
        {
            double at = 0.8 * r, y = 0.15 * r;
            int bill = p.Add(BeakColor, new[] { at * f, y - 2.5, (at + 3.4) * f, y - 2.4, (at + 5.6) * f, y - 1.2, (at + 6.6) * f, y + 1.0, (at + 6.2) * f, y + 3.1, (at + 5.2) * f, y + 1.8, (at + 3.4) * f, y + 1.7, at * f, y + 2.0 }, false, false, false);
            p.Patch(bill, hook, new[] { (at + 4.8) * f, -9, (at + 12) * f, -9, (at + 12) * f, 12, (at + 4.8) * f, 12.0 }, false);
        }

        public override void BillFront(Painter p, double r)
        {
            // Narrow between the eyes, then wide, and a narrow hook.
            int bill = p.Add(BeakColor, new[] { -1, -1.2, 1, -1.2, 1.1, 0.2, 2.1, 0.8, 2, 1.8, 1.1, 2.2, 1, 5, -1, 5, -1.1, 2.2, -2, 1.8, -2.1, 0.8, -1.1, 0.2 }, false, false, false);
            p.Patch(bill, hookFront, new[] { -5, 3, 5, 3, 5, 12, -5, 12.0 }, false);
        }

        public override void MarkBody(Painter p, int body) { p.Patch(body, tawny, new[] { 0.55 * Long, -3 * High, 1.0 * Long, -3 * High, 0.95 * Long, -0.55 * High, 0.45 * Long, -0.5 * High }, false); }
        public override void MarkWing(Painter p, int wing)
        {
            p.Patch(wing, bar, new[] { 0.2 * Long, -0.2 * High, -0.55 * Long, -0.42 * High, -0.6 * Long, -0.18 * High, 0.1 * Long, 0.08 * High }, false);
            p.Patch(wing, dark, new[] { -0.45 * Long, -2 * High, -0.2 * Long, 2 * High, -3 * Long, 2 * High, -3 * Long, -2 * High }, false);
        }

        public override void MarkHead(Painter p, int head, double r, double f)
        {
            p.Patch(head, tawny, new[] { -0.4 * r * f, -0.9 * r, -1.3 * r * f, -0.9 * r, -1.3 * r * f, 1.4 * r, -0.3 * r * f, 1.4 * r }, false);
        }

        public override void MarkOpen(Painter p, int wing, WingShape w) { p.Patch(wing, bar, w.Area(0.05, 0.42, 0.6, 0.52), false); }

        public override void FrontFeathers(Painter p, int body, double w, double v)
        {
            for (int i = 0; i < 9; i++)
            {
                double x = (-0.5 + 0.5 * (i % 3)) * w + (i / 3 % 2) * 0.2 * w, y = (-0.4 + 0.4 * (i / 3)) * v;
                p.Crease(body, x, y, x, y + 1, 1);
            }
        }
    }

    internal sealed class Ibis : Figure
    {
        static readonly Ramp white = new Ramp(0x5A5660, 0xBEBCC0, 0xECE8E0, 0xF9F6EE, 0xFFFFFF);

        public Ibis()
        {
            Long = 12.5; High = 6.8; Stance = 14; HeadSize = 3.7; HeadLong = 1.1; NeckX = 1.12; NeckY = -2.0; Neck = 0.66; NeckOut = 0.5; LongNeck = Black; SmallEye = true; Tail = 4; TailWidth = 4; TailEnd = 5; Leg = 10.5; Pace = 23; Steps = 12; Beak = 11; BeakHigh = 2.4; Span = 27; Chord = 11.5;
            Body = white; Belly = white; Head = Black; Wing = white; Flight = white; TailColor = Black; BeakColor = Black; LegColor = 0x8A5A58; EyeColor = 0x7A4A3C;
        }

        // Long and bent down like a sickle.
        public override void Bill(Painter p, double r, double f)
        {
            double at = 0.7 * r;
            p.Add(BeakColor, new[] { at * f, -1.3, (at + 4.5) * f, -0.7, (at + 8.5) * f, 1.6, (at + 11) * f, 5.6, (at + 10) * f, 5.8, (at + 7.4) * f, 3.0, (at + 4) * f, 1.2, at * f, 1.3 }, false, false, false);
        }

        public override void BillFront(Painter p, double r) { p.Add(BeakColor, new[] { -1.1, 0.2 * r, 1.1, 0.2 * r, 0.9, 6, 0.5, 9.5, -0.5, 9.5, -0.9, 6 }, false, false, false); }

        public override void MarkBody(Painter p, int body)
        {
            // The bare neck, to about half way down.
            p.Patch(body, Black, new[] { 0.95 * Long, -4 * High, 3 * Long, -4 * High, 3 * Long, 0.6 * High, 1.25 * Long, 0.2 * High, 1.1 * Long, -1.0 * High, 0.8 * Long, -1.3 * High }, false);
        }

        public override void MarkWing(Painter p, int wing)
        {
            // Black plumes hang over the tail.
            p.Patch(wing, Black, new[] { -0.72 * Long, -2 * High, -0.55 * Long, 2 * High, -3 * Long, 2 * High, -3 * Long, -2 * High }, false);
        }

        public override void MarkHead(Painter p, int head, double r, double f) { p.Patch(head, new Ramp(0x6A4A50), new[] { -0.5 * r * f, -1.3 * r, -0.75 * r * f, -1.3 * r, -0.95 * r * f, 1.3 * r, -0.6 * r * f, 1.3 * r }, false); }
        public override void MarkOpen(Painter p, int wing, WingShape w) { p.Patch(wing, Black, w.Map(0.84, -0.2, 1.3, -0.2, 1.3, 1.2, 0.72, 1.2), false); }

        public override void MarkFront(Painter p, int body, double w, double v)
        {
            p.Patch(body, Black, new[] { -0.6 * w, -3 * v, 0.6 * w, -3 * v, 0.5 * w, -0.72 * v, 0, -0.6 * v, -0.5 * w, -0.72 * v }, false);
        }
    }

    internal sealed class Emu : Figure
    {
        static readonly Ramp brown = new Ramp(0x7A6450), dark = new Ramp(0x54443A), blue = new Ramp(0x6E9CC0);

        public Emu()
        {
            Long = 16; High = 11; Stance = 8; HeadSize = 4; NeckX = 1.52; NeckY = -2.5; Neck = 0.62; NeckBent = true; LongNeck = brown; Skin = blue; Tail = 0; Leg = 17; LegWide = true; Pace = 33; Steps = 12; Beak = 4; BeakHigh = 2.4; Hook = 0.2; Span = 10; Chord = 8;
            Body = brown; Belly = new Ramp(0x907A62); Head = dark; Wing = brown; Flight = dark; TailColor = brown; BeakColor = Black; LegColor = 0x6E665E; EyeColor = 0xE09040;
        }

        public override void MarkBody(Painter p, int body)
        {
            p.Patch(body, dark, new[] { -1.4 * Long, 0.5 * High, -0.3 * Long, 0.72 * High, 0.4 * Long, 0.8 * High, 0.4 * Long, 2 * High, -1.4 * Long, 2 * High }, false);
        }

        // Shaggy.
        public override void Feathers(Painter p, int wing)
        {
            for (int i = 0; i < 13; i++)
            {
                double x = (0.42 - 0.27 * (i % 6)) * Long, y = (-0.55 + 0.42 * (i / 6) + 0.16 * (i % 2)) * High;
                p.Crease(wing, x, y, x - 2.6, y + 2.2, i % 3 == 0 ? 1 : -1);
            }
        }

        public override void Crest(Painter p, double r, double f)
        {
            p.Add(dark, new[] { 0.5 * r * f, -0.7 * r, 0.1 * r * f, -1.5 * r, -0.5 * r * f, -1.35 * r, -1.1 * r * f, -1.3 * r, -1.2 * r * f, -0.4 * r, -0.6 * r * f, 0.2 * r }, false);
        }
    }

    internal sealed class EmuChick : Figure
    {
        static readonly Ramp cream = new Ramp(0xDCC8A0), stripe = new Ramp(0x54382A);

        public EmuChick()
        {
            Long = 6; High = 4.4; Stance = 14; HeadSize = 3; NeckX = 0.95; NeckY = -1.6; Neck = 0.75; Tail = 0; Leg = 6; Pace = 13; Steps = 8; Beak = 2.2; BeakHigh = 1.5; Span = 4; Chord = 3;
            Body = cream; Belly = new Ramp(0xEEE2C8); Head = cream; Wing = cream; Flight = cream; TailColor = cream; BeakColor = new Ramp(0x6E5648); LegColor = 0x7A6A5C;
        }

        public override void MarkBody(Painter p, int body) { p.Patch(body, stripe, new[] { -1.3 * Long, -0.75 * High, 0.5 * Long, -1.0 * High, 0.6 * Long, -0.7 * High, -1.3 * Long, -0.35 * High }, false); }

        public override void MarkWing(Painter p, int wing)
        {
            p.Patch(wing, stripe, new[] { 0.7 * Long, -0.38 * High, -1.4 * Long, -0.38 * High, -1.4 * Long, -0.12 * High, 0.7 * Long, -0.12 * High }, false);
            p.Patch(wing, stripe, new[] { 0.7 * Long, 0.2 * High, -1.4 * Long, 0.2 * High, -1.4 * Long, 0.46 * High, 0.7 * Long, 0.46 * High }, false);
        }

        public override void Feathers(Painter p, int wing) { }

        public override void MarkHead(Painter p, int head, double r, double f)
        {
            for (int i = 0; i < 3; i++) p.Patch(head, stripe, Painter.Oval((0.2 - 0.5 * i) * r * f, (-0.75 + 0.25 * i) * r, 0.17 * r, 0.17 * r));
        }
    }
}
