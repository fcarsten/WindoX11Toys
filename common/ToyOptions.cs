using System;
using System.Drawing;
using System.Globalization;
using System.IO;

namespace WindoX11Toys
{
    /// <summary>Command line options. Each program adds its own to the ones here.</summary>
    internal abstract class ToyOptions
    {
        public bool Exit, Help;
        /// <summary>Keep going while energy saver is on.</summary>
        public bool IgnoreSaver;
        /// <summary>Draw behind the desktop icons if Windows allows it.</summary>
        public bool BehindIcons;
        public double DelayMinutes;
        public string LogFile;

        /// <summary>Minutes to wait when started at sign-in.</summary>
        public virtual double AutostartDelay { get { return 5; } }

        /// <summary>True if the program can draw behind the desktop icons, which is then the default.</summary>
        protected virtual bool CanGoBehindIcons { get { return false; } }

        protected ToyOptions() { BehindIcons = CanGoBehindIcons; }

        /// <summary>One line per option, tab separated, without the shared ones.</summary>
        protected abstract string OwnUsage { get; }

        /// <summary>Handles one option, or returns false if it is unknown.</summary>
        protected abstract bool ParseOption(string name, ArgReader args);

        /// <summary>The arguments that recreate the program's own current options.</summary>
        protected abstract string OwnArguments();

        public string Usage(string program)
        {
            return program + " [options]\n\n" + OwnUsage +
                (CanGoBehindIcons ? "-infront\t\tdraw in front of the desktop icons, not behind them\n" : "") +
                "-delay min\twait this many minutes before starting (default 0)\n" +
                "-ignoresaver\tkeep going while energy saver is on\n" +
                "-log file\t\tlog the windows it sees, for troubleshooting\n" +
                "-exit\t\tstop the running " + program + "\n" +
                "-help\t\tshow this text";
        }

        public void Parse(string[] arguments)
        {
            var args = new ArgReader(arguments);
            while (args.Next())
            {
                string a = args.Current;
                string name = a.StartsWith("--") ? a.Substring(1) : a.StartsWith("/") ? "-" + a.Substring(1) : a;
                name = name.ToLowerInvariant();
                switch (name)
                {
                    case "-delay": DelayMinutes = args.Number(0, 1440, false); break;
                    case "-ignoresaver": IgnoreSaver = true; break;
                    case "-exit": Exit = true; break;
                    case "-h": case "-?": case "-help": Help = true; break;
                    case "-log":
                        string file = args.Value();
                        try { LogFile = Path.GetFullPath(file); }
                        catch (Exception) { throw new ArgumentException("-log: cannot use the file name '" + file + "'"); }
                        break;
                    default:
                        if (CanGoBehindIcons && (name == "-infront" || name == "-behindicons")) { BehindIcons = name == "-behindicons"; break; }
                        if (!ParseOption(name, args)) throw new ArgumentException("Unknown option: " + a);
                        break;
                }
            }
        }

        /// <summary>Leaves out -log, which is for troubleshooting only.</summary>
        public string ToArguments(double delayMinutes)
        {
            return OwnArguments() + (CanGoBehindIcons && !BehindIcons ? " -infront" : "") + (IgnoreSaver ? " -ignoresaver" : "") + " -delay " + delayMinutes.ToString(CultureInfo.InvariantCulture);
        }

        protected static string Hex(Color c) { return string.Format("#{0:x2}{1:x2}{2:x2}", c.R, c.G, c.B); }
    }

    /// <summary>Walks through the command line and checks the values.</summary>
    internal sealed class ArgReader
    {
        readonly string[] args;
        int i = -1;
        string option;

        public ArgReader(string[] args) { this.args = args; }

        public string Current { get { return args[i]; } }

        public bool Next()
        {
            if (++i >= args.Length) return false;
            option = args[i];
            return true;
        }

        public string Value()
        {
            if (i + 1 >= args.Length) throw new ArgumentException(option + " needs a value");
            return args[++i];
        }

        /// <summary>For options with an optional number.</summary>
        public bool NumberFollows()
        {
            double v;
            return i + 1 < args.Length && double.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        }

        public double Number(double min, double max, bool whole)
        {
            double v;
            if (!double.TryParse(Value(), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ||
                !(v >= min && v <= max) || (whole && v != Math.Floor(v)))
                throw new ArgumentException(string.Format(CultureInfo.InvariantCulture,
                    "{0} needs a {1}number from {2} to {3}", option, whole ? "whole " : "", min, max));
            return v;
        }

        public Color Color()
        {
            string s = Value();
            try
            {
                Color c = ColorTranslator.FromHtml(s);
                if (!c.IsEmpty) return System.Drawing.Color.FromArgb(255, c);
            }
            catch (Exception) { }
            throw new ArgumentException(option + ": unknown color '" + s + "'");
        }
    }
}
