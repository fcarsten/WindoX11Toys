using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;

namespace WindoX11Toys.XBirds.Tests
{
    /// <summary>Themes in folders: saving the built-in birds as one, and what people can do wrong.</summary>
    internal static class ThemeTests
    {
        public static void AddTo(IDictionary<string, Action> tests)
        {
            tests.Add("theme-europe", () => SaveAndLoad(Kind.EuropeanWithYoung));
            tests.Add("theme-australia", () => SaveAndLoad(Kind.AustralianWithYoung));
            tests.Add("theme-mistakes", Mistakes);
            tests.Add("theme-optional", Optional);
        }

        // Every picture that a file can hold must be the same as before.
        static void SaveAndLoad(IEnumerable<Kind> built)
        {
            Check.InFolder(folder =>
            {
                ThemeExport.Write(folder, built);
                var theme = new Theme(folder);
                Check.Same("", string.Join("; ", theme.Problems), "problems");
                List<Kind> loaded = theme.Kinds.Concat(theme.Kinds.Where(k => k.Young != null).Select(k => k.Young)).ToList();
                Check.Same(string.Join(" ", built.Select(k => k.Name).OrderBy(n => n)), string.Join(" ", loaded.Select(k => k.Name).OrderBy(n => n)), "birds");
                int pictures = 0;
                foreach (Kind now in loaded)
                {
                    Kind was = built.First(k => k.Name == now.Name);
                    // These hold the drawings, which are compared below.
                    var drawings = new[] { "Figure", "Female", "Sheet", "FemaleSheet", "Young" };
                    foreach (FieldInfo f in typeof(Kind).GetFields(BindingFlags.Public | BindingFlags.Instance).Where(f => !drawings.Contains(f.Name)))
                        Check.Same(f.GetValue(was), f.GetValue(now), now.Name + ", " + f.Name);
                    Check.Same(was.Female != null, now.FemaleSheet != null, now.Name + " has a picture for the females");
                    foreach (int size in new[] { 1, 2, 3 })
                    {
                        pictures += Compare(now.Name, new BirdArt(was.Figure(), size), new SheetArt(now.Sheet, size, null), PosesInFile(now));
                        if (was.Female != null && now.FemaleSheet != null) pictures += Compare("female " + now.Name, new BirdArt(was.Female(), size), new SheetArt(now.FemaleSheet, size, null), PosesInFile(now));
                    }
                }
                Check.That(pictures > 5000, "only " + pictures + " pictures were compared");
                Check.Note(pictures + " pictures compared");
            });
        }

        static int Compare(string name, IBirdArt was, IBirdArt now, IEnumerable<Pose> poses)
        {
            int n = 0;
            foreach (Pose p in poses)
            {
                Check.That(AreSame(was.Get(p), now.Get(p)), name + " looks different: " + p.Act + " " + p.Frame + " " + p.Look);
                n++;
            }
            return n;
        }

        static IEnumerable<Pose> PosesInFile(Kind k)
        {
            foreach (Act act in Enum.GetValues(typeof(Act)))
            {
                bool above = act >= Act.Soar;
                if (act == Act.Sleep || ((above || act == Act.Strike) && !k.Soars) || (act == Act.Walk && k.Hops) || (act == Act.Cling && !k.Clings) || (act >= Act.Perch && !k.Flies) || (act == Act.Bound && !k.Bounds)) continue;
                bool cycle = new Pose(act).IsCycle, two = act == Act.Peck || act == Act.Shuffle || act == Act.Flutter || act == Act.Brake || act == Act.Cling;
                for (int frame = 0; frame < (cycle ? Pose.FullCycle : two ? 2 : 1); frame += cycle ? 7 : 1)
                    foreach (Look look in Enum.GetValues(typeof(Look)))
                    {
                        bool looks = act == Act.Stand || (act == Act.Cling && frame == 0) || (act == Act.Perch && look <= Look.Front);
                        if (look != Look.Ahead && !looks) continue;
                        yield return new Pose(act, above ? BirdArt.FromAbove : frame, act == Act.Flutter ? Look.Front : look);
                    }
            }
        }

