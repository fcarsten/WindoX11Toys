using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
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

            // Never let an error put up dialogs over and over: this is a toy that may have
            // been started at sign-in, so it writes the details to a file and goes away.
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (sender, e) => Fail(e.Exception);
            try { return Start(opt); }
            catch (Exception e) { Fail(e); return 1; }
        }

        static void Fail(Exception error)
        {
            try
            {
                File.WriteAllText(Path.Combine(Path.GetTempPath(), "xroach-error.txt"), DateTime.Now + "\r\n" + error);
            }
            catch (Exception) { }
            if (tray != null) tray.Visible = false;
            Environment.Exit(1);
        }

        static NotifyIcon tray;

        static int Start(Options opt)
        {
            bool first;
            EventWaitHandle exit;
            try { exit = new EventWaitHandle(false, EventResetMode.AutoReset, ExitEventName, out first); }
            catch (UnauthorizedAccessException)
            {
                MessageBox.Show("xroach is already running as administrator.", "xroach");
                return 1;
            }
            using (exit)
            {
                if (opt.Exit)
                {
                    if (!first) exit.Set();
                    return 0;
                }
                if (!first)
                {
                    // Also a way to stop it if the tray icon is missing or hidden.
                    if (MessageBox.Show("xroach is already running. Do you want to stop it?\n\n" +
                        "Its icon is in the notification area, possibly behind the ^ arrow.", "xroach",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes) exit.Set();
                    return 1;
                }
                try { Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal; }
                catch (System.ComponentModel.Win32Exception) { }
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
            using (tray = new NotifyIcon())
            using (var exitPoll = new System.Windows.Forms.Timer())
            {
                var status = new ToolStripMenuItem { Enabled = false };
                var pause = new ToolStripMenuItem("&Pause", null, delegate { colony.Paused = !colony.Paused; });
                var squish = new ToolStripMenuItem("&Squish on click", null, delegate { colony.Squish = !colony.Squish; });
                var classic = new ToolStripMenuItem("Classic &movement", null, delegate { colony.Classic = !colony.Classic; });
                var autostart = new ToolStripMenuItem("Start when I sign &in", null, delegate { ToggleAutostart(opt); });
                menu.Items.Add(status);
                menu.Items.Add(new ToolStripSeparator());
                menu.Items.Add(pause);
                menu.Items.Add(squish);
                menu.Items.Add(classic);
                menu.Items.Add("&Release 5 more", null, delegate { colony.Add(5); });
                menu.Items.Add("&Clean up remains", null, delegate { colony.CleanUp(); });
                menu.Items.Add(new ToolStripSeparator());
                menu.Items.Add(autostart);
                menu.Items.Add("E&xit", null, delegate { Application.ExitThread(); });
                menu.Opening += delegate
                {
                    status.Text = colony.Alive + (colony.Alive == 1 ? " roach" : " roaches") +
                        (colony.Waiting > 0 ? ", " + colony.Waiting + " waiting for a window" : "") +
                        (colony.GrowingTo > 0 ? ", growing to " + colony.GrowingTo : "") +
                        (colony.DelayLeft > 0 ? ", starting in " + colony.DelayLeft + " min" : "");
                    pause.Checked = colony.Paused;
                    squish.Checked = colony.Squish;
                    classic.Checked = colony.Classic;
                    autostart.Checked = AutostartEnabled();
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

        static bool AutostartEnabled()
        {
            try { return Autostart.Enabled; }
            catch (Exception e) { if (!IsAccessError(e)) throw; return false; }
        }

        static bool IsAccessError(Exception e)
        {
            return e is UnauthorizedAccessException || e is System.Security.SecurityException || e is IOException;
        }

        static void ToggleAutostart(Options opt)
        {
            try
            {
                if (Autostart.Enabled) Autostart.Disable(); else Autostart.Enable(opt);
            }
            catch (Exception e)
            {
                if (!IsAccessError(e)) throw;
                MessageBox.Show("Could not change the startup setting.\n\n" + e.Message, "xroach", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        static Icon MakeIcon(Options opt)
        {
            using (Bitmap bmp = SpriteSet.RoachImage(32, opt.RoachColor, 3))
                return Icon.FromHandle(bmp.GetHicon());
        }
    }
}
