using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;

namespace WindoX11Toys.XBirds
{
    /// <summary>The birds on one screen.</summary>
    internal sealed class BirdView : ScreenLayer
    {
        struct Item { public Picture Picture; public int X, Y; public bool Mirror; }

        readonly Dictionary<Tuple<Kind, int>, BirdArt> art = new Dictionary<Tuple<Kind, int>, BirdArt>();      // by size, too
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
                BirdArt a;
                int size = Math.Max(1, (int)Math.Round(dot * b.Near));
                Tuple<Kind, int> key = Tuple.Create(b.Kind, size);
                if (!art.TryGetValue(key, out a)) art.Add(key, a = new BirdArt(b.Kind.Figure(), size));
                Picture p = a.Get(b.Pose);
                var item = new Item { Picture = p, Mirror = b.FacesLeft, Y = (int)Math.Round(b.Y) - Floor.Top - p.FeetY };
                item.X = (int)Math.Round(b.X) - Floor.Left - (b.FacesLeft ? p.Sprite.Width - p.FeetX : p.FeetX);
                if (new Rectangle(item.X, item.Y, p.Sprite.Width, p.Sprite.Height).IntersectsWith(Front.Area)) now.Add(item);
            }
            bool same = now.Count == shown.Count;
            for (int i = 0; same && i < now.Count; i++)
                same = now[i].Picture == shown[i].Picture && now[i].X == shown[i].X && now[i].Y == shown[i].Y && now[i].Mirror == shown[i].Mirror;
            if (same) return;
            Rectangle changed = Rectangle.Empty;
            foreach (Item i in shown) { Front.Clear(AreaOf(i)); changed = Join(changed, AreaOf(i)); }
            foreach (Item i in now) { Front.Draw(i.Picture.Sprite, i.X, i.Y, Front.Area, i.Mirror); changed = Join(changed, AreaOf(i)); }
            shown = now;
            changed.Intersect(Front.Area);
            Layer.Present(changed);
        }

        static Rectangle AreaOf(Item i) { return new Rectangle(i.X, i.Y, i.Picture.Sprite.Width, i.Picture.Sprite.Height); }
        static Rectangle Join(Rectangle a, Rectangle b) { return a.IsEmpty ? b : Rectangle.Union(a, b); }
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

        public Aviary(Options opt) : base(opt, 33) { this.opt = opt; }

        protected override BirdView CreateScreen(int index, Rectangle floor, uint dpi, SurfaceMaker make) { return new BirdView(floor, dpi, opt.Size, make); }

        protected override void Update(double passed)
        {
            if (Screens.Count == 0) return;
            world.SetFloors(Screens.Select(s => s.Floor).ToList(), Screens.Select(s => BirdView.DotOf(opt.Size, s.Dpi) / 2.0).ToList());
            icons.Refresh(clock.Elapsed.TotalMilliseconds);
            if (knownIcons != icons.Found) FindPlaces();
            if (!populated) { populated = true; world.Restart(opt.Birds); }
            if (Screens.All(s => s.Covered)) return;
            world.MayLeave = !opt.Stay;
            world.Flock.Size = opt.Flock;
            if (!Still)
            {
                Native.POINT p;
                if (Native.GetCursorPos(out p)) world.Pointer = new Point(p.X, p.Y);
                world.Update(Math.Min(passed, 0.1));
            }
            foreach (BirdView s in Screens) if (!s.Covered) s.Render(world);
        }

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

        public override void BuildMenu(ToyMenu menu)
        {
            menu.Toggle("&Pause", () => Paused, on => Paused = on);
            menu.Command("&New birds", () => populated = false);
            menu.Command("Start a &murmuration", () => world.Flock.Perform());
            menu.Toggle("Birds can &leave", () => !opt.Stay, on => opt.Stay = !on);
            AddBehindIcons(menu);
        }

        protected override string LogLine { get { return world.Birds.Count + " birds, " + world.Birds.Count(b => b.InAir) + " in the air, " + world.Birds.Count(b => !b.InAir && b.Window != IntPtr.Zero) + " on windows and icons, " + world.Birds.Count(b => b.IsAway) + " fled from the screen, flock " + world.Flock.State; } }

        public override Bitmap IconImage()
        {
            Sprite s = new BirdArt(new Robin(), 1).Get(new Pose(Act.Stand)).Sprite;
            var bmp = new Bitmap(32, 32, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            for (int y = 0; y < s.Height; y++)
                for (int x = 0; x < s.Width; x++)
                {
                    int tx = x + (32 - s.Width) / 2, ty = y + (32 - s.Height) / 2;
                    if (tx >= 0 && ty >= 0 && tx < 32 && ty < 32) bmp.SetPixel(tx, ty, Color.FromArgb((int)s.Pixels[y * s.Width + x]));
                }
            return bmp;
        }
    }
}
