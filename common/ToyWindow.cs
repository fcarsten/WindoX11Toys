using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WindoX11Toys
{
    /// <summary>
    /// A borderless window with per-pixel transparency that never takes the focus and is
    /// not in the taskbar or Alt+Tab. Clicks go through it unless it is made clickable.
    /// </summary>
    internal class ToyWindow : NativeWindow
    {
        protected ToyWindow(string caption, bool clickable)
        {
            CreateHandle(new CreateParams {
                Caption = caption,
                Style = Native.WS_POPUP,
                ExStyle = Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE |
                          (clickable ? 0 : Native.WS_EX_TRANSPARENT),
                Width = 1, Height = 1 });
        }

        public void SetClickable(bool on)
        {
            int ex = Native.GetWindowLong(Handle, Native.GWL_EXSTYLE);
            Native.SetWindowLong(Handle, Native.GWL_EXSTYLE,
                on ? ex & ~Native.WS_EX_TRANSPARENT : ex | Native.WS_EX_TRANSPARENT);
        }

        public void Show() { Native.ShowWindow(Handle, Native.SW_SHOWNOACTIVATE); }

        protected virtual void OnMouseDown() { }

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
                    OnMouseDown();
                    return;
            }
            base.WndProc(ref m);
        }
    }

    /// <summary>A click-through window the size of a screen, drawn by writing to its pixels.</summary>
    internal sealed class Layer : ToyWindow, IDisposable
    {
        public Rectangle Area { get; private set; }
        /// <summary>Top-down rows of premultiplied BGRA.</summary>
        public readonly IntPtr Pixels;
        readonly IntPtr dc, bitmap, oldBitmap;
        bool drawn;

        public Layer(string caption, Rectangle area) : base(caption, false)
        {
            Area = area;
            var info = new Native.BITMAPINFO { Size = 40, Width = area.Width, Height = -area.Height, Planes = 1, BitCount = 32 };
            dc = Native.CreateCompatibleDC(IntPtr.Zero);
            bitmap = Native.CreateDIBSection(dc, ref info, 0, out Pixels, IntPtr.Zero, 0);
            if (bitmap == IntPtr.Zero) throw new OutOfMemoryException("Cannot create a " + area.Size + " bitmap");
            oldBitmap = Native.SelectObject(dc, bitmap);
        }

        /// <summary>Puts the changed part of the pixels on the screen.</summary>
        public unsafe void Present(Rectangle changed)
        {
            changed.Intersect(new Rectangle(0, 0, Area.Width, Area.Height));
            if (drawn && (changed.Width <= 0 || changed.Height <= 0)) return;
            var pos = new Native.POINT { X = Area.X, Y = Area.Y };
            var size = new Native.SIZE { CX = Area.Width, CY = Area.Height };
            var src = new Native.POINT();
            var blend = new Native.BLENDFUNCTION { SourceConstantAlpha = 255, AlphaFormat = 1 };
            var dirty = new Native.RECT { Left = changed.Left, Top = changed.Top, Right = changed.Right, Bottom = changed.Bottom };
            var info = new Native.UPDATELAYEREDWINDOWINFO {
                Size = Marshal.SizeOf(typeof(Native.UPDATELAYEREDWINDOWINFO)),
                Position = (IntPtr)(&pos), WindowSize = (IntPtr)(&size),
                SourceDc = dc, Source = (IntPtr)(&src), Blend = (IntPtr)(&blend), Flags = Native.ULW_ALPHA,
                Dirty = drawn ? (IntPtr)(&dirty) : IntPtr.Zero };
            drawn = Native.UpdateLayeredWindowIndirect(Handle, ref info);   // all of it next time if this fails
        }

        public void Dispose()
        {
            DestroyHandle();
            Native.SelectObject(dc, oldBitmap);
            Native.DeleteObject(bitmap);
            Native.DeleteDC(dc);
        }
    }
}
