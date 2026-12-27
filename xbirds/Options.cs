using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace WindoX11Toys.XBirds
{
    internal sealed class Options : ToyOptions
    {
        public int Birds = 15;
        public double Size = 1;
        public bool Stay, NoSwoop, NoFlockSwoop, NoAlarm, Dither;
        /// <summary>The kinds of birds that do not come, in alphabetical order.</summary>
        public readonly SortedSet<string> Without = new SortedSet<string>(StringComparer.Ordinal);
        /// <summary>Those that only come if the user chooses them.</summary>
        public readonly SortedSet<string> With = new SortedSet<string>(StringComparer.Ordinal);
        public int Flock = 40;
        /// <summary>A folder with other birds, <see cref="XBirds.Theme.Australia"/>, or null.</summary>
        public string Theme;
        /// <summary>A folder to write the built-in birds to, or null. Not a setting.</summary>
        public string ExportTo;

        public override double AutostartDelay { get { return 0; } }
        protected override bool CanGoBehindIcons { get { return true; } }

        protected override string OwnUsage
        {
            get
            {
                return "-birds n\t\tabout how many birds (default 15, max 200)\n" +
                    "-stay\t\tthe birds neither leave nor others come\n" +
                    "-flock n\tbirds in the flock of starlings (default 40, max 200, 0 for none)\n" +
                    "-without list\tkinds of birds that do not come, like partridge,buzzard\n" +
                    "-with list\tkinds that come only if chosen: budgerigar, an Australian bird\n" +
                    "-noalarm\t\tthe mouse pointer and windows that open or close frighten no bird\n" +
                    "-noswoop\tno bird swoops at the mouse pointer\n" +
                    "-noflockswoop\tthe buzzard does not swoop at the flock of starlings\n" +
                    "-size x\t\tscale of everything (default 1.0)\n" +
                    "-dither\t\tdraw the built-in birds with a pattern of dots between the shades\n" +
                    "-theme australia\tAustralian birds, or europe for the European ones\n" +
                    "-theme folder\tother birds, from a folder\n" +
                    "-exporttheme folder\tsave the European or Australian birds there, to draw others\n";
            }
        }

        protected override bool ParseOption(string name, ArgReader args)
        {
            switch (name)
            {
                case "-birds": Birds = (int)args.Number(1, 200, true); return true;
                case "-stay": Stay = true; return true;
                case "-flock": Flock = (int)args.Number(0, 200, true); return true;
                case "-without":
                    Without.UnionWith(Names(args));
                    return true;
                case "-with":
                    With.UnionWith(Names(args));
                    return true;
                case "-noalarm": NoAlarm = true; return true;
                case "-noswoop": NoSwoop = true; return true;
                case "-noflockswoop": NoFlockSwoop = true; return true;
                case "-dither": Dither = true; return true;
                case "-theme":
                    Theme = Folder(name, args, XBirds.Theme.Australia, XBirds.Theme.Europe);
                    if (Theme == XBirds.Theme.Europe) Theme = null;
                    return true;
                case "-exporttheme": ExportTo = Folder(name, args); return true;
                case "-size": Size = args.Number(0.5, 4, false); return true;
            }
            return false;
        }

        /// <summary>Whether this kind may come.</summary>
        public bool Wants(Kind kind) { return !Without.Contains(kind.Name) && (!kind.Optional || With.Contains(kind.Name)); }

        public void Switch(Kind kind)
        {
            bool wanted = Wants(kind);
            With.Remove(kind.Name);
            Without.Remove(kind.Name);
            if (wanted && !kind.Optional) Without.Add(kind.Name);
            if (!wanted && kind.Optional) With.Add(kind.Name);
        }

        static string[] Names(ArgReader args) { return args.Value().ToLowerInvariant().Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries); }

        static string Folder(string name, ArgReader args, params string[] words)
        {
            string folder = args.Value();
            foreach (string word in words) if (string.Equals(folder, word, StringComparison.OrdinalIgnoreCase)) return word;
            try { return Path.GetFullPath(folder); }
            catch (Exception) { throw new ArgumentException(name + ": cannot use the folder name '" + folder + "'"); }
        }

        protected override string OwnArguments()
        {
            var d = new Options();
            var c = CultureInfo.InvariantCulture;
            return (Birds != d.Birds ? " -birds " + Birds.ToString(c) : "") + (Stay ? " -stay" : "") + (Flock != d.Flock ? " -flock " + Flock.ToString(c) : "") + (Without.Count > 0 ? " -without " + string.Join(",", Without) : "") + (With.Count > 0 ? " -with " + string.Join(",", With) : "") + (NoAlarm ? " -noalarm" : "") + (NoSwoop ? " -noswoop" : "") + (NoFlockSwoop ? " -noflockswoop" : "") + (Size != d.Size ? " -size " + Size.ToString(c) : "") + (Dither ? " -dither" : "") + (Theme != null ? " -theme \"" + Theme + "\"" : "");
        }
    }
}
