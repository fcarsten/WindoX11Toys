using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Linq;

namespace WindoX11Toys.XBirds
{
    /// <summary>Draws the two pictures with the birds of a theme next to each other: sheet.png and australia.png.</summary>
    internal static class Overview
    {
        static readonly Pose Stand = new Pose(Act.Stand), FromFront = new Pose(Act.Perch, 0, Look.Front), Fly = new Pose(Act.Fly);

        public static void Draw(string folder)
        {
            DrawEuropean(Path.Combine(folder, "sheet.png"));
            DrawAustralian(Path.Combine(folder, "australia.png"));
        }

        // ---- Europe: many poses of each ----

        static void DrawEuropean(string file)
        {
            const int Wide = 1900, Edge = 10, Gap = 10, Line = 14, Scale = 4;
            using (var film = new Bitmap(Wide, 8000))
            using (Graphics g = Graphics.FromImage(film))
            {
                g.Clear(Tools.Back);
                int top = Edge;
                foreach (string name in new[] { "sparrow", "robin", "blackbird", "blue-tit", "pigeon", "partridge", "chick", "woodpecker", "starling", "buzzard" })
                {
                    Kind kind = Kind.Known.First(k => k.Name == name);
                    foreach (KeyValuePair<bool, Pose[]> row in EuropeanRows(kind))
                    {
                        List<Picture> pics = row.Value.Select(p => kind.ArtAt(Scale, row.Key).Get(p)).ToList();
                        int up = pics.Max(p => p.FeetY), high = up + pics.Max(p => p.Sprite.Height - p.FeetY) + Line, x = Edge;
                        foreach (Picture p in pics)
                        {
                            if (x + p.Sprite.Width > Wide - 5) { x = Edge; top += high; }
                            using (Bitmap b = Tools.ToBitmap(p.Sprite)) g.DrawImageUnscaled(b, x, top + up - p.FeetY);
                            x += p.Sprite.Width + Gap;
                        }
                        top += high;
                    }
                }
                using (Bitmap part = film.Clone(new Rectangle(0, 0, Wide, top), film.PixelFormat)) part.Save(file, ImageFormat.Png);
                Console.WriteLine("{0}: {1} x {2}", Path.GetFileName(file), Wide, top);
            }
        }

        // The key says whether it is the female.
        static IEnumerable<KeyValuePair<bool, Pose[]>> EuropeanRows(Kind kind)
        {
            Pose[] ground = { Stand, new Pose(Act.Stand, 0, Look.Up), new Pose(Act.Stand, 0, Look.Down), new Pose(Act.Stand, 0, Look.Front), new Pose(Act.Stand, 0, Look.Back),
                new Pose(Act.Walk, 0), new Pose(Act.Walk, 60), new Pose(Act.Walk, 120), new Pose(Act.Walk, 180), new Pose(Act.Peck, 0), new Pose(Act.Peck, 1), new Pose(Act.Preen, 0), new Pose(Act.Preen, 120), new Pose(Act.Sleep), new Pose(Act.Crouch) };
            Pose[] perch = { FromFront, new Pose(Act.Perch), new Pose(Act.Perch, 0, Look.Up), new Pose(Act.Perch, 0, Look.Down), new Pose(Act.Shuffle, 0, Look.Front), new Pose(Act.Shuffle, 1, Look.Front),
                new Pose(Act.Groom, 0), new Pose(Act.Groom, 120), new Pose(Act.Doze), new Pose(Act.Flutter, 0, Look.Front), new Pose(Act.Flutter, 1, Look.Front) };
            Pose[] air = { Fly, new Pose(Act.Fly, 40), new Pose(Act.Fly, 80), new Pose(Act.Fly, 120), new Pose(Act.Fly, 160), new Pose(Act.Fly, 200), new Pose(Act.Fly, 0, Look.Ahead, 25),
                new Pose(Act.Glide), new Pose(Act.Bound), new Pose(Act.Brake, 0), new Pose(Act.Brake, 1) };
            if (kind.Clings) air = new[] { new Pose(Act.Cling), new Pose(Act.Cling, 1), new Pose(Act.Cling, 0, Look.Back), new Pose(Act.Cling, 0, Look.Front) }.Concat(air).ToArray();

            yield return Row(false, ground);
            // Birds that stay on the ground.
            bool walks = kind.Name == "partridge" || kind.Name == "chick";
            if (!walks) yield return Row(false, perch);
            if (kind.Name == "chick") yield break;
            yield return Row(false, air);
            if (kind.Differs)
            {
                IEnumerable<Pose> some = Pick(ground, 0, 1, 3, 4, 5, 10, 11);
                if (!walks) some = some.Concat(Pick(perch, 0, 1, 6, 8, 10));
                yield return Row(true, some.Concat(Pick(air, 0, 2, 4)).ToArray());
            }
            if (!kind.Soars) yield break;
            yield return Row(false, Around(Act.Soar, BirdArt.FromBelow, 0, 45, 90, 135, 180, 270).ToArray());
            yield return Row(false, Around(Act.Soar, BirdArt.FromAbove, 0, 45, 90, 180, 315).Concat(Around(Act.Tuck, BirdArt.FromAbove, 0, 90, 270, 315)).ToArray());
            yield return Row(false, new[] { new Pose(Act.Strike) }.Concat(Around(Act.Dive, BirdArt.FromAbove, 0, 90, 180, 225, 270, 315)).ToArray());
            yield return Row(false, Enumerable.Range(0, BirdArt.Rolls).Select(i => new Pose(Act.Soar, i)).ToArray());
        }

