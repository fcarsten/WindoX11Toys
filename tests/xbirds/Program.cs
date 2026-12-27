using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace WindoX11Toys.XBirds.Tests
{
    /// <summary>
    /// Runs each test in a process of its own, several at the same time. The exit code is the number of
    /// tests that failed.
    /// </summary>
    internal static class Program
    {
        const int MostSeconds = 120;

        static readonly SortedDictionary<string, Action> tests = new SortedDictionary<string, Action>(StringComparer.Ordinal);

        [STAThread]
        static int Main(string[] args)
        {
            SettingsTests.AddTo(tests);
            DrawingTests.AddTo(tests);
            ThemeTests.AddTo(tests);
            LifeTests.AddTo(tests);
            SwoopTests.AddTo(tests);
            if (args.Length > 1 && args[0] == "-seed") { SimulatedDesktop.OtherSeed = int.Parse(args[1]); args = args.Skip(2).ToArray(); }
            if (args.Length == 2 && args[0] == "-run") return RunHere(args[1]);
            if (args.Length == 1 && args[0] == "-list") { foreach (string name in tests.Keys) Console.WriteLine(name); return 0; }
            List<string> wanted = tests.Keys.Where(n => args.Length == 0 || args.Any(n.Contains)).ToList();
            foreach (string a in args) if (!tests.Keys.Any(n => n.Contains(a))) { Console.WriteLine("There is no test called '" + a + "'"); return 1; }
            return RunAll(wanted);
        }

        static int RunHere(string name)
        {
            try { tests[name](); }
            catch (Exception e) { Check.That(false, e.ToString()); }
            return Check.Failures;
        }

        static int RunAll(List<string> names)
        {
            var clock = Stopwatch.StartNew();
            var failed = new List<string>();
            // Not all processors, because someone may be working on this PC.
            var some = new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) };
            Parallel.ForEach(names, some, name =>
            {
                string output;
                bool good = RunApart(name, out output);
                lock (failed)
                {
                    Console.WriteLine((good ? "passed  " : "FAILED  ") + name);
                    foreach (string line in output.Split('\n')) if (line.Trim() != "") Console.WriteLine("        " + line.TrimEnd());
                    if (!good) failed.Add(name);
                }
            });
            Console.WriteLine();
            Console.WriteLine("{0} of {1} tests passed in {2:0} s{3}", names.Count - failed.Count, names.Count, clock.Elapsed.TotalSeconds, failed.Count == 0 ? "" : ". Failed: " + string.Join(", ", failed));
            return failed.Count;
        }

        static bool RunApart(string name, out string output)
        {
            var start = new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName, "-seed " + SimulatedDesktop.OtherSeed + " -run " + name) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
            using (Process p = Process.Start(start))
            {
                try { p.PriorityClass = ProcessPriorityClass.BelowNormal; }
                catch (InvalidOperationException) { }        // it has ended already
                Task<string> text = p.StandardOutput.ReadToEndAsync();
                bool ended = p.WaitForExit(MostSeconds * 1000);
                if (!ended) { p.Kill(); p.WaitForExit(); }
                output = text.Result + (ended ? "" : "It did not end within " + MostSeconds + " s\n");
                return ended && p.ExitCode == 0;
            }
        }
    }

    internal static class Check
    {
        const int MostLines = 20;

        public static int Failures { get; private set; }

        /// <param name="what">What should be so.</param>
        public static void That(bool so, string what)
        {
            if (so) return;
            if (++Failures <= MostLines) Console.WriteLine("WRONG: " + what);
        }

        public static void Same(object wanted, object found, string what) { That(Equals(wanted, found), what + ": should be '" + wanted + "', but is '" + found + "'"); }

        /// <summary>Numbers that are good to know, but that nothing depends on.</summary>
        public static void Note(string text) { Console.WriteLine(text); }

        /// <summary>An empty folder that is deleted afterwards.</summary>
        public static void InFolder(Action<string> use)
        {
            string folder = Path.Combine(Path.GetTempPath(), "xbirds-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try { use(folder); }
            finally { Directory.Delete(folder, true); }
        }
    }
}
