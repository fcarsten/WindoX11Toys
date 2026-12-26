using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;

namespace WindoX11Toys.XAntFarm
{
    internal enum Cell : byte { Sky, Tunnel, Dirt, Sand, Rock }

    /// <summary>The world of one screen: a grid of cells, and the places where the ants dig.</summary>
    internal sealed class Farm
    {
        public const int Headroom = 45;      // rows above the soil, for the hills
        const int Shallow = 8;               // rows of soil that stay above a tunnel
        const int Mouth = 2;                 // columns to each side of an entrance that sand stays out of

        /// <summary>A place where a tunnel or chamber is being dug.</summary>
        public sealed class Front
        {
            public double X, Y, Angle, Drift;
            public int Left;                 // bites until it is finished
            public bool Shaft;               // still going straight down from the surface
            public double RadiusX, RadiusY;  // of the chamber, or 0 for a tunnel
            public int Diggers;
            public Field Way;
        }

        /// <summary>The number of steps from every cell to the nearest goal, or -1.</summary>
        public sealed class Field
        {
            public int[] Steps;
            public int Version = -1;
            public double Age;
        }

        public readonly int Width, Height;
        public readonly List<int> Entrances = new List<int>();
        public readonly List<Front> Fronts = new List<Front>();
        public readonly Field Outside = new Field { Age = 1e9 };
        public int Dug { get; private set; }
        /// <summary>Changes since they were last drawn, in cells.</summary>
        public readonly List<Rectangle> Changed = new List<Rectangle>();
        /// <summary>Counts the changes.</summary>
        public int Version { get; private set; }

        readonly Cell[] cells;
        readonly int[] top;                  // the highest solid cell of each column
        readonly int[] queue;
        readonly Random rnd;

        public Farm(int width, int height, Random rnd)
        {
            Width = width;
            Height = height;
            this.rnd = rnd;
            cells = new Cell[width * height];
            top = new int[width];
            queue = new int[width * height];
            double a = rnd.NextDouble() * 6, b = rnd.NextDouble() * 6;
            for (int x = 0; x < width; x++)
            {
                top[x] = Headroom + (int)Math.Round(1.6 * Math.Sin(a + x / 37.0) + 1.1 * Math.Sin(b + x / 13.0));
                for (int y = top[x]; y < height; y++) cells[y * width + x] = Cell.Dirt;
            }
            AddRocks();
        }

        // Boulders, more of them further down, which the ants have to dig around.
        void AddRocks()
        {
            const int CellsPerRock = 2400, Apart = 5;
            int first = Headroom + Shallow + 6, rows = Height - first;
            for (int n = Width * Math.Max(0, rows) / CellsPerRock; n > 0; n--)
            {
                double rx = 3 + 6 * rnd.NextDouble() * rnd.NextDouble() + 2 * rnd.NextDouble(), ry = rx * (0.55 + 0.25 * rnd.NextDouble());
                double a = rnd.NextDouble() * 6, b = rnd.NextDouble() * 6;
                for (int tries = 0; tries < 10; tries++)
                {
                    int cx = rnd.Next(Width), cy = first + (int)(rows * Math.Sqrt(rnd.NextDouble()));
                    if (!IsAllDirt(cx, cy, (int)(rx * 1.3) + Apart, (int)(ry * 1.3) + Apart)) continue;
                    for (int y = Math.Max(0, cy - (int)(ry * 1.3)); y <= Math.Min(Height - 1, cy + ry * 1.3); y++)
                        for (int x = Math.Max(0, cx - (int)(rx * 1.3)); x <= Math.Min(Width - 1, cx + rx * 1.3); x++)
                        {
                            double dx = (x - cx) / rx, dy = (y - cy) / ry, angle = Math.Atan2(dy, dx);
                            double edge = 1 + 0.16 * Math.Sin(2 * angle + a) + 0.12 * Math.Sin(3 * angle + b);
                            if (dx * dx + dy * dy <= edge * edge) cells[y * Width + x] = Cell.Rock;
                        }
                    break;
                }
            }
        }

