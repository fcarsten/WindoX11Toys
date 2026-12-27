using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WindoX11Toys.XBirds
{
    /// <summary>The birds on one screen.</summary>
    internal sealed class BirdView : ScreenLayer
    {
        struct Item : IEquatable<Item>
        {
            public Picture Picture;
            public int X, Y;
            public bool Mirror;

            public bool Equals(Item o) { return Picture == o.Picture && X == o.X && Y == o.Y && Mirror == o.Mirror; }
            public override bool Equals(object o) { return o is Item && Equals((Item)o); }
            public override int GetHashCode() { return X * 7919 + Y * 2 + (Mirror ? 1 : 0); }
        }

        readonly int dot;
        List<Item> shown = new List<Item>();

        public BirdView(Rectangle floor, uint dpi, double size, SurfaceMaker make) : base("xbirds", floor, floor, dpi, make)
        {
            dot = DotOf(size, dpi);
            Front.Clear(Front.Area);
            Layer.Present(Front.Area);
        }

        /// <summary>In whole pixels, so that the art stays crisp.</summary>
        public static int DotOf(double size, uint dpi) { return Math.Max(1, (int)Math.Round(2 * size * dpi / 96)); }

        public void Render(World world)
        {
            var now = new List<Item>();
            foreach (Bird b in world.Birds)
            {
                int size = Math.Max(1, (int)Math.Round(dot * b.Near));
                if (b.InFront || b.IsAway) continue;      // see Swoop
                Picture p = b.Kind.ArtAt(size, b.Female).Get(b.Pose);
                if (b.Carries) Add(now, Lure.Get(size, b), b);
                Add(now, p, b);
            }
            // Only what has changed, with all that overlaps it.
            var before = new HashSet<Item>(shown);
            var after = new HashSet<Item>(now);
            List<Rectangle> changed = Patches.Join(shown.Where(i => !after.Contains(i)).Concat(now.Where(i => !before.Contains(i))).Select(AreaOf), Front.Area);
            shown = now;
            if (changed.Count == 0) return;
            foreach (Rectangle r in changed)
            {
                Front.Clear(r);
                foreach (Item i in now) if (AreaOf(i).IntersectsWith(r)) Front.Draw(i.Picture.Sprite, i.X, i.Y, r, i.Mirror);
            }
            Layer.Present(changed);
        }

        void Add(List<Item> to, Picture p, Bird b)
        {
            var item = new Item { Picture = p, Mirror = b.FacesLeft, X = p.LeftOf((int)Math.Round(b.X) - Floor.Left, b.FacesLeft), Y = (int)Math.Round(b.Y) - Floor.Top - p.FeetY };
            if (AreaOf(item).IntersectsWith(Front.Area)) to.Add(item);
        }

        static Rectangle AreaOf(Item i) { return new Rectangle(i.X, i.Y, i.Picture.Sprite.Width, i.Picture.Sprite.Height); }
    }

    internal sealed class Aviary : LayerToy<BirdView>
    {
        readonly Options opt;
        readonly World world = new World(new Random());
        readonly DesktopIcons icons = new DesktopIcons();
        readonly Stopwatch clock = Stopwatch.StartNew();
        List<DesktopIcon> knownIcons;
        Dictionary<IntPtr, Rectangle> bounds = new Dictionary<IntPtr, Rectangle>();      // of the windows with birds
        Dictionary<IntPtr, Rectangle> knownApps;     // null before the first look
        bool populated;
        readonly Swoop swoop;
        double lastLook = -1e9;              // for full-screen programs
        bool busy;
        Theme theme;

        public Aviary(Options opt) : base(opt, 33)
        {
            this.opt = opt;
            UseTheme(opt.Theme);
            swoop = new Swoop((x, y) => (int)Math.Round(world.ScaleAt(x, y) * 2));
        }

        // ---- The theme ----

        public override string Problem
        {
            get { return base.Problem ?? (theme.Problems.Count == 0 ? null : "Theme: " + theme.Problems[0] + (theme.Problems.Count > 1 ? " (and " + (theme.Problems.Count - 1) + " more)" : "")); }
        }

        /// <param name="folder">Null for the European birds, or <see cref="Theme.Australia"/>.</param>
        void UseTheme(string folder)
        {
            opt.Theme = folder;
            theme = new Theme(folder);
            world.Kinds = WantedKinds();
            populated = false;
        }

        // The user wants to see it now, so also what is wrong with it.
        void ShowTheme(string folder)
        {
            UseTheme(folder);
            if (theme.Problems.Count > 0) MessageBox.Show("Some of this theme cannot be used:\n\n" + string.Join("\n", theme.Problems.Take(15)), "xbirds", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        static void AskForFolder(string text, string start, Action<string> use)
        {
            using (var ask = new FolderBrowserDialog { Description = text, SelectedPath = start ?? "", ShowNewFolderButton = true })
                if (ask.ShowDialog() == DialogResult.OK) use(ask.SelectedPath);
        }

        bool FromFolder { get { return opt.Theme != null && opt.Theme != Theme.Australia; } }

        void AddThemes(ToyMenu menu)
        {
            menu.Submenu("Bird them&e",
                Tuple.Create<string, Func<bool>, Action>("&European birds", () => opt.Theme == null, () => ShowTheme(null)),
                Tuple.Create<string, Func<bool>, Action>("&Australian birds", () => opt.Theme == Theme.Australia, () => ShowTheme(Theme.Australia)),
                Tuple.Create<string, Func<bool>, Action>("&From a folder...", () => FromFolder, () => AskForFolder("The folder with the theme", FromFolder ? opt.Theme : null, ShowTheme)),
                Tuple.Create<string, Func<bool>, Action>("&Reload", () => false, () => ShowTheme(opt.Theme)),
                Tuple.Create<string, Func<bool>, Action>("&Save as a theme to change...", () => false, () => AskForFolder("An empty folder for the theme", null, f => Program.Export(f, opt.Theme))));
        }

        public override void Dispose()
        {
            swoop.Dispose();
            base.Dispose();
        }

        protected override BirdView CreateScreen(int index, Rectangle floor, uint dpi, SurfaceMaker make) { return new BirdView(floor, dpi, opt.Size, make); }

        protected override void Update(double passed)
        {
            if (Screens.Count == 0) { swoop.Hide(); return; }
            world.SetFloors(Screens.Select(s => s.Floor).ToList(), Screens.Select(s => BirdView.DotOf(opt.Size, s.Dpi) / 2.0).ToList());
            icons.Refresh(clock.Elapsed.TotalMilliseconds);
            if (knownIcons != icons.Found) FindPlaces();
            if (!populated) { populated = true; world.Restart(opt.Birds); }
            world.MayLeave = !opt.Stay;
            Kind.Dithered = opt.Dither;
            world.Afraid = !opt.NoAlarm;
            world.SwoopsAtPointer = !opt.NoSwoop;
            world.SwoopsAtFlock = !opt.NoFlockSwoop;
            LookAtPointer();
            if (Screens.All(s => s.Covered) && !world.PointerHunt && !world.HawkSent)
            {
                if (!Still) world.WaitHidden(Math.Min(passed, 5));
                swoop.Hide();
                return;
            }
            world.Flock.Size = opt.Flock;
            // It must not hang in front of the windows.
            if (Still || busy) world.CallOffHunt();
            if (!Still) world.Update(Math.Min(passed, 0.1));
            foreach (BirdView s in Screens) if (!s.Covered) s.Render(world);
            swoop.Render(world);
        }

        // Where it is, and whether a swoop at it would disturb anyone.
        void LookAtPointer()
        {
            const int Showing = 1;
            var info = new Native.CURSORINFO { Size = Marshal.SizeOf(typeof(Native.CURSORINFO)) };
            bool known = Native.GetCursorInfo(ref info);
            if (known && !Still) world.Pointer = new Point(info.Position.X, info.Position.Y);
            var input = new Native.LASTINPUTINFO { Size = 8 };
            world.Idle = Native.GetLastInputInfo(ref input) ? unchecked((uint)Environment.TickCount - input.Time) / 1000.0 : 0;
            double now = clock.Elapsed.TotalMilliseconds;
            if (world.Idle < 1.5 && !world.PointerHunt) busy = false;
            else if (now - lastLook > 500) { lastLook = now; busy = FullScreen.BusyScreens().Count > 0; }
            world.Today = DateTime.Today;
            world.MayHunt = known && info.Flags == Showing && !busy && !Still;
        }

        protected override bool Hurries { get { return !Still && (world.Swoops || world.PointerHunt); } }
        protected override bool WorksHidden { get { return world.HawkSent; } }

        const double Room = 50;              // that a bird needs, at 100% scaling

        protected override void Scanned()
        {
            if (Screens.Count == 0) return;
            WindowsMoved();
            FindPlaces();
            if (Desk.Watch.Previewing) return;
            var apps = new Dictionary<IntPtr, Rectangle>();
            foreach (AppWindow w in Desk.Apps) apps[w.Handle] = w.Bounds;
            if (knownApps != null && !Still)
            {
                foreach (KeyValuePair<IntPtr, Rectangle> a in apps) if (!knownApps.ContainsKey(a.Key)) world.WindowAlarm(a.Value);
                foreach (KeyValuePair<IntPtr, Rectangle> a in knownApps) if (!apps.ContainsKey(a.Key)) world.WindowAlarm(a.Value);
            }
            knownApps = apps;
        }

        void FindPlaces()
        {
            world.SetFloors(Screens.Select(s => s.Floor).ToList(), Screens.Select(s => BirdView.DotOf(opt.Size, s.Dpi) / 2.0).ToList());
            knownIcons = icons.Found;
            double size = Room * Screens.Max(s => BirdView.DotOf(opt.Size, s.Dpi) / 2.0);
            List<Ledge> all = Ledge.Find(Desk, knownIcons.ConvertAll(i => i.Picture), size);
            world.SetPlaces(all, Ledge.Open(all, Desk.Covers, size * 0.7, size * 0.8),
                Side.Find(Desk.Apps, Desk.Covers, Desk.Floor, size * 0.7, size * 2.4), Desk.Covers);
        }

        // Keeps the birds on their windows.
        protected override void WindowsMoved()
        {
            var now = new Dictionary<IntPtr, Rectangle>();
            foreach (Bird b in world.Birds)
            {
                Rectangle r, old;
                if (b.Window.ToInt64() <= 0 || now.ContainsKey(b.Window) || !Desktop.TryGetBounds(b.Window, out r)) continue;     // icons have negative numbers
                now.Add(b.Window, r);
                if (!bounds.TryGetValue(b.Window, out old) || old == r) continue;
                world.MoveWindow(b.Window, old, r);
            }
            bounds = now;
        }

        public override string Status { get { return DelayLeft > 0 ? "Starts in " + Math.Ceiling(DelayLeft / 60) + " min" : Paused ? "Paused" : world.Birds.Count(b => !b.IsAway) + " birds"; } }

        static readonly int[] counts = { 6, 15, 30, 60 };
        static readonly string[] countNames = { "&Few", "&Some", "&Many", "&Very many" };

        public override void BuildMenu(ToyMenu menu)
        {
            menu.Toggle("&Pause", () => Paused, on => Paused = on);
            menu.Command("&New birds", () => populated = false);
            menu.Submenu("N&umber of birds", counts.Select((c, i) => Tuple.Create<string, Func<bool>, Action>(countNames[i], () => opt.Birds == c, () => { opt.Birds = c; world.SetCount(c); })).ToArray());
            AddKinds(menu);
            AddThemes(menu);
            menu.Toggle("Dithered s&hading", () => opt.Dither, on => opt.Dither = on);
            menu.Toggle("Birds can &leave", () => !opt.Stay, on => opt.Stay = !on);
            menu.Toggle("&Afraid of mouse and windows", () => !opt.NoAlarm, on => opt.NoAlarm = !on);
            menu.Separator();
            menu.Command("Start a &murmuration", () => world.Flock.Perform());
            menu.Command("Sen&d in the buzzard", () => world.SendHawk());
            menu.Toggle("Buzzard swoops mouse p&ointer", () => !opt.NoSwoop, on => opt.NoSwoop = !on);
            menu.Toggle("Buzzard swoops s&tarlings", () => !opt.NoFlockSwoop, on => opt.NoFlockSwoop = !on);
            NameHunter(menu.Strip);
            menu.Separator();
            AddBehindIcons(menu);
        }

        // The last three entries say which birds the theme has for this. Others that swoop get an entry of their own.
        void NameHunter(ToolStrip strip)
        {
            int last = strip.Items.Count - 1;
            ToolStripItem send = strip.Items[last - 2], pointer = strip.Items[last - 1], flock = strip.Items[last];
            var others = new List<ToolStripItem>();
            ((ContextMenuStrip)strip).Opening += delegate
            {
                foreach (ToolStripItem i in others) i.Dispose();
                others.Clear();
                foreach (Kind k in theme.Kinds.Where(k => k.Swoops))
                {
                    Kind kind = k;
                    var item = new ToolStripMenuItem("Send in the " + kind.Name, null, delegate { world.SendRaider(kind); });
                    others.Add(item);
                    strip.Items.Insert(strip.Items.IndexOf(send) + others.Count, item);
                }
                Kind hunter = theme.Kinds.FirstOrDefault(k => k.Soars), prey = world.Kinds.FirstOrDefault(k => k.Flocks) ?? theme.Kinds.FirstOrDefault(k => k.Flocks);
                string name = hunter == null ? "buzzard" : hunter.Name, start = char.ToUpperInvariant(name[0]) + name.Substring(1) + " swoops ";
                send.Text = "Sen&d in the " + name;
                pointer.Text = others.Count > 0 ? "Birds swoop mouse p&ointer" : start + "mouse p&ointer";
                flock.Text = start + (prey == null ? "s&tarlings" : prey.Name.Insert(1, "&") + "s");
            };
        }

        // Those of the theme, which may have changed since the menu was last open.
        void AddKinds(ToyMenu menu)
        {
            var parent = new ToolStripMenuItem("&Kinds of birds");
            menu.Strip.Items.Add(parent);
            menu.Strip.Opening += delegate
            {
                while (parent.DropDownItems.Count > 0) parent.DropDownItems[0].Dispose();
                foreach (Kind k in theme.Kinds)
                {
                    Kind kind = k;
                    parent.DropDownItems.Add(new ToolStripMenuItem(kind.Name, null, delegate
                    {
                        opt.Switch(kind);
                        world.SetKinds(WantedKinds());
                    }) { Checked = opt.Wants(kind) });
                }
            };
        }

        List<Kind> WantedKinds() { return theme.Kinds.Where(opt.Wants).ToList(); }

        protected override string LogLine { get { return world.Birds.Count + " birds, " + world.Birds.Count(b => b.InAir) + " in the air, " + world.Birds.Count(b => !b.InAir && b.Window != IntPtr.Zero) + " on windows and icons, " + world.Birds.Count(b => b.IsAway) + " fled from the screen, flock " + world.Flock.State + ", hawk " + world.HawkState; } }

        public override Bitmap IconImage() { return Icon(32); }

        /// <summary>A robin, in any size. Small icons only show its head and breast, which fill them.</summary>
        public static Bitmap Icon(int size)
        {
            const int portrait = 16, fine = 12;            // dots of the picture, and pixels per dot to reduce from
            bool small = size <= 48;
            Sprite s = new BirdArt(new Robin(), fine).Get(new Pose(Act.Stand)).Sprite;
            var bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (var bird = new Bitmap(s.Width, s.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                for (int y = 0; y < s.Height; y++)
                    for (int x = 0; x < s.Width; x++) bird.SetPixel(x, y, Color.FromArgb((int)s.Pixels[y * s.Width + x]));
                int dots = small ? portrait : Math.Max(s.Width, s.Height) / fine, side = dots * fine;
                // Dots of whole pixels are crisp.
                int fill = small || size < dots ? size : size / dots * dots;
                if (fill < size * 0.86) fill = size;
                g.InterpolationMode = fill % dots == 0 ? System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor : System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                // The head is at the upper right.
                var part = small ? new Rectangle(s.Width - side, 0, side, side) : new Rectangle((s.Width - side) / 2, (s.Height - side) / 2, side, side);
                g.DrawImage(bird, new Rectangle((size - fill) / 2, (size - fill) / 2, fill, fill), part, GraphicsUnit.Pixel);
            }
            return bmp;
        }
    }
}
