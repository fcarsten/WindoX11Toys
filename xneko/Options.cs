using System.Drawing;
using System.Globalization;

namespace WindoX11Toys.XNeko
{
    internal sealed class Options : ToyOptions
    {
        public double Speed = 32;        // pixels per step, with 8 steps a second as in the original
        public double Idle = 6;          // how far the pointer may move without waking the cat
        public double Size = 1.5;        // 1 is the original 32 pixels
        public bool Tora;
        public bool Ground = true;       // walk and jump instead of running everywhere
        public Color? Fur, Line;

        public override double AutostartDelay { get { return 0; } }

        public Color FurColor { get { return Fur ?? (Tora ? Color.FromArgb(0xF2, 0xA6, 0x4B) : Color.White); } }
        public Color LineColor { get { return Line ?? Color.FromArgb(0x20, 0x1C, 0x1C); } }

        protected override string OwnUsage
        {
            get
            {
                return "-speed x\t\thow fast the cat runs (default 32, the original's was 13)\n" +
                    "-idle x\t\thow far the pointer may move before the cat reacts (default 6)\n" +
                    "-size x\t\tsize of the cat, 1 is the original 32 pixels (default 1.5)\n" +
                    "-classic\t\trun anywhere like the original, not just on the ground\n" +
                    "-tora\t\ta tabby cat\n" +
                    "-bg color\t\tcolor of the fur, name or #rrggbb\n" +
                    "-fg color\t\tcolor of the lines\n";
            }
        }

        protected override bool ParseOption(string name, ArgReader args)
        {
            switch (name)
            {
                case "-speed": Speed = args.Number(1, 500, false); return true;
                case "-idle": Idle = args.Number(0, 500, false); return true;
                case "-size": Size = args.Number(0.5, 8, false); return true;
                case "-classic": Ground = false; return true;
                case "-ground": Ground = true; return true;       // the default
                case "-tora": Tora = true; return true;
                case "-bg": Fur = args.Color(); return true;
                case "-fg": Line = args.Color(); return true;
            }
            return false;
        }

        protected override string OwnArguments()
        {
            var d = new Options();
            var c = CultureInfo.InvariantCulture;
            string s = "";
            if (Speed != d.Speed) s += " -speed " + Speed.ToString(c);
            if (Idle != d.Idle) s += " -idle " + Idle.ToString(c);
            if (Size != d.Size) s += " -size " + Size.ToString(c);
            if (!Ground) s += " -classic";
            if (Tora) s += " -tora";
            if (Fur.HasValue) s += " -bg " + Hex(Fur.Value);
            if (Line.HasValue) s += " -fg " + Hex(Line.Value);
            return s;
        }
    }
}
