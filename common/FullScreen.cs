using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace WindoX11Toys
{
    /// <summary>Finds the screens that a game, a video or a presentation has to itself.</summary>
    internal static class FullScreen
    {
        const int GWL_STYLE = -16, WS_CAPTION = 0xC00000, WS_THICKFRAME = 0x40000;

        /// <summary>The bounds of the screens that should be left alone.</summary>
        public static List<Rectangle> BusyScreens()
        {
            var busy = new List<Rectangle>();
            var open = Screen.AllScreens.ToList();       // those not decided yet
            IntPtr shell = Native.GetShellWindow();
            Native.EnumWindows((h, l) =>                  // top to bottom
            {
                if (h == shell) return false;
                if (!Native.IsWindowVisible(h) || Native.IsIconic(h) || !Desktop.IsShown(h)) return true;
                Rectangle r;
                if (!Desktop.IsOpaqueCover(h) || !Desktop.IsAppWindow(h, Native.ClassOf(h)) || !Desktop.TryGetBounds(h, out r)) return true;
                // With a taskbar that hides itself, a maximized window is as large as the screen.
                bool maximized = Native.IsZoomed(h) && (Native.GetWindowLong(h, GWL_STYLE) & (WS_CAPTION | WS_THICKFRAME)) != 0;
                for (int i = open.Count - 1; i >= 0; i--)
                {
                    if (!maximized && r.Contains(open[i].Bounds)) busy.Add(open[i].Bounds);
                    else if (!r.Contains(open[i].WorkingArea)) continue;
                    open.RemoveAt(i);
                }
                return open.Count > 0;
            }, IntPtr.Zero);

            // Windows also knows about presentation mode and about games that take over the
            // display, but not where. If we cannot tell either, leave all screens alone.
            int state;
            if (busy.Count == 0 && Native.SHQueryUserNotificationState(out state) == 0 && state >= 2 && state <= 4)
                busy.AddRange(Screen.AllScreens.Select(s => s.Bounds));
            return busy;
        }
    }
}
