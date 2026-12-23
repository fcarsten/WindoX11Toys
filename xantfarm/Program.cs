using System;
using System.Reflection;

[assembly: AssemblyTitle("xantfarm for Windows")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace WindoX11Toys.XAntFarm
{
    internal static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            var opt = new Options();
            return ToyApp.Launch("xantfarm", args, opt, () => new AntFarm(opt));
        }
    }
}
