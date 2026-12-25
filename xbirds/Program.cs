using System;
using System.Reflection;

[assembly: AssemblyTitle("xbirds for Windows")]

namespace WindoX11Toys.XBirds
{
    internal static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            var opt = new Options();
            return ToyApp.Launch("xbirds", args, opt, () => new Aviary(opt));
        }
    }
}
