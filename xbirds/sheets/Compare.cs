using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Linq;

namespace WindoX11Toys.XBirds
{
    /// <summary>
    /// Finds the poses that look different from another version of the program. This file is built once with each
    /// version, writes the pictures of all poses to a file, and then compares the two files.
    /// </summary>
    internal static class Compare
    {
        sealed class Shot { public string Name; public int Size, Width, Height, FeetX, FeetY; public int[] Pixels; }

        // ---- Writing ----

        /// <summary>Writes all poses of these kinds to a file.</summary>
        /// <param name="size">1 is the size on a screen at 100%.</param>
        public static void Save(string file, int size, List<Kind> kinds)
        {
            using (var to = new BinaryWriter(File.Create(file)))
                foreach (Kind kind in kinds)
                    foreach (bool female in kind.Differs ? new[] { false, true } : new[] { false })
                        foreach (Pose pose in Sheets.Groups(kind).SelectMany(g => g.Value).Distinct())
                        {
                            Picture pic = kind.ArtAt(size, female).Get(pose);
                            to.Write(kind.Name + (kind.Differs ? female ? ", female" : ", male" : "") + ": " + Tools.NameOf(pose));
                            foreach (int n in new[] { size, pic.Sprite.Width, pic.Sprite.Height, pic.FeetX, pic.FeetY }) to.Write(n);
                            foreach (uint p in pic.Sprite.Pixels) to.Write((int)p);
                        }
        }

        static Dictionary<string, Shot> Load(string file)
        {
            var all = new Dictionary<string, Shot>();
            using (var from = new BinaryReader(File.OpenRead(file)))
                while (from.BaseStream.Position < from.BaseStream.Length)
                {
                    var s = new Shot { Name = from.ReadString(), Size = from.ReadInt32(), Width = from.ReadInt32(), Height = from.ReadInt32(), FeetX = from.ReadInt32(), FeetY = from.ReadInt32() };
                    s.Pixels = new int[s.Width * s.Height];
                    for (int i = 0; i < s.Pixels.Length; i++) s.Pixels[i] = from.ReadInt32();
                    all[s.Name] = s;
                }
            return all;
        }

        // ---- Comparing ----

        /// <summary>Draws the poses that differ, before on the left and after on the right.</summary>
        public static void Draw(string before, string after, string file)
        {
            Dictionary<string, Shot> old = Load(before), now = Load(after);
            List<string> names = now.Keys.Concat(old.Keys.Where(n => !now.ContainsKey(n))).ToList();
            List<string> changed = names.Where(n => !(old.ContainsKey(n) && now.ContainsKey(n) && Same(old[n], now[n]))).ToList();
            Console.WriteLine("{0} of {1} poses look different", changed.Count, names.Count);
            foreach (var kind in changed.GroupBy(n => n.Split(':')[0])) Console.WriteLine("  {0}: {1}", kind.Key, string.Join("; ", kind.Select(n => n.Split(':')[1].Trim())));
            File.Delete(file);
            if (changed.Count == 0) return;

            // In columns with cells of the same size.
            const int Edge = 10, Text = 20, Most = 400;
            if (changed.Count > Most) Console.WriteLine("The picture shows only the first {0}", Most);
            changed = changed.Take(Most).ToList();
            List<Shot> shown = changed.SelectMany(n => new[] { old, now }.Where(d => d.ContainsKey(n)).Select(d => d[n])).ToList();
            int times = Math.Max(1, 4 / shown[0].Size), left = shown.Max(s => s.FeetX), up = shown.Max(s => s.FeetY);
            int wide = (left + shown.Max(s => s.Width - s.FeetX)) * times + Edge, high = (up + shown.Max(s => s.Height - s.FeetY)) * times + Text + Edge;
            int across = Math.Max(1, Math.Min(changed.Count, 1900 / (2 * wide + Edge)));
            using (var film = new Bitmap(across * (2 * wide + Edge) + Edge, (changed.Count + across - 1) / across * high + Edge))
            using (Graphics g = Graphics.FromImage(film))
            using (var font = new Font("Segoe UI", 9))
            {
                g.Clear(Tools.Back);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                for (int i = 0; i < changed.Count; i++)
                {
                    int x = Edge + i % across * (2 * wide + Edge), y = Edge + i / across * high;
                    foreach (Dictionary<string, Shot> version in new[] { old, now })
                    {
                        Shot s;
                        if (version.TryGetValue(changed[i], out s))
                            using (Bitmap b = Tools.ToBitmap(s.Width, s.Height, s.Pixels))
                                g.DrawImage(b, x + (left - s.FeetX) * times, y + (up - s.FeetY) * times, s.Width * times, s.Height * times);
                        x += wide;
                    }
                    g.DrawString(changed[i], font, Brushes.White, x - 2 * wide, y + high - Text - Edge);
                }
                film.Save(file, ImageFormat.Png);
            }
            Console.WriteLine("Before and after: " + file);
        }

        static bool Same(Shot a, Shot b) { return a.Width == b.Width && a.Height == b.Height && a.FeetX == b.FeetX && a.FeetY == b.FeetY && a.Pixels.SequenceEqual(b.Pixels); }
    }
}
