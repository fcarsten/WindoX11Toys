using System;

namespace WindoX11Toys.XAntFarm
{
    /// <summary>
    /// One ant. It wanders about, goes to a place where there is digging to do, carries the
    /// dirt outside and drops it on the hill. It panics when poked with the mouse pointer.
    /// </summary>
    internal sealed class Ant
    {
        enum Mood { Wander, GoDig, Carry, Unload }

        readonly Farm farm;
        readonly Random rnd;
        Mood mood = Mood.Wander;
        Farm.Front front;
        bool biting;
        int patience, side;
        double pause, panic, scareX, scareY;       // in cycles, and where the scare came from
        int x, y, fromX, fromY;
        double part = 1;                           // of the way between the two cells
        int dirX = 1, dirY;

        public int Load { get; private set; }
        public double X { get { return fromX + (x - fromX) * part; } }
        public double Y { get { return fromY + (y - fromY) * part; } }
        public bool Moving { get { return pause <= 0; } }
        public bool Panicking { get { return panic > 0; } }
        public bool Biting { get { return biting; } }

        // For drawing, kept by the view.
        public double Angle, Walked;
        public bool Flipped;
        public int Facing;

        public Ant(Farm farm, Random rnd)
        {
            this.farm = farm;
            this.rnd = rnd;
            do x = rnd.Next(farm.Width); while (farm.InMouth(x) && farm.Width > 40);
            y = Math.Max(0, farm.TopOf(x) - 1);
            fromX = x;
            fromY = y;
            dirX = rnd.Next(2) * 2 - 1;
            Angle = dirX > 0 ? 0 : Math.PI;
            patience = rnd.Next(60);
        }

        /// <summary>The direction it is going, in radians.</summary>
        public double Heading { get { return Math.Atan2(dirY, dirX); } }

        public void Scare(double fromX, double fromY)
        {
            scareX = fromX;
            scareY = fromY;
            if (panic <= 0) { pause = 0; biting = false; }
            panic = 40 + rnd.Next(30);
        }

        public void Leave() { SetFront(null); }

        void SetFront(Farm.Front f)
        {
            if (front != null) front.Diggers--;
            front = f;
            if (front != null) front.Diggers++;
        }

        public void Step(double cycles)
        {
            if (panic > 0) panic -= cycles;
            if (pause > 0) { pause -= cycles; return; }
            part += cycles * (panic > 0 ? 2.5 : Load > 0 ? 0.85 : 1);
            while (part >= 1)
            {
                if (pause > 0) { part = 1; return; }
                fromX = x;
                fromY = y;
                part -= 1;
                Decide();
                if (x == fromX && y == fromY) { part = 1; return; }
                dirX = x - fromX;
                dirY = y - fromY;
            }
        }

        void Decide()
        {
            if (farm.IsSolid(x, y))      // sand fell here
            {
                while (y > 0 && farm.IsSolid(x, y)) y--;
                return;
            }
            if (!farm.CanStand(x, y)) { y++; return; }       // falls
            if (panic > 0) { Flee(); return; }
            switch (mood)
            {
                case Mood.Wander: Wander(); break;
                case Mood.GoDig: GoDig(); break;
                case Mood.Carry: Carry(); break;
                case Mood.Unload: Unload(); break;
            }
        }

        void Relax(int cycles)
        {
            SetFront(null);
            mood = Mood.Wander;
            patience = cycles;
        }

        void Wander()
        {
            if (--patience <= 0)
            {
                patience = 20 + rnd.Next(80);
                FindWork();
            }
            if (farm.Finished && farm[x, y] == Cell.Sky && rnd.NextDouble() < 0.02 && farm.TakeSand(x))
            {
                Load = 1;
                StartUnloading();
                return;
            }
            if (rnd.NextDouble() < 0.02) { pause = 4 + rnd.Next(25); return; }
            Stroll();
        }

        void FindWork()
        {
            if (farm.Fronts.Count == 0) return;
            Farm.Front f = farm.Fronts[rnd.Next(farm.Fronts.Count)];
            if (f.Diggers >= 6 || farm.StepsAt(farm.WayTo(f), x, y) < 0) return;
            SetFront(f);
            mood = Mood.GoDig;
        }

