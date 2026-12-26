using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

[assembly: AssemblyTitle("xbirds for Windows")]

namespace WindoX11Toys.XBirds
{
    internal static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            // This is done without starting the birds, also if they fly already.
            var given = new Options();
            try { given.Parse(args); } catch (ArgumentException) { }
            if (given.ExportTo != null && !given.Help) return Export(given.ExportTo, given.Theme) ? 0 : 1;
            var opt = new Options();
            return ToyApp.Launch("xbirds", args, opt, () => new Aviary(opt));
        }

        /// <summary>Writes the built-in birds as a theme, and tells the user.</summary>
        /// <param name="theme">The one in use. One from a folder counts as the European birds.</param>
        public static bool Export(string folder, string theme)
        {
            try { ThemeExport.Write(folder, theme == Theme.Australia ? Kind.AustralianWithYoung : Kind.EuropeanWithYoung); }
            catch (Exception e)
            {
                if (!(e is IOException || e is UnauthorizedAccessException || e is ExternalException)) throw;
                MessageBox.Show("Could not save the theme.\n\n" + e.Message, "xbirds", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            MessageBox.Show((theme == Theme.Australia ? "The Australian birds" : "The European birds") + " are now a theme in\n" + folder, "xbirds");
            return true;
        }
    }
}
