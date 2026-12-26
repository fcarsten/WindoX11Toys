using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace WindoX11Toys.XBirds
{
    /// <summary>Writes the built-in birds as a theme, to start from when drawing others.</summary>
    internal static class ThemeExport
    {
        /// <summary>Writes the files, or throws an <see cref="IOException"/> if any of them is there already.</summary>
        /// <param name="kinds">With the young.</param>
        public static void Write(string folder, IEnumerable<Kind> kinds)
        {
            string[] files = kinds.SelectMany(k => new[] { k.Name + ".png", k.Name + ".txt", k.Female == null ? null : k.Name + Theme.Hen + ".png" }).Where(f => f != null).Concat(new[] { Theme.About }).ToArray();
            foreach (string f in files) if (File.Exists(Path.Combine(folder, f))) throw new IOException("There is a file " + f + " in this folder already. Nothing was written.");
            Directory.CreateDirectory(folder);
            foreach (Kind k in kinds) Write(folder, k);
            File.WriteAllText(Path.Combine(folder, Theme.About), string.Join("\r\n",
                "# A theme for xbirds. Every bird in this folder has a text file and a picture.",
                "name    = " + Path.GetFileName(folder.TrimEnd('\\', '/')),
                "# The built-in birds that also come, unless there are files with their name: europe, australia, none, or a list.",
                "builtin = none", ""));
        }

        static IEnumerable<Pose> Frames(string row)
        {
            Look[] looks = { Look.Ahead, Look.Up, Look.Down, Look.Front, Look.Back, Look.BackUp };
            switch (row)
            {
                case "stand": return looks.Select(l => new Pose(Act.Stand, 0, l));
                case "walk": return Cycle(Act.Walk, BirdArt.Steps);
                case "peck": return Pair(Act.Peck);
                case "preen": return Cycle(Act.Preen, 2);
                case "crouch": return One(Act.Crouch);
                case "perch": return looks.Take(4).Select(l => new Pose(Act.Perch, 0, l));
                case "shuffle": return Pair(Act.Shuffle);
                case "groom": return Cycle(Act.Groom, 2);
                case "doze": return One(Act.Doze);
                case "flutter": return new[] { new Pose(Act.Flutter, 0, Look.Front), new Pose(Act.Flutter, 1, Look.Front) };
                case "cling": return looks.Select(l => new Pose(Act.Cling, 0, l));
                case "tap": return new[] { new Pose(Act.Cling, 1) };
                case "fly": return Cycle(Act.Fly, BirdArt.Flaps);
                case "glide": return One(Act.Glide);
                case "bound": return One(Act.Bound);
                case "brake": return Pair(Act.Brake);
                case "strike": return One(Act.Strike);
                default:
                    Act act = row.StartsWith("soar") ? Act.Soar : row.StartsWith("tuck") ? Act.Tuck : Act.Dive;
                    return new[] { new Pose(act, row.EndsWith("above") ? BirdArt.FromAbove : BirdArt.FromBelow) };
            }
        }

        static IEnumerable<Pose> Cycle(Act act, int count) { return Enumerable.Range(0, count).Select(i => new Pose(act, i * Pose.FullCycle / count)); }
        static IEnumerable<Pose> Pair(Act act) { return new[] { new Pose(act, 0), new Pose(act, 1) }; }
        static IEnumerable<Pose> One(Act act) { return new[] { new Pose(act) }; }

        static bool Uses(Kind k, string row)
        {
            switch (row)
            {
                case "walk": return !k.Hops;
                case "stand": case "peck": case "preen": case "crouch": return true;
                case "cling": case "tap": return k.Clings;
                case "bound": return k.Bounds;
                case "strike": return k.Soars;
                default: return row.Contains("-") ? k.Soars : k.Flies;
            }
        }

        static string Day(int day) { return (day / 100).ToString("00") + "-" + (day % 100).ToString("00"); }

        static List<List<Picture>> Draw(Func<Figure> figure, string[] rows)
        {
            Figure f = figure();
            var art = new BirdArt(f, 1);
            return rows.Select(r => (r == "walk" ? Cycle(Act.Walk, f.Steps) : Frames(r)).Select(art.Get).ToList()).ToList();
        }

        static void Save(List<List<Picture>> all, string file, int width, int height, int left, int top)
        {
            using (var bmp = new Bitmap(width * all.Max(r => r.Count), height * all.Count, PixelFormat.Format32bppArgb))
            {
                for (int r = 0; r < all.Count; r++)
                    for (int c = 0; c < all[r].Count; c++)
                    {
                        Picture p = all[r][c];
                        for (int i = 0; i < p.Sprite.Pixels.Length; i++)
                            if (p.Sprite.Pixels[i] != 0) bmp.SetPixel(c * width + left - p.FeetX + i % p.Sprite.Width, r * height + top - p.FeetY + i / p.Sprite.Width, Color.FromArgb((int)p.Sprite.Pixels[i]));
                    }
                bmp.Save(file, ImageFormat.Png);
            }
        }

        static void Write(string folder, Kind k)
        {
            string[] rows = Sheet.Names.Where(r => Uses(k, r)).ToArray();
            var males = Draw(k.Figure, rows);
            var females = k.Female == null ? null : Draw(k.Female, rows);
            // One grid for both.
            List<Picture> each = males.Concat(females ?? males).SelectMany(p => p).ToList();
            // A free dot all around, and a size that is easy to work with.
            int left = 1 + each.Max(p => p.FeetX), top = 1 + each.Max(p => p.FeetY);
            int width = (left + each.Max(p => p.Sprite.Width - p.FeetX) + 8) / 8 * 8, height = (top + each.Max(p => p.Sprite.Height - p.FeetY) + 8) / 8 * 8;
            Save(males, Path.Combine(folder, k.Name + ".png"), width, height, left, top);
            if (females != null) Save(females, Path.Combine(folder, k.Name + Theme.Hen + ".png"), width, height, left, top);
            var t = new StringBuilder();
            Action<string, object> add = (name, value) => t.Append(name.PadRight(8) + "= " + (value is bool ? (bool)value ? "yes" : "no" : Convert.ToString(value, CultureInfo.InvariantCulture)) + "\r\n");
            t.Append("# What every entry means is in GRAPHICS.md of xbirds.\r\n");
            add("format", 1);
            add("like", k.Name);
            t.Append("\r\n");
            add("cell", width + " " + height);
            add("anchor", left + " " + top);
            add("rows", string.Join(", ", rows));
            t.Append("\r\n");
            if (k.Female != null) add("females", k.Females);
            if (!k.IsYoung)
            {
                add("share", k.Share);
                add("single", k.Single);
                if (k.Optional) add("optional", true);
                add("group", k.GroupLeast + " " + k.GroupMost);
            }
            if (k.YoungName != null) { add("young", k.YoungName); add("chicks", k.Chicks); }
            if (k.Flies) { add("speed", k.Speed); add("beat", k.Beat); add("bounds", k.Bounds); add("perches", k.Perches); }
            if (k.Flies && !k.Soars) add("flocks", k.Flocks);
            if (k.Clings) { add("sides", k.Sides); add("taps", k.Taps); }
            if (k.Swoops)
            {
                add("swoops", true);
                add("season", k.SeasonFrom == 0 ? "always" : Day(k.SeasonFrom) + " " + Day(k.SeasonTo));
                add("takes", k.Takes.ToString().ToLowerInvariant());
            }
            if (!k.Soars) { add("pace", k.Pace); add("stride", k.Stride); add("hops", k.Hops); }
            add("notice", k.Notice);
            add("shy", k.Shy);
            add("close", k.Close);
            add("room", k.Room);
            File.WriteAllText(Path.Combine(folder, k.Name + ".txt"), t.ToString());
        }
    }
}
