using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace WindoX11Toys
{
    /// <summary>
    /// A click-through picture between the icons and the wallpaper.
    ///
    /// Windows ties the input handling of a child window to that of its parent, even in another
    /// program: if ours stopped responding, the desktop could freeze with it. So the window
    /// lives on a thread that does nothing else, and if even that thread gets stuck, a watchdog
    /// ends this program, which removes the window.
    /// </summary>
    internal sealed class DesktopChild : ISurface
    {
        const int BeatMs = 1000, MostMissedBeats = 5, WM_STOP = 0x8000;
        const uint SWP_ASYNCWINDOWPOS = 0x4000;

        public Rectangle Area { get; private set; }
        public IntPtr Pixels { get; private set; }

        readonly DesktopHost host;
        readonly Thread thread;
        readonly ManualResetEvent ready = new ManualResetEvent(false);
        volatile ChildWindow window;
        volatile string failure;
        volatile bool stop;
        volatile int beats;
        Compositor compositor;
        string drawProblem;

        [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, uint key, byte alpha, uint flags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool SetProp(IntPtr h, string name, IntPtr value);
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h, int cmd);
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out Native.RECT r);
        [DllImport("user32.dll")] static extern bool ScreenToClient(IntPtr h, ref Native.POINT p);
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Native.POINT p);
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32.dll")] static extern uint GetPixel(IntPtr dc, int x, int y);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
        [DllImport("user32.dll")] static extern IntPtr GetThreadDesktop(uint thread);
        [DllImport("user32.dll")] static extern bool GetUserObjectInformation(IntPtr o, int what, out int value, int size, IntPtr needed);

        sealed class ChildWindow : NativeWindow
        {
            protected override void WndProc(ref Message m)
            {
                if (m.Msg == WM_STOP) { DestroyHandle(); return; }
                base.WndProc(ref m);
                if (m.Msg == 0x82) Application.ExitThread();       // WM_NCDESTROY, also when the desktop goes away
            }
        }

        // ---- Creating ---------------------------------------------------------------------

        DesktopChild(DesktopHost host, Rectangle area)
        {
            this.host = host;
            Area = area;
            Pixels = Marshal.AllocHGlobal((IntPtr)((long)area.Width * area.Height * 4));
            thread = new Thread(Pump) { IsBackground = true, Name = "desktop child", Priority = ThreadPriority.Highest };
            thread.SetApartmentState(ApartmentState.STA);
        }

        /// <summary>Makes a hidden window. Returns null and the reason if it does not work.</summary>
        public static DesktopChild Attach(DesktopHost host, Rectangle area, out string problem)
        {
            Native.RECT r;
            var corner = new Native.POINT { X = area.X, Y = area.Y };
            if (!GetClientRect(host.Window, out r) || !ScreenToClient(host.Window, ref corner)) { problem = "cannot measure the desktop"; return null; }
            if (corner.X < 0 || corner.Y < 0 || corner.X + area.Width > r.Right || corner.Y + area.Height > r.Bottom)
            {
                problem = "the desktop does not reach over the whole screen";
                return null;
            }
            var child = new DesktopChild(host, area);
            child.thread.Start(corner);
            if (!child.ready.WaitOne(3000)) child.failure = "creating the window takes too long";
            else new Thread(child.Watch) { IsBackground = true, Name = "watchdog", Priority = ThreadPriority.Highest }.Start();
            if (child.failure == null)
                try { child.compositor = new Compositor(child.window.Handle, area.Size); }
                catch (ExternalException e) { child.failure = DrawProblem(e); }
                catch (DllNotFoundException e) { child.failure = "cannot draw: " + e.Message; }
            problem = child.failure;
            if (problem == null) return child;
            child.Dispose();
            return null;
        }

        static string DrawProblem(ExternalException e) { return "cannot draw: " + e.Message + " (" + e.ErrorCode.ToString("x8") + ")"; }

        void Pump(object corner)
        {
            var at = (Native.POINT)corner;
            var w = new ChildWindow();
            try
            {
                w.CreateHandle(new CreateParams {
                    Caption = "WindoX11Toys behind icons", Parent = host.Window, Style = Native.WS_CHILD,
                    ExStyle = Native.WS_EX_LAYERED | Native.WS_EX_TRANSPARENT | Native.WS_EX_NOACTIVATE | Native.WS_EX_NOPARENTNOTIFY |
                              Native.WS_EX_NOREDIRECTIONBITMAP,
                    X = at.X, Y = at.Y, Width = Area.Width, Height = Area.Height });
                SetProp(w.Handle, DesktopHost.Mark, (IntPtr)1);
                SetLayeredWindowAttributes(w.Handle, 0, 255, Native.LWA_ALPHA);
                // Directly behind the icons, which leaves the wallpaper behind us. Hidden so far.
                if (!Native.SetWindowPos(w.Handle, host.Icons, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE))
                    failure = "cannot go behind the icons";
            }
            catch (Win32Exception e) { failure = "cannot create the window: " + e.Message; }
            window = w;
            using (var beat = new System.Windows.Forms.Timer { Interval = BeatMs })
            {
                beat.Tick += delegate
                {
                    beats++;
                    if (Freeze) Thread.Sleep(Timeout.Infinite);
                    if (stop) Application.ExitThread();
                };
                beat.Start();
                ready.Set();
                if (failure == null && !stop) Application.Run();
            }
            if (w.Handle != IntPtr.Zero) w.DestroyHandle();
        }

        /// <summary>For tests: lets the thread of the window get stuck.</summary>
        public static bool Freeze = false;

        // Counts missed beats instead of time, which also passes while the PC sleeps.
        void Watch()
        {
            int last = beats, missed = 0;
            while (!thread.Join(BeatMs))
            {
                missed = beats != last || !Native.IsWindow(window.Handle) ? 0 : missed + 1;
                last = beats;
                if (missed < MostMissedBeats) continue;
                ToyApp.LeaveNote("The window behind the desktop icons stopped responding. The program ended itself to keep the desktop working.");
                Process.GetCurrentProcess().Kill();
            }
        }

        // ---- Drawing ----------------------------------------------------------------------

        public void Show() { ShowWindowAsync(window.Handle, Native.SW_SHOWNOACTIVATE); }

        /// <summary>Puts the changed part of the pixels on the screen. <see cref="Check"/> tells if that failed.</summary>
        public void Present(Rectangle changed) { Present(new List<Rectangle> { changed }); }

        public void Present(List<Rectangle> changed)
        {
            if (drawProblem != null) return;
            try { compositor.Present(Pixels, changed); }
            catch (ExternalException e) { drawProblem = DrawProblem(e); }
        }

        public bool UsesHardware { get { return compositor.UsesHardware; } }

        // ---- Checking ---------------------------------------------------------------------

        /// <summary>Returns what is wrong, or null. Cheap enough to call often.</summary>
        /// <param name="lost">True if this cannot get right again by itself.</param>
        public string Check(out bool lost)
        {
            IntPtr h = window.Handle;
            lost = true;
            if (!host.Exists) return "the desktop is gone";
            if (h == IntPtr.Zero || !Native.IsWindow(h)) return "our window is gone";
            if (Native.GetAncestor(h, Native.GA_PARENT) != host.Window) return "our window is no longer on the desktop";
            if (drawProblem != null) return drawProblem;
            lost = false;
            string problem = host.Look();
            if (problem != null) return problem;
            List<IntPtr> order = host.Children();
            int ours = order.IndexOf(h);
            if (ours < order.IndexOf(host.Icons) || ours > order.IndexOf(host.Wallpaper))
            {
                // Happens when Windows makes a new window for the wallpaper.
                Native.SetWindowPos(h, host.Icons, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE | SWP_ASYNCWINDOWPOS);
                return "our window is not between icons and wallpaper";
            }
            if (!Native.IsWindowVisible(h) || !Desktop.IsShown(h)) return "our window is hidden";
            return BoundsOf(h) != Area ? "our window was moved" : null;
        }

        static Rectangle BoundsOf(IntPtr h)
        {
            Native.RECT r;
            return Native.GetWindowRect(h, out r) ? Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom) : Rectangle.Empty;
        }

        const int Points = 9, Needed = 3;
        readonly List<KeyValuePair<Point, uint>> remembered = new List<KeyValuePair<Point, uint>>();
        readonly Random rnd = new Random();

        unsafe uint PixelAt(Point p) { return ((uint*)Pixels)[(long)p.Y * Area.Width + p.X]; }

        /// <summary>Picks some opaque points of the picture for <see cref="IsSeen"/>.</summary>
        public void Remember()
        {
            remembered.Clear();
            for (int i = 0; i < 5000 && remembered.Count < Points; i++)
            {
                var p = new Point(rnd.Next(Area.Width), rnd.Next(Area.Height));
                uint c = PixelAt(p);
                if (c >> 24 == 255) remembered.Add(new KeyValuePair<Point, uint>(p, c));
            }
        }

        /// <summary>
        /// Compares the screen with the remembered points that are still the same. Null if there
        /// is no telling, for example because windows are in front. Icons can hide a point too,
        /// so a third of them is enough. Call it before drawing the next frame.
        /// </summary>
        public bool? IsSeen()
        {
            int io;
            const int UOI_IO = 6;      // false while Windows shows another desktop, for example to ask for permission
            if (GetUserObjectInformation(GetThreadDesktop(GetCurrentThreadId()), UOI_IO, out io, 4, IntPtr.Zero) && io == 0) return null;
            List<Rectangle> inFront = host.Children().TakeWhile(c => c != window.Handle).
                Where(c => DesktopHost.IsOurs(c) && Native.IsWindowVisible(c)).Select(BoundsOf).ToList();
            int right = 0, wrong = 0;
            IntPtr screen = GetDC(IntPtr.Zero);
            if (screen == IntPtr.Zero) return null;
            try
            {
                foreach (KeyValuePair<Point, uint> k in remembered)
                {
                    if (PixelAt(k.Key) != k.Value) continue;
                    var p = new Point(k.Key.X + Area.X, k.Key.Y + Area.Y);
                    IntPtr top = Native.GetAncestor(WindowFromPoint(new Native.POINT { X = p.X, Y = p.Y }), Native.GA_ROOT);
                    if (top != host.Window || inFront.Any(r => r.Contains(p))) continue;
                    uint c = GetPixel(screen, p.X, p.Y), e = k.Value;       // 0x00BBGGRR and 0xAARRGGBB
                    if (c == 0xFFFFFFFF) continue;
                    int off = Math.Abs((int)(c & 255) - (int)(e >> 16 & 255)) + Math.Abs((int)(c >> 8 & 255) - (int)(e >> 8 & 255)) +
                              Math.Abs((int)(c >> 16 & 255) - (int)(e & 255));
                    if (off < 60) right++; else wrong++;
                    if (right == Needed) return true;
                }
            }
            finally { ReleaseDC(IntPtr.Zero, screen); }
            return right + wrong < Needed ? (bool?)null : right * Points >= (right + wrong) * Needed;
        }

        /// <summary>Removes the window. If the desktop hangs, the thread does that as soon as it can.</summary>
        public void Dispose()
        {
            stop = true;
            if (compositor != null) compositor.Dispose();
            compositor = null;
            if (window != null && window.Handle != IntPtr.Zero) PostMessage(window.Handle, WM_STOP, IntPtr.Zero, IntPtr.Zero);
            if (window != null) thread.Join(1000);
            Marshal.FreeHGlobal(Pixels);
            Pixels = IntPtr.Zero;
        }
    }
}
