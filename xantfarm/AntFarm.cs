using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace WindoX11Toys.XAntFarm
{
    /// <summary>Runs one farm per screen and keeps them in the checkpoint file.</summary>
    internal sealed class AntFarm : LayerToy<FarmView>
    {
        const string Header = "xantfarm 1";
        const double SaveSeconds = 300, PokeCells = 6;

        readonly Options opt;
        readonly Random rnd = new Random();
        // Also those of screens that are not connected right now, so that they are still
        // there when the screen comes back.
        readonly Dictionary<string, Farm> farms = new Dictionary<string, Farm>();
        readonly Dictionary<string, int> saved = new Dictionary<string, int>();
        double sinceSave, sincePlan;
        Backdrop backdrop;                   // only for the classic style
        int backdropSeen;
        bool saveFailed;
        Native.POINT pointer;

        public AntFarm(Options opt) : base(opt, 40)
        {
            this.opt = opt;
            Native.GetCursorPos(out pointer);
            // Ticking "Keep the farm" lasts until it is unticked, however xantfarm is started.
            string usual = Options.DefaultCheckpoint;
            if (opt.Checkpoint == null && File.Exists(usual) && MayOverwrite(usual)) opt.Checkpoint = usual;
            if (opt.Checkpoint != null) Load();
        }

        protected override FarmView CreateScreen(int index, Rectangle floor, uint dpi, SurfaceMaker make)
        {
            foreach (string unused in farms.Where(f => f.Value.Dug == 0 && !Screens.Any(s => s.Farm == f.Value)).Select(f => f.Key).ToList())
                farms.Remove(unused);
            Size grid = FarmView.GridOf(opt, floor, dpi);
            string key = string.Format(CultureInfo.InvariantCulture, "{0} {1} {2}", index, grid.Width, grid.Height);
            Farm farm;
            if (!farms.TryGetValue(key, out farm)) farms[key] = farm = new Farm(grid.Width, grid.Height, rnd);
            farm.Fronts.ForEach(f => f.Diggers = 0);
            return new FarmView(opt, floor, dpi, farm, Background(FarmView.AreaOf(floor, farm, FarmView.CellOf(opt, dpi))), make);
        }

        Color[] Background(Rectangle area)
        {
            if (!opt.Classic) return new Color[0];
            if (backdrop == null) backdrop = new Backdrop();
            return backdrop.ColorsIn(area);
        }

        void WatchBackground()
        {
            if (backdrop == null) return;
            if (!opt.Classic) { backdrop.Dispose(); backdrop = null; return; }
            if (backdrop.Version == backdropSeen) return;
            backdropSeen = backdrop.Version;
            foreach (FarmView s in Screens) s.Suit(Background(s.Layer.Area));
        }

        protected override bool WorksHidden { get { return true; } }

        protected override void Update(double passed)
        {
            // The ants go on working behind the windows; that takes next to no time.
            double seconds = Math.Min(passed, 0.5);
            Rectangle poke = Poke();
            sincePlan += seconds;
            bool plan = sincePlan > 1;
            if (plan) sincePlan = 0;
            WatchBackground();
            foreach (FarmView s in Screens)
            {
                while (s.Ants.Count < opt.Ants) s.Ants.Add(new Ant(s.Farm, rnd));
                while (s.Ants.Count > opt.Ants) { s.Ants[s.Ants.Count - 1].Leave(); s.Ants.RemoveAt(s.Ants.Count - 1); }
                if (!Still)
                {
                    s.Farm.Pass(seconds);
                    if (plan) s.Farm.PlanWork(Math.Max(1, Math.Min(6, opt.Ants / 5)));
                    if (!poke.IsEmpty) Scare(s, poke.Location);
                    foreach (Ant a in s.Ants) a.Step(seconds * opt.Cycles);
                }
                if (!s.Covered) s.Render(Still ? 0 : seconds);
            }
            sinceSave += seconds;
            if (sinceSave > SaveSeconds) Save();
        }

        // Where the pointer has moved to, if it is over the desktop, or empty.
        Rectangle Poke()
        {
            Native.POINT p;
            if (!Native.GetCursorPos(out p) || (p.X == pointer.X && p.Y == pointer.Y)) return Rectangle.Empty;
            pointer = p;
            return Desk.Covers.Any(r => r.Contains(p.X, p.Y)) ? Rectangle.Empty : new Rectangle(p.X, p.Y, 1, 1);
        }

        static void Scare(FarmView s, Point at)
        {
            if (!s.Layer.Area.Contains(at)) return;
            double x = (double)(at.X - s.Layer.Area.X) / s.CellSize - 0.5, y = (double)(at.Y - s.Layer.Area.Y) / s.CellSize - 0.5;
            foreach (Ant a in s.Ants)
                if ((a.X - x) * (a.X - x) + (a.Y - y) * (a.Y - y) < PokeCells * PokeCells) a.Scare(x, y);
        }

        // ---- Checkpoint -------------------------------------------------------------------

        /// <summary>False if the file is there but was not written by xantfarm.</summary>
        public static bool MayOverwrite(string file)
        {
            try
            {
                if (!File.Exists(file) || new FileInfo(file).Length == 0) return true;
                using (var r = new StreamReader(file)) return r.ReadLine() == Header;
            }
            catch (Exception e) { if (IsFileError(e)) return false; throw; }
        }

        static bool IsFileError(Exception e) { return e is IOException || e is UnauthorizedAccessException || e is System.Security.SecurityException; }

        void Load()
        {
            try
            {
                if (!File.Exists(opt.Checkpoint)) return;
                using (var r = new StreamReader(opt.Checkpoint))
                {
                    if (r.ReadLine() != Header) return;
                    for (string line = r.ReadLine(); line != null; line = r.ReadLine())
                    {
                        string[] w = line.Split(' ');
                        if (w.Length != 4 || w[0] != "farm") throw new FormatException("farm expected");
                        int index = int.Parse(w[1], CultureInfo.InvariantCulture);
                        int width = int.Parse(w[2], CultureInfo.InvariantCulture), height = int.Parse(w[3], CultureInfo.InvariantCulture);
                        if (index < 0 || width < 40 || height < Farm.Headroom + 20 || width > 10000 || height > 10000) throw new FormatException("bad size");
                        string key = string.Format(CultureInfo.InvariantCulture, "{0} {1} {2}", index, width, height);
                        Farm farm = Farm.Read(r, width, height, rnd);
                        farms[key] = farm;
                        saved[key] = farm.Version;
                    }
                }
            }
            catch (Exception e)
            {
                if (!IsFileError(e) && !(e is FormatException) && !(e is OverflowException)) throw;
                farms.Clear();
                saved.Clear();
                // Start again, but leave the user a chance to repair an edited file.
                try { File.Copy(opt.Checkpoint, opt.Checkpoint + ".bad", true); }
                catch (Exception e2) { if (!IsFileError(e2)) throw; }
            }
        }

        void Save()
        {
            sinceSave = 0;
            if (opt.Checkpoint == null) return;
            var keep = farms.Where(f => f.Value.Dug > 0).ToList();
            int version;
            if (keep.Count == saved.Count && keep.All(f => saved.TryGetValue(f.Key, out version) && version == f.Value.Version)) return;
            try
            {
                if (!MayOverwrite(opt.Checkpoint)) throw new IOException("Not an ant farm");
                Directory.CreateDirectory(Path.GetDirectoryName(opt.Checkpoint));
                // Written next to it first, so that a crash cannot leave half a farm.
                string temp = opt.Checkpoint + ".new";
                using (var w = new StreamWriter(temp))
                {
                    w.WriteLine(Header);
                    foreach (var f in keep) { w.WriteLine("farm " + f.Key); f.Value.Write(w); }
                }
                if (File.Exists(opt.Checkpoint)) File.Replace(temp, opt.Checkpoint, null); else File.Move(temp, opt.Checkpoint);
                saved.Clear();
                foreach (var f in keep) saved[f.Key] = f.Value.Version;
                saveFailed = false;
            }
            catch (Exception e) { if (!IsFileError(e)) throw; saveFailed = true; }
        }

        // ---- Tray -------------------------------------------------------------------------

        public override string Status
        {
            get
            {
                if (DelayLeft > 0) return "The ants arrive in " + Math.Ceiling(DelayLeft / 60) + " min";
                if (saveFailed) return "Cannot save the farm";
                if (Paused) return "Paused";
                if (Screens.Count == 0) return "Starting";
                return "Dug " + Screens.Average(s => 100.0 * Math.Min(s.Farm.Dug, s.Farm.MostDug) / s.Farm.MostDug).ToString("0") + "% of the farm";
            }
        }

        public override void BuildMenu(ToyMenu menu)
        {
            menu.Toggle("&Pause", () => Paused, on => Paused = on);
            menu.Submenu("&Ants", new[] { 5, 10, 20, 50, 100 }.Select(n =>
                Choice(n + " per screen", () => opt.Ants == n, () => opt.Ants = n)).ToArray());
            menu.Submenu("&Speed", Speed("&Slow", 8), Speed("&Normal", 15), Speed("&Fast", 30), Speed("&Very fast", 60));
            menu.Submenu("S&oil", Soil("&Shallow", 20), Soil("&Medium", 35), Soil("&Deep", 60));
            menu.Submenu("S&tyle", Style("&Modern", false), Style("&Classic", true));
            menu.Toggle("&Keep the farm for next time", () => opt.Checkpoint != null, Keep);
            menu.Command("Start a &new farm...", StartAgain);
            AddBehindIcons(menu);
        }

        static Tuple<string, Func<bool>, Action> Choice(string text, Func<bool> get, Action set) { return Tuple.Create(text, get, set); }

        Tuple<string, Func<bool>, Action> Speed(string text, double cycles)
        {
            return Choice(text, () => opt.Cycles == cycles, () => opt.Cycles = cycles);
        }

        Tuple<string, Func<bool>, Action> Soil(string text, int percent)
        {
            return Choice(text, () => opt.Soil == percent, () => { opt.Soil = percent; RebuildScreens(); });
        }

        Tuple<string, Func<bool>, Action> Style(string text, bool classic)
        {
            return Choice(text, () => opt.Classic == classic, () => { opt.Classic = classic; RebuildScreens(); });
        }

        void Keep(bool on)
        {
            string usual = Options.DefaultCheckpoint;
            if (!on && opt.Checkpoint == usual && MayOverwrite(usual))
            {
                try { File.Delete(usual); }
                catch (Exception e) { if (!IsFileError(e)) throw; }
            }
            opt.Checkpoint = on ? usual : null;
            saved.Clear();
            saveFailed = false;
            Save();
        }

        void StartAgain()
        {
            if (MessageBox.Show("Do you want to replace the farm on every screen with a new one?", "xantfarm",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            foreach (string key in farms.Where(f => Screens.Any(s => s.Farm == f.Value)).Select(f => f.Key).ToList()) farms.Remove(key);
            RebuildScreens();
        }

        protected override string LogLine
        {
            get
            {
                return string.Join(" ", Screens.Select(s => string.Format("[{0} covered={1} ants={2} dug={3}/{4} fronts={5} entrances={6}]",
                    s.Layer.Area, s.Covered, s.Ants.Count, s.Farm.Dug, s.Farm.MostDug, s.Farm.Fronts.Count, s.Farm.Entrances.Count)));
            }
        }

        public override Bitmap IconImage() { return FarmView.Icon(32, opt); }

        public override void Dispose()
        {
            Save();
            if (backdrop != null) backdrop.Dispose();
            base.Dispose();
        }
    }
}
