using System;
using System.Drawing;

namespace WindoX11Toys.XRoach
{
    /// <summary>A roach (or its remains): a small click-through window on the desktop.</summary>
    internal sealed class Roach : ToyWindow
    {
        static readonly IntPtr memDc = Native.CreateCompatibleDC(IntPtr.Zero);

        public double X, Y;             // centre, in physical pixels
        public int Heading;             // heading being drawn
        public int Target;              // heading being turned towards
        public bool TurnLeft;
        public int Steps;               // ticks until the next random turn
        public double Walked;           // drives the leg animation
        public bool Hidden, Squished, Stranded;
        public readonly Gait Gait = new Gait();   // not used by -classic
        public SpriteSet Sprites;
        public int SplatIndex;

        public event Action<Roach> Clicked;

        public Roach(bool clickable) : base("xroach", clickable) { }

        public Rectangle BoundsAt(double x, double y)
        {
            int s = Sprites.Size;
            return new Rectangle((int)Math.Round(x) - s / 2, (int)Math.Round(y) - s / 2, s, s);
        }

        public Rectangle Bounds { get { return BoundsAt(X, Y); } }

        public void Draw()
        {
            int gait = (int)(Walked / (Sprites.Size * 0.2)) % SpriteSet.Gaits;
            IntPtr bmp = Squished ? Sprites.Splat(SplatIndex) : Sprites.Roach(Heading, gait);
            Rectangle b = Bounds;
            var pos = new Native.POINT { X = b.X, Y = b.Y };
            var size = new Native.SIZE { CX = b.Width, CY = b.Height };
            var src = new Native.POINT();
            var blend = new Native.BLENDFUNCTION { SourceConstantAlpha = 255, AlphaFormat = 1 };
            IntPtr old = Native.SelectObject(memDc, bmp);
            Native.UpdateLayeredWindow(Handle, IntPtr.Zero, ref pos, ref size, memDc, ref src, 0, ref blend, Native.ULW_ALPHA);
            Native.SelectObject(memDc, old);
        }

        protected override void OnMouseDown() { if (Clicked != null) Clicked(this); }
    }
}
