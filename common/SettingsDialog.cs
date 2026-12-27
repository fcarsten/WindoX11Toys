using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WindoX11Toys
{
    /// <summary>
    /// A window for the settings of a toy. Every change is in force at once, so there is no OK or Cancel.
    /// It is built from groups in two columns, and built again if the scaling of its screen or the
    /// texts change, because Windows Forms does not do that by itself for programs without a config file.
    /// </summary>
    internal sealed class SettingsDialog : Form
    {
        const int WM_DPICHANGED = 0x2E0, MostRows = 8;

        sealed class Section
        {
            public string Title;
            public bool Right;
            public readonly List<Action<GroupBox>> Items = new List<Action<GroupBox>>();
        }

        readonly List<Section> sections = new List<Section>();
        readonly List<Func<string>> texts = new List<Func<string>>();       // that can change while it is open
        readonly List<Action> refresh = new List<Action>(), slowRefresh = new List<Action>();
        readonly List<NumericUpDown> numbers = new List<NumericUpDown>();
        readonly Timer timer = new Timer { Interval = 500 };
        int dpi = 96, y;
        string shownTexts;
        bool filling;

        public SettingsDialog(string title, Icon icon)
        {
            Text = title;
            Icon = icon;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.Manual;
            timer.Tick += delegate { Follow(); };
        }

        // ---- What is in it ----

        /// <summary>Begins a group. What is added next goes into it.</summary>
        /// <param name="right">In the right column.</param>
        public void Group(string title, bool right) { sections.Add(new Section { Title = title, Right = right }); }

        void Add(Action<GroupBox> item) { sections[sections.Count - 1].Items.Add(item); }

        /// <param name="note">Shown below while it is not null.</param>
        /// <param name="slow">To look at the value only when the window comes to the front.</param>
        public void Toggle(Func<string> text, Func<bool> get, Action<bool> set, Func<string> note = null, bool slow = false)
        {
            texts.Add(text);
            if (note != null) texts.Add(note);
            Add(box =>
            {
                CheckBox c = NewCheckBox(text());
                c.Location = new Point(Scaled(12), y);
                box.Controls.Add(c);
                y = c.Bottom + Scaled(3);
                Action show = delegate { c.Checked = get(); };
                (slow ? slowRefresh : refresh).Add(show);
                c.Click += delegate { set(c.Checked); show(); };
                string more = note == null ? null : note();
                if (more == null) return;
                var l = new Label { Text = more, UseMnemonic = false, AutoSize = true, MaximumSize = new Size(Scaled(260), 0), ForeColor = SystemColors.GrayText, Location = new Point(Scaled(28), y) };
                box.Controls.Add(l);
                y = l.Bottom + Scaled(5);
            });
        }

        /// <summary>A whole number.</summary>
        public void Number(string text, string unit, int min, int max, int step, Func<int> get, Action<int> set)
        {
            Add(box =>
            {
                var l = new Label { Text = text, AutoSize = true };
                var n = new NumericUpDown { Minimum = min, Maximum = max, Increment = step, Width = Scaled(58), TextAlign = HorizontalAlignment.Right, AccessibleName = text, Tag = l };
                var u = new Label { Text = unit, AutoSize = true, Tag = n };
                box.Controls.AddRange(new Control[] { l, n, u });
                n.Top = y;
                l.Location = new Point(Scaled(12), y + (n.Height - l.Height) / 2);
                u.Top = l.Top;
                y = n.Bottom + Scaled(6);
                numbers.Add(n);
                refresh.Add(delegate { if (!n.ContainsFocus) n.Value = Math.Max(min, Math.Min(max, get())); });
                n.ValueChanged += delegate { if (!filling) set((int)n.Value); };
            });
        }

        /// <summary>Several things that can be ticked, in three columns. Many of them can be scrolled.</summary>
        /// <param name="label">What to show for a name.</param>
        public void Choices(string title, Func<IEnumerable<string>> names, Func<string, string> label, Func<string, bool> get, Action<string> change)
        {
            texts.Add(() => string.Join("\n", names()));
            Add(box =>
            {
                var l = new Label { Text = title, AutoSize = true, Location = new Point(Scaled(12), y + Scaled(4)) };
                box.Controls.Add(l);
                y = l.Bottom + Scaled(3);
                List<string> known = names().ToList();
                List<CheckBox> all = known.Select(n => NewCheckBox(label(n))).ToList();
                if (all.Count == 0) return;
                int rows = (all.Count + 2) / 3, wide = all.Max(c => c.Width) + Scaled(6), high = all[0].Height + Scaled(2);
                var panel = new Panel { Location = new Point(Scaled(12), y), AutoScroll = rows > MostRows };
                panel.Size = new Size((all.Count + rows - 1) / rows * wide + (rows > MostRows ? SystemInformation.VerticalScrollBarWidth * 2 : 0), Math.Min(rows, MostRows) * high);
                for (int i = 0; i < all.Count; i++)
                {
                    CheckBox c = all[i];
                    string name = known[i];
                    c.Location = new Point(i / rows * wide, i % rows * high);
                    refresh.Add(delegate { c.Checked = get(name); });
                    c.Click += delegate { if (c.Checked != get(name)) change(name); };
                }
                panel.Controls.AddRange(all.ToArray());
                box.Controls.Add(panel);
                y = panel.Bottom + Scaled(4);
            });
        }

        // Windows draws these itself, sharp at any scaling.
        CheckBox NewCheckBox(string text)
        {
            int width = TextRenderer.MeasureText(text, Font, Size.Empty, TextFormatFlags.NoPrefix).Width;
            return new CheckBox { Text = text, UseMnemonic = false, FlatStyle = FlatStyle.System, Size = new Size(width + Scaled(20), Math.Max(Font.Height, Scaled(17)) + Scaled(2)) };
        }

        // ---- Building it ----

        int Scaled(int pixels) { return (int)Math.Round(pixels * dpi / 96.0); }

        /// <summary>Shows it in the middle of the screen with this place.</summary>
        public void Open(Point near)
        {
            Rectangle area = Screen.FromPoint(near).WorkingArea;
            Location = new Point(area.Left + area.Width / 3, area.Top + area.Height / 3);       // so that it is made with the right scaling
            CreateHandle();
            Build((int)Native.DpiAt(near.X, near.Y));
            Location = new Point(area.Left + Math.Max(0, area.Width - Width) / 2, area.Top + Math.Max(0, area.Height - Height) / 2);
            Show();
            Activate();
            timer.Start();
        }

        /// <param name="most">The room for it, or empty for that on its screen. If it needs more, it can be scrolled.</param>
        public void Build(int newDpi, Size most = new Size())
        {
            Point scrolled = AutoScrollPosition;
            AutoScrollPosition = Point.Empty;
            AutoScroll = false;
            string focused = ActiveControl == null ? null : ActiveControl.Name;
            SuspendLayout();
            while (Controls.Count > 0) Controls[0].Dispose();
            refresh.Clear();
            slowRefresh.Clear();
            numbers.Clear();
            if (shownTexts == null || dpi != newDpi)
            {
                Font message = SystemFonts.MessageBoxFont;
                Font = new Font(message.FontFamily, message.SizeInPoints * newDpi / 72, GraphicsUnit.Pixel);
            }
            dpi = newDpi;
            shownTexts = AllTexts();

            var boxes = new List<GroupBox>();
            foreach (Section s in sections)
            {
                var box = new GroupBox { Text = s.Title };
                Controls.Add(box);
                boxes.Add(box);
                y = Font.Height + Scaled(8);
                foreach (var item in s.Items) item(box);
                AlignNumbers(box);
                box.Size = new Size(box.Controls.Cast<Control>().Max(c => c.Right) + Scaled(12), y + Scaled(6));
            }
            int gap = Scaled(10), left = gap, bottom = 0;
            foreach (bool right in new[] { false, true })
            {
                List<GroupBox> column = boxes.Where((b, i) => sections[i].Right == right).ToList();
                if (column.Count == 0) continue;
                int top = gap, width = column.Max(b => b.Width);
                foreach (GroupBox b in column)
                {
                    b.SetBounds(left, top, width, b.Height);
                    top = b.Bottom + gap;
                }
                bottom = Math.Max(bottom, top);
                left += width + gap;
            }
            var close = new Button { Text = "Close", FlatStyle = FlatStyle.System, Size = new Size(Scaled(80), Font.Height + Scaled(10)) };
            close.Location = new Point(left - gap - close.Width, bottom);
            close.Click += delegate { Close(); };
            Controls.Add(close);
            int number = 0;
            NameAll(this, ref number);
            ResumeLayout();
            Fill(true);
            // Not with ClientSize alone: it takes the borders for those of another scaling.
            var wanted = new Size(left, close.Bottom + gap);
            ClientSize = wanted;
            FitInto(most.IsEmpty ? Screen.FromControl(this).WorkingArea.Size : most, wanted, Size - ClientSize);
            // It is given as a negative place, but set as a positive one.
            if (AutoScroll) AutoScrollPosition = new Point(-scrolled.X, -scrolled.Y);
            Control[] same = string.IsNullOrEmpty(focused) ? new Control[0] : Controls.Find(focused, true);
            if (same.Length > 0) ActiveControl = same[0];
        }

        // A small screen with a high scaling may not have room for everything.
        void FitInto(Size most, Size wanted, Size border)
        {
            Size room = most - border, view = wanted;
            bool high = wanted.Height > room.Height, wide = wanted.Width + (high ? SystemInformation.VerticalScrollBarWidth : 0) > room.Width;
            if (wide && wanted.Height + SystemInformation.HorizontalScrollBarHeight > room.Height) high = true;
            if (high) view.Width += SystemInformation.VerticalScrollBarWidth;
            if (wide) view.Height += SystemInformation.HorizontalScrollBarHeight;
            Size = new Size(Math.Min(view.Width, room.Width), Math.Min(view.Height, room.Height)) + border;
            AutoScrollMinSize = high || wide ? wanted : Size.Empty;
            AutoScroll = high || wide;
        }

        // Below each other, after the longest text.
        void AlignNumbers(GroupBox box)
        {
            List<NumericUpDown> all = box.Controls.OfType<NumericUpDown>().ToList();
            if (all.Count == 0) return;
            int x = all.Max(n => ((Control)n.Tag).Right) + Scaled(8);
            foreach (NumericUpDown n in all) n.Left = x;
            foreach (Label u in box.Controls.OfType<Label>().Where(l => l.Tag is NumericUpDown)) u.Left = x + all[0].Width + Scaled(3);
        }

        // So that the same one has the focus after building it again.
        static void NameAll(Control parent, ref int number)
        {
            foreach (Control c in parent.Controls)
            {
                c.Name = "c" + number++;
                if (!(c is NumericUpDown)) NameAll(c, ref number);
            }
        }

        string AllTexts() { return string.Join("\n", texts.Select(t => t() ?? "")); }

        void Fill(bool slow)
        {
            filling = true;
            foreach (Action a in refresh.ToArray()) a();
            if (slow) foreach (Action a in slowRefresh.ToArray()) a();
            filling = false;
        }

        // The menu can change things as well.
        void Follow() { if (AllTexts() != shownTexts) Build(dpi); else Fill(false); }

        protected override void OnActivated(EventArgs e) { base.OnActivated(e); Fill(true); }

        protected override bool ProcessCmdKey(ref Message m, Keys key)
        {
            if (key != Keys.Escape) return base.ProcessCmdKey(ref m, key);
            Close();
            return true;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Asking for the value takes over what has been typed.
            foreach (NumericUpDown n in numbers) { decimal typed = n.Value; }
            base.OnFormClosing(e);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg != WM_DPICHANGED || shownTexts == null) return;
            var place = (Native.RECT)Marshal.PtrToStructure(m.LParam, typeof(Native.RECT));
            Location = new Point(place.Left, place.Top);
            Build((int)((long)m.WParam & 0xFFFF));
        }

        protected override void Dispose(bool all)
        {
            if (all) timer.Dispose();
            base.Dispose(all);
        }
    }
}
