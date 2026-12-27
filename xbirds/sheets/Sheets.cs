using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Linq;

namespace WindoX11Toys.XBirds
{
    /// <summary>
    /// Draws one large picture per kind of bird with all of its poses, to check the drawings.
    /// It is not part of the program; make.ps1 builds and runs it.
    /// </summary>
    internal static class Sheets
    {
        const int Wide = 1900, Gap = 14, Line = 20;

        sealed class Item { public Bitmap Image; public string Name; public int FeetY; }

        static int Main(string[] args)
        {
            string folder = args[0];
            List<Kind> kinds = Kind.European.Concat(Kind.Australian).ToList();
            foreach (Kind k in kinds.ToArray()) if (k.Young != null) kinds.Add(k.Young);
            foreach (Kind k in kinds.Distinct())
            {
                if (args.Length > 1 && !args.Skip(1).Contains(k.Name)) continue;
                Draw(k, Path.Combine(folder, k.Name + ".png"));
            }
            return 0;
        }

        static void Draw(Kind kind, string file)
        {
            // Small birds are drawn larger, so that all sheets show about the same detail.
            int widest = kind.ArtAt(1).Get(new Pose(kind.Flies ? Act.Glide : Act.Stand)).Sprite.Width;
            int scale = Math.Max(4, Math.Min(9, (int)Math.Round((kind.Flies ? 300.0 : 200.0) / widest)));
            var rows = new List<KeyValuePair<string, List<Item>>>();
            foreach (bool female in kind.Differs ? new[] { false, true } : new[] { false })
            {
                IBirdArt art = kind.ArtAt(scale, female);
                foreach (KeyValuePair<string, List<Pose>> group in Groups(kind))
                    rows.Add(new KeyValuePair<string, List<Item>>((kind.Differs ? female ? "Female: " : "Male: " : "") + group.Key, group.Value.Select(p => Make(art, p)).ToList()));
            }
            using (var film = new Bitmap(Wide, 12000))
            using (Graphics g = Graphics.FromImage(film))
            using (var small = new Font("Segoe UI", 9))
            using (var large = new Font("Segoe UI", 13, FontStyle.Bold))
            {
                g.Clear(Color.FromArgb(0, 99, 177));
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                int y = 10;
                foreach (KeyValuePair<string, List<Item>> row in rows)
                {
                    g.DrawString(kind.Name + ", " + row.Key, large, Brushes.White, Gap, y);
                    y += 34;
                    for (int i = 0; i < row.Value.Count; )
                    {
                        // As many as fit, with their feet on one line.
                        var line = new List<Item>();
                        for (int x = Gap; i < row.Value.Count; i++)
                        {
                            Item t = row.Value[i];
                            int w = Room(g, small, t);
                            if (line.Count > 0 && x + w + Gap > Wide) break;
                            line.Add(t);
                            x += w + Gap;
                        }
                        int up = line.Max(t => t.FeetY), down = line.Max(t => t.Image.Height - t.FeetY), at = Gap;
                        foreach (Item t in line)
                        {
                            int w = Room(g, small, t);
                            g.DrawImageUnscaled(t.Image, at + (w - t.Image.Width) / 2, y + up - t.FeetY);
                            g.DrawString(t.Name, small, Brushes.White, at + (w - g.MeasureString(t.Name, small).Width) / 2, y + up + down + 2);
                            at += w + Gap;
                        }
                        y += up + down + Line + Gap;
                    }
                }
                using (Bitmap part = film.Clone(new Rectangle(0, 0, Wide, Math.Min(film.Height, y)), PixelFormat.Format24bppRgb)) part.Save(file, ImageFormat.Png);
                Console.WriteLine("{0}: {1} times, {2} x {3}", kind.Name, scale, Wide, y);
            }
            foreach (Item t in rows.SelectMany(r => r.Value)) t.Image.Dispose();
        }

        static int Room(Graphics g, Font font, Item t) { return Math.Max(t.Image.Width, (int)Math.Ceiling(g.MeasureString(t.Name, font).Width)); }