        // The edges around them may have another size.
        static bool AreSame(Picture a, Picture b)
        {
            int left = Math.Max(a.FeetX, b.FeetX), top = Math.Max(a.FeetY, b.FeetY);
            int right = Math.Max(a.Sprite.Width - a.FeetX, b.Sprite.Width - b.FeetX), bottom = Math.Max(a.Sprite.Height - a.FeetY, b.Sprite.Height - b.FeetY);
            for (int y = -top; y < bottom; y++)
                for (int x = -left; x < right; x++) if (PixelAt(a, x, y) != PixelAt(b, x, y)) return false;
            return true;
        }

        static uint PixelAt(Picture p, int x, int y)
        {
            x += p.FeetX;
            y += p.FeetY;
            return x < 0 || y < 0 || x >= p.Sprite.Width || y >= p.Sprite.Height ? 0 : p.Sprite.Pixels[y * p.Sprite.Width + x];
        }

        // ---- Mistakes ----

        /// <summary>A theme with nothing but a robin, to break in different ways.</summary>
        sealed class Robin
        {
            public string Folder;

            public string File(string name) { return Path.Combine(Folder, name); }
            public void Replace(string old, string now)
            {
                string text = System.IO.File.ReadAllText(File("robin.txt"));
                Check.That(text.Contains(old), "robin.txt no longer has '" + old + "' in it, so this test needs a change");
                System.IO.File.WriteAllText(File("robin.txt"), text.Replace(old, now));
            }
            public void Add(string line) { System.IO.File.AppendAllText(File("robin.txt"), "\r\n" + line + "\r\n"); }
            public void Write(string name, string text) { System.IO.File.WriteAllText(File(name), text); }
            public void Delete(string name) { System.IO.File.Delete(File(name)); }
            public void Copy(string from, string to) { System.IO.File.Copy(File(from), File(to)); }
            public void Rename(string name)
            {
                System.IO.File.Move(File("robin.txt"), File(name + ".txt"));
                System.IO.File.Move(File("robin.png"), File(name + ".png"));
            }
        }

        static void Mistakes()
        {
            Check.InFolder(folder =>
            {
                string good = Path.Combine(folder, "good");
                ThemeExport.Write(good, Kind.EuropeanWithYoung);
                int n = 0;
                // The message has to name what is wrong, or be null if nothing is. The other birds still come.
                Action<string, string, Action<Robin>, int> with = (what, message, change, birds) =>
                {
                    var r = new Robin { Folder = Path.Combine(folder, "robin" + n++) };
                    Directory.CreateDirectory(r.Folder);
                    foreach (string f in new[] { "robin.txt", "robin.png" }) File.Copy(Path.Combine(good, f), r.File(f));
                    change(r);
                    var theme = new Theme(r.Folder);
                    string found = string.Join("; ", theme.Problems);
                    if (message == null) Check.Same("", found, what + ": problems"); else Check.That(found.Contains(message), what + ": should say '" + message + "', but says '" + found + "'");
                    Check.Same(birds, theme.Kinds.Count, what + ": number of birds");
                };
                Action<string, string, Action<Robin>> test = (what, message, change) => with(what, message, change, Kind.European.Length);

                test("unchanged", null, r => { });
                test("only habits", null, r => { r.Delete("robin.png"); r.Write("robin.txt", "format = 1\nshare = 9"); });
                with("a new bird", null, r => r.Rename("gull"), Kind.European.Length + 1);
                test("a new bird that is like none", "like:", r => { r.Replace("like    = robin", ""); r.Rename("gull"); });

                test("no picture", "there is no picture 'robin.png'", r => r.Delete("robin.png"));
                test("the picture is a text", "not a picture", r => r.Write("robin.png", "hello"));
                test("the picture is cut off", "robin.txt:", r => { byte[] all = File.ReadAllBytes(r.File("robin.png")); File.WriteAllBytes(r.File("robin.png"), all.Take(all.Length / 3).ToArray()); });
                test("a row is missing", "the picture has", r => r.Replace("stand, walk", "stand"));
                test("a row is unknown", "'wlak'", r => r.Replace("walk", "wlak"));
                test("a picture without a text", "emu.png", r => r.Copy("robin.png", "emu.png"));

                test("letters for a number", "cell:", r => r.Replace("cell    = ", "cell    = x"));
                test("a number that is too large", "speed:", r => r.Replace("speed   = 300", "speed   = 9e99"));
                test("a number that is none", "speed:", r => r.Replace("speed   = 300", "speed   = NaN"));
                test("sides", "sides:", r => r.Add("sides = 2"));
                test("an unknown entry", "'pase'", r => r.Replace("pace", "pase"));
                test("a line without =", "line 3", r => r.Replace("like    = robin", "like robin"));

                test("a season", null, r => r.Add("swoops = yes\r\nseason = 11-15 02-01\r\ntakes = sausage"));
                test("a season with a wrong day", "season:", r => r.Add("season = 13-01 02-01"));
                test("a season of one day", "season:", r => r.Add("season = 09-01"));
                test("takes something unknown", "takes:", r => r.Add("takes = pizza"));
                test("takes a number", "takes:", r => r.Add("takes = 7"));
                test("a partridge that swoops", "swoops:", r => { r.Replace("like    = robin", "like    = partridge"); r.Add("swoops = yes"); });

                test("a female", null, r => { r.Copy("robin.png", "robin-female.png"); r.Add("females = 0.3"); });
                test("too many females", "females:", r => r.Add("females = 2"));
                test("the female is a text", "robin-female.png", r => r.Write("robin-female.png", "hello"));
                test("the female has another size", "robin-female.png", r => { using (var b = new Bitmap(40, 40)) b.Save(r.File("robin-female.png")); });
                test("a female without a male", "emu-female.png", r => r.Copy("robin.png", "emu-female.png"));

                test("built-in birds that are not there", "'moa'", r => r.Write("theme.txt", "builtin = moa"));
                with("one Australian bird", null, r => r.Write("theme.txt", "builtin = emu"), 2);
                test("no birds at all", "there are no birds in it", r => { r.Delete("robin.png"); r.Delete("robin.txt"); r.Write("theme.txt", "builtin = none"); });
                Check.That(new Theme(Path.Combine(folder, "nowhere")).Problems.Count == 1, "a folder that does not exist should be a problem");
            });
        }

