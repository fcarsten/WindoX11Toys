using System;
using System.Collections.Generic;
using System.Linq;

namespace WindoX11Toys.XBirds
{
    /// <summary>What sets a kind of bird apart. Lengths are in pixels at 100% scaling, times in seconds.</summary>
    internal sealed class Kind
    {
        public string Name;
        /// <summary>The built-in drawing, or null.</summary>
        public Func<Figure> Figure;
        /// <summary>Drawings from a file, or null.</summary>
        public Sheet Sheet;
        Dictionary<int, IBirdArt> art = new Dictionary<int, IBirdArt>();      // by size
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
        /// <summary>Prefers the sides of windows.</summary>
        public bool Clings;
        public double Share = 1;             // of the birds
        /// <summary>There is only one, or one group, at a time.</summary>
        public bool Single;
        /// <summary>Also comes as a large flock.</summary>
        public bool Flocks;
        /// <summary>The kind of the young that follow it, or null.</summary>
        public Kind Young;
        public string YoungName;
        public int Chicks = 4;               // how many young
        /// <summary>Only comes along with others.</summary>
        public bool IsYoung;

        /// <summary>The smallest group that comes.</summary>
        public int Least { get { return GroupLeast + (Young != null ? Chicks : 0); } }

        /// <summary>Its pictures, with this many pixels per dot.</summary>
        public IBirdArt ArtAt(int dot)
        {
            IBirdArt a;
            if (art.TryGetValue(dot, out a)) return a;
            a = Figure == null ? null : new BirdArt(Figure(), dot);
            if (Sheet != null) a = new SheetArt(Sheet, dot, a);
            art.Add(dot, a);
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

        public static readonly Kind[] All =
        {
            new Kind { Name = "sparrow", Figure = () => new Sparrow(), Speed = 330, Beat = 13, Bounds = true, Hops = true, Pace = 60, Notice = 230, Shy = 170, Close = 80, Perches = 0.55, GroupLeast = 3, GroupMost = 5, Share = 4 },
            new Kind { Name = "robin", Figure = () => new Robin(), Speed = 300, Beat = 12, Pace = 85, Notice = 200, Shy = 125, Close = 65, Perches = 0.45, Share = 2 },
            new Kind { Name = "pigeon", Figure = () => new Pigeon(), Speed = 380, Beat = 7, Pace = 30, Notice = 95, Shy = 85, Close = 50, Perches = 0.6, Room = 18, GroupLeast = 2, GroupMost = 3, Share = 3 },
            new Kind { Name = "starling", Figure = () => new Starling(), Speed = 400, Beat = 11, Pace = 48, Notice = 210, Shy = 160, Close = 75, Perches = 0.75, Room = 12, GroupLeast = 2, GroupMost = 4, Share = 2, Flocks = true },
            new Kind { Name = "woodpecker", Figure = () => new Woodpecker(), Speed = 340, Beat = 9, Bounds = true, Pace = 30, Notice = 200, Shy = 130, Close = 65, Perches = 0.85, Clings = true, Single = true },
            new Kind { Name = "quail", Figure = () => new Quail(), Pace = 44, Notice = 190, Room = 18, Flies = false, Young = Chick, YoungName = "chick", Single = true },
            new Kind { Name = "hawk", Figure = () => new Hawk(), Speed = 290, Beat = 3.5, Notice = 260, Shy = 150, Close = 90, Perches = 1, Room = 32, Soars = true, Single = true },
        };

        /// <summary>With the young.</summary>
        public static IEnumerable<Kind> BuiltIn { get { return All.Concat(new[] { Chick }); } }
    }
}
