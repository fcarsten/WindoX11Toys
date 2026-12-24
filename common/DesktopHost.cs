using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace WindoX11Toys
{
    /// <summary>
    /// The desktop as Windows 11 builds it since version 24H2: a window with two children, the
    /// icons in front and the wallpaper behind. On some PCs the one for the wallpaper is missing until
    /// a program asks for it, and without it nothing of ours appears. None of this is documented, so
    /// anything that is not as expected is a reason to stay away. Only AskForWallpaper changes anything.
    /// </summary>
    internal sealed class DesktopHost
    {
        /// <summary>Marks our windows, so that the toys accept each other.</summary>
        public const string Mark = "WindoX11Toys.BehindIcons";

        /// <summary>For tests: a window to use in place of the desktop.</summary>
        public static IntPtr StandIn = IntPtr.Zero;

        public IntPtr Window, Icons, Wallpaper;

        /// <summary>True if all is as expected, except that there is no window for the wallpaper.</summary>
        public bool LacksWallpaper { get; private set; }

        /// <summary>How many tries, a second apart, the last problem is worth.</summary>
        public int WorthTries { get; private set; }

        /// <summary>
        /// True if Explorer has been running for a while. What is missing then is not about to come.
        /// </summary>
        public bool Settled { get { return RunsFor(SettlingSeconds); } }

        bool RunsFor(double seconds)
        {
            try
            {
                using (Process p = Process.GetProcessById((int)Native.ProcessOf(Window)))
                    return (DateTime.Now - p.StartTime).TotalSeconds > seconds;
            }
            catch (ArgumentException) { return false; }                     // it has just gone
            catch (InvalidOperationException) { return false; }
            catch (System.ComponentModel.Win32Exception) { return false; }  // we may not know
        }

        /// <summary>False soon after Explorer has started, as it may still make the window by itself.</summary>
        public bool MayAsk { get { return LacksWallpaper && RunsFor(WallpaperSeconds); } }

        /// <summary>
        /// Asks Explorer to make the window for the wallpaper, as live wallpaper programs do. The
        /// message is not documented. The window stays until Explorer ends. Returns whether
        /// Explorer has answered, which does not mean that it did it.
        /// </summary>
        public bool AskForWallpaper()
        {
            IntPtr result;
            return SendMessageTimeout(Window, WM_SPLIT_DESKTOP, (IntPtr)0xD, (IntPtr)1, 2, 1000, out result) != IntPtr.Zero;
        }

        const uint WM_SPLIT_DESKTOP = 0x052C;      // our name for it
        const int SettlingSeconds = 120, WallpaperSeconds = 20;
        const int Starting = 30, Changing = 10, Lasting = 1;      // Explorer can take a while after signing in

        static readonly uint ownPid = (uint)Process.GetCurrentProcess().Id;

        [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr h, uint msg, IntPtr w, IntPtr l, uint flags, uint ms, out IntPtr result);
        [DllImport("user32.dll")] static extern IntPtr GetWindowDpiAwarenessContext(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr GetThreadDpiAwarenessContext();
        [DllImport("user32.dll")] static extern bool AreDpiAwarenessContextsEqual(IntPtr a, IntPtr b);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetProp(IntPtr h, string name);

        /// <summary>False while there is no desktop, for example because Explorer restarts.</summary>
        public bool Exists { get { return Window != IntPtr.Zero && Native.IsWindow(Window); } }

        /// <summary>Returns why the desktop cannot be used, or null if it can.</summary>
        public static string Find(out DesktopHost host)
        {
            host = new DesktopHost { Window = StandIn != IntPtr.Zero ? StandIn : Native.GetShellWindow() };
            host.WorthTries = Starting;
            if (!host.Exists) return "there is no desktop window";
            IntPtr w = host.Window;
            string owner = StandIn != IntPtr.Zero ? "explorer" : NameOf(Native.ProcessOf(w));
            if (owner == null) return "the desktop has just gone";
            if (!Native.IsWindowVisible(w)) return "the desktop is hidden";
            host.WorthTries = Lasting;
            if (!owner.Equals("explorer", StringComparison.OrdinalIgnoreCase)) return "the desktop belongs to " + owner;
            if ((Native.GetWindowLong(w, Native.GWL_EXSTYLE) & Native.WS_EX_NOREDIRECTIONBITMAP) == 0) return "this needs Windows 11 24H2 or later";
            if (!AreDpiAwarenessContextsEqual(GetWindowDpiAwarenessContext(w), GetThreadDpiAwarenessContext())) return "the desktop handles scaling differently";
            string problem = host.Look();
            if (problem != null) return problem;
            IntPtr result;
            return SendMessageTimeout(w, 0, IntPtr.Zero, IntPtr.Zero, 2, 500, out result) != IntPtr.Zero ? null : "the desktop does not respond";
        }

        static string NameOf(uint pid)
        {
            try { using (Process p = Process.GetProcessById((int)pid)) return p.ProcessName; }
            catch (ArgumentException) { return null; }
            catch (InvalidOperationException) { return null; }
        }

        /// <summary>
        /// Finds the icons and the wallpaper, which Windows may replace at any time. Returns
        /// what is wrong, or null.
        /// </summary>
        public string Look()
        {
            Icons = Wallpaper = IntPtr.Zero;
            LacksWallpaper = false;
            WorthTries = Changing;
            uint pid = Native.ProcessOf(Window);
            foreach (IntPtr c in Children())
            {
                if (IsOurs(c)) continue;
                string name = Native.ClassOf(c);
                uint owner = Native.ProcessOf(c);
                if (owner == 0) continue;              // it has just gone
                if (owner != pid) return "another program uses the desktop (" + (NameOf(owner) ?? name) + ")";
                if (!Native.IsWindowVisible(c)) continue;
                if (name == "SHELLDLL_DefView" && Icons == IntPtr.Zero && Wallpaper == IntPtr.Zero) Icons = c;
                else if (name == "WorkerW" && Icons != IntPtr.Zero) { if (Wallpaper == IntPtr.Zero) Wallpaper = c; }
                else return "there is an unknown window on the desktop (" + name + ")";
            }
            if (Icons == IntPtr.Zero || Wallpaper == IntPtr.Zero) WorthTries = Starting;
            LacksWallpaper = Icons != IntPtr.Zero && Wallpaper == IntPtr.Zero;
            return Icons == IntPtr.Zero ? "the window with the icons is missing" :
                LacksWallpaper ? "the window with the wallpaper is missing" : null;
        }

        /// <summary>True for the windows of all our toys.</summary>
        public static bool IsOurs(IntPtr child) { return Native.ProcessOf(child) == ownPid || GetProp(child, Mark) != IntPtr.Zero; }

        /// <summary>The child windows from front to back.</summary>
        public List<IntPtr> Children()
        {
            var list = new List<IntPtr>();
            for (IntPtr c = Native.GetWindow(Window, Native.GW_CHILD); c != IntPtr.Zero && list.Count < 1000; c = Native.GetWindow(c, Native.GW_HWNDNEXT)) list.Add(c);
            return list;
        }
    }
}
