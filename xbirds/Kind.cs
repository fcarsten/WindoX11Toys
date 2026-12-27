using System;
using System.Collections.Generic;
using System.Linq;

namespace WindoX11Toys.XBirds
{
    internal enum Prize { Nothing, Lure, Sausage }

    /// <summary>What sets a kind of bird apart. Lengths are in pixels at 100% scaling, times in seconds.</summary>
    internal sealed class Kind
    {
        public string Name;
        /// <summary>The built-in drawing, or null.</summary>
        public Func<Figure> Figure;
        /// <summary>The same for the females, or null if they look like the males.</summary>
        public Func<Figure> Female;
        /// <summary>Drawings from a file, or null.</summary>
        public Sheet Sheet, FemaleSheet;
        /// <summary>How many of them are female, from 0 to 1. Only matters if one can see it.</summary>
        public double Females = 0.5;
        Dictionary<int, IBirdArt> art = new Dictionary<int, IBirdArt>();      // by size, negative for the females
        bool artDithered;
        double artScale;
        /// <summary>How all the built-in birds are drawn, see <see cref="Painter.Dither"/>.</summary>
        public static bool Dithered;
        /// <summary>The size that the user wants. Pictures for another one are forgotten.</summary>
        public static double Scale;
        public double Speed = 330;           // in the air
        public double Beat = 11;             // of the wings, per second
        /// <summary>Flies in bounds: some beats, then a moment with closed wings.</summary>
        public bool Bounds;
        public double Pace = 34;             // on the ground
        /// <summary>How far it gets with a full cycle of steps.</summary>
        public double Stride = 22;
        public bool Hops;
        public double Notice = 170;          // how near the pointer has to be to get its attention
        /// <summary>How near a fast pointer has to come to frighten it.</summary>
        public double Shy = 140;
        /// <summary>It never lets the pointer come nearer than this, however used to it it is.</summary>
        public double Close = 70;
        /// <summary>How likely it chooses a window or an icon to land on rather than the ground.</summary>
        public double Perches;
        public double Room = 13;             // that it takes up to each side
        public int GroupLeast = 1, GroupMost = 1;
        public bool Flies = true;
        /// <summary>A bird of prey, which a <see cref="Hunter"/> flies.</summary>
        public bool Soars;
        /// <summary>Can sit on the sides of windows.</summary>
        public bool Clings;
        /// <summary>How likely such a bird chooses a side rather than another place.</summary>
        public double Sides = 0.85;
        /// <summary>How often it taps there, per second.</summary>
        public double Taps = 26;
        /// <summary>Is no bird of prey, but swoops at the mouse pointer now and then.</summary>
        public bool Swoops;
        /// <summary>The first and the last day of the year on which it does so, as month * 100 + day, or 0 for always.</summary>
        public int SeasonFrom, SeasonTo;
        /// <summary>What it carries off from the pointer.</summary>
        public Prize Takes;
        /// <summary>What reaches the pointer in a swoop, the claws or the beak, from the middle of the bird to the front and down.</summary>
        public double GrabX = 30, GrabY = -4;
        public double Share = 1;             // of the birds
        /// <summary>There is only one, or one group, at a time.</summary>
        public bool Single;
        /// <summary>Also comes as a large flock.</summary>
        public bool Flocks;
        /// <summary>Only comes if the user chooses it.</summary>
        public bool Optional;
        /// <summary>The kind of the young that follow it, or null.</summary>
        public Kind Young;
        public string YoungName;
        public int Chicks = 4;               // how many young
        /// <summary>Only comes along with others.</summary>
        public bool IsYoung;

        /// <summary>Whether it swoops at this time of the year. A season may go past the end of the year.</summary>
        public bool IsSeason(DateTime day)
        {
            int d = day.Month * 100 + day.Day;
            return SeasonFrom == 0 || (SeasonFrom <= SeasonTo ? d >= SeasonFrom && d <= SeasonTo : d >= SeasonFrom || d <= SeasonTo);
        }

        /// <summary>The smallest group that comes.</summary>
        public int Least { get { return GroupLeast + (Young != null ? Chicks : 0); } }

        /// <summary>Whether males and females look different.</summary>
        public bool Differs { get { return Female != null || FemaleSheet != null; } }

        /// <summary>Which birds of a group are female. If one can see it, larger groups have some of both.</summary>
        public bool[] Mix(int count, Random rnd)
        {
            var mix = new bool[count];
            if (!Differs) return mix;
            int left = count == 1 ? (rnd.NextDouble() < Females ? 1 : 0) : (int)Math.Round(count * Females);
            if (count > 1 && Females > 0 && Females < 1) left = Math.Max(1, Math.Min(count - 1, left));
            for (int i = 0; i < count; i++) if (rnd.Next(count - i) < left) { mix[i] = true; left--; }
            return mix;
        }

