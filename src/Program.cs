using System;
using System.Drawing;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("xroach for Windows")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace WinRoach
{
    internal static class Program
    {
        const string ExitEventName = "Local\\WinRoach.Exit";

        [STAThread]
        static int Main(string[] args)
        {
            Options opt;
            try { opt = Options.Parse(args); }
            catch (ArgumentException e)
            {
                MessageBox.Show(e.Message + "\n\n" + Options.Usage, "xroach", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 2;
            }
            if (opt.Help)
            {
                MessageBox.Show(Options.Usage, "xroach");
                return 0;
            }

            bool first;
            using (var exit = new EventWaitHandle(false, EventResetMode.AutoReset, ExitEventName, out first))
            {
                if (opt.Exit)
                {
                    if (!first) exit.Set();
                    return 0;
                }
                if (!first)
                {
                    MessageBox.Show("xroach is already running. Look for the roach in the notification area.", "xroach");
                    return 1;
                }
                Application.EnableVisualStyles();
                Run(opt, exit);
            }
            return 0;
        }

        static void Run(Options opt, EventWaitHandle exit)
        {
            using (var colony = new Colony(opt))
            using (var menu = new ContextMenuStrip())
            using (var icon = MakeIcon(opt))
            using (var tray = new NotifyIcon())
            using (var exitPoll = new System.Windows.Forms.Timer())
            {
                var status = new ToolStripMenuItem { Enabled = false };
                var pause = new ToolStripMenuItem("&Pause", null, delegate { colony.Paused = !colony.Paused; });
                var squish = new ToolStripMenuItem("&Squish on click", null, delegate { colony.Squish = !colony.Squish; });
                var classic = new ToolStripMenuItem("Classic &movement", null, delegate { colony.Classic = !colony.Classic; });
                menu.Items.Add(status);
                menu.Items.Add(new ToolStripSeparator());
                menu.Items.Add(pause);
                menu.Items.Add(squish);
                menu.Items.Add(classic);
                menu.Items.Add("&Release 5 more", null, delegate { colony.Add(5); });
                menu.Items.Add("&Clean up remains", null, delegate { colony.CleanUp(); });
                menu.Items.Add(new ToolStripSeparator());
                menu.Items.Add("E&xit", null, delegate { Application.ExitThread(); });
                menu.Opening += delegate
                {
                    status.Text = colony.Alive + (colony.Alive == 1 ? " roach" : " roaches") +
                        (colony.Waiting > 0 ? ", " + colony.Waiting + " waiting for a window" : "") +
                        (colony.GrowingTo > 0 ? ", growing to " + colony.GrowingTo : "");
                    pause.Checked = colony.Paused;
                    squish.Checked = colony.Squish;
                    classic.Checked = colony.Classic;
                };
                tray.Text = "xroach";
                tray.Icon = icon;
                tray.ContextMenuStrip = menu;
                tray.Visible = true;

                exitPoll.Interval = 500;
                exitPoll.Tick += delegate { if (exit.WaitOne(0)) Application.ExitThread(); };
                exitPoll.Start();

                Application.Run();
                tray.Visible = false;
            }
        }

        static Icon MakeIcon(Options opt)
        {
            using (var set = new SpriteSet(32, opt.RoachColor, opt.GutsColor, false))
            using (var bmp = new Bitmap(32, 32, System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
            {
                // Image.FromHbitmap drops alpha, so copy the pixels across by hand.
                using (Bitmap src = Image.FromHbitmap(set.Roach(3, 0)))
                {
                    var r = new Rectangle(0, 0, 32, 32);
                    var a = src.LockBits(r, System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppRgb);
                    var b = bmp.LockBits(r, System.Drawing.Imaging.ImageLockMode.WriteOnly, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                    var row = new int[32 * 32];
                    System.Runtime.InteropServices.Marshal.Copy(a.Scan0, row, 0, row.Length);
                    System.Runtime.InteropServices.Marshal.Copy(row, 0, b.Scan0, row.Length);
                    src.UnlockBits(a);
                    bmp.UnlockBits(b);
                }
                return Icon.FromHandle(bmp.GetHicon());
            }
        }
    }
}
