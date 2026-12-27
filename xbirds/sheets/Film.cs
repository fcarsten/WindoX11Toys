using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using WindoX11Toys.XBirds.Tests;

namespace WindoX11Toys.XBirds
{
    /// <summary>
    /// Checks movements. It lets birds of one kind live on a desktop that exists only here, lists by how much
    /// neighbouring pictures differ, and draws some movements picture by picture.
    /// </summary>
    internal static class Film
    {
        const int PerSecond = 30, Across = 9, Birds = 8;

        /// <summary>One picture of a bird, and where it was.</summary>
        sealed class Shot
        {
            public Pose Pose;
            public Picture Picture;
            public bool Female, FacesLeft, InAir, OnWindow;
            public int X, Y, Time;
        }

        /// <summary>From one pose to another, as often as it happened.</summary>
        sealed class Change { public int Count; public double Sum, Most; }

        public static void Make(Kind kind, string folder, int minutes)
        {
            var changes = new Dictionary<string, Change>();
            List<List<Shot>> lives = Watch(kind, minutes, changes);
            Console.WriteLine("{0}: how much of the bird changes, on average and at most, and how often. Without turning round", kind.Name);
            foreach (KeyValuePair<string, Change> c in changes.OrderByDescending(c => c.Value.Sum / c.Value.Count).Take(25))
                Console.WriteLine("  {0,4:0%} {1,4:0%} {2,6}  {3}", c.Value.Sum / c.Value.Count, c.Value.Most, c.Value.Count, c.Key);

            // Without the ones from the last time.
            string start = Path.Combine(folder, kind.Name);
            foreach (string part in new[] { "-moves", "-ground", "-window" }) File.Delete(start + part + ".png");
            Draw(Moves(lives), 2, start + "-moves.png");
            Draw(Longest(lives, false), 3, start + "-ground.png");
            Draw(Longest(lives, true), 3, start + "-window.png");
        }

        // ---- Watching ----

        // For each bird the pictures that it showed, without those that stay the same.
        static List<List<Shot>> Watch(Kind kind, int minutes, Dictionary<string, Change> changes)
        {
            var desk = new SimulatedDesktop(5);
            desk.Windows[1] = new Rectangle(300, 560, 800, 380);
            desk.Windows[2] = new Rectangle(1300, 450, 450, 420);
            desk.Look();
            desk.World.Flock.Size = 0;
            desk.World.Kinds = new List<Kind> { kind };
            desk.World.Restart(Birds);
            var last = new Dictionary<Bird, Shot>();
            var lives = new Dictionary<Bird, List<Shot>>();
            // Many poses share a picture, which is called like the first of them.
            var names = new Dictionary<Picture, string>();
            for (int time = 0; time < minutes * 60 * PerSecond; time++)
            {
                desk.World.Update(1.0 / PerSecond);
                foreach (Bird b in desk.World.Birds)
                {
                    if (b.IsAway || b.Kind != kind) { last.Remove(b); continue; }
                    var now = new Shot { Pose = b.Pose, Picture = kind.ArtAt(1, b.Female).Get(b.Pose), Female = b.Female, FacesLeft = b.FacesLeft, InAir = b.InAir, OnWindow = b.Window != IntPtr.Zero, X = (int)Math.Round(b.X), Y = (int)Math.Round(b.Y), Time = time };
                    Shot before;
                    bool known = last.TryGetValue(b, out before);
                    last[b] = now;
                    if (!names.ContainsKey(now.Picture)) names[now.Picture] = Tools.NameOf(now.Pose);
                    if (known && before.Picture == now.Picture && before.FacesLeft == now.FacesLeft) continue;
                    if (!lives.ContainsKey(b)) lives[b] = new List<Shot>();
                    lives[b].Add(now);
                    if (known && before.FacesLeft == now.FacesLeft) Note(changes, names, before, now);
                }
            }
            return lives.Values.ToList();
        }

        static void Note(Dictionary<string, Change> changes, Dictionary<Picture, string> names, Shot a, Shot b)
        {
            bool flies = a.InAir && b.InAir;
            string name = (flies ? "air: " : b.OnWindow ? "window: " : "ground: ") + names[a.Picture] + " -> " + names[b.Picture];
            Change c;
            if (!changes.TryGetValue(name, out c)) changes[name] = c = new Change();
            // In the air it moves on, and only the shape counts.
            double part = Difference(a, b, flies ? 0 : a.X - b.X, flies ? 0 : a.Y - b.Y);
            c.Count++;
            c.Sum += part;
            c.Most = Math.Max(c.Most, part);
        }

        // How many places are covered in only one of the pictures, as a part of the larger one.
        static double Difference(Shot a, Shot b, int dx, int dy)
        {
            HashSet<Point> one = Covered(a, dx, dy), two = Covered(b, 0, 0);
            int most = Math.Max(one.Count, two.Count);
            one.SymmetricExceptWith(two);
            return most == 0 ? 0 : one.Count / (double)most;
        }

