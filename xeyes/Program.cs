using System;
using System.Reflection;

[assembly: AssemblyTitle("xeyes for Windows")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace WindoX11Toys.XEyes
{
    internal static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            var opt = new Options();
            return ToyApp.Launch("xeyes", args, opt, () => new Eyes(opt));
        }
    }
}
