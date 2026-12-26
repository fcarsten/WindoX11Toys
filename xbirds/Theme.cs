using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace WindoX11Toys.XBirds
{
    /// <summary>Something is wrong with the files of a theme. The message is for the user.</summary>
    internal sealed class ThemeException : Exception { public ThemeException(string message) : base(message) { } }

    /// <summary>
    /// Which kinds of birds there are, how they look and what sets them apart. A folder can add kinds, and
    /// replace or remove the built-in ones, see GRAPHICS.md. A file with a mistake is left out.
    /// </summary>
    internal sealed class Theme
    {
        public const string About = "theme.txt";
        /// <summary>Stands in the place of a folder for the Australian birds, which need no files.</summary>
        public const string Australia = "australia";
        /// <summary>The same for the European birds, which also come if there is no theme. "all" is the older name in theme.txt.</summary>
        public const string Europe = "europe";
        /// <summary>Follows the name of a bird in the name of the picture of its females.</summary>
        public const string Hen = "-female";

        public string Name { get; private set; }
        /// <summary>Those that come on their own, so without the young.</summary>
        public List<Kind> Kinds { get; private set; }
        /// <summary>What is wrong, one line each.</summary>
        public readonly List<string> Problems = new List<string>();

        /// <param name="folder">Null for the European birds, or <see cref="Australia"/>.</param>
        public Theme(string folder)
        {
            Name = "European birds";
            Kinds = Kind.European.ToList();
            if (folder == null) return;
            if (folder == Australia)
            {
                Name = "Australian birds";
                Kinds = Kind.Australian.ToList();
                return;
            }
            Name = Path.GetFileName(folder.TrimEnd('\\', '/'));
            try { Load(folder); }
            catch (Exception e)
            {
                if (!(e is IOException || e is UnauthorizedAccessException || e is System.Security.SecurityException || e is ArgumentException || e is NotSupportedException)) throw;
                Problems.Add("cannot read the folder: " + e.Message);
                Kinds = Kind.European.ToList();
            }
        }

        void Load(string folder)
        {
            if (!Directory.Exists(folder)) { Problems.Add("there is no folder '" + folder + "'"); return; }
            List<Kind> built = Kind.EuropeanWithYoung.ToList();
            string about = Path.Combine(folder, About);
            if (File.Exists(about)) Try(About, () =>
            {
                Entries e = Entries.Read(about);
                Name = e.Text("name") ?? Name;
                e.Text("author");
                e.Text("license");
                string keep = e.Text("builtin") ?? "all";
                string[] names = Entries.List(keep);
                foreach (string n in names) if (n != "all" && n != "none" && n != Europe && n != Australia && Kind.Known.All(k => k.Name != n)) throw new ThemeException("builtin: there is no built-in bird '" + n + "'");
                built = Kind.Known.Where(k => names.Contains(k.Name) || (Kind.EuropeanWithYoung.Contains(k) ? names.Contains("all") || names.Contains(Europe) : names.Contains(Australia))).ToList();
                // A bird that is named is wanted.
                foreach (Kind k in built.Where(k => k.Optional && names.Contains(k.Name)).ToArray())
                {
                    Kind wanted = k.Copy();
                    wanted.Optional = false;
                    built[built.IndexOf(k)] = wanted;
                }
                e.Finish();
            });
            var all = built.ToDictionary(k => k.Name);
            foreach (string file in Directory.GetFiles(folder, "*.txt").OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
            {
                string name = Path.GetFileNameWithoutExtension(file).ToLowerInvariant();
                if (name + ".txt" == About || name == "readme" || name == "license") continue;
                Try(Path.GetFileName(file), () => all[name] = ReadKind(file, name));
            }
            foreach (string file in Directory.GetFiles(folder, "*.png"))
                if (!File.Exists(Path.ChangeExtension(file, ".txt")) && !IsOfFemale(file)) Problems.Add(Path.GetFileName(file) + ": there is no text file for it");
            // The young are named, and may come from this folder too.
            foreach (Kind k in all.Values.ToList())
            {
                if (k.YoungName == null) continue;
                Kind young;
                if (!all.TryGetValue(k.YoungName, out young)) young = Kind.Known.FirstOrDefault(b => b.Name == k.YoungName);
                if (young != null && !young.IsYoung) young = null;
                if (young == null) Problems.Add(k.Name + ".txt: young: there is no '" + k.YoungName + "' that is like a chick");
                Kind with = k.Copy();
                with.Young = young;
                all[k.Name] = with;
            }
            Kinds = all.Values.Where(k => !k.IsYoung).ToList();
            if (Kinds.Count > 0) return;
            Problems.Add("there are no birds in it");
            Kinds = Kind.European.ToList();
        }

        static string FemaleOf(string file) { return Path.Combine(Path.GetDirectoryName(file), Path.GetFileNameWithoutExtension(file) + Hen + ".png"); }

        // Whether there is a bird that this picture of a female belongs to.
        static bool IsOfFemale(string file)
        {
            string name = Path.GetFileNameWithoutExtension(file);
            return name.EndsWith(Hen, StringComparison.OrdinalIgnoreCase) && File.Exists(Path.Combine(Path.GetDirectoryName(file), name.Substring(0, name.Length - Hen.Length) + ".txt"));
        }

        void Try(string file, Action read)
        {
            try { read(); }
            catch (ThemeException e) { Problems.Add(file + ": " + e.Message); }
        }

        static Kind ReadKind(string file, string name)
        {
            if (!Regex.IsMatch(name, "^[a-z0-9-]+$")) throw new ThemeException("the name may only have letters without accents, digits and hyphens");
            Entries e = Entries.Read(file);
            if (e.Number("format", 1, 1000, 0) != 1) throw new ThemeException("format: only 1 is known");
            string like = e.Text("like");
            Kind own = Kind.Known.FirstOrDefault(b => b.Name == name), model = like == null ? own : Kind.Known.FirstOrDefault(b => b.Name == like);
            if (model == null) throw new ThemeException(like == null ? "like: needs the name of a built-in bird, because '" + name + "' is none" : "like: there is no built-in bird '" + like + "'");
            Kind k = model.Copy();
            k.Name = name;
            // Only a bird that keeps the name of a built-in one may use its drawings.
            k.Figure = own == null ? null : own.Figure;
            k.Female = own == null ? null : own.Female;
            k.Speed = e.Number("speed", 50, 1000, k.Speed);
            k.Beat = e.Number("beat", 0.5, 30, k.Beat);
            k.Bounds = e.Flag("bounds", k.Bounds);
            k.Pace = e.Number("pace", 5, 400, k.Pace);
            k.Stride = e.Number("stride", 4, 400, k.Stride);
            k.Hops = e.Flag("hops", k.Hops);
            k.Notice = e.Number("notice", 0, 600, k.Notice);
            k.Shy = e.Number("shy", 0, 600, k.Shy);
            k.Close = e.Number("close", 0, 300, k.Close);
            k.Perches = e.Number("perches", 0, 1, k.Perches);
            k.Room = e.Number("room", 4, 150, k.Room);
            k.Share = e.Number("share", 0, 100, k.Share);
            k.Females = e.Number("females", 0, 1, k.Females);
            k.Single = e.Flag("single", k.Single);
            k.Optional = e.Flag("optional", false);
            k.Flocks = e.Flag("flocks", k.Flocks);
            k.Sides = e.Number("sides", 0, 1, k.Sides);
            k.Taps = e.Number("taps", 1, 30, k.Taps);
            k.Swoops = e.Flag("swoops", k.Swoops);
            ReadSeason(e.Text("season"), k);
            string takes = e.Text("takes");
            if (takes != null && (!Enum.TryParse(takes, true, out k.Takes) || !Enum.IsDefined(typeof(Prize), k.Takes))) throw new ThemeException("takes: needs nothing, lure or sausage");
            int[] group = e.Numbers("group", 2, 1, 20);
            if (group != null)
            {
                if (group[0] > group[1]) throw new ThemeException("group: the smaller number comes first");
                k.GroupLeast = group[0];
                k.GroupMost = group[1];
            }
            k.Chicks = (int)e.Number("chicks", 1, 10, k.Chicks);
            string young = e.Text("young");
            if (young != null) { k.YoungName = young == "none" ? null : young.ToLowerInvariant(); k.Young = null; }
            if (k.YoungName != null && (k.Flies || k.IsYoung)) throw new ThemeException("young: only birds like the partridge can have some");
            if (k.Flocks && (!k.Flies || k.Soars)) throw new ThemeException("flocks: not for birds like the " + model.Name);
            if (k.Swoops && (!k.Flies || k.Soars)) throw new ThemeException("swoops: not for birds like the " + model.Name);
            e.Text("author");
            e.Text("license");

            int[] cell = e.Numbers("cell", 2, 4, 256), anchor = e.Numbers("anchor", 2, 0, 256);
            int detail = (int)e.Number("detail", 1, 4, 1);
            string rows = e.Text("rows");
            var anchors = new Dictionary<string, Point>();
            foreach (string row in Sheet.Names)
            {
                int[] a = e.Numbers("anchor." + row, 2, 0, 256);
                if (a != null) anchors.Add(row, new Point(a[0], a[1]));
            }
            e.Finish();
            // Unless that is a bird of its own.
            string female = FemaleOf(file);
            bool two = File.Exists(female) && !File.Exists(Path.ChangeExtension(female, ".txt"));
            if (rows == null)
            {
                // Only other habits.
                if (own == null) throw new ThemeException("rows: is missing");
                if (cell != null || anchor != null || two || File.Exists(Path.ChangeExtension(file, ".png"))) throw new ThemeException("rows: is missing");
                return k;
            }
            if (cell == null) throw new ThemeException("cell: is missing");
            if (anchor == null) throw new ThemeException("anchor: is missing");
            string[] names = Entries.List(rows);
            foreach (string n in names) if (!Sheet.Names.Contains(n)) throw new ThemeException("rows: there is no animation '" + n + "'");
            if (names.Distinct().Count() != names.Length) throw new ThemeException("rows: one is there twice");
            if (own == null)
                foreach (string n in new[] { "stand", k.Flies ? "fly" : null, k.Clings ? "cling" : null, k.Soars ? "soar-above" : null })
                    if (n != null && !names.Contains(n)) throw new ThemeException("rows: a new bird like the " + model.Name + " needs '" + n + "'");
            k.Sheet = new Sheet(Path.ChangeExtension(file, ".png"), new Size(cell[0], cell[1]), new Point(anchor[0], anchor[1]), anchors, detail, names);
            if (!two) { k.Female = null; return k; }      // then all look like this picture
            try { k.FemaleSheet = new Sheet(female, k.Sheet.Cell, new Point(anchor[0], anchor[1]), anchors, detail, names); }
            catch (ThemeException wrong) { throw new ThemeException(Path.GetFileName(female) + ": " + wrong.Message); }
            return k;
        }

        // Two days like 09-01 11-15, or always.
        static void ReadSeason(string text, Kind k)
        {
            if (text == null) return;
            k.SeasonFrom = k.SeasonTo = 0;
            if (text.ToLowerInvariant() == "always") return;
            var days = new List<DateTime>();
            foreach (string part in Entries.List(text))
            {
                DateTime day;
                // In a leap year.
                if (DateTime.TryParseExact("2000-" + part, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day)) days.Add(day);
            }
            if (days.Count != 2 || Entries.List(text).Length != 2) throw new ThemeException("season: needs always, or two days like 09-01 11-15");
            k.SeasonFrom = days[0].Month * 100 + days[0].Day;
            k.SeasonTo = days[1].Month * 100 + days[1].Day;
        }

        /// <summary>A text file with a name and a value in each line.</summary>
        sealed class Entries
        {
            readonly Dictionary<string, string> values = new Dictionary<string, string>();

            public static Entries Read(string file)
            {
                var e = new Entries();
                if (new FileInfo(file).Length > 1 << 20) throw new ThemeException("the file is too large");
                int number = 0;
                foreach (string raw in File.ReadAllLines(file))
                {
                    number++;
                    string line = raw.Trim();
                    if (line == "" || line[0] == '#') continue;
                    int at = line.IndexOf('=');
                    if (at < 0) throw new ThemeException("line " + number + ": there is no '=' in it");
                    string name = line.Substring(0, at).Trim().ToLowerInvariant();
                    if (e.values.ContainsKey(name)) throw new ThemeException("line " + number + ": '" + name + "' is there twice");
                    e.values.Add(name, line.Substring(at + 1).Trim());
                }
                return e;
            }

            /// <summary>The words of a list, with commas or blanks in between.</summary>
            public static string[] List(string text) { return text.ToLowerInvariant().Split(new[] { ',', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries); }

            /// <summary>Takes an entry out, or returns null.</summary>
            public string Text(string name)
            {
                string v;
                if (!values.TryGetValue(name, out v)) return null;
                values.Remove(name);
                if (v == "") throw new ThemeException(name + ": the value is missing");
                return v;
            }

            public double Number(string name, double least, double most, double usual)
            {
                string t = Text(name);
                double v;
                if (t == null) return usual;
                if (double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && v >= least && v <= most) return v;
                throw new ThemeException(string.Format(CultureInfo.InvariantCulture, "{0}: needs a number from {1} to {2}", name, least, most));
            }

            public int[] Numbers(string name, int count, int least, int most)
            {
                string t = Text(name);
                if (t == null) return null;
                string[] parts = List(t);
                var v = new int[count];
                for (int i = 0; i < count; i++)
                    if (parts.Length != count || !int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out v[i]) || v[i] < least || v[i] > most)
                        throw new ThemeException(string.Format("{0}: needs {1} whole numbers from {2} to {3}", name, count, least, most));
                return v;
            }

            public bool Flag(string name, bool usual)
            {
                string t = Text(name);
                if (t == null) return usual;
                t = t.ToLowerInvariant();
                if (t != "yes" && t != "no") throw new ThemeException(name + ": needs yes or no");
                return t == "yes";
            }

            public void Finish() { if (values.Count > 0) throw new ThemeException("there is no entry '" + values.Keys.First() + "'"); }
        }
    }
}
