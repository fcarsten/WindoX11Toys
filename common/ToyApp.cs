using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace WindoX11Toys
{
    /// <summary>One of the programs, as seen by <see cref="ToyApp"/>.</summary>
    internal abstract class Toy : IDisposable
    {
        /// <summary>Shown at the top of the tray menu.</summary>
        public abstract string Status { get; }
        /// <summary>Shown instead of the status if something is wrong, otherwise null.</summary>
        public virtual string Problem { get { return null; } }
        public abstract void BuildMenu(ToyMenu menu);
        /// <summary>A 32 pixel image for the tray icon.</summary>
        public abstract Bitmap IconImage();
        public abstract void Dispose();
    }

    /// <summary>The tray menu. Check marks are refreshed each time it opens.</summary>
    internal sealed class ToyMenu
    {
        public readonly ContextMenuStrip Strip = new ContextMenuStrip();
        readonly List<Action> refresh = new List<Action>();

        public ToyMenu() { Strip.Opening += delegate { foreach (Action a in refresh) a(); }; }

        public void Label(Func<string> text)
        {
            var item = new ToolStripMenuItem { Enabled = false };
            Strip.Items.Add(item);
            refresh.Add(delegate { item.Text = text(); });
        }

        /// <summary>Like a label, but only there while it has a text.</summary>
        public void Note(Func<string> text)
        {
            var item = new ToolStripMenuItem { Enabled = false, Visible = false };
            Strip.Items.Add(item);
            refresh.Add(delegate { item.Text = text() ?? ""; item.Visible = item.Text != ""; });
        }

        public void Command(string text, Action run) { Strip.Items.Add(text, null, delegate { run(); }); }

        public void Toggle(string text, Func<bool> get, Action<bool> set) { Toggle(Strip.Items, text, get, set); }

        public void Submenu(string text, params Tuple<string, Func<bool>, Action>[] choices)
        {
            var parent = new ToolStripMenuItem(text);
            foreach (var c in choices)
            {
                Action pick = c.Item3;
                Toggle(parent.DropDownItems, c.Item1, c.Item2, on => pick());
            }
            Strip.Items.Add(parent);
        }

        public void Separator() { Strip.Items.Add(new ToolStripSeparator()); }

        void Toggle(ToolStripItemCollection items, string text, Func<bool> get, Action<bool> set)
        {
            var item = new ToolStripMenuItem(text, null, delegate { set(!get()); });
            items.Add(item);
            refresh.Add(delegate { item.Checked = get(); });
        }
    }

    /// <summary>What the programs have in common: start, tray icon, single instance, exit and errors.</summary>
    internal static class ToyApp
    {
        static string name;
        static NotifyIcon tray;

        public static int Launch(string programName, string[] args, ToyOptions opt, Func<Toy> create)
        {
            name = programName;
            try { opt.Parse(args); }
            catch (ArgumentException e)
            {
                MessageBox.Show(e.Message + "\n\n" + opt.Usage(name), name, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 2;
            }
            if (opt.Help)
            {
                MessageBox.Show(opt.Usage(name), name);
                return 0;
            }

            // Never let an error put up dialogs over and over: this is a toy that may have
            // been started at sign-in, so it writes the details to a file and goes away.
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (sender, e) => Fail(e.Exception);
            try { return Start(opt, create); }
            catch (Exception e) { Fail(e); return 1; }
        }

        static void Fail(Exception error)
        {
            LeaveNote(error.ToString());
            if (tray != null) tray.Visible = false;
            Environment.Exit(1);
        }

        /// <summary>Writes down why the program ends.</summary>
        public static void LeaveNote(string text)
        {
            try { File.WriteAllText(Path.Combine(Path.GetTempPath(), (name ?? "toy") + "-error.txt"), DateTime.Now + "\r\n" + text); }
            catch (Exception) { }
        }

        static int Start(ToyOptions opt, Func<Toy> create)
        {
            bool first;
            EventWaitHandle exit;
            try { exit = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\WindoX11Toys." + name + ".Exit", out first); }
            catch (UnauthorizedAccessException)
            {
                MessageBox.Show(name + " is already running as administrator.", name);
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
                    if (MessageBox.Show(name + " is already running. Do you want to stop it?\n\n" +
                        "Its icon is in the notification area, possibly behind the ^ arrow.", name,
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes) exit.Set();
                    return 1;
                }
                try { Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal; }
                catch (System.ComponentModel.Win32Exception) { }
                Application.EnableVisualStyles();
                Rest.Start(opt);
                using (Toy toy = create()) Run(toy, opt, exit);
                Rest.Stop();
            }
            return 0;
        }

        static void Run(Toy toy, ToyOptions opt, EventWaitHandle exit)
        {
            var menu = new ToyMenu();
            using (menu.Strip)
            using (Bitmap image = toy.IconImage())
            using (Icon icon = Icon.FromHandle(image.GetHicon()))
            using (tray = new NotifyIcon())
            using (var exitPoll = new System.Windows.Forms.Timer())
            {
                menu.Label(() => toy.Problem ?? Rest.Status ?? toy.Status);
                menu.Separator();
                toy.BuildMenu(menu);
                menu.Separator();
                menu.Toggle("&Rest while energy saver is on", () => !Rest.IgnoreSaver, on => Rest.IgnoreSaver = !on);
                menu.Toggle("Start when I sign &in", AutostartEnabled, on => SetAutostart(on, opt));
                menu.Command("E&xit", Application.ExitThread);
                tray.Text = name;
                tray.Icon = icon;
                tray.ContextMenuStrip = menu.Strip;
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
            try { return Autostart.IsEnabled(name); }
            catch (Exception e) { if (!IsAccessError(e)) throw; return false; }
        }

        static void SetAutostart(bool on, ToyOptions opt)
        {
            try
            {
                if (on) Autostart.Enable(name, opt); else Autostart.Disable(name);
            }
            catch (Exception e)
            {
                if (!IsAccessError(e)) throw;
                MessageBox.Show("Could not change the startup setting.\n\n" + e.Message, name, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        static bool IsAccessError(Exception e)
        {
            return e is UnauthorizedAccessException || e is System.Security.SecurityException || e is IOException;
        }
    }
}