        bool IsAllDirt(int cx, int cy, int rx, int ry)
        {
            if (cy - ry < Headroom + Shallow) return false;
            for (int y = cy - ry; y <= Math.Min(Height - 1, cy + ry); y++)
                for (int x = Math.Max(0, cx - rx); x <= Math.Min(Width - 1, cx + rx); x++)
                    if (this[x, y] != Cell.Dirt) return false;
            return true;
        }

        public Cell this[int x, int y] { get { return cells[y * Width + x]; } }

        /// <summary>When this much is dug, the farm is finished.</summary>
        public int MostDug { get { return Width * (Height - Headroom) / 5; } }
        public bool Finished { get { return Dug >= MostDug; } }

        bool Inside(int x, int y) { return x >= 0 && y >= 0 && x < Width && y < Height; }

        public bool IsSolid(int x, int y)
        {
            if (y >= Height) return true;
            return Inside(x, y) && cells[y * Width + x] >= Cell.Dirt;
        }

        /// <summary>True where an ant can hold on to something.</summary>
        public bool CanStand(int x, int y)
        {
            if (!Inside(x, y)) return false;
            Cell c = cells[y * Width + x];
            if (c >= Cell.Dirt) return false;
            int reach = c == Cell.Tunnel ? 2 : 1;
            for (int dy = -reach; dy <= reach; dy++)
                for (int dx = -reach; dx <= reach; dx++)
                    if (IsSolid(x + dx, y + dy)) return true;
            return false;
        }

        public int TopOf(int x) { return top[x]; }

        public bool InMouth(int x) { return Entrances.Any(e => Math.Abs(e - x) <= Mouth); }

        public bool IsOutside(int x, int y) { return this[x, y] == Cell.Sky && !InMouth(x); }

        void Set(int x, int y, Cell c)
        {
            cells[y * Width + x] = c;
            if (Changed.Count >= 1000)
            {
                Rectangle all = Changed.Aggregate(Rectangle.Union);
                Changed.Clear();
                Changed.Add(all);
            }
            Changed.Add(new Rectangle(x, y, 1, 1));
            Version++;
        }

        // ---- Sand -----------------------------------------------------------------------

        /// <summary>Drops a grain, which rolls down until the slope is gentle enough.</summary>
        public void AddSand(int x)
        {
            x = Math.Max(0, Math.Min(Width - 1, x));
            for (int i = 1; InMouth(x) && i < 20; i++) x = Math.Max(0, Math.Min(Width - 1, x + (i % 2 == 0 ? i : -i)));
            if (InMouth(x)) return;
            int first = rnd.Next(2) * 2 - 1;
            while (true)
            {
                int to = Roll(x, first);
                if (to == x) to = Roll(x, -first);
                if (to == x) break;
                x = to;
            }
            if (top[x] < 6) return;          // blown away
            Set(x, --top[x], Cell.Sand);
            foreach (int e in Entrances) if (Math.Abs(e - x) == Mouth + 1) LineMouth(e);
        }

        // Every move goes further down, so this comes to an end.
        int Roll(int x, int side)
        {
            for (int d = 1; d <= 3; d++)
            {
                int n = x + d * side;
                if (n < 0 || n >= Width || InMouth(n)) return x;
                if (top[n] > top[x]) return n;
            }
            return x;
        }

        // Where sand has piled up on both sides, the entrance becomes a longer tunnel.
        void LineMouth(int e)
        {
            int left = e - Mouth - 1, right = e + Mouth + 1;
            if (left < 0 || right >= Width) return;
            for (int y = Math.Max(top[left], top[right]); y < Height; y++)
            {
                bool more = false;
                for (int x = left + 1; x < right; x++)
                    if (this[x, y] == Cell.Sky) { Set(x, y, Cell.Tunnel); more = true; }
                if (!more) return;
            }
        }

