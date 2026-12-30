using System.Drawing;
using System.Globalization;

namespace WindoX11Toys.XRoach
{
    internal sealed class Options : ToyOptions
    {
        public int Roaches = 10;
        public double Speed = 20.0;
        public double Size = 1.0;
        public Color RoachColor = Color.FromArgb(0x45, 0x20, 0x0C);
        public Color GutsColor = Color.FromArgb(0xC8, 0xD0, 0x40);
        public bool Squish, Classic;
        public const double UsualMinutes = 15;
        public double GradualMinutes;   // 0 means all roaches spawn at once

        protected override string OwnUsage
        {
            get
            {
                return "-roaches n\tnumber of roaches (default 10, max 500)\n" +
                    "-gradual [min]\tstart with 3 roaches, grow to the full number over\n\t\t15 (or min) minutes, and replace squished ones\n" +
                    "-speed x\t\tspeed of the roaches (default 20)\n" +
                    "-rc color\t\troach color, name or #rrggbb (default dark brown)\n" +
                    "-squish\t\tlet roaches be squished by clicking them\n" +
                    "-rgc color\tcolor of squished guts (default yellow-green)\n" +
                    "-classic\t\tmove as in the original xroach\n" +
                    "-size x\t\tscale of the roaches (default 1.0)\n";
            }
        }

        protected override bool ParseOption(string name, ArgReader args)
        {
            switch (name)
            {
                case "-roaches": Roaches = (int)args.Number(0, 500, true); return true;
                case "-speed": Speed = args.Number(0.1, 200, false); return true;
                case "-size": Size = args.Number(0.25, 8, false); return true;
                case "-rc": RoachColor = args.Color(); return true;
                case "-rgc": GutsColor = args.Color(); return true;
                case "-squish": Squish = true; return true;
                case "-classic": Classic = true; return true;
                case "-gradual": GradualMinutes = args.NumberFollows() ? args.Number(0.1, 1440, false) : UsualMinutes; return true;
            }
            return false;
        }

        protected override string OwnArguments()
        {
            var d = new Options();
            var c = CultureInfo.InvariantCulture;
            string s = "";
            if (Roaches != d.Roaches) s += " -roaches " + Roaches.ToString(c);
            if (Speed != d.Speed) s += " -speed " + Speed.ToString(c);
            if (Size != d.Size) s += " -size " + Size.ToString(c);
            if (RoachColor != d.RoachColor) s += " -rc " + Hex(RoachColor);
            if (GutsColor != d.GutsColor) s += " -rgc " + Hex(GutsColor);
            if (GradualMinutes > 0) s += " -gradual " + GradualMinutes.ToString(c);
            if (Squish) s += " -squish";
            if (Classic) s += " -classic";
            return s;
        }
    }
}
