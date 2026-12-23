using System;
using System.Reflection;

[assembly: AssemblyTitle("xneko for Windows")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace WindoX11Toys.XNeko
{
    internal static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            var opt = new Options();
            return ToyApp.Launch("xneko", args, opt, () => new Neko(opt));
        }
    }
}