        static Item Make(IBirdArt art, Pose pose)
        {
            Picture pic = art.Get(pose);
            Sprite s = pic.Sprite;
            var image = new Bitmap(s.Width, s.Height, PixelFormat.Format32bppPArgb);
            for (int y = 0; y < s.Height; y++)
                for (int x = 0; x < s.Width; x++) image.SetPixel(x, y, Color.FromArgb((int)s.Pixels[y * s.Width + x]));
            string name = pose.Act.ToString().ToLowerInvariant();
            if (pose.Frame != 0) name += " " + pose.Frame;
            if (pose.Look != Look.Ahead) name += ", " + pose.Look.ToString().ToLowerInvariant();
            if (pose.Angle != 0) name += ", " + pose.Angle + "°";
            return new Item { Image = image, Name = name, FeetY = pic.FeetY };
        }

        static IEnumerable<KeyValuePair<string, List<Pose>>> Groups(Kind kind)
        {
            yield return Group("on the ground", new Pose(Act.Stand), new Pose(Act.Stand, 0, Look.Up), new Pose(Act.Stand, 0, Look.Down), new Pose(Act.Stand, 0, Look.Front), new Pose(Act.Stand, 0, Look.Back),
                new Pose(Act.Stand, 0, Look.BackUp), new Pose(Act.Walk, 0), new Pose(Act.Walk, 60), new Pose(Act.Walk, 120), new Pose(Act.Walk, 180), new Pose(Act.Peck, BirdArt.Bending), new Pose(Act.Peck, 0), new Pose(Act.Peck, 1),
                new Pose(Act.Preen, 0), new Pose(Act.Preen, 120), new Pose(Act.Sleep), new Pose(Act.Crouch));
            int steps = kind.Figure().Steps;
            if (steps > BirdArt.Steps) yield return Group("walking", Enumerable.Range(0, steps).Select(i => new Pose(Act.Walk, i * Pose.FullCycle / steps)).ToArray());
            if (!kind.Flies) yield break;
            yield return Group("on a window", new Pose(Act.Perch, 0, Look.Front), new Pose(Act.Perch), new Pose(Act.Perch, 0, Look.Up), new Pose(Act.Perch, 0, Look.Down), new Pose(Act.Shuffle, 0, Look.Front),
                new Pose(Act.Shuffle, 1, Look.Front), new Pose(Act.Groom, 0), new Pose(Act.Groom, 120), new Pose(Act.Doze), new Pose(Act.Flutter, 0, Look.Front), new Pose(Act.Flutter, 1, Look.Front));
            if (kind.Clings) yield return Group("on the side of a window", new Pose(Act.Cling), new Pose(Act.Cling, 1), new Pose(Act.Cling, 0, Look.Back), new Pose(Act.Cling, 0, Look.Front));
            var air = new List<Pose>();
            for (int i = 0; i < 6; i++) air.Add(new Pose(Act.Fly, 40 * i));
            air.AddRange(new[] { new Pose(Act.Fly, 0, Look.Ahead, 30), new Pose(Act.Glide), new Pose(Act.Glide, 0, Look.Ahead, 15), new Pose(Act.Glide, 0, Look.Ahead, -15), new Pose(Act.Bound), new Pose(Act.Brake, 0), new Pose(Act.Brake, 1) });
            if (kind.Soars) air.Add(new Pose(Act.Strike));
            yield return Group("in the air", air.ToArray());
            if (!kind.Soars) yield break;
            yield return Group("rolling over", Enumerable.Range(0, BirdArt.Rolls).Select(i => new Pose(Act.Soar, i)).ToArray());
            yield return Group("from above", Around(Act.Soar, BirdArt.FromAbove));
            yield return Group("from below", Around(Act.Soar, BirdArt.FromBelow));
            yield return Group("half closed", Around(Act.Tuck, BirdArt.FromAbove));
            yield return Group("diving", Around(Act.Dive, BirdArt.FromAbove));
        }

        static Pose[] Around(Act act, int roll) { return Enumerable.Range(0, 8).Select(i => new Pose(act, roll, Look.Ahead, BirdArt.Heading(45 * i))).ToArray(); }

        static KeyValuePair<string, List<Pose>> Group(string name, params Pose[] poses) { return new KeyValuePair<string, List<Pose>>(name, poses.ToList()); }
    }
}
