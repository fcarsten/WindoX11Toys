using System;
using System.Drawing;
using System.Globalization;
using System.IO;

namespace WindoX11Toys.XAntFarm
{
    internal sealed class Options : ToyOptions
    {
        public int Ants = 20;                // per screen
        public double Cycles = 15;           // steps per second
        public double Size = 1.0;
        public int Soil = 35;                // percent of the screen height
        public Color DirtColor = Color.FromArgb(0x6E, 0x4A, 0x2C), AirColor = Color.FromArgb(0xC4, 0xA2, 0x78);
        public Color SandColor = Color.FromArgb(0xDC, 0xB4, 0x6E), AntColor = Color.FromArgb(0x3A, 0x14, 0x0C);
        public string Checkpoint;            // null: the farm is not kept

        public override double AutostartDelay { get { return 0; } }

        public static string DefaultCheckpoint
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "WindoX11Toys", "xantfarm.txt");
            }
        }

        protected override bool CanGoBehindIcons { get { return true; } }

        protected override string OwnUsage
        {
            get
            {
                return "-num n\t\tants per screen (default 20, max 500)\n" +
                    "-c n\t\tspeed in cycles per second (default 15, max 120)\n" +
                    "-size x\t\tscale of everything (default 1.0)\n" +
                    "-soil n\t\theight of the soil in percent of the screen (default 35)\n" +
                    "-dirt color\t\tcolor of the soil, name or #rrggbb (default #6e4a2c)\n" +
                    "-air color\t\tcolor of the tunnels (default #c4a278)\n" +
                    "-sand color\tcolor of the dug-up sand (default #dcb46e)\n" +
                    "-ant color\t\tcolor of the ants (default #3a140c)\n" +
                    "-checkpoint file\tkeep the farm in this file and go on with it next time\n";
            }
        }

        protected override bool ParseOption(string name, ArgReader args)
        {
            switch (name)
            {
                case "-num": Ants = (int)args.Number(0, 500, true); return true;
                case "-c": Cycles = args.Number(1, 120, false); return true;
                case "-size": Size = args.Number(0.5, 4, false); return true;
                case "-soil": Soil = (int)args.Number(10, 90, true); return true;
                case "-dirt": DirtColor = args.Color(); return true;
                case "-air": AirColor = args.Color(); return true;
                case "-sand": SandColor = args.Color(); return true;
                case "-ant": AntColor = args.Color(); return true;
                case "-checkpoint": case "-checkpointfile": ParseCheckpoint(args.Value()); return true;
            }
            return false;
        }

        void ParseCheckpoint(string file)
        {
            try { Checkpoint = Path.GetFullPath(file); }
            catch (Exception) { throw new ArgumentException("-checkpoint: cannot use the file name '" + file + "'"); }
            // It gets overwritten, so make sure that it is not one of the user's other files.
            if (Directory.Exists(Checkpoint) || !AntFarm.MayOverwrite(Checkpoint))
                throw new ArgumentException("-checkpoint: '" + file + "' exists and is not an ant farm, so it is left alone");
        }

        // Only what differs from the defaults, because Windows limits the length of a startup entry.
        protected override string OwnArguments()
        {
            var d = new Options();
            var c = CultureInfo.InvariantCulture;
            string s = "-num " + Ants.ToString(c);
            if (Cycles != d.Cycles) s += " -c " + Cycles.ToString(c);
            if (Size != d.Size) s += " -size " + Size.ToString(c);
            if (Soil != d.Soil) s += " -soil " + Soil.ToString(c);
            if (DirtColor != d.DirtColor) s += " -dirt " + Hex(DirtColor);
            if (AirColor != d.AirColor) s += " -air " + Hex(AirColor);
            if (SandColor != d.SandColor) s += " -sand " + Hex(SandColor);
            if (AntColor != d.AntColor) s += " -ant " + Hex(AntColor);
            if (Checkpoint != null && Checkpoint != DefaultCheckpoint) s += " -checkpoint \"" + Checkpoint + "\"";
            return s;
        }
    }
}