        void GoDig()
        {
            if (!farm.Fronts.Contains(front)) { biting = false; Relax(10 + rnd.Next(40)); return; }
            Farm.Field way = farm.WayTo(front);
            int steps = farm.StepsAt(way, x, y);
            if (steps < 0) { biting = false; Relax(20); Stroll(); return; }
            if (steps > 0) { biting = false; Follow(way); return; }
            if (!biting)
            {
                biting = true;
                pause = 12 + rnd.Next(28);
                dirX = Math.Sign(Math.Round(front.X - x));
                dirY = Math.Sign(Math.Round(front.Y - y));
                if (dirX == 0 && dirY == 0) dirY = 1;
                return;
            }
            biting = false;
            Load = farm.Dig(front);
            SetFront(null);
            mood = Load > 0 ? Mood.Carry : Mood.Wander;
            patience = Load > 0 ? 3000 : 10;
        }

        void Carry()
        {
            if (farm.IsOutside(x, y)) { StartUnloading(); return; }
            Farm.Field way = farm.WayOutside();
            if (--patience <= 0) { Load = 0; Relax(20); return; }     // hopelessly lost
            if (farm.StepsAt(way, x, y) > 0) Follow(way); else Stroll();
        }

        void StartUnloading()
        {
            mood = Mood.Unload;
            int nearest = -1;
            foreach (int e in farm.Entrances)
                if (nearest < 0 || Math.Abs(e - x) < Math.Abs(nearest - x)) nearest = e;
            side = nearest < 0 || nearest == x ? rnd.Next(2) * 2 - 1 : Math.Sign(x - nearest);
            // Wider hills as they grow, so that they keep their shape.
            double spread = 3 + 0.7 * Math.Sqrt((double)farm.Dug / Math.Max(1, farm.Entrances.Count));
            patience = 3 + (int)Math.Abs(Gauss() * spread);
        }

        double Gauss()
        {
            return Math.Sqrt(-2 * Math.Log(1 - rnd.NextDouble())) * Math.Cos(2 * Math.PI * rnd.NextDouble());
        }

        void Unload()
        {
            int bestX = x, bestY = y;
            double best = -1;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx, ny = y + dy;
                    if ((dx == 0 && dy == 0) || (dx == -dirX && dy == -dirY) || dx == -side) continue;
                    if (!farm.CanStand(nx, ny) || farm[nx, ny] != Cell.Sky) continue;
                    double score = Math.Abs(dx) * 2 + (farm.IsSolid(nx, ny + 1) ? 0.5 : 0) + rnd.NextDouble() * 0.1;
                    if (score > best) { best = score; bestX = nx; bestY = ny; }
                }
            if (--patience <= 0 || best < 0 || (farm.InMouth(bestX) && !farm.InMouth(x)))
            {
                for (; Load > 0; Load--) farm.AddSand(x);
                pause = 3 + rnd.Next(6);
                Relax(rnd.Next(2) == 0 ? 20 + rnd.Next(80) : 1);
                return;
            }
            x = bestX;
            y = bestY;
        }

        // ---- Walking ----------------------------------------------------------------------

        void Follow(Farm.Field way)
        {
            int now = farm.StepsAt(way, x, y);
            Go((nx, ny) =>
            {
                int s = farm.StepsAt(way, nx, ny);
                return s < 0 || s >= now ? double.NegativeInfinity : Along(nx, ny) * 0.3 + Hold(nx, ny);
            });
        }

        void Stroll()
        {
            Go((nx, ny) => Along(nx, ny) + Hold(nx, ny) * 0.5 + rnd.NextDouble() * 1.2);
        }

        void Flee()
        {
            Go((nx, ny) =>
            {
                double far = Math.Sqrt((nx - scareX) * (nx - scareX) + (ny - scareY) * (ny - scareY));
                double now = Math.Sqrt((x - scareX) * (x - scareX) + (y - scareY) * (y - scareY));
                return far - now + Along(nx, ny) * 0.8 + rnd.NextDouble() * 0.8;
            });
        }

        // 1 for straight on, -1 for back.
        double Along(int nx, int ny)
        {
            int dx = nx - x, dy = ny - y;
            return (dx * dirX + dy * dirY) / Math.Sqrt((dx * dx + dy * dy) * Math.Max(1, dirX * dirX + dirY * dirY));
        }

        // Better with the feet on something than in the middle of a tunnel.
        double Hold(int nx, int ny)
        {
            return farm.IsSolid(nx, ny + 1) || farm.IsSolid(nx, ny - 1) || farm.IsSolid(nx + 1, ny) || farm.IsSolid(nx - 1, ny) ? 0.5 : 0;
        }

        void Go(Func<int, int, double> score)
        {
            int bestX = x, bestY = y;
            double best = double.NegativeInfinity;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if ((dx == 0 && dy == 0) || !farm.CanStand(x + dx, y + dy)) continue;
                    double s = score(x + dx, y + dy);
                    if (s > best) { best = s; bestX = x + dx; bestY = y + dy; }
                }
            x = bestX;
            y = bestY;
        }
    }
}
