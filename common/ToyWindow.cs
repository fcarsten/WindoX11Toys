using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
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

        public void Hide() { Native.ShowWindow(Handle, Native.SW_HIDE); }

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

    /// <summary>A picture on the screen.</summary>
    internal interface ISurface : IDisposable
    {
        /// <summary>On the screen.</summary>
        Rectangle Area { get; }
        /// <summary>Top-down rows of premultiplied BGRA.</summary>
        IntPtr Pixels { get; }
        /// <summary>Puts the changed part of the pixels on the screen.</summary>
        void Present(Rectangle changed);
        /// <summary>The same for several parts, at the same time.</summary>
        void Present(List<Rectangle> changed);
        void Show();
    }

    /// <summary>A click-through window of any size, drawn by writing to its pixels or with <see cref="Draw"/>.</summary>
    internal class Layer : ToyWindow, ISurface
    {
        public Rectangle Area { get; private set; }
        /// <summary>Top-down rows of premultiplied BGRA.</summary>
        public IntPtr Pixels { get; private set; }
        readonly IntPtr dc;
        IntPtr bitmap, oldBitmap;
        bool drawn;

        public Layer(string caption, Rectangle area) : base(caption, false)
        {
            dc = Native.CreateCompatibleDC(IntPtr.Zero);
            SetArea(area);
        }

        /// <summary>Moves or resizes the layer from the next Present on. Resizing clears it.</summary>
        public void SetArea(Rectangle area)
        {
            if (area == Area) return;
            if (area.Size != Area.Size)
            {
                FreeBitmap();
                var info = new Native.BITMAPINFO { Size = 40, Width = area.Width, Height = -area.Height, Planes = 1, BitCount = 32 };
                IntPtr bits;
                bitmap = Native.CreateDIBSection(dc, ref info, 0, out bits, IntPtr.Zero, 0);
                if (bitmap == IntPtr.Zero) throw new OutOfMemoryException("Cannot create a " + area.Size + " bitmap");
                oldBitmap = Native.SelectObject(dc, bitmap);
                Pixels = bits;
            }
            Area = area;
            drawn = false;
        }

        void FreeBitmap()
        {
            if (bitmap == IntPtr.Zero) return;
            Native.SelectObject(dc, oldBitmap);
            Native.DeleteObject(bitmap);
            bitmap = IntPtr.Zero;
        }

        /// <summary>Clears the layer and draws it anew. For small layers.</summary>
        public void Draw(Action<Graphics> paint)
        {
            using (var bmp = new Bitmap(Area.Width, Area.Height, Area.Width * 4, PixelFormat.Format32bppPArgb, Pixels))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                paint(g);
            }
            drawn = false;
        }

        public void SetTopmost(bool on)
        {
            Native.SetWindowPos(Handle, on ? Native.HWND_TOPMOST : Native.HWND_NOTOPMOST, 0, 0, 0, 0,
                Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE | Native.SWP_NOOWNERZORDER);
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

        // Windows takes only one rectangle at a time, and needs long for each.
        public void Present(List<Rectangle> changed)
        {
            if (changed.Count > 0) Present(changed.Aggregate(Rectangle.Union));
        }

        public void Dispose()
        {
            DestroyHandle();
            FreeBitmap();
            Native.DeleteDC(dc);
        }
    }
}
