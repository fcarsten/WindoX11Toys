using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace WindoX11Toys.XBirds.Tests
{
    /// <summary>What birds do over hours: coming and going, sitting, climbing, and the large flock.</summary>
    internal static class LifeTests
    {
        const double Step = 0.1;

        public static void AddTo(IDictionary<string, Action> tests)
        {
            foreach (string t in new[] { Theme.Europe, Theme.Australia })
            {
                string theme = t == Theme.Europe ? null : t;
                tests.Add("life-" + t, () => Live(1, Screens.Two, theme, 15, false));
                tests.Add("life-stay-" + t, () => Live(2, Screens.One, theme, 15, true));
                tests.Add("life-many-" + t, () => Live(3, Screens.Mixed, theme, 60, false));
                tests.Add("climb-" + t, () => Climb(42, theme));
                tests.Add("menu-" + t, () => { ChangeEverything(1, Screens.Two, theme); ChangeEverything(2, Screens.One, theme); });
                tests.Add("flock-" + t, () => { Fly(1, theme); Fly(3, theme); });
            }
            tests.Add("mix", MixOfFemales);
            tests.Add("numbers", Numbers);
        }

        static bool IsBroken(Bird b) { return double.IsNaN(b.X + b.Y) || double.IsInfinity(b.X + b.Y); }

        // Six hours: three with someone at the PC, then three with nobody.
        static void Live(int seed, Screens screens, string theme, int wanted, bool stay)
        {
            var desk = new SimulatedDesktop(seed, screens, theme, wanted, stay);
            var user = new SimulatedUser(desk, seed + 100);
            World world = desk.World;
            var restless = new Dictionary<Bird, double>();
            var seenKinds = new HashSet<string>();
            var noHold = new Dictionary<Bird, double>();
            // Birds may take a way below or above a screen that is smaller than its neighbours, and
            // some leave the flock while they are still on their way to it from far outside.
            Rectangle near = Rectangle.Inflate(desk.Bounds, 1500, 700);
            int least = int.MaxValue, most = 0, looks = 0;
            double sum = 0, fullAfter = -1;
            world.MayHunt = true;
            for (int i = 0; i < 6 * 3600 / Step; i++)
            {
                double time = i * Step;
                bool work = time < 3 * 3600;
                if (work) user.Work(Step);
                if (i % 50 == 0) desk.Look();
                world.Idle = work ? 0 : 1000;
                world.Update(Step);
                int here = world.Birds.Count(b => !b.Departing && !b.OfFlock);
                if (fullAfter < 0 && here >= wanted) fullAfter = time;
                if (fullAfter < 0 || i % 10 != 0) continue;
                looks++;
                sum += here;
                least = Math.Min(least, here);
                most = Math.Max(most, here);
                foreach (Bird b in world.Birds)
                {
                    seenKinds.Add(b.Kind.Name);
                    Check.That(!IsBroken(b), b.Kind.Name + " is nowhere");
                    Check.That(b.Kind.Soars || b.OfFlock || near.Contains((int)b.X, (int)b.Y), b.Kind.Name + " is lost far outside, at " + (int)b.X + "," + (int)b.Y);
                    // While it climbs, another window may have moved in front of its way. It notices when it next looks at them.
                    double lost;
                    noHold.TryGetValue(b, out lost);
                    noHold[b] = !b.Settled || b.Side == 0 || desk.HasSide(b) ? 0 : lost + 10 * Step;
                    Check.That(noHold[b] < 50 * Step + 1, b.Kind.Name + " clings to a window that is not there");
                    bool flies = (b.InAir && !b.Kind.Soars && !b.Flocking) || (world.IsOutside(b.X, b.Y, 30) && !b.OfFlock);
                    double since;
                    if (!flies) restless.Remove(b);
                    else restless[b] = since = (restless.TryGetValue(b, out since) ? since : 0) + 10 * Step;
                    if (flies) Check.That(restless[b] < 120, b.Kind.Name + " finds no place to land for two minutes");
                }
                Check.That(world.Birds.Count(b => b.Kind.Soars) <= 1, "more than one bird of prey");
                foreach (Bird gone in restless.Keys.Where(b => !world.Birds.Contains(b)).ToList()) restless.Remove(gone);
                foreach (Bird gone in noHold.Keys.Where(b => !world.Birds.Contains(b)).ToList()) noHold.Remove(gone);
            }
            Check.That(fullAfter >= 0 && fullAfter < 120, "the birds should all be there within two minutes, not after " + fullAfter + " s");
            // Without coming and going there are more for a while, because groups are not split.
            Check.That(least >= Math.Ceiling(wanted / 3.0) && most <= wanted * 1.5, "between a third and one and a half times of " + wanted + " birds, not " + least + " to " + most);
            if (!stay) foreach (Kind k in world.Kinds) Check.That(seenKinds.Contains(k.Name), "no " + k.Name + " came in six hours");
            Check.Note(string.Format("all there after {0:0} s, then {1} to {2} birds, {3:0.0} on average", fullAfter, least, most, sum / looks));
        }

        static void Climb(int seed, string theme)
        {
            var desk = new SimulatedDesktop(seed, Screens.One, theme, 14, true);
            desk.Windows[1] = new Rectangle(500, 300, 700, 500);
            desk.Look();
            desk.World.Flock.Size = 0;
            // One of its kind is there all the time.
            desk.World.Kinds = desk.World.Kinds.Where(k => k.Clings).ToList();
            desk.World.Restart(3);
            int left = 0, right = 0;
            HashSet<Bird> clung = new HashSet<Bird>(), inside = new HashSet<Bird>();
            int fromInside = 0;
            for (int i = 0; i < 40000; i++)
            {
                desk.World.Update(1 / 30.0);
                foreach (Bird b in desk.World.Birds)
                {
                    bool on = b.Side != 0 && !b.InAir && b.Settled;
                    if (on && clung.Add(b)) { if (b.Side < 0) left++; else right++; }
                    if (!on) clung.Remove(b);
                    bool lands = b.InAir && b.Side != 0 && Math.Abs(b.X - b.PlaceX) < 60 && Math.Abs(b.Y - b.PlaceY) < 25;
                    if (!lands || (b.X - b.PlaceX) * b.Side >= -12) inside.Remove(b); else if (inside.Add(b)) fromInside++;
                }
            }
            Check.That(left > 0 && right > 0, "birds should land on both sides, not " + left + " times left and " + right + " times right");
            // It can happen to one that was on the ground behind the window.
            Check.That(fromInside * 10 <= left + right, fromInside + " of " + (left + right) + " landings on a side came from behind the window");
            Check.Note("landed " + left + " times on the left and " + right + " times on the right");
        }

        // Whatever is in the menu and the settings, at any moment.
        static void ChangeEverything(int seed, Screens screens, string theme)
        {
            const double Fast = 1 / 20.0;
            var rnd = new Random(seed);
            var desk = new SimulatedDesktop(seed, screens, theme, 15, seed % 2 == 0);
            World world = desk.World;
            List<Kind> all = world.Kinds;
            var inSight = new Dictionary<Bird, bool>();
            for (int i = 0; i < 20 * 3000; i++)
            {
                if (i % 100 == 0) desk.Look();
                if (rnd.Next(260) == 0)
                    switch (rnd.Next(9))
                    {
                        case 0: case 1: case 2: world.Flock.Perform(); break;
                        case 3: world.SetKinds(all.Where(k => rnd.Next(4) > 0).ToList()); break;
                        case 4: world.SetKinds(all); break;
                        case 5: world.SetCount(rnd.Next(1, 40)); break;
                        case 6: world.SendHawk(); break;
                        case 7:
                            world.Flock.Size = rnd.Next(3) * 40;
                            if (world.Flock.Size == 0) world.Flock.Disband();
                            break;
                        case 8:
                            desk.Windows[1] = new Rectangle(rnd.Next(0, 900), rnd.Next(80, 500), rnd.Next(300, 900), rnd.Next(200, 500));
                            desk.Look();
                            world.WindowAlarm(desk.Windows[1]);
                            break;
                    }
                if (rnd.Next(30) == 0) world.Pointer = new Point(rnd.Next(0, 1920), rnd.Next(0, 1040));
                world.Update(Fast);
                foreach (Bird b in world.Birds)
                {
                    Check.That(!IsBroken(b), b.Kind.Name + " is nowhere");
                    Check.That(!b.OfFlock || !b.Settled, b.Kind.Name + " sits, but belongs to the flock");
                    Check.That(!b.OfFlock || world.Flock.IsThere, b.Kind.Name + " belongs to a flock that is not there");
                }
                foreach (Bird b in inSight.Keys.Where(b => !world.Birds.Contains(b)).ToList())
                {
                    Check.That(!inSight[b], b.Kind.Name + " vanished in sight, at " + (int)b.X + "," + (int)b.Y);
                    inSight.Remove(b);
                }
                foreach (Bird b in world.Birds) inSight[b] = !b.IsAway && !world.IsOutside(b.X, b.Y, 0);
            }
            // The size of everything changes as well.
            for (int i = 0; i < 30 * 600; i++)
            {
                if (i % 300 == 0)
                {
                    double size = 0.5 + rnd.Next(8) * 0.5;
                    world.SetFloors(desk.Floors, desk.Floors.Select(f => size).ToList());
                }
                world.Update(1 / 30.0);
                foreach (Bird b in world.Birds) Check.That(!IsBroken(b), b.Kind.Name + " is nowhere after a change of size");
            }
        }

        static void Fly(int seed, string theme)
        {
            const double Fast = 1 / 30.0;
            const int Size = 40;
            var desk = new SimulatedDesktop(seed, Screens.One, theme, 15, true);
            World world = desk.World;
            world.Flock.Size = Size;
            world.SwoopsAtFlock = false;
            world.Flock.Perform();
            var last = new Dictionary<Bird, PointF>();
            double samples = 0, outside = 0, seconds = 0, farthest = 0, apart = 0, looks = 0;
            int most = 0;
            for (int i = 0; i < 30 * 160; i++)
            {
                world.Update(Fast);
                List<Bird> flock = world.Birds.Where(b => b.Flocking).ToList();
                most = Math.Max(most, flock.Count);
                foreach (Bird gone in last.Keys.Where(b => !b.Flocking || !world.Birds.Contains(b)).ToList()) last.Remove(gone);
                foreach (Bird b in flock)
                {
                    PointF was;
                    if (last.TryGetValue(b, out was)) farthest = Math.Max(farthest, SimulatedDesktop.Distance(was.X, was.Y, b.X, b.Y));
                    last[b] = new PointF((float)b.X, (float)b.Y);
                }
                if (world.Flock.State != "murmur" || flock.Count == 0) continue;
                seconds += Fast;
                samples += flock.Count;
                outside += flock.Count(b => world.IsOutside(b.X, b.Y, 0));
                if (i % 10 != 0) continue;
                looks++;
                apart += 1 - LargestGroup(flock) / (double)flock.Count;
            }
            Check.Same(Size, most, "birds in the flock");
            Check.That(seconds > 20, "it should wheel for at least 20 s, not " + (int)seconds);
            Check.That(outside < 0.2 * samples, "it should stay on the screen, but is outside " + (int)(100 * outside / Math.Max(1, samples)) + "% of the time");
            Check.That(apart < 0.2 * looks, "it should stay together, but " + (int)(100 * apart / Math.Max(1, looks)) + "% are apart");
            // About 320 pixels per second.
            Check.That(farthest < 25, "no bird should jump, but one moved " + (int)farthest + " pixels in a frame");
            Check.Note(string.Format("wheeled for {0:0} s, {1:0.0}% outside, {2:0.0}% apart, largest move {3:0.0} px", seconds, 100 * outside / samples, 100 * apart / looks, farthest));
        }

        // Of birds that are close to others of the group.
        static int LargestGroup(List<Bird> birds)
        {
            var left = new List<Bird>(birds);
            int largest = 0;
            while (left.Count > 0)
            {
                var todo = new Stack<Bird>(new[] { left[0] });
                left.RemoveAt(0);
                int count = 0;
                while (todo.Count > 0)
                {
                    Bird b = todo.Pop();
                    count++;
                    foreach (Bird n in left.Where(o => Math.Abs(o.X - b.X) + Math.Abs(o.Y - b.Y) < 130).ToList()) { left.Remove(n); todo.Push(n); }
                }
                largest = Math.Max(largest, count);
            }
            return largest;
        }

        static void MixOfFemales()
        {
            var rnd = new Random(1);
            foreach (Kind k in Kind.Known)
                for (int count = 1; count < 9; count++)
                    for (int i = 0; i < 200; i++)
                    {
                        bool[] mix = k.Mix(count, rnd);
                        int females = mix.Count(f => f);
                        Check.Same(count, mix.Length, k.Name + ": size of a group");
                        if (!k.Differs) Check.Same(0, females, k.Name + ": females, although one cannot see it");
                        else if (count > 1) Check.That(females > 0 && females < count, k.Name + ": a group of " + count + " has " + females + " females");
                    }
        }

        static void Numbers()
        {
            foreach (bool stay in new[] { false, true })
            {
                var desk = new SimulatedDesktop(3, Screens.One, null, 15, stay);
                World world = desk.World;
                List<Kind> all = world.Kinds;
                Func<int> here = () => world.Birds.Count(b => !b.Departing && !b.OfFlock);
                desk.Run(60);
                Check.That(here() >= 10, "15 birds wanted, but there are " + here());
                world.SetKinds(all.Where(k => k.Name != "sparrow" && !k.Flocks).ToList());
                desk.Run(60);
                Check.That(!world.Birds.Any(b => (b.Kind.Name == "sparrow" || b.Kind.Flocks) && !b.Departing), "birds that are not wanted are still there");
                world.SetKinds(new List<Kind>());
                desk.Run(60);
                Check.Same(0, world.Birds.Count, "birds without any kinds");
                world.SetKinds(all);
                desk.Run(stay ? 60 : 300);
                Check.That(here() > 5, "they should come back, but there are " + here());
            }
        }
    }
}