        /// <summary>Takes a loose grain off the surface, away from the entrances. Never leaves a spike standing.</summary>
        public bool TakeSand(int x)
        {
            if (top[x] >= Height || this[x, top[x]] != Cell.Sand || Entrances.Any(e => Math.Abs(e - x) < 6)) return false;
            if ((x > 0 && top[x - 1] < top[x]) || (x < Width - 1 && top[x + 1] < top[x])) return false;
            Set(x, top[x]++, Cell.Sky);
            return true;
        }

        // ---- Digging --------------------------------------------------------------------

        /// <summary>Finds a new place to dig if there are fewer than wanted.</summary>
        public void PlanWork(int wanted)
        {
            if (Finished || Fronts.Count >= wanted) return;
            int mostEntrances = Math.Min(1 + Dug / 900, Math.Max(1, Width / 110));
            if (Entrances.Count < mostEntrances && StartEntrance()) return;
            if (Entrances.Count > 0 && Fronts.Count == Fronts.Count(f => !f.Shaft)) StartBranch();
        }

        bool StartEntrance()
        {
            for (int tries = 0; tries < 30; tries++)
            {
                int x = Width / 12 + rnd.Next(Math.Max(1, Width - Width / 6));
                if (x < 8 || x >= Width - 8 || this[x, top[x]] != Cell.Dirt) continue;
                if (Entrances.Any(e => Math.Abs(e - x) < 60)) continue;
                Entrances.Add(x);
                AddShaft(x, top[x] - 1);
                return true;
            }
            return false;
        }

        void AddShaft(int x, int y)
        {
            Fronts.Add(new Front { X = x, Y = y, Angle = Math.PI / 2, Drift = Lean(0.5), Shaft = true, Left = 45 + rnd.Next(40) });
        }

        double Lean(double most) { return Math.PI / 2 + (rnd.NextDouble() * 2 - 1) * most; }

        void StartBranch()
        {
            bool deep = false;
            for (int tries = 0; tries < 3000; tries++)
            {
                int x = rnd.Next(Width), y = Headroom + Shallow + rnd.Next(Math.Max(1, Height - Headroom - Shallow));
                if (y >= Height || this[x, y] != Cell.Tunnel) continue;
                deep = true;
                // Mostly sideways and a little down.
                double angle = (rnd.Next(2) == 0 ? 0 : Math.PI) + (rnd.NextDouble() - 0.5) * 1.6;
                if (Math.Sin(angle) < -0.3) angle = -angle;
                if (!IsDirtAhead(x, y, angle, 3, 11, 3)) continue;
                Fronts.Add(new Front { X = x, Y = y, Angle = angle, Drift = angle, Left = 25 + rnd.Next(60) });
                return;
            }
            if (deep) return;
            // A farm that was saved when it had only just begun: go on with an entrance.
            int e = Entrances[rnd.Next(Entrances.Count)], bottom = top[e];
            for (int y = 0; y < Height; y++) if (this[e, y] == Cell.Tunnel) bottom = y;
            AddShaft(e, Math.Min(bottom, Height - 1));
        }

        bool IsDirtAhead(double x, double y, double angle, int from, int to, int side)
        {
            double c = Math.Cos(angle), s = Math.Sin(angle);
            for (int d = from; d <= to; d++)
                for (int w = -side; w <= side; w++)
                    if (!CanDig((int)Math.Round(x + c * d - s * w), (int)Math.Round(y + s * d + c * w))) return false;
            return true;
        }

        bool CanDig(int x, int y)
        {
            return x >= 4 && x < Width - 4 && y >= Headroom + Shallow && y < Height - 3 && this[x, y] == Cell.Dirt;
        }

        /// <summary>Digs a little further. Returns how many cells that gave, 0 when there is no more to do.</summary>
        public int Dig(Front f)
        {
            int got = f.RadiusX > 0 ? DigChamber(f) : DigTunnel(f);
            Dug += got;
            if (got == 0 || Finished) Fronts.Remove(f);
            return got;
        }

