using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace WindoX11Toys.XAntFarm
{
    /// <summary>
    /// Knows roughly what the desktop background looks like, and notices when it changes. Asks
    /// Windows on a thread of its own, because that can take a while.
    /// </summary>
    internal sealed class Backdrop : IDisposable
    {
        const int LookMs = 15000, FirstMs = 1500, Columns = 64, Rows = 36;

        sealed class Screen
        {
            public Rectangle Area;
            public Color[] Colors;                   // Columns by Rows, or null if unknown
        }

        readonly ManualResetEvent stop = new ManualResetEvent(false), looked = new ManualResetEvent(false);
        readonly Thread thread;
        volatile List<Screen> screens = new List<Screen>();
        volatile int version;
        string seen = "";

        /// <summary>Goes up when the background has changed.</summary>
        public int Version { get { return version; } }

        public Backdrop()
        {
            thread = new Thread(Watch) { IsBackground = true, Name = "Backdrop", Priority = ThreadPriority.BelowNormal };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            looked.WaitOne(FirstMs);                 // or else the colours would change right after the start
        }

        /// <summary>Samples of the background in a part of the screen. Empty if unknown.</summary>
        public Color[] ColorsIn(Rectangle part)
        {
            var found = new List<Color>();
            foreach (Screen s in screens)
            {
                if (s.Colors == null || !s.Area.IntersectsWith(part)) continue;
                for (int i = 0; i < s.Colors.Length; i++)
                {
                    int x = s.Area.X + (int)((i % Columns + 0.5) * s.Area.Width / Columns), y = s.Area.Y + (int)((i / Columns + 0.5) * s.Area.Height / Rows);
                    if (part.Contains(x, y)) found.Add(s.Colors[i]);
                }
            }
            return found.ToArray();
        }

        void Watch()
        {
            do
            {
                try { Look(); }
                catch (Exception) { }                // the usual colours will do
                looked.Set();
            }
            while (!stop.WaitOne(LookMs));
        }

        void Look()
        {
            var w = (IDesktopWallpaper)new DesktopWallpaper();
            try
            {
                uint count, color;
                int position;
                w.GetMonitorDevicePathCount(out count);
                w.GetBackgroundColor(out color);
                w.GetPosition(out position);
                var areas = new List<Rectangle>();
                var files = new List<string>();
                string now = color + " " + position;
                for (uint i = 0; i < count; i++)
                {
                    string id, file;
                    Native.RECT r;
                    w.GetMonitorDevicePathAt(i, out id);
                    if (w.GetMonitorRECT(id, out r) != 0 || r.Right <= r.Left || r.Bottom <= r.Top) continue;      // not connected
                    if (w.GetWallpaper(id, out file) != 0) file = null;
                    areas.Add(Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom));
                    files.Add(file ?? "");
                    now += "|" + areas[areas.Count - 1] + file + (string.IsNullOrEmpty(file) ? 0 : File.GetLastWriteTimeUtc(file).Ticks);
                }
                if (now == seen) return;
                Color plain = Color.FromArgb((int)(color & 255), (int)(color >> 8 & 255), (int)(color >> 16 & 255));
                Rectangle all = Rectangle.Empty;
                foreach (Rectangle a in areas) all = all.IsEmpty ? a : Rectangle.Union(all, a);
                var list = new List<Screen>();
                for (int i = 0; i < areas.Count; i++)
                    list.Add(new Screen { Area = areas[i], Colors = Sample(files[i], plain, position, areas[i], all) });
                screens = list;
                seen = now;
                version++;
            }
            finally { Marshal.ReleaseComObject(w); }
        }

        // Draws a tiny picture of what the screen shows.
        static Color[] Sample(string file, Color plain, int position, Rectangle area, Rectangle all)
        {
            using (var tiny = new Bitmap(Columns, Rows))
            {
                using (Graphics g = Graphics.FromImage(tiny))
                {
                    g.Clear(plain);
                    if (file != "")
                    {
                        // Some kinds of picture cannot be read here.
                        try
                        {
                            using (var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                            using (Image image = Image.FromStream(stream, false, false))
                            {
                                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                                g.PixelOffsetMode = PixelOffsetMode.Half;
                                g.ScaleTransform((float)Columns / area.Width, (float)Rows / area.Height);
                                Rectangle r = Place(image.Size, position, area, all);
                                r.Offset(-area.X, -area.Y);
                                g.DrawImage(image, r);
                            }
                        }
                        catch (Exception) { return null; }
                    }
                }
                var colors = new Color[Columns * Rows];
                for (int i = 0; i < colors.Length; i++) colors[i] = tiny.GetPixel(i % Columns, i / Columns);
                return colors;
            }
        }

        // Where the picture goes. A tiled one is taken to have much the same colours all over.
        static Rectangle Place(Size image, int position, Rectangle area, Rectangle all)
        {
            const int Center = 0, Fit = 3, Fill = 4, Span = 5;
            Rectangle to = position == Span ? all : area;
            if (position != Center && position != Fit && position != Fill && position != Span) return to;
            double x = (double)to.Width / image.Width, y = (double)to.Height / image.Height;
            double scale = position == Center ? 1 : position == Fit ? Math.Min(x, y) : Math.Max(x, y);
            int w = (int)Math.Ceiling(image.Width * scale), h = (int)Math.Ceiling(image.Height * scale);
            return new Rectangle(to.X + (to.Width - w) / 2, to.Y + (to.Height - h) / 2, w, h);
        }

        public void Dispose() { stop.Set(); }        // the thread may be waiting for Windows, so do not wait for it

        // ---- Windows ----------------------------------------------------------------------

        [ComImport, Guid("C2CF3110-460E-4fc1-B9D0-8A1C0C9CC4BD")]
        class DesktopWallpaper { }

        [ComImport, Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDesktopWallpaper
        {
            void SetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string monitor, [MarshalAs(UnmanagedType.LPWStr)] string file);
            [PreserveSig] int GetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string monitor, [MarshalAs(UnmanagedType.LPWStr)] out string file);
            void GetMonitorDevicePathAt(uint index, [MarshalAs(UnmanagedType.LPWStr)] out string monitor);
            void GetMonitorDevicePathCount(out uint count);
            [PreserveSig] int GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)] string monitor, out Native.RECT area);
            void SetBackgroundColor(uint color);
            void GetBackgroundColor(out uint color);
            void SetPosition(int position);
            void GetPosition(out int position);
        }
    }
}
