using System;
using System.Drawing;

namespace WindoX11Toys
{
    /// <summary>
    /// Finds a taskbar that hides itself. Windows does not leave it out of the usable area, so
    /// while it is there it covers the bottom of the screen.
    /// </summary>
    internal static class Taskbar
    {
        // Not documented, but the same since Windows 95. Without them there is just no taskbar.
        static readonly string[] classes = { "Shell_TrayWnd", "Shell_SecondaryTrayWnd" };

        /// <summary>The lowest place on the screen that the taskbar does not cover now.</summary>
        /// <param name="floor">The usable area of the screen.</param>
        /// <param name="sliver">What remains visible of a hidden one does not count, up to this height.</param>
        public static int TopOn(Rectangle floor, int sliver)
        {
            foreach (string cls in classes)
                for (IntPtr h = IntPtr.Zero; (h = Native.FindWindowEx(IntPtr.Zero, h, cls, null)) != IntPtr.Zero; )
                {
                    Native.RECT r;
                    if (!Native.IsWindowVisible(h) || !Native.GetWindowRect(h, out r)) continue;
                    int across = Math.Min(r.Right, floor.Right) - Math.Max(r.Left, floor.Left);
                    if (across > floor.Width / 2 && r.Bottom >= floor.Bottom && r.Top < floor.Bottom - sliver &&
                        r.Top > floor.Top + floor.Height / 2) return r.Top;
                }
            return floor.Bottom;
        }
    }
}
