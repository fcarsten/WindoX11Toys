using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace WindoX11Toys.XBirds
{
    /// <summary>Makes the pictures of one kind of bird in one size.</summary>
    internal interface IBirdArt { Picture Get(Pose pose); }

    /// <summary>The pictures of a bird from a file: a grid with one animation per row, see GRAPHICS.md.</summary>
    internal sealed class Sheet
    {
        public const int MostFrames = 16;
        /// <summary>All animations that there are.</summary>
        public static readonly string[] Names =
        {
            "stand", "walk", "peck", "preen", "crouch", "perch", "shuffle", "groom", "doze", "flutter", "cling", "tap",
            "fly", "glide", "bound", "brake", "strike", "soar-above", "soar-below", "tuck-above", "tuck-below", "dive-above", "dive-below"
        };

        public readonly Size Cell;
        /// <summary>Pixels of the file per dot.</summary>
        public readonly int Detail;
        readonly Dictionary<string, uint[][]> rows = new Dictionary<string, uint[][]>();
        readonly Dictionary<string, Point> anchors;
        readonly Point anchor;

        /// <summary>Reads the file, or throws a <see cref="ThemeException"/> that says what is wrong with it.</summary>
        public Sheet(string file, Size cell, Point anchor, Dictionary<string, Point> anchors, int detail, string[] names)
        {
            Cell = cell;
            Detail = detail;
            this.anchor = anchor;
            this.anchors = anchors;
            int width, height;
            uint[] pixels = Read(file, out width, out height);
            if (width % cell.Width != 0 || height != names.Length * cell.Height)
                throw new ThemeException(string.Format("the picture has {0} x {1} pixels, but {2} rows of {3} x {4} need a height of {5} and a width that is a multiple of {3}", width, height, names.Length, cell.Width, cell.Height, names.Length * cell.Height));
            for (int r = 0; r < names.Length; r++)
            {
                var frames = new List<uint[]>();
                for (int c = 0; c < width / cell.Width && c < MostFrames; c++)
                {
                    var f = new uint[cell.Width * cell.Height];
                    for (int y = 0; y < cell.Height; y++) Array.Copy(pixels, (r * cell.Height + y) * width + c * cell.Width, f, y * cell.Width, cell.Width);
                    if (f.All(p => p >> 24 == 0)) break;
                    frames.Add(f);
                }
                if (frames.Count == 0) throw new ThemeException("the row '" + names[r] + "' is empty");
                rows.Add(names[r], frames.ToArray());
            }
        }

        static uint[] Read(string file, out int width, out int height)
        {
            const int most = 4096;
            try
            {
                // From memory, so that the file stays free for the program that draws it.
                if (new FileInfo(file).Length > 64 << 20) throw new ThemeException("the picture is too large");
                using (var memory = new MemoryStream(File.ReadAllBytes(file)))
                using (var bmp = new Bitmap(memory))
                {
                    width = bmp.Width;
                    height = bmp.Height;
                    if (width > most || height > most) throw new ThemeException("the picture is larger than " + most + " x " + most);
                    BitmapData d = bmp.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
                    var pixels = new uint[width * height];
                    var row = new int[width];
                    for (int y = 0; y < height; y++)
                    {
                        Marshal.Copy(d.Scan0 + y * d.Stride, row, 0, width);
                        Buffer.BlockCopy(row, 0, pixels, y * width * 4, width * 4);
                    }
                    bmp.UnlockBits(d);
                    return pixels;
                }
            }
            catch (FileNotFoundException) { throw new ThemeException("there is no picture '" + Path.GetFileName(file) + "'"); }
            catch (ArgumentException) { throw new ThemeException("'" + Path.GetFileName(file) + "' is not a picture that can be read"); }
            catch (ExternalException) { throw new ThemeException("'" + Path.GetFileName(file) + "' is not a picture that can be read"); }
            catch (OutOfMemoryException) { throw new ThemeException("'" + Path.GetFileName(file) + "' is not a picture that can be read"); }
        }

        public bool Has(string row) { return rows.ContainsKey(row); }
        public int Count(string row) { return rows[row].Length; }
        public uint[] Frame(string row, int number) { return rows[row][number]; }
        public Point AnchorOf(string row) { Point p; return anchors.TryGetValue(row, out p) ? p : anchor; }
    }

    /// <summary>Shows a <see cref="Sheet"/>. Turns, tilts and enlarges its frames as needed.</summary>
    internal sealed class SheetArt : IBirdArt
    {
        // What to show if a row is missing, from the same bird.
        static readonly Dictionary<string, string> instead = new Dictionary<string, string>
        {
            { "walk", "stand" }, { "peck", "stand" }, { "preen", "stand" }, { "crouch", "stand" }, { "perch", "stand" },
            { "shuffle", "perch" }, { "groom", "perch" }, { "doze", "perch" }, { "flutter", "perch" }, { "cling", "stand" }, { "tap", "cling" },
            { "glide", "fly" }, { "bound", "glide" }, { "brake", "fly" }, { "strike", "brake" }, { "fly", "stand" },
            { "soar-above", "glide" }, { "soar-below", "soar-above" }, { "tuck-above", "soar-above" }, { "tuck-below", "soar-below" }, { "dive-above", "tuck-above" }, { "dive-below", "tuck-below" }
        };

        readonly Sheet sheet;
        readonly int dot;
        readonly IBirdArt builtIn;
        readonly Dictionary<Pose, Picture> known = new Dictionary<Pose, Picture>();

        /// <param name="dot">Pixels on the screen per dot.</param>
        /// <param name="builtIn">For the rows that are missing. If this is null, others of the sheet have to do.</param>
        public SheetArt(Sheet sheet, int dot, IBirdArt builtIn)
        {
            this.sheet = sheet;
            this.dot = dot;
            this.builtIn = builtIn;
        }

        public Picture Get(Pose pose)
        {
            Picture p;
            if (!known.TryGetValue(pose, out p)) known.Add(pose, p = Make(pose));
            return p;
        }

        Picture Make(Pose pose)
        {
            int at = 0;                                // the frame, or which part of a cycle
            bool cycle = pose.IsCycle;
            double angle = 0, squeeze = 1;
            string row;
            switch (pose.Act)
            {
                case Act.Stand: row = "stand"; at = (int)pose.Look; break;
                case Act.Walk: row = "walk"; break;
                case Act.Peck:
                    bool bends = pose.Frame == BirdArt.Bending;
                    row = bends ? "stand" : "peck";
                    at = bends ? (int)Look.Down : pose.Frame;
                    break;
                case Act.Preen: row = "preen"; break;
                case Act.Crouch: row = "crouch"; break;
                case Act.Cling: row = pose.Frame == 1 ? "tap" : "cling"; at = pose.Frame == 1 ? 0 : (int)pose.Look; break;
                case Act.Perch: row = "perch"; at = pose.Look > Look.Front ? 0 : (int)pose.Look; break;
                case Act.Shuffle: row = "shuffle"; at = pose.Frame; break;
                case Act.Groom: row = "groom"; break;
                case Act.Sleep: case Act.Doze: row = "doze"; break;
                case Act.Flutter: row = "flutter"; at = pose.Frame; break;
                case Act.Fly: row = "fly"; angle = pose.Angle; break;
                case Act.Glide: row = "glide"; angle = pose.Angle; break;
                case Act.Bound: row = "bound"; angle = pose.Angle; break;
                case Act.Brake: row = "brake"; at = pose.Frame; break;
                case Act.Strike: row = "strike"; break;
                default:
                    double cos = Math.Cos(pose.Frame * 2 * Math.PI / BirdArt.Rolls);
                    row = (pose.Act == Act.Soar ? "soar" : pose.Act == Act.Tuck ? "tuck" : "dive") + (cos < 0.01 ? "-above" : "-below");
                    squeeze = Math.Max(0.12, Math.Abs(cos));
                    angle = pose.Angle;
                    break;
            }
            if (!sheet.Has(row) && builtIn != null) return builtIn.Get(pose);
            bool look = row == "stand" || row == "perch" || row == "cling";
            while (!sheet.Has(row))
            {
                bool looked = look;
                if (row == "peck") at = pose.Frame == 1 ? (int)Look.Down : 0;
                else if (row == "flutter" || row == "doze") at = (int)Look.Front;
                else if (!looked) at = 0;
                row = instead[row];
                look = row == "stand" || row == "perch" || row == "cling";
                if (row != "walk" && row != "fly") cycle = false;
            }
            int count = sheet.Count(row);
            if (cycle) at = pose.Frame * count / Pose.FullCycle;
            else if (at >= count) at = look ? 0 : count - 1;
            uint[] pixels = sheet.Frame(row, at);
            int width = sheet.Cell.Width, height = sheet.Cell.Height;
            Point anchor = sheet.AnchorOf(row);
            if (angle != 0 || squeeze < 1) pixels = Turn(pixels, ref width, ref height, ref anchor, angle, squeeze);
            return Enlarge(pixels, width, height, anchor);
        }

        // Turned counterclockwise around the anchor, and made narrower across the bird before.
        uint[] Turn(uint[] from, ref int width, ref int height, ref Point anchor, double degrees, double squeeze)
        {
            // Turning dots leaves ragged edges. That is much better from a smooth enlargement.
            int w = width, h = height, fine = sheet.Detail == 1 ? 4 : 1;
            uint[] src = from;
            for (int f = 1; f < fine; f *= 2) src = Double(src, w * f, h * f);
            double a = degrees * Math.PI / 180, cos = Math.Cos(a), sin = Math.Sin(a);
            int right = Math.Max(anchor.X, w - anchor.X), down = Math.Max(anchor.Y, h - anchor.Y), r = (int)Math.Ceiling(Math.Sqrt(right * right + down * down)) + 1;
            var to = new uint[4 * r * r];
            for (int y = 0; y < 2 * r; y++)
                for (int x = 0; x < 2 * r; x++)
                {
                    double dx = x + 0.5 - r, dy = y + 0.5 - r;
                    int u = (int)Math.Floor((dx * cos - dy * sin + anchor.X) * fine), v = (int)Math.Floor(((dx * sin + dy * cos) / squeeze + anchor.Y) * fine);
                    if (u >= 0 && v >= 0 && u < w * fine && v < h * fine) to[y * 2 * r + x] = src[v * w * fine + u];
                }
            width = height = 2 * r;
            anchor = new Point(r, r);
            return to;
        }

        // Twice as large, with corners rounded where two neighbours agree (the method known as EPX or Scale2x).
        static uint[] Double(uint[] p, int w, int h)
        {
            var to = new uint[4 * w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    uint c = p[y * w + x], up = y > 0 ? p[(y - 1) * w + x] : 0, down = y < h - 1 ? p[(y + 1) * w + x] : 0, left = x > 0 ? p[y * w + x - 1] : 0, right = x < w - 1 ? p[y * w + x + 1] : 0;
                    int i = 2 * y * 2 * w + 2 * x;
                    bool edge = up != down && left != right;
                    to[i] = edge && left == up ? left : c;
                    to[i + 1] = edge && up == right ? right : c;
                    to[i + 2 * w] = edge && left == down ? left : c;
                    to[i + 2 * w + 1] = edge && down == right ? right : c;
                }
            return to;
        }

        Picture Enlarge(uint[] from, int width, int height, Point anchor)
        {
            double s = (double)dot / sheet.Detail;
            // The anchor stays between two pixels.
            int ax = (int)Math.Ceiling(anchor.X * s), ay = (int)Math.Ceiling(anchor.Y * s);
            var big = new Sprite(Math.Max(1, ax + (int)Math.Ceiling((width - anchor.X) * s)), Math.Max(1, ay + (int)Math.Ceiling((height - anchor.Y) * s)), g => { });
            int parts = dot % sheet.Detail == 0 ? 1 : 4;       // of a pixel, to each side
            for (int y = 0; y < big.Height; y++)
                for (int x = 0; x < big.Width; x++)
                {
                    int a = 0, r = 0, g = 0, b = 0;
                    for (int i = 0; i < parts * parts; i++)
                    {
                        int u = (int)Math.Floor((x - ax + (i % parts + 0.5) / parts) / s + anchor.X), v = (int)Math.Floor((y - ay + (i / parts + 0.5) / parts) / s + anchor.Y);
                        if (u < 0 || v < 0 || u >= width || v >= height) continue;
                        uint c = from[v * width + u];
                        a += (int)(c >> 24); r += (int)(c >> 16 & 255); g += (int)(c >> 8 & 255); b += (int)(c & 255);
                    }
                    int n = parts * parts;
                    big.Pixels[y * big.Width + x] = (uint)(a / n) << 24 | (uint)(r / n) << 16 | (uint)(g / n) << 8 | (uint)(b / n);
                }
            Point at;
            Sprite sprite = big.Trim(out at);
            return new Picture { Sprite = sprite, FeetX = ax - at.X, FeetY = ay - at.Y };
        }
    }
}
