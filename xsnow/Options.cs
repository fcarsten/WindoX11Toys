// Copyright (c) 2026 Carsten Friedrich
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Drawing;
using System.Globalization;

namespace WindoX11Toys.XSnow
{
    internal sealed class Options : ToyOptions
    {
        public int Snowflakes = 150;         // per screen
        public Color SnowColor = Color.FromArgb(0xFF, 0xFA, 0xFA);
        public double SpeedFactor = 100;     // percent
        public double Size = 1.0;
        public bool Wind = true, KeepSnow = true, Santa = true, Rudolph = true, ShowTrees = true;
        public bool SnowOnIcons = true;
        public bool Stir = true;             // by the mouse pointer
        public bool FallInFront = true;      // snow that comes off a window
        public double WindTimer = 30;        // seconds
        public int WindowDepth = 30, ScreenDepth = 50;
        public int Trees = 6;                // per screen

        public override double AutostartDelay { get { return 0; } }

        protected override bool CanGoBehindIcons { get { return true; } }

        protected override string OwnUsage
        {
            get
            {
                return "-snowflakes n\tflakes in the air per screen (default 150, max 2000)\n" +
                    "-snowspeedfactor n\tspeed of the snow in percent (default 100)\n" +
                    "-sc color\t\tsnow color, name or #rrggbb (default #fffafa)\n" +
                    "-size x\t\tscale of everything (default 1.0)\n" +
                    "-nowind\t\tno gusts of wind\n" +
                    "-nostir\t\tthe mouse pointer does not stir the snow\n" +
                    "-windtimer n\tseconds between gusts, roughly (default 30)\n" +
                    "-wsnowdepth n\tdepth of the snow on windows (default 30, 0 for none)\n" +
                    "-ssnowdepth n\tdepth of the snow on the ground (default 50, 0 for none)\n" +
                    "-noiconsnow\tno snow on the desktop icons\n" +
                    "-fallbehind\tsnow that comes off a window falls behind it\n" +
                    "-nokeepsnow\tsnow does not settle anywhere\n" +
                    "-trees n\t\ttrees per screen (default 6)\n" +
                    "-notrees\t\tno trees\n" +
                    "-nosanta\t\tno Santa\n" +
                    "-norudolph\tSanta without Rudolph\n";
            }
        }

        protected override bool ParseOption(string name, ArgReader args)
        {
            switch (name)
            {
                case "-snowflakes": Snowflakes = (int)args.Number(0, 2000, true); return true;
                case "-snowspeedfactor": SpeedFactor = args.Number(10, 500, false); return true;
                case "-sc": SnowColor = args.Color(); return true;
                case "-size": Size = args.Number(0.5, 4, false); return true;
                case "-nowind": Wind = false; return true;
                case "-nostir": Stir = false; return true;
                case "-windtimer": WindTimer = args.Number(1, 3600, false); return true;
                case "-wsnowdepth": WindowDepth = (int)args.Number(0, 200, true); return true;
                case "-ssnowdepth": ScreenDepth = (int)args.Number(0, 200, true); return true;
                case "-noiconsnow": SnowOnIcons = false; return true;
                case "-fallbehind": FallInFront = false; return true;
                case "-nokeepsnow": KeepSnow = false; return true;
                case "-trees": Trees = (int)args.Number(0, 50, true); return true;
                case "-notrees": ShowTrees = false; return true;
                case "-nosanta": Santa = false; return true;
                case "-norudolph": Rudolph = false; return true;
            }
            return false;
        }

        // Only what differs from the defaults, because Windows limits the length of a startup entry.
        protected override string OwnArguments()
        {
            var d = new Options();
            var c = CultureInfo.InvariantCulture;
            string s = "-snowflakes " + Snowflakes.ToString(c);
            if (SpeedFactor != d.SpeedFactor) s += " -snowspeedfactor " + SpeedFactor.ToString(c);
            if (SnowColor != d.SnowColor) s += " -sc " + Hex(SnowColor);
            if (Size != d.Size) s += " -size " + Size.ToString(c);
            if (!Wind) s += " -nowind";
            if (!Stir) s += " -nostir";
            if (WindTimer != d.WindTimer) s += " -windtimer " + WindTimer.ToString(c);
            if (WindowDepth != d.WindowDepth) s += " -wsnowdepth " + WindowDepth.ToString(c);
            if (ScreenDepth != d.ScreenDepth) s += " -ssnowdepth " + ScreenDepth.ToString(c);
            if (!SnowOnIcons) s += " -noiconsnow";
            if (!FallInFront) s += " -fallbehind";
            if (!KeepSnow) s += " -nokeepsnow";
            if (Trees != d.Trees) s += " -trees " + Trees.ToString(c);
            if (!ShowTrees) s += " -notrees";
            if (!Santa) s += " -nosanta";
            if (!Rudolph) s += " -norudolph";
            return s;
        }
    }
}
