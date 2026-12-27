using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace WindoX11Toys.XBirds
{
    /// <summary>
    /// Tools for work on the drawings. They are not part of the program; the scripts in this folder
    /// build and run them.
    /// </summary>
    internal static class Tools
    {
        /// <summary>The blue of the desktop.</summary>
        public static readonly Color Back = Color.FromArgb(0, 99, 177);

        static int Main(string[] args)
        {
            string[] rest = args.Skip(1).ToArray();
            switch (args.Length > 0 ? args[0] : "")
            {
                case "sheets":
                    foreach (Kind k in Chosen(rest.Skip(1))) Sheets.Draw(k, Path.Combine(rest[0], k.Name + ".png"));
                    return 0;
                case "overview": Overview.Draw(rest[0]); return 0;
                case "poses": Compare.Save(rest[0], int.Parse(rest[1]), Chosen(rest.Skip(2))); return 0;
                case "compare": Compare.Draw(rest[0], rest[1], rest[2]); return 0;
                case "film": foreach (Kind k in Chosen(rest.Skip(2))) Film.Make(k, rest[0], int.Parse(rest[1])); return 0;
            }
            Console.Error.WriteLine("Use the scripts in xbirds\\sheets.");
            return 2;
        }

        /// <summary>The kinds with these names, or all of them. The young ones count as kinds of their own.</summary>
        static List<Kind> Chosen(IEnumerable<string> names)
        {
            List<Kind> kinds = Kind.European.Concat(Kind.Australian).ToList();
            foreach (Kind k in kinds.ToArray()) if (k.Young != null) kinds.Add(k.Young);
            kinds = kinds.Distinct().ToList();
            List<string> only = names.ToList();
            string wrong = only.FirstOrDefault(n => !kinds.Any(k => k.Name == n));
            if (wrong != null)
            {
                Console.Error.WriteLine("There is no bird called " + wrong + ", only " + string.Join(", ", kinds.Select(k => k.Name)));
                Environment.Exit(2);
            }
            return only.Count == 0 ? kinds : kinds.Where(k => only.Contains(k.Name)).ToList();
        }

        public static Bitmap ToBitmap(Sprite s) { return ToBitmap(s.Width, s.Height, s.Pixels.Select(p => (int)p).ToArray()); }

        public static Bitmap ToBitmap(int width, int height, int[] pixels)
        {
            var image = new Bitmap(width, height, PixelFormat.Format32bppPArgb);
            // The pixels are stored like in the picture, with the colours already multiplied by how solid they are.
            BitmapData data = image.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, image.PixelFormat);
            Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
            image.UnlockBits(data);
            return image;
        }

        public static string NameOf(Pose pose)
        {
            string name = pose.Act.ToString().ToLowerInvariant();
            if (pose.Frame != 0) name += " " + pose.Frame;
            if (pose.Look != Look.Ahead) name += ", " + pose.Look.ToString().ToLowerInvariant();
            if (pose.Angle != 0) name += ", " + pose.Angle + "\u00b0";
            return name;
        }
    }
}
