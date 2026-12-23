using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WindoX11Toys
{
    internal struct AppWindow
    {
        public IntPtr Handle;
        public Rectangle Bounds;
    }

    /// <summary>Tracks which screen areas are covered by windows, and where the desktop sits in the z-order.</summary>
    internal sealed class Desktop
    {
        public readonly List<Rectangle> Covers = new List<Rectangle>();
        public readonly List<string> CoverNames = new List<string>();
        /// <summary>The covers that are ordinary application windows.</summary>
        public readonly List<AppWindow> Apps = new List<AppWindow>();
        /// <summary>The usable area of each screen, without the taskbar.</summary>
        public readonly List<Rectangle> Floor = new List<Rectangle>();

        /// <summary>Set when our windows are not directly above the desktop.</summary>
        public bool Misplaced;

        const double LostMs = 10000;         // Explorer is back much sooner when it restarts
        readonly System.Diagnostics.Stopwatch sinceFound = System.Diagnostics.Stopwatch.StartNew();
        bool scanned;

        /// <summary>False while the desktop is missing, so Place cannot work.</summary>
        public bool Found { get { return desktop != IntPtr.Zero || AtBottom; } }

        /// <summary>
        /// True if the desktop has been missing for so long that it is not going to come, for
        /// example with another shell. We then go below all windows, which needs no desktop.
        /// </summary>
        public bool AtBottom { get; private set; }

        // Windows may keep something below even the lowest window, most likely the desktop that
        // we failed to recognize. What is still there after we went to the bottom is accepted.
        readonly HashSet<IntPtr> below = new HashSet<IntPtr>(), accepted = new HashSet<IntPtr>();
        bool acceptBelow;

        /// <summary>For the tray menu, or null.</summary>
        public string Problem
        {
            get
            {
                return !scanned || desktop != IntPtr.Zero ? null :
                    AtBottom ? "Desktop not recognized, trying without" : "Looking for the desktop";
            }
        }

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
            Apps.Clear();
            below.Clear();
            seenDesktop = coverSinceOwn = seenOwn = Misplaced = false;
            desktop = IntPtr.Zero;
            shell = Native.GetShellWindow();
            shellPid = 0;
            if (shell != IntPtr.Zero) Native.GetWindowThreadProcessId(shell, out shellPid);
            primary = Screen.PrimaryScreen == null ? Rectangle.Empty : Screen.PrimaryScreen.Bounds;
            Native.EnumWindows(callback, IntPtr.Zero);
            if (desktop != IntPtr.Zero || !scanned) sinceFound.Restart();
            AtBottom = desktop == IntPtr.Zero && sinceFound.Elapsed.TotalMilliseconds > LostMs;
            if (AtBottom)
            {
                if (acceptBelow) { accepted.Clear(); accepted.UnionWith(below); }
                Misplaced = !below.IsSubsetOf(accepted);
            }
            acceptBelow = false;
            scanned = true;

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
            // These names are not documented, but the shell window is, whatever its name.
            if (h == shell || cls == "Progman" || cls == "WorkerW")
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
            if (AtBottom && seenOwn) { below.Add(h); return true; }
            Covers.Add(r);
            CoverNames.Add(cls + " " + r);
            if (IsAppWindow(h, cls)) Apps.Add(new AppWindow { Handle = h, Bounds = r });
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

        public static bool IsShown(IntPtr h)
        {
            int cloaked;
            return Native.DwmGetWindowAttribute(h, Native.DWMWA_CLOAKED, out cloaked, 4) != 0 || cloaked == 0;
        }

        // Overlays do not count, including the windows of the other toys.
        public static bool IsOpaqueCover(IntPtr h)
        {
            int ex = Native.GetWindowLong(h, Native.GWL_EXSTYLE);
            if ((ex & Native.WS_EX_TRANSPARENT) != 0) return false;
            const int overlay = Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE;
            if ((ex & overlay) == overlay) return false;
            if ((ex & Native.WS_EX_LAYERED) != 0)
            {
                uint key, flags; byte alpha;
                if (Native.GetLayeredWindowAttributes(h, out key, out alpha, out flags) &&
                    (flags & Native.LWA_ALPHA) != 0 && alpha < 128) return false;
            }
            return true;
        }

        // Menus, tooltips, the taskbar and the Start menu come and go quickly.
        public static bool IsAppWindow(IntPtr h, string cls)
        {
            if ((Native.GetWindowLong(h, Native.GWL_EXSTYLE) & (Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE)) != 0) return false;
            if (cls == "#32768" || cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd" ||
                cls == "Windows.UI.Core.CoreWindow") return false;
            uint pid;
            Native.GetWindowThreadProcessId(h, out pid);
            return pid != ownPid;
        }

        public static bool TryGetBounds(IntPtr h, out Rectangle bounds)
        {
            Native.RECT r;
            // The extended frame excludes the invisible resize border.
            if (Native.DwmGetWindowAttribute(h, Native.DWMWA_EXTENDED_FRAME_BOUNDS, out r, Marshal.SizeOf(typeof(Native.RECT))) != 0 &&
                !Native.GetWindowRect(h, out r)) { bounds = Rectangle.Empty; return false; }
            bounds = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
            return bounds.Width > 1 && bounds.Height > 1;
        }

        int placeStrikes;     // rises while another program contests our place in the z-order
        double lastPlace = -1e9, lastLog = -1e9;

        /// <summary>
        /// Moves our windows back if they are misplaced. If another program also insists on
        /// being at the bottom, retries only now and then instead of flickering.
        /// </summary>
        public void KeepPlace(double nowMs)
        {
            if (!Misplaced) { placeStrikes = Math.Max(0, placeStrikes - 1); return; }
            placeStrikes = Math.Min(60, placeStrikes + 3);
            if (placeStrikes > 30 && nowMs - lastPlace < 2000) return;
            lastPlace = nowMs;
            Place(own);
            acceptBelow = AtBottom;
        }

        /// <summary>For -log: writes a line and the current covers, at most once a second.</summary>
        public void Log(string file, double nowMs, Func<string> line)
        {
            if (file == null || nowMs - lastLog < 1000) return;
            lastLog = nowMs;
            try
            {
                var info = new FileInfo(file);
                if (info.Exists && info.Length > 10000000) return;
                File.AppendAllText(file, string.Format(CultureInfo.InvariantCulture, "{0:HH:mm:ss.fff} {1} misplaced={2} desktop={3}\r\n  under: {4}\r\n",
                    DateTime.Now, line(), Misplaced, AtBottom ? "missing" : desktop == IntPtr.Zero ? "awaited" : "found", string.Join("; ", CoverNames)));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        /// <summary>Puts our windows directly above the desktop, below every application.</summary>
        public void Place(IEnumerable<IntPtr> windows)
        {
            if (!Found) return;
            IntPtr above = desktop;
            int limit = 10000;   // the order can change while we walk it
            if (!AtBottom)
                do above = Native.GetWindow(above, Native.GW_HWNDPREV);
                while (above != IntPtr.Zero && own.Contains(above) && --limit > 0);
            // Zero means nothing is above the desktop, and also HWND_TOP, which is then right.
            // But it also means failure, if the desktop has just gone. When in doubt, go to
            // the bottom: being behind the desktop is harmless and the next scan corrects it.
            if (AtBottom || limit == 0 || (above == IntPtr.Zero && !Native.IsWindow(desktop))) above = Native.HWND_BOTTOM;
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
