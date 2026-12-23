using System;
using System.Drawing;
using System.Globalization;
using System.Text.RegularExpressions;

namespace WindoX11Toys.XEyes
{
    internal sealed class Options : ToyOptions
    {
        public const int MinSize = 20, MaxSize = 2000;

        public int Width = 150, Height = 100;
        public int X = 40, Y = 40;
        public bool FromRight = true, FromBottom;     // which edges of the main screen X and Y count from
        public Color PupilColor = Color.Black, OutlineColor = Color.Black, WhiteColor = Color.White;
        public bool OnTop = true, ClickThrough;

        public override double AutostartDelay { get { return 0; } }

        protected override string OwnUsage
        {
            get
            {
                return "-geometry WxH+X+Y\tsize and position (default 150x100-40+40;\n\t\t-X and -Y count from the right and the bottom)\n" +
                    "-fg color\t\tcolor of the pupils, name or #rrggbb (default black)\n" +
                    "-outline color\tcolor of the outline (default black)\n" +
                    "-center color\tcolor of the whites (default white)\n" +
                    "-notop\t\tallow other windows to cover the eyes\n" +
                    "-clickthrough\tclicks go through the eyes, so they cannot be moved\n";
            }
        }

        protected override bool ParseOption(string name, ArgReader args)
        {
            switch (name)
            {
                case "-geometry": case "-g": ParseGeometry(args.Value()); return true;
                case "-fg": PupilColor = args.Color(); return true;
                case "-outline": OutlineColor = args.Color(); return true;
                case "-center": WhiteColor = args.Color(); return true;
                case "-notop": OnTop = false; return true;
                case "-clickthrough": ClickThrough = true; return true;
            }
            return false;
        }

        // The usual X11 form. "+-100" is 100 pixels beyond the left or top edge.
        void ParseGeometry(string text)
        {
            Match m = Regex.Match(text, @"^(?:=?(\d{1,5})[xX](\d{1,5}))?(?:([+-])(-?\d{1,5})([+-])(-?\d{1,5}))?$");
            if (!m.Success || text.Length == 0) throw new ArgumentException("-geometry needs a value like 150x100+20+20, 150x100 or -40+40");
            if (m.Groups[1].Success)
            {
                Width = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                Height = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                if (Math.Min(Width, Height) < MinSize || Math.Max(Width, Height) > MaxSize)
                    throw new ArgumentException("-geometry: the size must be from " + MinSize + " to " + MaxSize);
            }
            if (!m.Groups[3].Success) return;
            FromRight = m.Groups[3].Value == "-";
            X = int.Parse(m.Groups[4].Value, CultureInfo.InvariantCulture);
            FromBottom = m.Groups[5].Value == "-";
            Y = int.Parse(m.Groups[6].Value, CultureInfo.InvariantCulture);
        }

        protected override string OwnArguments()
        {
            string s = string.Format(CultureInfo.InvariantCulture, "-geometry {0}x{1}{2}{3}{4}{5}",
                Width, Height, FromRight ? "-" : "+", X, FromBottom ? "-" : "+", Y);
            if (PupilColor.ToArgb() != Color.Black.ToArgb()) s += " -fg " + Hex(PupilColor);
            if (OutlineColor.ToArgb() != Color.Black.ToArgb()) s += " -outline " + Hex(OutlineColor);
            if (WhiteColor.ToArgb() != Color.White.ToArgb()) s += " -center " + Hex(WhiteColor);
            if (!OnTop) s += " -notop";
            if (ClickThrough) s += " -clickthrough";
            return s;
        }
    }
}
