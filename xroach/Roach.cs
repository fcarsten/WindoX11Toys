using System;
using System.Drawing;
using System.Windows.Forms;

namespace WinRoach
{
    /// <summary>A roach (or its remains): a small click-through window on the desktop.</summary>
    internal sealed class Roach : NativeWindow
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

        public Roach(bool clickable)
        {
            CreateHandle(new CreateParams {
                Caption = "xroach",
                Style = Native.WS_POPUP,
                ExStyle = Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE |
                          (clickable ? 0 : Native.WS_EX_TRANSPARENT),
                Width = 1, Height = 1 });
        }

        public Rectangle BoundsAt(double x, double y)
        {
            int s = Sprites.Size;
            return new Rectangle((int)Math.Round(x) - s / 2, (int)Math.Round(y) - s / 2, s, s);
        }

        public Rectangle Bounds { get { return BoundsAt(X, Y); } }

        public void SetClickable(bool on)
        {
            int ex = Native.GetWindowLong(Handle, Native.GWL_EXSTYLE);
            Native.SetWindowLong(Handle, Native.GWL_EXSTYLE,
                on ? ex & ~Native.WS_EX_TRANSPARENT : ex | Native.WS_EX_TRANSPARENT);
        }

        public void Show() { Native.ShowWindow(Handle, Native.SW_SHOWNOACTIVATE); }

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

        protected override void WndProc(ref Message m)
        {
            switch (m.Msg)
            {
                case Native.WM_CLOSE:
                    // Sent by taskkill, for example. Letting just this window go would leave
                    // us with a handle that Windows may later give to another program.
                    Application.ExitThread();
                    return;
                case Native.WM_MOUSEACTIVATE:
                    m.Result = (IntPtr)Native.MA_NOACTIVATE;
                    return;
                case Native.WM_LBUTTONDOWN:
                case Native.WM_RBUTTONDOWN:
                case Native.WM_MBUTTONDOWN:
                    if (Clicked != null) Clicked(this);
                    return;
            }
            base.WndProc(ref m);
        }
    }
}