        int DigTunnel(Front f)
        {
            for (int tries = 0; tries < 4; tries++)
            {
                if (f.Left-- <= 0) return StartChamber(f);
                if (f.Shaft && f.Y >= Headroom + Shallow + 2) f.Shaft = false;
                if (!f.Shaft)
                {
                    f.Angle += (rnd.NextDouble() - 0.5) * 0.5 + (f.Drift - f.Angle) * 0.08;
                    if (!IsDirtAhead(f.X, f.Y, f.Angle, 3, 6, 3) && !Turn(f)) return StartChamber(f);
                }
                f.X += Math.Cos(f.Angle);
                f.Y += Math.Sin(f.Angle);
                if (f.Shaft && f.Y >= Height - 3) return 0;
                int got = 0, cx = (int)Math.Round(f.X), cy = (int)Math.Round(f.Y);
                if (Inside(cx, cy) && this[cx, cy] == Cell.Rock) return 0;
                for (int y = cy - 1; y <= cy + 1; y++)
                    for (int x = cx - 1; x <= cx + 1; x++)
                        if (Inside(x, y) && y < Height - 1 && (this[x, y] == Cell.Dirt || this[x, y] == Cell.Sand)) { Set(x, y, Cell.Tunnel); got++; }
                if (got > 0) return got;
            }
            return 0;
        }

        // Something is in the way: takes the smallest turn that avoids it.
        bool Turn(Front f)
        {
            int side = rnd.Next(2) * 2 - 1;
            for (double turn = 0.3; turn < 1.6; turn += 0.3)
                for (int i = 0; i < 2; i++, side = -side)
                    if (IsDirtAhead(f.X, f.Y, f.Angle + side * turn, 3, 7, 3))
                    {
                        f.Drift = f.Angle += side * turn;
                        return true;
                    }
            return false;
        }

        int StartChamber(Front f)
        {
            if (f.Shaft || rnd.NextDouble() < 0.25) return 0;
            f.RadiusX = 6 + rnd.NextDouble() * 6;
            f.RadiusY = f.RadiusX * 0.45;
            return DigChamber(f);
        }

        // Takes the cells nearest to where the tunnel ended, so the chamber grows from there.
        int DigChamber(Front f)
        {
            var next = new List<Tuple<double, int, int>>();
            for (int y = (int)(f.Y - f.RadiusY); y <= f.Y + f.RadiusY * 0.8; y++)       // a flat floor
                for (int x = (int)(f.X - f.RadiusX); x <= f.X + f.RadiusX; x++)
                {
                    double dx = (x - f.X) / f.RadiusX, dy = (y - f.Y) / f.RadiusY;
                    if (dx * dx + dy * dy <= 1 && CanDig(x, y)) next.Add(Tuple.Create(dx * dx + dy * dy, x, y));
                }
            next.Sort((a, b) => a.Item1.CompareTo(b.Item1));
            int got = 0;
            foreach (var n in next)
            {
                if (got == 3) break;
                if (!TouchesTunnel(n.Item2, n.Item3)) continue;
                Set(n.Item2, n.Item3, Cell.Tunnel);
                got++;
            }
            return got;
        }

        bool TouchesTunnel(int x, int y)
        {
            return this[x - 1, y] == Cell.Tunnel || this[x + 1, y] == Cell.Tunnel ||
                this[x, y - 1] == Cell.Tunnel || this[x, y + 1] == Cell.Tunnel;
        }

        // ---- Finding the way --------------------------------------------------------------

        /// <summary>Lets the fields get older. They are brought up to date when needed, twice a second at most.</summary>
        public void Pass(double seconds)
        {
            Outside.Age += seconds;
            foreach (Front f in Fronts) if (f.Way != null) f.Way.Age += seconds;
        }

