using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace WindoX11Toys.XBirds.Tests
{
    /// <summary>Birds that swoop at the mouse pointer. This is the only time that anything is in front of the windows.</summary>
    internal static class SwoopTests
    {
        const int Rounds = 60;
        const double Step = 0.0155;

        enum Layout { NoWindow, OneWindow, AllCovered, Gaps }

        public static void AddTo(IDictionary<string, Action> tests)
        {
            tests.Add("swoop-buzzard", () => Swoop(1, null, "buzzard", Screens.Two));
            tests.Add("swoop-eagle", () => Swoop(4, Theme.Australia, "eagle", Screens.One));
            tests.Add("swoop-magpie", () => Swoop(1, Theme.Australia, "magpie", Screens.One));
            tests.Add("swoop-kookaburra", () => Swoop(2, Theme.Australia, "kookaburra", Screens.Two));
            tests.Add("swoop-scaling", () => Swoop(3, Theme.Australia, "kookaburra", Screens.Mixed));
            tests.Add("seasons", Seasons);
            tests.Add("hunt-flock", HuntFlock);
        }

        static Rectangle[] WindowsFor(Layout layout, SimulatedDesktop desk)
        {
            switch (layout)
            {
                case Layout.OneWindow: return new[] { new Rectangle(200, 300, 900, 600) };
                case Layout.AllCovered: return desk.Floors.ToArray();
                case Layout.Gaps: return new[] { new Rectangle(100, 80, 1100, 900), new Rectangle(1250, 400, 600, 500) };
                default: return new Rectangle[0];
            }
        }

        static void Swoop(int seed, string theme, string name, Screens screens)
        {
            var rnd = new Random(seed);
            int strikes = 0, pulledUp = 0;
            double longest = 0, inFront = 0;
            for (int round = 0; round < Rounds; round++)
            {
                string where = "round " + round + ": ";
                var layout = (Layout)(round % 4);
                // Sometimes the mouse is used in the middle of it, or a program goes to full screen.
                bool userMoves = round % 3 == 1, calledOff = round % 12 == 5, wasCalledOff = false, moved = false, struck = false, ended = false;
                var desk = new SimulatedDesktop(seed * 100 + round, screens, theme, 14, round % 3 == 0);
                World world = desk.World;
                Kind kind = world.Kinds.First(k => k.Name == name);
                Prize prize = kind.Takes;
                world.Flock.Size = !kind.Soars && round % 7 == 0 ? 40 : 0;
                int number = 1;
                foreach (Rectangle r in WindowsFor(layout, desk)) desk.Windows[number++] = r;
                desk.Look();
                Rectangle floor = desk.Floors[rnd.Next(desk.Floors.Count)];
                var at = new Point(rnd.Next(floor.Left + 5, floor.Right - 5), round % 5 == 0 ? floor.Top + rnd.Next(5, 180) : rnd.Next(floor.Top + 200, floor.Bottom));
                world.Pointer = at;
                world.Idle = 100;
                world.SwoopsAtPointer = false;
                desk.Run(43);
                if (kind.Soars) { world.SwoopsAtPointer = true; world.SendHawk(); } else world.SendRaider(kind);
                world.MayHunt = true;

                Bird bird = null;
                double time = 0, front = 0, x = 0, y = 0;
                bool wasInFront = false, wasAway = true;
                while (time < 130 && !ended)
                {
                    world.Update(Step);
                    time += Step;
                    if (bird == null)
                    {
                        bird = world.Birds.FirstOrDefault(b => b.Hunter != null && b.Kind == kind && !b.Departing);
                        if (bird == null) continue;
                        x = bird.X;
                        y = bird.Y;
                    }
                    string state = bird.Hunter == null ? "free" : bird.IsAway ? "away" : bird.InAir ? bird.Hunter.State : "perched";
                    bool dives = state.StartsWith("dive"), hovers = state.StartsWith("hover");
                    double scale = world.ScaleAt(bird.X, bird.Y);
                    if (!bird.IsAway && !wasAway) Check.That(SimulatedDesktop.Distance(x, y, bird.X, bird.Y) / scale < 20, where + "it jumps while in state " + state);
                    x = bird.X;
                    y = bird.Y;
                    wasAway = bird.IsAway;
                    if (bird.InFront != wasInFront && !bird.IsAway && !wasCalledOff)
                        Check.That(world.IsOpen(x, y, 100 * scale) || world.IsOutside(x, y, 100 * scale), where + "it appears or disappears in front of a window");
                    wasInFront = bird.InFront;
                    if (bird.InFront) front += Step;
                    if (dives && userMoves && !moved && rnd.NextDouble() < 0.03)
                    {
                        moved = true;
                        world.Idle = 0;
                        world.Pointer = new Point(at.X + 30, at.Y);
                    }
                    if (calledOff && !wasCalledOff && time > 1 && (dives || hovers || rnd.NextDouble() < 0.002))
                    {
                        wasCalledOff = true;
                        world.CallOffHunt();
                        world.MayHunt = false;
                        Check.That(!world.Birds.Any(b => b.InFront), where + "it is still in front after it was called off");
                    }
                    if (state.StartsWith("strike") && !struck)
                    {
                        struck = true;
                        int side = bird.X < world.Pointer.X ? 1 : -1;
                        double off = SimulatedDesktop.Distance(bird.X + side * kind.GrabX * scale, bird.Y + kind.GrabY * scale, world.Pointer.X, world.Pointer.Y);
                        Check.That(off < 2 * scale, where + "it misses the pointer by " + (int)off + " pixels");
                        Check.That(!moved, where + "it strikes although the mouse was used");
                    }
                    if (struck && state.StartsWith("leave")) Check.Same(prize != Prize.Nothing, bird.Carries, where + "carries something off");
                    ended = bird.Hunter == null || ((bird.IsAway || bird.Gone) && time > 3 && (struck || moved || wasCalledOff)) || ((moved || wasCalledOff) && !bird.InFront && time > 3 && state == "circle");
                }
                Check.That(bird != null, where + "no bird came");
                if (bird == null) continue;
                // A bird of prey that was called off just goes on with its life.
                Check.That(ended || (kind.Soars && wasCalledOff), where + "it does not come to an end");
                Check.That(struck || moved || wasCalledOff, where + "it never swoops");
                if (struck) strikes++; else if (moved) pulledUp++;
                longest = Math.Max(longest, time);
                inFront = Math.Max(inFront, front);
                if (kind.Soars) continue;
                world.MayHunt = false;
                for (int i = 0; i < 30 * 110 && !(bird.Gone || bird.Departing || bird.Settled); i++) world.Update(1 / 30.0);
                Check.That(bird.Gone || bird.Departing || bird.Settled, where + "it does not go back to its life");
            }
            Check.That(strikes > Rounds / 3 && pulledUp > 5, "strikes and pulling up should both happen, not " + strikes + " and " + pulledUp + " times");
            Check.That(inFront < 40, "in front of the windows for " + (int)inFront + " s");
            Check.Note(string.Format("{0} strikes, pulled up {1} times, longest {2:0} s, in front for at most {3:0} s", strikes, pulledUp, longest, inFront));
        }

        // How often they come on their own in 8 hours while nobody uses the mouse.
        static void Seasons()
        {
            foreach (int month in new[] { 4, 10 })
            {
                var desk = new SimulatedDesktop(1, Screens.One, Theme.Australia);
                World world = desk.World;
                world.Pointer = new Point(900, 500);
                world.MayHunt = true;
                world.Idle = 100;
                world.Today = new DateTime(2026, month, 1);
                var swoops = new Dictionary<string, int> { { "eagle", 0 }, { "magpie", 0 }, { "kookaburra", 0 } };
                Bird last = null;
                for (int i = 0; i < 20 * 3600 * 8; i++)
                {
                    world.Update(0.05);
                    Bird b = world.Birds.FirstOrDefault(q => q.InFront);
                    if (b != null && b != last) { Check.That(swoops.ContainsKey(b.Kind.Name), "a " + b.Kind.Name + " swoops"); swoops[b.Kind.Name]++; }
                    last = b;
                }
                Check.That(swoops["eagle"] > 0 && swoops["kookaburra"] > 0, "eagles and kookaburras should swoop in month " + month);
                Check.Same(month == 10, swoops["magpie"] > 0, "magpies swoop in month " + month);
                Check.That(swoops.Values.Sum() < 120, "too often: " + swoops.Values.Sum() + " times in 8 hours");
                Check.Note("month " + month + ": " + string.Join(", ", swoops.Select(s => s.Key + " " + s.Value)));
            }
        }

        // The flock gets away, and the bird of prey keeps out of the way of the windows.
        static void HuntFlock()
        {
            int dives = 0;
            double diving = 0, close = 0;
            for (int seed = 1; seed <= 3; seed++)
            {
                var desk = new SimulatedDesktop(seed, Screens.One, null, 12);
                World world = desk.World;
                desk.Windows[1] = new Rectangle(300, 700, 900, 300);
                desk.Look();
                world.Flock.Size = 40;
                world.SendHawk();
                world.CallOffHunt();
                bool was = false;
                for (int i = 0; i < 60000; i++)
                {
                    if (i % 6000 == 0) world.Flock.Perform();
                    if (i % 300 == 0) desk.Look();
                    world.Update(Step);
                    Bird hawk = world.Birds.FirstOrDefault(b => b.Kind.Soars && !b.IsAway);
                    bool now = hawk != null && hawk.InAir && hawk.Hunter.State.StartsWith("dive");
                    if (now && !was) dives++;
                    was = now;
                    Check.That(!world.Birds.Any(b => b.InFront), "it is in front of the windows without a pointer to swoop at");
                    if (!now) continue;
                    // One may pass in front of it or behind it for a moment.
                    diving += Step;
                    if (world.Birds.Any(b => b.Flocking && SimulatedDesktop.Distance(b.X, b.Y, hawk.X, hawk.Y) < 20)) close += Step;
                }
            }
            Check.That(dives > 0, "it should dive at the flock");
            Check.That(close < 0.1 * diving, string.Format("birds are close to it for {0:0.0} of {1:0.0} s, so it seems to catch some", close, diving));
            Check.Note(string.Format("{0} dives in {1:0.0} s, with a bird close to it for {2:0.00} s", dives, diving, close));
        }
    }
}
