using System;
using System.Reflection;

[assembly: AssemblyTitle("xroach for Windows")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace WindoX11Toys.XRoach
{
    internal static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            var opt = new Options();
            return ToyApp.Launch("xroach", args, opt, () => new Colony(opt));
        }
    }
}
