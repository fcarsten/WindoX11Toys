using System;
using System.Drawing;
using System.Globalization;

namespace WinRoach
{
    internal sealed class Options
    {
        public int Roaches = 10;
        public double Speed = 20.0;
        public double Size = 1.0;
        public Color RoachColor = Color.FromArgb(0x45, 0x20, 0x0C);
        public Color GutsColor = Color.FromArgb(0xC8, 0xD0, 0x40);
        public bool Squish, Classic, Exit, Help;
        public double GradualMinutes;   // 0 means all roaches spawn at once
        public double DelayMinutes;     // before the first roaches spawn
        public string LogFile;

        public const string Usage =
            "xroach [options]\n\n" +
            "-roaches n\tnumber of roaches (default 10, max 500)\n" +
            "-gradual [min]\tstart with 3 roaches, grow to the full number over\n\t\t15 (or min) minutes, and replace squished ones\n" +
            "-delay min\twait this many minutes before spawning (default 0)\n" +
            "-speed x\t\tspeed of the roaches (default 20)\n" +
            "-rc color\t\troach color, name or #rrggbb (default dark brown)\n" +
            "-squish\t\tlet roaches be squished by clicking them\n" +
            "-rgc color\tcolor of squished guts (default yellow-green)\n" +
            "-classic\t\tmove as in the original xroach\n" +
            "-size x\t\tscale of the roaches (default 1.0)\n" +
            "-log file\t\tlog what roaches can hide under, for troubleshooting\n" +
            "-exit\t\tstop the running xroach\n" +
            "-help\t\tshow this text";

        public static Options Parse(string[] args)
        {
            var o = new Options();
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                string name = a.StartsWith("--") ? a.Substring(1) : a.StartsWith("/") ? "-" + a.Substring(1) : a;
                switch (name.ToLowerInvariant())
                {
                    case "-roaches": o.Roaches = (int)Number(args, ref i, 0, 500, true); break;
                    case "-speed": o.Speed = Number(args, ref i, 0.1, 200, false); break;
                    case "-size": o.Size = Number(args, ref i, 0.25, 8, false); break;
                    case "-rc": o.RoachColor = ParseColor(args, ref i); break;
                    case "-rgc": o.GutsColor = ParseColor(args, ref i); break;
                    case "-squish": o.Squish = true; break;
                    case "-classic": o.Classic = true; break;
                    case "-gradual":
                        // The minutes are optional, so only take the next argument if it is a number.
                        double ignored;
                        bool given = i + 1 < args.Length && double.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out ignored);
                        o.GradualMinutes = given ? Number(args, ref i, 0.1, 1440, false) : 15;
                        break;
                    case "-delay": o.DelayMinutes = Number(args, ref i, 0, 1440, false); break;
                    case "-log":
                        string file = Value(args, ref i);
                        try { o.LogFile = System.IO.Path.GetFullPath(file); }
                        catch (Exception) { throw new ArgumentException("-log: cannot use the file name '" + file + "'"); }
                        break;
                    case "-exit": o.Exit = true; break;
                    case "-h": case "-?": case "-help": o.Help = true; break;
                    default: throw new ArgumentException("Unknown option: " + a);
                }
            }
            return o;
        }

        /// <summary>The command line that recreates these options. Leaves out -log, which would grow forever.</summary>
        public string ToArguments(double delayMinutes)
        {
            string s = string.Format(CultureInfo.InvariantCulture,
                "-roaches {0} -speed {1} -size {2} -rc {3} -rgc {4} -delay {5}",
                Roaches, Speed, Size, Hex(RoachColor), Hex(GutsColor), delayMinutes);
            if (GradualMinutes > 0) s += " -gradual " + GradualMinutes.ToString(CultureInfo.InvariantCulture);
            if (Squish) s += " -squish";
            if (Classic) s += " -classic";
            return s;
        }

        static string Hex(Color c) { return string.Format("#{0:x2}{1:x2}{2:x2}", c.R, c.G, c.B); }

        static string Value(string[] args, ref int i)
        {
            if (i + 1 >= args.Length) throw new ArgumentException(args[i] + " needs a value");
            return args[++i];
        }

        static double Number(string[] args, ref int i, double min, double max, bool whole)
        {
            string name = args[i], s = Value(args, ref i);
            double v;
            if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ||
                !(v >= min && v <= max) || (whole && v != Math.Floor(v)))
                throw new ArgumentException(string.Format(CultureInfo.InvariantCulture,
                    "{0} needs a {1}number from {2} to {3}", name, whole ? "whole " : "", min, max));
            return v;
        }

        static Color ParseColor(string[] args, ref int i)
        {
            string name = args[i], s = Value(args, ref i);
            try
            {
                Color c = ColorTranslator.FromHtml(s);
                if (!c.IsEmpty) return Color.FromArgb(255, c);
            }
            catch (Exception) { }
            throw new ArgumentException(name + ": unknown color '" + s + "'");
        }
    }
}
