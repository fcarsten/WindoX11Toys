using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace WindoX11Toys.XBirds.Tests
{
    internal enum Screens
    {
        One,
        /// <summary>Side by side, one a little lower.</summary>
        Two,
        /// <summary>Three of different sizes and scaling, one of them upright.</summary>
        Mixed
    }

    /// <summary>Birds on screens and windows that exist only here. The same seed always gives the same birds.</summary>
    internal sealed class SimulatedDesktop
    {
        /// <summary>Added to all seeds, to run the same tests with other birds.</summary>
        public static int OtherSeed = 0;

        /// <summary>What a bird needs above it, in pixels.</summary>
        const int Room = 50;

        public readonly List<Rectangle> Floors;
        /// <summary>By number, and the highest number is in front.</summary>
        public readonly Dictionary<int, Rectangle> Windows = new Dictionary<int, Rectangle>();
        public readonly World World;
        List<Side> sides;

        public SimulatedDesktop(int seed, Screens screens = Screens.One, string theme = null, int birds = 15, bool stay = false)
        {
            var scales = new List<double>();
            if (screens == Screens.Mixed)
            {
                Floors = new List<Rectangle> { new Rectangle(-1440, -300, 1440, 2500), new Rectangle(0, 0, 2560, 1390), new Rectangle(2560, 200, 3840, 2080) };
                scales.AddRange(new[] { 1.5, 1, 2 });
            }
            else
            {
                Floors = new List<Rectangle> { new Rectangle(0, 0, 1920, 1040) };
                if (screens == Screens.Two) Floors.Add(new Rectangle(1920, 200, 1920, 1040));
                scales.AddRange(Floors.Select(f => 1.0));
            }
            World = new World(new Random(seed + OtherSeed * 1000)) { MayLeave = !stay, Kinds = new Theme(theme).Kinds.Where(k => !k.Optional).ToList() };
            World.SetFloors(Floors, scales);
            Look();
            World.Restart(birds);
        }

        public Rectangle Bounds { get { return Floors.Aggregate(Rectangle.Union); } }

        /// <summary>Tells the birds where the windows and icons are now.</summary>
        public void Look()
        {
            List<Rectangle> covers = Windows.OrderByDescending(w => w.Key).Select(w => w.Value).ToList();
            List<Ledge> all = Floors.Select(f => new Ledge { Left = f.Left, Right = f.Right, Y = f.Bottom }).ToList();
            foreach (KeyValuePair<int, Rectangle> w in Windows)
            {
                // Only on screens with room above it, like Ledge.Find.
                Rectangle b = w.Value;
                List<Rectangle> on = Floors.Where(f => b.Top - Room >= f.Top && b.Top <= f.Bottom - Room / 4 && b.Right > f.Left && b.Left < f.Right).ToList();
                if (on.Count > 0) all.Add(new Ledge { Window = (IntPtr)w.Key, Left = Math.Max(on.Min(f => f.Left), b.Left), Right = Math.Min(on.Max(f => f.Right), b.Right), Y = b.Top, Corner = b.Location });
            }
            for (int i = 0; i < 5; i++) all.Add(new Ledge { Window = (IntPtr)(-1 - i), IsIcon = true, Left = 20, Right = 68, Y = 120 + i * 110 });
            List<AppWindow> apps = Windows.OrderByDescending(w => w.Key).Select((w, i) => new AppWindow { Handle = (IntPtr)w.Key, Bounds = w.Value, Level = i }).ToList();
            sides = Side.Find(apps, covers, Floors, 35, 120);
            World.SetPlaces(all, Ledge.Open(all, covers, 35, 40), sides, covers);
        }

        /// <summary>
        /// Whether there is a side of a window under a bird that clings. While it climbs, another window may
        /// just have moved in front of the place where it is.
        /// </summary>
        public bool HasSide(Bird b) { return sides.Any(s => s.Window == b.Window && s.Of == b.Side && Math.Abs(s.X - b.X) < 3 && b.Y >= s.Top - 5 && b.Y <= s.Bottom + 5); }

        public void Run(double seconds, double step = 1 / 30.0) { for (double t = 0; t < seconds; t += step) World.Update(step); }

        public static double Distance(double x0, double y0, double x1, double y1) { return Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0)); }
    }

    /// <summary>Someone who works with the mouse and opens, moves and closes windows.</summary>
    internal sealed class SimulatedUser
    {
        readonly SimulatedDesktop desk;
        readonly Random rnd;
        Point pointer = new Point(900, 500);
        int next = 1;

        public SimulatedUser(SimulatedDesktop desk, int seed)
        {
            this.desk = desk;
            rnd = new Random(seed + SimulatedDesktop.OtherSeed * 1000);
        }

        Rectangle SomeWindow()
        {
            Rectangle b = desk.Bounds;
            return new Rectangle(rnd.Next(b.Left, b.Right - 500), rnd.Next(80, 600), rnd.Next(300, 1300), rnd.Next(200, 800));
        }

        public void Work(double seconds)
        {
            Rectangle b = desk.Bounds;
            if (rnd.NextDouble() < 0.02) pointer = new Point(rnd.Next(b.Left, b.Right), rnd.Next(b.Top, b.Bottom));
            else if (rnd.NextDouble() < 0.3) pointer.Offset(rnd.Next(-60, 61), rnd.Next(-60, 61));
            desk.World.Pointer = pointer;
            if (rnd.NextDouble() < seconds / 40)
            {
                Rectangle changed;
                if (desk.Windows.Count == 0 || (desk.Windows.Count < 5 && rnd.Next(2) == 0)) desk.Windows[next++] = changed = SomeWindow();
                else
                {
                    int old = desk.Windows.Keys.ElementAt(rnd.Next(desk.Windows.Count));
                    changed = desk.Windows[old];
                    desk.Windows.Remove(old);
                }
                desk.Look();
                desk.World.WindowAlarm(changed);
            }
            if (desk.Windows.Count == 0 || rnd.NextDouble() >= seconds / 30) return;
            int moved = desk.Windows.Keys.ElementAt(rnd.Next(desk.Windows.Count));
            Rectangle was = desk.Windows[moved], now = was;
            now.Offset(rnd.Next(-60, 61), rnd.Next(-20, 21));
            if (now.Left < b.Left || now.Right > b.Right || now.Top < 60 || now.Top > 900) return;
            desk.Windows[moved] = now;
            desk.World.MoveWindow((IntPtr)moved, was, now);
            desk.Look();
        }
    }
}
