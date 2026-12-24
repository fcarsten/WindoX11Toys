using System;
using System.Reflection;

[assembly: AssemblyTitle("xantfarm for Windows")]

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
