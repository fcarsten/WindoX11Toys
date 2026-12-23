using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WinRoach
{
    /// <summary>Tracks which screen areas are covered by windows, and where the desktop sits in the z-order.</summary>
    internal sealed class Desktop
    {
        public readonly List<Rectangle> Covers = new List<Rectangle>();
        public readonly List<string> CoverNames = new List<string>();
        /// <summary>The covers that are application windows, so good places to spawn under.</summary>
        public readonly List<Rectangle> Nests = new List<Rectangle>();
        public List<Rectangle> Floor = new List<Rectangle>();   // where roaches may walk

        /// <summary>Set when our windows are not directly above the desktop.</summary>
        public bool Misplaced;

        /// <summary>False if the desktop was not found, so Place cannot work.</summary>
        public bool Found { get { return desktop != IntPtr.Zero; } }

        static readonly uint ownPid = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
        IntPtr desktop, shell;
        uint shellPid;
        Rectangle primary;
        HashSet<IntPtr> own;
        bool seenDesktop, coverSinceOwn, seenOwn;
        readonly Native.EnumWindowsProc callback;

        public Desktop() { callback = OnWindow; }

        public void Scan(HashSet<IntPtr> ownWindows)
        {
            own = ownWindows;
            Covers.Clear();
            CoverNames.Clear();
            Nests.Clear();
            seenDesktop = coverSinceOwn = seenOwn = Misplaced = false;
            desktop = IntPtr.Zero;
            shell = Native.GetShellWindow();
            shellPid = 0;
            if (shell != IntPtr.Zero) Native.GetWindowThreadProcessId(shell, out shellPid);
            primary = Screen.PrimaryScreen == null ? Rectangle.Empty : Screen.PrimaryScreen.Bounds;
            Native.EnumWindows(callback, IntPtr.Zero);

            Floor.Clear();
            foreach (Screen s in Screen.AllScreens) Floor.Add(s.WorkingArea);
        }

        // Called top to bottom in z-order.
        bool OnWindow(IntPtr h, IntPtr lParam)
        {
            if (own.Contains(h))
            {
                if (seenDesktop) Misplaced = true;
                seenOwn = true;
                return true;
            }
            if (!Native.IsWindowVisible(h)) return true;
            string cls = Native.ClassOf(h);
            if (cls == "Progman" || cls == "WorkerW")
            {
                // "Show desktop" raises one of these above all windows, so the
                // topmost one marks the level the user sees as the desktop.
                if (!seenDesktop && IsShown(h) && IsDesktop(h, cls))
                {
                    seenDesktop = true;
                    desktop = h;
                    if (coverSinceOwn) Misplaced = true;
                }
                return true;
            }
            if (seenDesktop || Native.IsIconic(h) || !IsShown(h)) return true;

            Rectangle r;
            if (!IsOpaqueCover(h) || !TryGetBounds(h, out r)) return true;
            Covers.Add(r);
            CoverNames.Add(cls + " " + r);
            if (IsAppWindow(h, cls)) Nests.Add(r);
            if (seenOwn) coverSinceOwn = true;
            return true;
        }

        // Being strict matters: taking some other window for the desktop would put the
        // roaches in front of the user's applications.
        bool IsDesktop(IntPtr h, string cls)
        {
            if (h == shell) return true;
            if (shell == IntPtr.Zero) return cls == "Progman";
            uint pid;
            Native.GetWindowThreadProcessId(h, out pid);
            Rectangle r;
            return pid == shellPid && TryGetBounds(h, out r) && r.Contains(primary);
        }

        static bool IsShown(IntPtr h)
        {
            int cloaked;
            return Native.DwmGetWindowAttribute(h, Native.DWMWA_CLOAKED, out cloaked, 4) != 0 || cloaked == 0;
        }

        // Click-through and mostly transparent overlays are not places to hide.
        static bool IsOpaqueCover(IntPtr h)
        {
            int ex = Native.GetWindowLong(h, Native.GWL_EXSTYLE);
            if ((ex & Native.WS_EX_TRANSPARENT) != 0) return false;
            if ((ex & Native.WS_EX_LAYERED) != 0)
            {
                uint key, flags; byte alpha;
                if (Native.GetLayeredWindowAttributes(h, out key, out alpha, out flags) &&
                    (flags & Native.LWA_ALPHA) != 0 && alpha < 128) return false;
            }
            return true;
        }

        // Menus, tooltips, the taskbar and the Start menu come and go too quickly to nest under.
        static bool IsAppWindow(IntPtr h, string cls)
        {
            if ((Native.GetWindowLong(h, Native.GWL_EXSTYLE) & (Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE)) != 0) return false;
            if (cls == "#32768" || cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd" ||
                cls == "Windows.UI.Core.CoreWindow") return false;
            uint pid;
            Native.GetWindowThreadProcessId(h, out pid);
            return pid != ownPid;
        }

        static bool TryGetBounds(IntPtr h, out Rectangle bounds)
        {
            Native.RECT r;
            // The extended frame excludes the invisible resize border.
            if (Native.DwmGetWindowAttribute(h, Native.DWMWA_EXTENDED_FRAME_BOUNDS, out r, Marshal.SizeOf(typeof(Native.RECT))) != 0 &&
                !Native.GetWindowRect(h, out r)) { bounds = Rectangle.Empty; return false; }
            bounds = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
            return bounds.Width > 1 && bounds.Height > 1;
        }

        /// <summary>Puts our windows directly above the desktop, below every application.</summary>
        public void Place(IEnumerable<IntPtr> windows)
        {
            if (desktop == IntPtr.Zero) return;
            IntPtr above = desktop;
            int limit = 10000;   // the order can change while we walk it
            do above = Native.GetWindow(above, Native.GW_HWNDPREV);
            while (above != IntPtr.Zero && own.Contains(above) && --limit > 0);
            // Zero means nothing is above the desktop, and also HWND_TOP, which is then right.
            // But it also means failure, if the desktop has just gone. When in doubt, go to
            // the bottom: being behind the desktop is harmless and the next scan corrects it.
            if (limit == 0 || (above == IntPtr.Zero && !Native.IsWindow(desktop))) above = Native.HWND_BOTTOM;
            const uint flags = Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE | Native.SWP_NOOWNERZORDER;
            foreach (IntPtr h in windows)
                if (!Native.SetWindowPos(h, above, 0, 0, 0, 0, flags))
                    Native.SetWindowPos(h, Native.HWND_BOTTOM, 0, 0, 0, 0, flags);
        }

        /// <summary>True when the union of <paramref name="tiles"/> contains all of <paramref name="r"/>.</summary>
        public static bool Contains(List<Rectangle> tiles, Rectangle r, int from = 0)
        {
            if (r.Width <= 0 || r.Height <= 0) return true;
            for (int i = from; i < tiles.Count; i++)
            {
                Rectangle c = Rectangle.Intersect(tiles[i], r);
                if (c.Width <= 0 || c.Height <= 0) continue;
                // Every piece left over around c must be covered by the later tiles.
                return Contains(tiles, Rectangle.FromLTRB(r.Left, r.Top, r.Right, c.Top), i + 1)
                    && Contains(tiles, Rectangle.FromLTRB(r.Left, c.Bottom, r.Right, r.Bottom), i + 1)
                    && Contains(tiles, Rectangle.FromLTRB(r.Left, c.Top, c.Left, c.Bottom), i + 1)
                    && Contains(tiles, Rectangle.FromLTRB(c.Right, c.Top, r.Right, c.Bottom), i + 1);
            }
            return false;
        }
    }
}