        /// <summary>The name of a kind for people to read, like Blue Tit for blue-tit.</summary>
        public static string TitleOf(string name)
        {
            // Those that keep a hyphen.
            foreach (string s in new[] { "Fairy-wren", "Gang-gang", "Red-rumped Parrot" }) if (name == s.ToLowerInvariant().Replace(' ', '-')) return s;
            return string.Join(" ", name.Split(new[] { '-', ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(w => char.ToUpperInvariant(w[0]) + w.Substring(1)));
        }

        /// <summary>Its pictures, with this many pixels per dot.</summary>
        public IBirdArt ArtAt(int dot, bool female = false)
        {
            IBirdArt a;
            if (artDithered != Dithered || artScale != Scale) { artDithered = Dithered; artScale = Scale; art.Clear(); }
            female &= Differs;
            int key = female ? -dot : dot;
            if (art.TryGetValue(key, out a)) return a;
            Func<Figure> figure = female ? Female ?? Figure : Figure;
            Sheet sheet = female ? FemaleSheet : Sheet;
            a = figure == null ? null : new BirdArt(figure(), dot, Dithered);
            if (sheet != null) a = new SheetArt(sheet, dot, a);
            art.Add(key, a);
            return a;
        }

        /// <summary>For a bird from a file. Its pictures are not taken along.</summary>
        public Kind Copy()
        {
            var k = (Kind)MemberwiseClone();
            k.art = new Dictionary<int, IBirdArt>();
            return k;
        }

        public static readonly Kind Chick = new Kind { Name = "chick", Figure = () => new Chick(), Pace = 60, Notice = 150, Room = 7, Flies = false, IsYoung = true };

        /// <summary>The birds of the European theme, without the young.</summary>
        public static readonly Kind[] European =
        {
            new Kind { Name = "sparrow", Figure = () => new Sparrow(), Female = () => new Sparrow(true), Speed = 330, Beat = 13, Bounds = true, Hops = true, Pace = 60, Notice = 230, Shy = 170, Close = 80, Perches = 0.55, GroupLeast = 3, GroupMost = 5, Share = 4 },
            new Kind { Name = "robin", Figure = () => new Robin(), Speed = 300, Beat = 12, Pace = 85, Notice = 200, Shy = 125, Close = 65, Perches = 0.45, Share = 2 },
            new Kind { Name = "blackbird", Figure = () => new Blackbird(), Female = () => new Blackbird(true), Speed = 340, Beat = 9, Pace = 80, Hops = true, Notice = 210, Shy = 135, Close = 70, Perches = 0.4, Room = 15, GroupMost = 2, Share = 2 },
            new Kind { Name = "blue-tit", Figure = () => new BlueTit(), Speed = 300, Beat = 15, Bounds = true, Hops = true, Pace = 55, Notice = 200, Shy = 130, Close = 60, Perches = 0.75, Room = 11, GroupLeast = 2, GroupMost = 3, Share = 2 },
            new Kind { Name = "pigeon", Figure = () => new Pigeon(), Speed = 380, Beat = 7, Pace = 30, Notice = 95, Shy = 85, Close = 50, Perches = 0.6, Room = 18, GroupLeast = 2, GroupMost = 3, Share = 3 },
            new Kind { Name = "starling", Figure = () => new Starling(), Speed = 400, Beat = 11, Pace = 48, Notice = 210, Shy = 160, Close = 75, Perches = 0.75, Room = 12, GroupLeast = 2, GroupMost = 4, Share = 2, Flocks = true },
            new Kind { Name = "woodpecker", Figure = () => new Woodpecker(), Female = () => new Woodpecker(true), Speed = 340, Beat = 9, Bounds = true, Pace = 30, Notice = 200, Shy = 130, Close = 65, Perches = 0.85, Clings = true, Single = true },
            new Kind { Name = "partridge", Figure = () => new Partridge(), Female = () => new Partridge(true), Pace = 44, Notice = 190, Room = 18, Flies = false, Young = Chick, YoungName = "chick", Single = true },
            new Kind { Name = "buzzard", Figure = () => new Buzzard(), Speed = 290, Beat = 3.5, Notice = 260, Shy = 150, Close = 90, Perches = 1, Room = 32, Soars = true, Single = true, Takes = Prize.Lure, GrabX = 20, GrabY = 22 },
        };

        public static IEnumerable<Kind> EuropeanWithYoung { get { return European.Concat(new[] { Chick }); } }

        static readonly Kind emuChick = new Kind { Name = "emu-chick", Figure = () => new EmuChick(), Pace = 80, Stride = 26, Notice = 150, Room = 9, Flies = false, IsYoung = true };

        /// <summary>The birds of the Australian theme, without the young.</summary>
        public static readonly Kind[] Australian =
        {
            new Kind { Name = "fairy-wren", Figure = () => new FairyWren(), Female = () => new FairyWren(true), Females = 0.7, Speed = 290, Beat = 15, Hops = true, Pace = 65, Notice = 200, Shy = 150, Close = 70, Perches = 0.35, Room = 11, GroupLeast = 2, GroupMost = 4, Share = 2 },
            new Kind { Name = "noisy-miner", Figure = () => new NoisyMiner(), Speed = 350, Beat = 11, Hops = true, Pace = 55, Notice = 230, Shy = 110, Close = 60, Perches = 0.65, GroupLeast = 2, GroupMost = 4, Share = 2 },
            new Kind { Name = "magpie", Figure = () => new Magpie(), Female = () => new Magpie(true), Speed = 360, Beat = 7, Pace = 50, Stride = 30, Notice = 240, Shy = 95, Close = 55, Perches = 0.3, Room = 18, GroupMost = 2, Share = 2.5, Swoops = true, SeasonFrom = 901, SeasonTo = 1115, GrabX = 52, GrabY = -4 },
            new Kind { Name = "kookaburra", Figure = () => new Kookaburra(), Speed = 320, Beat = 7, Pace = 26, Hops = true, Notice = 220, Shy = 90, Close = 55, Perches = 0.92, Room = 17, GroupMost = 2, Share = 1.5, Swoops = true, Takes = Prize.Sausage, GrabX = 45, GrabY = -4 },
            new Kind { Name = "cockatoo", Figure = () => new Cockatoo(), Female = () => new Cockatoo(true), Speed = 350, Beat = 5.5, Pace = 30, Notice = 200, Shy = 100, Close = 60, Perches = 0.55, Room = 19, GroupLeast = 2, GroupMost = 3, Share = 1.5 },
            new Kind { Name = "galah", Figure = () => new Galah(), Female = () => new Galah(true), Speed = 370, Beat = 7, Pace = 30, Notice = 170, Shy = 110, Close = 60, Perches = 0.4, Room = 16, GroupLeast = 2, GroupMost = 4, Share = 1.5 },
            new Kind { Name = "gang-gang", Figure = () => new GangGang(), Female = () => new GangGang(true), Speed = 330, Beat = 6, Pace = 24, Notice = 130, Shy = 80, Close = 50, Perches = 0.9, Room = 16, GroupLeast = 2, GroupMost = 2, Clings = true, Sides = 0.2, Taps = 5 },
            new Kind { Name = "king-parrot", Figure = () => new KingParrot(), Female = () => new KingParrot(true), Speed = 370, Beat = 7.5, Pace = 28, Notice = 190, Shy = 120, Close = 65, Perches = 0.7, Room = 15, GroupMost = 2 },
            new Kind { Name = "rosella", Figure = () => new Rosella(), Speed = 380, Beat = 9, Bounds = true, Pace = 30, Notice = 200, Shy = 140, Close = 70, Perches = 0.55, Room = 14, GroupMost = 2 },
            new Kind { Name = "eastern-rosella", Figure = () => new EasternRosella(), Speed = 380, Beat = 9.5, Bounds = true, Pace = 32, Notice = 200, Shy = 145, Close = 70, Perches = 0.45, Room = 13, GroupMost = 2, Share = 1.5 },
            new Kind { Name = "lorikeet", Figure = () => new Lorikeet(), Speed = 430, Beat = 12, Pace = 36, Hops = true, Notice = 180, Shy = 120, Close = 60, Perches = 0.85, GroupLeast = 2, GroupMost = 4, Share = 2 },
            new Kind { Name = "red-rumped-parrot", Figure = () => new RedRumpedParrot(), Female = () => new RedRumpedParrot(true), Speed = 390, Beat = 11, Pace = 34, Notice = 200, Shy = 140, Close = 70, Perches = 0.4, Room = 13, GroupLeast = 2, GroupMost = 4, Share = 1.5, Flocks = true },
            new Kind { Name = "budgerigar", Figure = () => new Budgerigar(), Female = () => new Budgerigar(true), Speed = 400, Beat = 13, Pace = 30, Notice = 200, Shy = 150, Close = 70, Perches = 0.7, Room = 11, GroupLeast = 2, GroupMost = 4, Flocks = true, Optional = true },
            new Kind { Name = "treecreeper", Figure = () => new Treecreeper(), Female = () => new Treecreeper(true), Speed = 310, Beat = 9, Pace = 34, Hops = true, Notice = 190, Shy = 130, Close = 65, Perches = 0.85, Clings = true, Taps = 9, Single = true },
            new Kind { Name = "ibis", Figure = () => new Ibis(), Speed = 340, Beat = 5, Pace = 42, Stride = 46, Notice = 180, Shy = 85, Close = 50, Perches = 0.35, Room = 24, GroupMost = 3, Share = 2 },
            new Kind { Name = "emu", Figure = () => new Emu(), Pace = 62, Stride = 66, Notice = 260, Shy = 120, Close = 70, Room = 34, Flies = false, Young = emuChick, YoungName = "emu-chick", Chicks = 3, Single = true },
            new Kind { Name = "eagle", Figure = () => new Eagle(), Speed = 290, Beat = 2.6, Notice = 260, Shy = 150, Close = 90, Perches = 1, Room = 36, Soars = true, Single = true, Takes = Prize.Lure, GrabX = 22, GrabY = 23 },
        };

        public static IEnumerable<Kind> AustralianWithYoung { get { return Australian.Concat(new[] { emuChick }); } }

        /// <summary>All that this program can draw.</summary>
        public static IEnumerable<Kind> Known { get { return EuropeanWithYoung.Concat(AustralianWithYoung); } }
    }
}