        static KeyValuePair<bool, Pose[]> Row(bool female, Pose[] poses) { return new KeyValuePair<bool, Pose[]>(female, poses); }
        static IEnumerable<Pose> Pick(Pose[] from, params int[] which) { return which.Select(i => from[i]); }
        static IEnumerable<Pose> Around(Act act, int roll, params int[] angles) { return angles.Select(a => new Pose(act, roll, Look.Ahead, a)); }

        // ---- Australia: a few poses of each, with names ----

        static void DrawAustralian(string file)
        {
            const int Wide = 430, High = 160, Across = 3, Scale = 3, Taller = 90;
            Kind[] kinds = Kind.Australian;
            int rows = (kinds.Length + Across - 1) / Across;
            using (var film = new Bitmap(Wide * Across, High * rows + Taller + 20))
            using (Graphics g = Graphics.FromImage(film))
            using (var font = new Font("Segoe UI", 11))
            {
                g.Clear(Tools.Back);
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                for (int n = 0; n < kinds.Length; n++)
                {
                    Kind kind = kinds[n];
                    // The emu in the last row needs more room.
                    int left = n % Across * Wide, floor = n / Across * High + (n / Across == rows - 1 ? Taller : 0) + 125;
                    List<Bitmap> birds = AustralianPoses(kind).Select(p => Tools.ToBitmap(kind.ArtAt(Scale, p.Key).Get(p.Value).Sprite)).ToList();
                    if (kind.Young != null) birds.AddRange(new[] { Stand, new Pose(Act.Walk) }.Select(p => Tools.ToBitmap(kind.Young.ArtAt(Scale).Get(p).Sprite)));
                    int gap = (Wide - birds.Sum(b => b.Width)) / (birds.Count + 1), x = left + gap;
                    foreach (Bitmap b in birds)
                    {
                        g.DrawImageUnscaled(b, x, floor - b.Height);
                        x += b.Width + gap;
                        b.Dispose();
                    }
                    g.DrawString(kind.Name, font, Brushes.White, left + (Wide - g.MeasureString(kind.Name, font).Width) / 2, floor + 10);
                }
                film.Save(file, ImageFormat.Png);
                Console.WriteLine("{0}: {1} x {2}", Path.GetFileName(file), film.Width, film.Height);
            }
        }

        // The key says whether it is the female.
        static IEnumerable<KeyValuePair<bool, Pose>> AustralianPoses(Kind kind)
        {
            yield return One(false, Stand);
            if (kind.Differs) yield return One(true, Stand);
            if (kind.Name == "ibis") yield return One(false, new Pose(Act.Peck, 0));
            if (kind.Name == "emu") yield return One(false, new Pose(Act.Peck, 1));
            if (kind.Soars) yield return One(false, new Pose(Act.Soar));
            if (!kind.Flies || kind.Soars) yield break;
            if (kind.Clings && kind.Differs) { yield return One(false, new Pose(Act.Cling)); yield return One(true, Fly); yield break; }
            // These two are too wide for more.
            if (kind.Name != "ibis" && kind.Name != "magpie") yield return One(kind.Differs, FromFront);
            if (kind.Name == "fairy-wren") yield return One(true, new Pose(Act.Peck, 1));
            yield return One(false, Fly);
        }

        static KeyValuePair<bool, Pose> One(bool female, Pose pose) { return new KeyValuePair<bool, Pose>(female, pose); }
    }
}