        // The budgerigar comes only if the user or a theme wants it.
        static void Optional()
        {
            var australia = new Theme(Theme.Australia);
            var options = new Options();
            Kind budgerigar = australia.Kinds.First(k => k.Name == "budgerigar"), parrot = australia.Kinds.First(k => k.Name == "red-rumped-parrot");
            Check.That(!options.Wants(budgerigar) && options.Wants(parrot), "only the budgerigar is off at first");
            options.Switch(budgerigar);
            Check.Same("-with budgerigar", options.ToArguments(), "saved after ticking it");
            Check.That(SettingsTests.Parse(options.ToArguments()).Wants(budgerigar), "it is on after loading that");
            options.Switch(budgerigar);
            options.Switch(parrot);
            Check.Same("-without red-rumped-parrot", options.ToArguments(), "saved after unticking another one");
            options.Switch(parrot);
            Check.Same("", options.ToArguments(), "saved when all is as at first");
            Options both = SettingsTests.Parse("-with budgerigar -without budgerigar");
            Check.That(!both.Wants(budgerigar), "-without is stronger than -with");
            both.Switch(budgerigar);
            Check.That(both.Wants(budgerigar), "ticking it helps against both");

            Check.InFolder(folder =>
            {
                Func<string, string> wanted = about =>
                {
                    File.WriteAllText(Path.Combine(folder, Theme.About), about);
                    return string.Join(" ", new Theme(folder).Kinds.Where(new Options().Wants).Select(k => k.Name));
                };
                Check.That(!wanted("builtin = australia").Contains("budgerigar"), "a theme with the Australian birds has it only on request");
                Check.That(wanted("builtin = australia, budgerigar").Contains("budgerigar"), "a theme that names it has it");
                Check.Same("budgerigar", wanted("builtin = budgerigar"), "a theme with nothing else");
                Check.That(budgerigar.Optional, "that must not change the built-in one");
                File.WriteAllText(Path.Combine(folder, "budgerigar.txt"), "format = 1\r\noptional = yes\r\n");
                Check.Same("", wanted("builtin = none"), "a theme that makes it optional");
            });
        }
    }
}
