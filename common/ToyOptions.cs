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
        /// <summary>Forget the settings.</summary>
        public bool Reset;
        /// <summary>True after parsing an option that says what the toy should be like.</summary>
        public bool HasOwn { get; private set; }
        /// <summary>Keep going while energy saver is on.</summary>
        public bool IgnoreSaver;
        /// <summary>Draw behind the desktop icons if Windows allows it.</summary>
        public bool BehindIcons;
        public double DelayMinutes;
        public string LogFile;
        /// <summary>Show what is only for trying things out. Not a setting.</summary>
        public bool Debug;

        /// <summary>Minutes to wait when started at sign-in.</summary>
        public virtual double AutostartDelay { get { return 5; } }

        /// <summary>True if the program can draw behind the desktop icons, which is then the default.</summary>
        protected virtual bool CanGoBehindIcons { get { return false; } }

        /// <summary>True if the program has something to show with -debug.</summary>
        protected virtual bool HasDebug { get { return false; } }

        protected ToyOptions() { BehindIcons = CanGoBehindIcons; }

        /// <summary>Another one of the same kind, with the defaults.</summary>
        public ToyOptions Fresh() { return (ToyOptions)Activator.CreateInstance(GetType()); }

        /// <summary>One line per option, tab separated, without the shared ones.</summary>
        protected abstract string OwnUsage { get; }

        /// <summary>Handles one option, or returns false if it is unknown.</summary>
        protected abstract bool ParseOption(string name, ArgReader args);

        /// <summary>The arguments that recreate the program's own current options. Only what differs from the
        /// defaults, each with a space before it.</summary>
        protected abstract string OwnArguments();

        public string Usage(string program)
        {
            return program + " [options]\n\nWithout options it uses the settings from its tray menu.\n\n" + OwnUsage +
                (CanGoBehindIcons ? "-infront\t\tdraw in front of the desktop icons, not behind them\n" : "") +
                "-delay min\twait this many minutes before starting (default 0)\n" +
                "-ignoresaver\tkeep going while energy saver is on\n" +
                "-reset\t\tforget the saved settings\n" +
                (HasDebug ? "-debug\t\tmore in the tray menu, for trying things out\n" : "") +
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
                    case "-ignoresaver": IgnoreSaver = HasOwn = true; break;
                    case "-reset": Reset = true; break;
                    case "-exit": Exit = true; break;
                    case "-h": case "-?": case "-help": Help = true; break;
                    case "-log":
                        string file = args.Value();
                        try { LogFile = Path.GetFullPath(file); }
                        catch (Exception) { throw new ArgumentException("-log: cannot use the file name '" + file + "'"); }
                        break;
                    default:
                        if (HasDebug && name == "-debug") { Debug = true; break; }
                        HasOwn = true;
                        if (CanGoBehindIcons && (name == "-infront" || name == "-behindicons")) { BehindIcons = name == "-behindicons"; break; }
                        if (!ParseOption(name, args)) throw new ArgumentException("Unknown option: " + a);
                        break;
                }
            }
        }

        /// <summary>The options that make up the settings.</summary>
        public string ToArguments()
        {
            return (OwnArguments() + (CanGoBehindIcons && !BehindIcons ? " -infront" : "") + (IgnoreSaver ? " -ignoresaver" : "")).Trim();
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
