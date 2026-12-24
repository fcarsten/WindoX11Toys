using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace WindoX11Toys
{
    /// <summary>
    /// Keeps what the user has chosen for the next start, written like the command line. A start
    /// with options of its own neither uses nor changes that, so that it is good for trying things.
    /// </summary>
    internal sealed class Settings
    {
        readonly string file, title;
        readonly ToyOptions opt;
        string saved, seen;

        /// <summary>False while options from the command line are in force.</summary>
        public bool Keeping { get; private set; }

        public static string FileFor(string program)
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WindoX11Toys", program + "-settings.txt");
        }

        /// <param name="opt">Gets the settings. Must be untouched.</param>
        public Settings(string program, string file, ToyOptions opt)
        {
            title = "# Settings of " + program + ", written like its command line options. Delete this file to forget them.";
            this.file = file;
            this.opt = opt;
        }

        /// <param name="args">Of the command line, which must be valid.</param>
        public void Load(string[] args)
        {
            ToyOptions given = opt.Fresh();
            given.Parse(args);
            Keeping = !given.HasOwn;
            if (given.Reset) Forget();
            string[] kept = Keeping ? Read() : null;
            if (kept != null && IsValid(kept)) opt.Parse(kept);
            opt.DelayMinutes = 0;
            opt.Parse(args);
            saved = seen = opt.ToArguments();
        }

        string[] Read()
        {
            try { return File.Exists(file) ? Split(string.Join(" ", File.ReadAllLines(file).Where(l => !l.StartsWith("# ")))) : null; }
            catch (Exception e) { if (!IsFileError(e)) throw; return null; }
        }

        // It may come from another version, or someone has edited it. Then the defaults have to do.
        bool IsValid(string[] kept)
        {
            try { opt.Fresh().Parse(kept); return true; }
            catch (ArgumentException) { return false; }
        }

        /// <summary>Takes over the options of an old sign-in entry, unless there are settings already.</summary>
        public void Adopt(string arguments)
        {
            if (File.Exists(file) || !IsValid(Split(arguments))) return;
            ToyOptions old = opt.Fresh();
            old.Parse(Split(arguments));
            Write(old.ToArguments());
        }

        /// <summary>To be called now and then. Saves a change once it is complete, for example after dragging.</summary>
        public void Check()
        {
            if (!Keeping) return;
            string now = opt.ToArguments();
            if (now != saved && now == seen) TryWrite(now);
            seen = now;
        }

        /// <summary>To be called at the end.</summary>
        public void Finish()
        {
            string now = opt.ToArguments();
            if (Keeping && now != saved) TryWrite(now);
        }

        /// <summary>Keeps the present options from now on, even if they are from the command line.</summary>
        public void KeepThese()
        {
            Write(opt.ToArguments());
            Keeping = true;
        }

        void TryWrite(string arguments)
        {
            try { Write(arguments); }
            catch (Exception e) { if (!IsFileError(e)) throw; saved = arguments; }      // not again and again
        }

        void Write(string arguments)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            string temp = file + ".new";
            File.WriteAllLines(temp, new[] { title, arguments });
            if (File.Exists(file)) File.Replace(temp, file, null); else File.Move(temp, file);
            saved = seen = arguments;
        }

        void Forget()
        {
            try { File.Delete(file); }
            catch (Exception e) { if (!IsFileError(e)) throw; }
        }

        static bool IsFileError(Exception e) { return e is IOException || e is UnauthorizedAccessException || e is System.Security.SecurityException; }

        /// <summary>Takes a command line apart. Quotes hold together what has spaces in it.</summary>
        public static string[] Split(string arguments)
        {
            var parts = new List<string>();
            foreach (Match m in Regex.Matches(arguments, "\"([^\"]*)\"|[^\\s\"]+")) parts.Add(m.Groups[1].Success ? m.Groups[1].Value : m.Value);
            return parts.ToArray();
        }
    }
}