        static HashSet<Point> Covered(Shot s, int dx, int dy)
        {
            var found = new HashSet<Point>();
            Sprite p = s.Picture.Sprite;
            int left = s.Picture.LeftOf(dx, s.FacesLeft), top = dy - s.Picture.FeetY;
            for (int i = 0; i < p.Pixels.Length; i++)
                if (p.Pixels[i] != 0) found.Add(new Point(left + (s.FacesLeft ? p.Width - 1 - i % p.Width : i % p.Width), top + i / p.Width));
            return found;
        }

        // ---- Choosing ----

        // One row each for a take-off, a landing, a walk, and the largest change of the angle in flight.
        static List<Shot> Moves(List<List<Shot>> lives)
        {
            var rows = new List<List<Shot>>();
            AddFirst(rows, lives, (l, i) => i > 2 && l[i].Pose.Act == Act.Fly && l[i - 1].Pose.Act == Act.Crouch, 2);
            AddFirst(rows, lives, (l, i) => i > 6 && l[i - 1].Pose.Act == Act.Brake && !l[i].InAir && !l[i].OnWindow, 6);
            AddFirst(rows, lives, (l, i) => l.Skip(i).Take(Across).All(s => s.Pose.Act == Act.Walk), 0);
            int most = 0;
            List<Shot> steepest = null;
            foreach (List<Shot> l in lives)
                for (int i = 4; i + 5 < l.Count; i++)
                {
                    int turn = Math.Abs(l[i].Pose.Angle - l[i - 1].Pose.Angle);
                    if (turn <= most || l[i].Pose.Act != Act.Fly || l[i - 1].Pose.Act != Act.Fly || l[i].FacesLeft != l[i - 1].FacesLeft || l[i].Time - l[i - 1].Time > 2) continue;
                    most = turn;
                    steepest = l.GetRange(i - 4, Across);
                }
            if (steepest != null) rows.Add(steepest);
            return rows.SelectMany(r => r).ToList();
        }

        // The first place that fits, with some pictures before it.
        static void AddFirst(List<List<Shot>> rows, List<List<Shot>> lives, Func<List<Shot>, int, bool> fits, int before)
        {
            foreach (List<Shot> l in lives)
                for (int i = before; i - before + Across <= l.Count; i++)
                    if (fits(l, i)) { rows.Add(l.GetRange(i - before, Across)); return; }
        }

        // A long time on the ground or on a window, in which it does as much as possible.
        static List<Shot> Longest(List<List<Shot>> lives, bool onWindow)
        {
            var runs = new List<List<Shot>> { new List<Shot>() };
            foreach (List<Shot> l in lives)
            {
                foreach (Shot s in l)
                    if (s.OnWindow == onWindow && !s.InAir && !s.Female) runs.Last().Add(s);
                    else runs.Add(new List<Shot>());
                runs.Add(new List<Shot>());
            }
            List<Shot> best = runs.OrderByDescending(r => Math.Min(r.Count, 60) + 20 * r.Select(s => s.Pose.Act).Distinct().Count()).First();
            // Of what it does again and again only the start and the end.
            var some = new List<Shot>();
            for (int i = 0, same = 0; i < best.Count && some.Count < 6 * Across; i++)
            {
                same = i > 0 && best[i].Pose.Act == best[i - 1].Pose.Act ? same + 1 : 0;
                if (same < 5 || (i + 1 < best.Count && best[i + 1].Pose.Act != best[i].Pose.Act)) some.Add(best[i]);
            }
            return some;
        }

        // ---- Drawing ----

        static void Draw(List<Shot> shots, int times, string file)
        {
            if (shots.Count == 0) return;
            const int Text = 22, Edge = 6;
            // Mirrored birds reach as far to the other side.
            int half = Math.Max(90, shots.Max(s => Math.Max(s.Picture.FeetX, s.Picture.Sprite.Width - s.Picture.FeetX)) * times + Edge);
            int up = shots.Max(s => s.Picture.FeetY) * times + Edge, high = up + shots.Max(s => s.Picture.Sprite.Height - s.Picture.FeetY) * times + Text;
            using (var film = new Bitmap(Across * 2 * half, (shots.Count + Across - 1) / Across * high))
            using (Graphics g = Graphics.FromImage(film))
            using (var font = new Font("Segoe UI", 8))
            {
                g.Clear(Tools.Back);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                for (int i = 0; i < shots.Count; i++)
                {
                    Shot s = shots[i];
                    int x = i % Across * 2 * half, y = i / Across * high;
                    using (Bitmap b = Tools.ToBitmap(s.Picture.Sprite))
                    {
                        if (s.FacesLeft) b.RotateFlip(RotateFlipType.RotateNoneFlipX);
                        g.DrawImage(b, x + half + s.Picture.LeftOf(0, s.FacesLeft) * times, y + up - s.Picture.FeetY * times, b.Width * times, b.Height * times);
                    }
                    g.DrawString((s.Time / (double)PerSecond).ToString("0.00") + " " + Tools.NameOf(s.Pose), font, Brushes.White, x + 4, y + high - Text + 4);
                }
                film.Save(file, ImageFormat.Png);
            }
            Console.WriteLine("  " + file);
        }
    }
}
