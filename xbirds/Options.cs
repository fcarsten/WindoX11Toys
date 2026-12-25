using System.Globalization;

namespace WindoX11Toys.XBirds
{
    internal sealed class Options : ToyOptions
    {
        public int Birds = 15;
        public double Size = 1;
        public bool Stay;

        public override double AutostartDelay { get { return 0; } }
        protected override bool CanGoBehindIcons { get { return true; } }

        protected override string OwnUsage
        {
            get
            {
                return "-birds n\t\tabout how many birds (default 15, max 200)\n" +
                    "-stay\t\tthe birds neither leave nor others come\n" +
                    "-size x\t\tscale of everything (default 1.0)\n";
            }
        }

        protected override bool ParseOption(string name, ArgReader args)
        {
            switch (name)
            {
                case "-birds": Birds = (int)args.Number(1, 200, true); return true;
                case "-stay": Stay = true; return true;
                case "-size": Size = args.Number(0.5, 4, false); return true;
            }
            return false;
        }

        protected override string OwnArguments()
        {
            var d = new Options();
            var c = CultureInfo.InvariantCulture;
            return (Birds != d.Birds ? " -birds " + Birds.ToString(c) : "") + (Stay ? " -stay" : "") + (Size != d.Size ? " -size " + Size.ToString(c) : "");
        }
    }
}