        /// <summary>Leads past the rim of the entrances, so to the lower side of a hill.</summary>
        public Field WayOutside()
        {
            if (IsOld(Outside)) Spread(Outside, i => IsOutside(i % Width, i / Width));
            return Outside;
        }

        public Field WayTo(Front f)
        {
            if (f.Way == null) f.Way = new Field { Age = 1e9 };
            if (IsOld(f.Way))
            {
                // A chamber is dug all along its wall; a tunnel only at its end.
                double rx = Math.Max(2.6, f.RadiusX), ry = Math.Max(2.6, f.RadiusY);
                Spread(f.Way, i =>
                {
                    double dx = (i % Width - f.X) / rx, dy = (i / Width - f.Y) / ry;
                    return dx * dx + dy * dy <= 1;
                });
            }
            return f.Way;
        }

        bool IsOld(Field f) { return f.Steps == null || (f.Version != Version && f.Age > 0.5); }

        void Spread(Field f, Func<int, bool> isGoal)
        {
            if (f.Steps == null) f.Steps = new int[cells.Length];
            f.Version = Version;
            f.Age = 0;
            int head = 0, tail = 0;
            for (int i = 0; i < cells.Length; i++)
            {
                f.Steps[i] = -1;
                if (cells[i] >= Cell.Dirt || !isGoal(i) || !CanStand(i % Width, i / Width)) continue;
                f.Steps[i] = 0;
                queue[tail++] = i;
            }
            while (head < tail)
            {
                int i = queue[head++], x = i % Width, y = i / Width;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (!Inside(x + dx, y + dy)) continue;
                        int n = i + dy * Width + dx;
                        if (f.Steps[n] >= 0 || cells[n] >= Cell.Dirt || !CanStand(x + dx, y + dy)) continue;
                        f.Steps[n] = f.Steps[i] + 1;
                        queue[tail++] = n;
                    }
            }
        }

        public int StepsAt(Field f, int x, int y) { return Inside(x, y) ? f.Steps[y * Width + x] : -1; }

        // ---- Checkpoint -------------------------------------------------------------------

        const string Letters = " .#o@";       // in the order of Cell

        public void Write(TextWriter w)
        {
            w.WriteLine("entrances " + string.Join(" ", Entrances));
            var line = new char[Width];
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++) line[x] = Letters[(int)this[x, y]];
                w.WriteLine(line);
            }
        }

        /// <summary>Throws a FormatException if the text makes no sense.</summary>
        public static Farm Read(TextReader r, int width, int height, Random rnd)
        {
            var farm = new Farm(width, height, rnd);
            bool rocks = false;
            string[] words = (r.ReadLine() ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0 || words[0] != "entrances") throw new FormatException("entrances expected");
            foreach (string word in words.Skip(1))
            {
                int x = int.Parse(word, System.Globalization.CultureInfo.InvariantCulture);
                if (x < 8 || x >= width - 8) throw new FormatException("entrance outside the farm");
                farm.Entrances.Add(x);
            }
            for (int y = 0; y < height; y++)
            {
                string line = (r.ReadLine() ?? "").PadRight(width);     // editors may cut off spaces
                if (line.Length != width) throw new FormatException("line too long");
                for (int x = 0; x < width; x++)
                {
                    int c = Letters.IndexOf(line[x]);
                    if (c < 0) throw new FormatException("unknown character");
                    farm.cells[y * width + x] = (Cell)c;
                    rocks |= c == (int)Cell.Rock;
                    if (c == (int)Cell.Tunnel && y >= Headroom) farm.Dug++;
                }
            }
            for (int x = 0; x < width; x++)
            {
                farm.top[x] = 0;
                while (farm.top[x] < height - 1 && farm[x, farm.top[x]] < Cell.Dirt) farm.top[x]++;
            }
            if (!rocks) farm.AddRocks();     // saved before there were any
            return farm;
        }
    }
}
