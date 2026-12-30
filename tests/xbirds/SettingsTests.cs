using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WindoX11Toys.XBirds.Tests
{
    /// <summary>Options, the menu and the settings window. The windows open far off the screen.</summary>
    internal static class SettingsTests
    {
        const int BM_CLICK = 0xF5, WM_DPICHANGED = 0x2E0;
        const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;

        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr window, int message, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr window, int message, IntPtr w, ref Native.RECT l);

        public static void AddTo(IDictionary<string, Action> tests)
        {
            tests.Add("options", SavedOptions);
            tests.Add("menu-entries", MenuEntries);
            tests.Add("settings-window", SettingsWindow);
            tests.Add("settings-window-many", ManyKinds);
            tests.Add("settings-window-counts", CountsAsWindow);
        }

        public static Options Parse(string line)
        {
            var o = new Options();
            o.Parse(Settings.Split(line));
            return o;
        }

        static void SavedOptions()
        {
            Check.Same("", Parse("").ToArguments(), "nothing to save at first");
            // Each one is saved as it was given.
            foreach (string s in new[] { "-birds 30", "-stay", "-flock 0", "-without partridge,robin", "-with budgerigar", "-noswoop", "-noflockswoop", "-size 1.5", "-dither", "-theme \"australia\"", "-infront", "-ignoresaver" })
            {
                Check.Same(s, Parse(s).ToArguments(), "saved");
                Check.That(Parse(s).HasOwn, s + " counts as an option");
            }
            Check.Same("", Parse("-noalarm").ToArguments(), "an old option is accepted, but not kept");
            Check.That(Parse("-debug").Debug && !Parse("-debug").HasOwn, "-debug is no setting, so the saved ones are used");
            Check.Same("", Parse("-debug").ToArguments(), "-debug is not saved");
            foreach (string s in new[] { "-birds 0", "-birds x", "-size 9", "-birds", "-nonsense" })
            {
                bool refused = false;
                try { Parse(s); } catch (ArgumentException) { refused = true; }
                Check.That(refused, "'" + s + "' should be refused");
            }
        }

        // With a delay, so that it draws nothing on the desktop.
        static Aviary NewAviary(string line, out Options options)
        {
            options = Parse(line);
            options.DelayMinutes = 1000;
            return new Aviary(options);
        }

        static string MenuOf(string line)
        {
            Options options;
            using (Aviary birds = NewAviary(line, out options))
            {
                var menu = new ToyMenu();
                using (menu.Strip)
                {
                    birds.BuildMenu(menu);
                    typeof(ToolStripDropDown).GetMethod("OnOpening", Hidden).Invoke(menu.Strip, new object[] { new System.ComponentModel.CancelEventArgs() });
                    return string.Join(", ", menu.Strip.Items.OfType<ToolStripMenuItem>().Where(i => i.Text != "").Select(i => i.Text.Replace("&", "")));
                }
            }
        }

        static void MenuEntries()
        {
            const string Always = "Pause, Replace all birds, Number of birds, Bird theme";
            Check.Same(Always, MenuOf(""), "the menu");
            Check.Same(Always + ", Start a murmuration, Send in the buzzard", MenuOf("-debug"), "the menu with -debug");
            Check.Same(Always + ", Start a murmuration, Send in the eagle, Send in the magpie, Send in the kookaburra", MenuOf("-debug -theme australia"), "the menu with -debug and the Australian birds");
        }

        // ---- The window ----

        static IEnumerable<Control> All(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                yield return c;
                if (!(c is NumericUpDown)) foreach (Control inside in All(c)) yield return inside;
            }
        }

        static CheckBox BoxOf(SettingsDialog d, string text) { return All(d).OfType<CheckBox>().First(c => c.Text == text); }

        static void Click(SettingsDialog d, string text) { SendMessage(BoxOf(d, text).Handle, BM_CLICK, IntPtr.Zero, IntPtr.Zero); }

        static void Call(object of, string method, params object[] values) { of.GetType().GetMethod(method, Hidden).Invoke(of, values); }

        static void ShowOffScreen(SettingsDialog d, int dpi, Size most = new Size())
        {
            d.ShowInTaskbar = false;
            d.Location = new Point(-9000, -9000);
            IntPtr made = d.Handle;
            d.Build(dpi, most);
            d.Show();
            Application.DoEvents();
        }

        static void CheckLayout(SettingsDialog d, string what)
        {
            foreach (Control parent in new Control[] { d }.Concat(All(d)).Where(p => !(p is NumericUpDown)))
            {
                // What is in a panel can be scrolled, and on a small screen the whole window.
                Rectangle room = parent == d ? d.DisplayRectangle : parent.ClientRectangle;
                if (!(parent is Panel)) foreach (Control c in parent.Controls) Check.That(room.Contains(c.Bounds), what + ": '" + c.Text + "' is cut off");
                foreach (Control a in parent.Controls)
                    foreach (Control b in parent.Controls)
                        if (parent.Controls.IndexOf(a) < parent.Controls.IndexOf(b)) Check.That(!a.Bounds.IntersectsWith(b.Bounds), what + ": '" + a.Text + "' and '" + b.Text + "' overlap");
            }
            foreach (CheckBox c in All(d).OfType<CheckBox>())
                Check.That(c.Width > TextRenderer.MeasureText(c.Text, c.Font).Width + d.Font.Height * 2 / 3, what + ": no room for '" + c.Text + "'");
        }

        static void SettingsWindow()
        {
            Application.EnableVisualStyles();
            foreach (string theme in new[] { Theme.Europe, Theme.Australia })
                foreach (int dpi in new[] { 96, 120, 144, 192 })
                {
                    Options options;
                    using (Aviary birds = NewAviary("-theme " + theme, out options))
                    using (var d = new SettingsDialog("test", SystemIcons.Application))
                    {
                        birds.AddSettings(d);
                        ShowOffScreen(d, dpi);
                        CheckLayout(d, theme + " at " + dpi + " dpi");
                    }
                }
            UseWindow();
            SmallScreens();
        }

        // Windows makes no window larger than the screen, so everything has to be in reach by scrolling.
        static void SmallScreens()
        {
            Options options;
            foreach (int dpi in new[] { 96, 144, 192 })
                foreach (Size most in new[] { new Size(1000, 700), new Size(700, 500), new Size(400, 300) })
                    using (Aviary birds = NewAviary("-theme australia", out options))
                    using (var d = new SettingsDialog("test", SystemIcons.Application))
                    {
                        string what = "at " + dpi + " dpi in " + most.Width + " x " + most.Height;
                        birds.AddSettings(d);
                        ShowOffScreen(d, dpi, most);
                        Check.That(d.Width <= most.Width && d.Height <= most.Height, what + ": the window is too large, " + d.Size);
                        CheckLayout(d, what);
                        Button close = d.Controls.OfType<Button>().Single();
                        d.ScrollControlIntoView(close);
                        Check.That(d.ClientRectangle.Contains(close.Bounds), what + ": 'Close' cannot be reached, " + close.Bounds + " in " + d.ClientRectangle);
                        // The same after building it again while it is scrolled.
                        d.Build(dpi, most);
                        CheckLayout(d, what + ", again");
                        Check.That(d.Controls.Cast<Control>().Max(c => c.Bottom) - d.Controls.Cast<Control>().Min(c => c.Top) < d.DisplayRectangle.Height, what + ": something is in the wrong place");
                    }
        }

        static void UseWindow()
        {
            Options o;
            using (Aviary birds = NewAviary("-theme australia", out o))
            using (var d = new SettingsDialog("test", SystemIcons.Application))
            {
                birds.AddSettings(d);
                ShowOffScreen(d, 144);
                Click(d, "Emu");
                Check.That(o.Without.Contains("emu"), "Emu is off");
                Click(d, "Emu");
                Check.That(!o.Without.Contains("emu"), "Emu is on again");
                Click(d, "Budgerigar");
                Check.That(o.With.Contains("budgerigar"), "Budgerigar is on");
                Click(d, "Birds can leave");
                Click(d, "Birds swoop mouse pointer");
                Click(d, "Birds of prey swoop flocks");
                Click(d, "Dithered shading");
                Check.That(o.Stay && o.NoSwoop && o.NoFlockSwoop && o.Dither, "the ticks change the options");
                Click(d, "Birds stay behind desktop icons");
                Check.That(!o.BehindIcons, "in front of the icons");
                Click(d, "Birds stay behind desktop icons");
                Check.That(o.BehindIcons, "behind the icons again");
                NumericUpDown[] numbers = All(d).OfType<NumericUpDown>().ToArray();
                numbers[0].Value = 22;
                numbers[1].Value = 0;
                numbers[2].Value = 150;
                Check.That(o.Birds == 22 && o.Flock == 0 && o.Size == 1.5, "the numbers change the options");

                // What the menu or a command line has set, also if the window could not set it.
                o.Size = 1.3;
                o.Stay = false;
                Call(d, "Follow");
                Check.That(numbers[2].Value == 130 && BoxOf(d, "Birds can leave").Checked, "the window follows the options");
                Check.Same(1.3, o.Size, "following must not change the size");
                Call(birds, "UseTheme", new object[] { null });
                Call(d, "Follow");
                Check.That(All(d).Any(c => c.Text == "Sparrow") && !All(d).Any(c => c.Text == "Emu"), "the kinds follow the theme");

                // As if it was moved to another screen.
                Size was = d.DisplayRectangle.Size;
                var place = new Native.RECT { Left = -9000, Top = -9000, Right = -8000, Bottom = -8000 };
                SendMessage(d.Handle, WM_DPICHANGED, (IntPtr)(192 | 192 << 16), ref place);
                Check.That(d.DisplayRectangle.Width > was.Width * 1.2, "it grows with the scaling");
                CheckLayout(d, "after a change of the scaling");

                // Typed, but the cursor is still in it.
                NumericUpDown number = All(d).OfType<NumericUpDown>().First();
                number.Text = "44";
                typeof(UpDownBase).GetProperty("UserEdit", Hidden).SetValue(number, true, null);
                d.Close();
                Check.Same(44, o.Birds, "a number that was typed just before closing");
            }
        }

        // Birds can sit on it, although it belongs to the program itself.
        static void CountsAsWindow()
        {
            using (var desk = new Desktop())
            using (var other = new Form { FormBorderStyle = FormBorderStyle.FixedSingle, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-9000, -9000) })
            using (var d = new SettingsDialog("test", SystemIcons.Application))
            {
                var none = new HashSet<IntPtr>();
                d.Group("Birds", false);
                d.Toggle(() => "Something", () => true, v => { });
                ShowOffScreen(d, 96);
                other.Show();
                desk.Scan(none, 0);
                Check.That(desk.Apps.Any(w => w.Handle == d.Handle), "the settings window counts");
                Check.That(!desk.Apps.Any(w => w.Handle == other.Handle), "other windows of the program do not");
                Check.That(!desk.Watch.Changed, "nothing new after a look");
                d.Left += 50;
                Check.That(desk.Watch.Changed && desk.Watch.Moved, "it tells when it moves");
                desk.Scan(none, 100);
                IntPtr was = d.Handle;
                d.Close();
                Check.That(desk.Watch.Changed, "it tells when it closes");
                desk.Scan(none, 200);
                Check.That(!desk.Apps.Any(w => w.Handle == was), "it is gone");
            }
        }

        static void ManyKinds()
        {
            Application.EnableVisualStyles();
            foreach (int count in new[] { 0, 1, 24, 25, 100 })
                using (var d = new SettingsDialog("test", SystemIcons.Application))
                {
                    var on = new HashSet<string>();
                    d.Group("Birds", false);
                    d.Choices("Kinds", () => Enumerable.Range(1, count).Select(i => "some-bird-" + i), Kind.TitleOf, on.Contains, n => { if (!on.Remove(n)) on.Add(n); });
                    d.Toggle(() => "Something that is wide enough", () => true, v => { });
                    ShowOffScreen(d, 96);
                    CheckLayout(d, count + " kinds");
                    Panel panel = All(d).OfType<Panel>().FirstOrDefault();
                    Check.Same(count > 24, panel != null && panel.VerticalScroll.Visible, count + " kinds can be scrolled");
                    Check.That(d.Height < 400, count + " kinds make the window " + d.Height + " pixels high");
                    if (count == 0) continue;
                    CheckBox last = All(d).OfType<CheckBox>().Last(c => c.Parent is Panel);
                    d.ActiveControl = last;
                    Check.That(panel.ClientRectangle.Contains(last.Bounds), "the last of " + count + " can be reached");
                    SendMessage(last.Handle, BM_CLICK, IntPtr.Zero, IntPtr.Zero);
                    Check.That(on.Contains("some-bird-" + count), "the last of " + count + " can be ticked");
                }
            Check.Same("Blue Tit, Fairy-wren, Red-rumped Parrot, Barn Owl", string.Join(", ", new[] { "blue-tit", "fairy-wren", "red-rumped-parrot", "barn-owl" }.Select(Kind.TitleOf)), "names of birds");
        }
    }
}
