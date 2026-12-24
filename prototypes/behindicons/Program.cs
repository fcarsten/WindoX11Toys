using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace WindoX11Toys.BehindIconsTest
{
    /// <summary>
    /// Tests drawing behind the desktop icons, with the same code as the toys. Without -attach
    /// it only looks at the desktop and says whether it would try. With -attach it draws a test
    /// picture for a while and reports what happens.
    /// </summary>
    internal static class Program
    {
        static StreamWriter report;
        static readonly Stopwatch clock = Stopwatch.StartNew();

        [STAThread]
        static int Main(string[] args)
        {
            bool attach = false;
            double seconds = 60;
            try
            {
                for (int i = 0; i < args.Length; i++)
                    switch (args[i])
                    {
                        case "-attach": attach = true; break;
                        case "-seconds": seconds = Math.Max(1, Math.Min(3600, double.Parse(args[++i], CultureInfo.InvariantCulture))); break;
                        case "-standin": DesktopHost.StandIn = (IntPtr)long.Parse(args[++i], CultureInfo.InvariantCulture); break;
                        case "-freeze": DesktopChild.Freeze = true; break;
                        default: throw new FormatException();
                    }
                if (DesktopChild.Freeze && DesktopHost.StandIn == IntPtr.Zero) throw new FormatException();     // never on the real desktop
            }
            catch (Exception e)
            {
                if (!(e is FormatException) && !(e is IndexOutOfRangeException) && !(e is OverflowException)) throw;
                Console.WriteLine("behindicons                      only look at the desktop and report\n" +
                    "behindicons -attach [-seconds n] draw behind the icons for n seconds (default 60)");
                return 2;
            }
            try { report = new StreamWriter(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "report.txt")) { AutoFlush = true }; }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            using (report) return Run(attach, seconds);
        }

        static void Say(string text)
        {
            string line = string.Format(CultureInfo.InvariantCulture, "{0,7:0.00}  {1}", clock.Elapsed.TotalSeconds, text);
            Console.WriteLine(line);
            if (report != null) report.WriteLine(line);
        }

        static int Run(bool attach, double seconds)
        {
            Say("Windows " + Environment.OSVersion.Version + ", " + (Environment.Is64BitProcess ? "64" : "32") + " bit");
            foreach (Screen s in Screen.AllScreens) Say("screen " + s.Bounds + " work area " + s.WorkingArea + " dpi " + Native.DpiAt(s.Bounds.X + 1, s.Bounds.Y + 1));
            DesktopHost host;
            string problem = DesktopHost.Find(out host);
            Describe(host.Window, 0);
            Say(problem == null ? "the desktop is as expected" : "NOT possible: " + problem);
            if (host.LacksWallpaper) Say("with -attach it asks Explorer for that window");
            if (!attach) return problem == null ? 0 : 1;

            var surfaces = new List<ISurface>();
            int problems = 0, frames = 0;
            bool confirmed = false;
            var behind = new BehindIcons(true);
            behind.Report = text =>
            {
                Say(text);
                if (text.StartsWith("problem")) problems++;
                if (text.StartsWith("the picture")) confirmed = true;
            };
            Action clear = delegate
            {
                foreach (ISurface c in surfaces) c.Dispose();
                surfaces.Clear();
                behind.Ended();
            };
            var presenting = new Stopwatch();
            double end = clock.Elapsed.TotalMilliseconds + seconds * 1000;
            while (clock.Elapsed.TotalMilliseconds < end && behind.Wanted)
            {
                double now = clock.Elapsed.TotalMilliseconds;
                if (behind.Active && !behind.Check(now)) { clear(); confirmed = false; }
                if (!behind.Active && behind.Wanted && behind.IsTime(now) && behind.Prepare(now))
                    try
                    {
                        foreach (Rectangle area in Areas())
                        {
                            ISurface c = behind.Make("", area);
                            surfaces.Add(c);
                            Paint(c.Pixels, area.Size, now / 1000);
                            c.Present(new Rectangle(Point.Empty, area.Size));     // before showing, so nothing else is ever seen
                        }
                        behind.Started(now);
                        foreach (ISurface c in surfaces) c.Show();
                    }
                    catch (BehindIconsException e) { clear(); behind.Failed(e.Message, now); }
                foreach (ISurface c in surfaces)
                {
                    Paint(c.Pixels, c.Area.Size, now / 1000);
                    presenting.Start();
                    c.Present(new Rectangle(Point.Empty, c.Area.Size));
                    presenting.Stop();
                }
                if (behind.Active) frames++;
                Application.DoEvents();
                Thread.Sleep(30);
            }
            bool attached = behind.Active;
            Say("the desktop now:");
            Describe(Native.GetShellWindow() == IntPtr.Zero || DesktopHost.StandIn != IntPtr.Zero ? host.Window : Native.GetShellWindow(), 0);
            clear();
            if (frames > 0) Say(string.Format(CultureInfo.InvariantCulture, "{0} frames, {1:0.0} ms each to hand over the picture", frames, presenting.Elapsed.TotalMilliseconds / frames));
            Say("RESULT: " + (!behind.Wanted ? "NOT possible, a toy would draw in front of the icons now" : !attached ? "NOT attached at the end, was still waiting to try again" :
                !confirmed ? "NOT confirmed on the screen" : problems == 0 ? "works" : "works after " + problems + " problem(s)"));
            Say("windows of ours left on the desktop: " + (host.Exists ? host.Children().Count(c => Native.ProcessOf(c) == (uint)Process.GetCurrentProcess().Id) : 0));
            return attached && confirmed ? 0 : 1;
        }

        // The bottom of each screen, or all of the stand-in.
        static List<Rectangle> Areas()
        {
            Native.RECT r;
            if (DesktopHost.StandIn != IntPtr.Zero && Native.GetWindowRect(DesktopHost.StandIn, out r)) return new List<Rectangle> { Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom) };
            return Screen.AllScreens.Select(s => new Rectangle(s.WorkingArea.X, s.WorkingArea.Bottom - s.WorkingArea.Height / 2, s.WorkingArea.Width, s.WorkingArea.Height / 2)).ToList();
        }

        static void Describe(IntPtr h, int depth)
        {
            if (h == IntPtr.Zero || depth > 2) return;
            Native.RECT r;
            Native.GetWindowRect(h, out r);
            Say(string.Format("{0}{1} visible={2} style={3:x8} ex={4:x8} process={5} {6}", new string(' ', depth * 2), Native.ClassOf(h), Native.IsWindowVisible(h),
                Native.GetWindowLong(h, -16), Native.GetWindowLong(h, Native.GWL_EXSTYLE), Native.ProcessOf(h), Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom)));
            foreach (IntPtr c in new DesktopHost { Window = h }.Children()) Describe(c, depth + 1);
        }

        // Ground, half transparent water and a moving ball, on a clear background.
        static void Paint(IntPtr pixels, Size size, double time)
        {
            using (var bmp = new Bitmap(size.Width, size.Height, size.Width * 4, PixelFormat.Format32bppPArgb, pixels))
            using (Graphics g = Graphics.FromImage(bmp))
            using (var ground = new SolidBrush(Color.FromArgb(0x6E, 0x4A, 0x2C)))
            using (var water = new SolidBrush(Color.FromArgb(110, 40, 120, 255)))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.FillRectangle(water, 0, size.Height / 2, size.Width, size.Height / 2);
                g.FillRectangle(ground, 0, size.Height - 30, size.Width, 30);
                g.FillEllipse(Brushes.Orange, (float)((Math.Sin(time) + 1) / 2 * (size.Width - 50)), size.Height * 0.4f, 50, 50);
            }
        }
    }
}
