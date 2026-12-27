using System;
using System.Collections.Generic;

namespace WindoX11Toys.XBirds
{
    /// <summary>The shades of one colour, from the outline to the highlight.</summary>
    internal sealed class Ramp
    {
        public const int Outline = 0, Shadow = 1, Middle = 2, Light = 3, Highlight = 4;
        public readonly int[] Colors;

        public Ramp(int outline, int shadow, int middle, int light, int highlight)
        {
            Colors = new[] { outline, shadow, middle, light, highlight };
        }

        /// <summary>Makes the others from the middle one: shadows are cooler, lights are warmer.</summary>
        public Ramp(int middle)
            : this(Mix(Scale(middle, 0.30), 0x1E1430, 0.35), Mix(Scale(middle, 0.72), 0x32285A, 0.14), middle,
                Mix(middle, 0xFFF2CC, 0.26 * Gloss(middle)), Mix(middle, 0xFFFBEE, 0.55 * Gloss(middle))) { }

        // Dark colours get weaker lights, or the tips of dark wings and tails would look pale.
        static double Gloss(int c) { return Math.Min(1, 0.4 + ((c >> 16 & 255) * 0.3 + (c >> 8 & 255) * 0.59 + (c & 255) * 0.11) / 220); }

        static int Scale(int c, double f) { return Mix(0, c, f); }

        public static int Mix(int a, int b, double part)
        {
            int c = 0;
            for (int shift = 0; shift <= 16; shift += 8)
                c |= (int)Math.Round((a >> shift & 255) * (1 - part) + (b >> shift & 255) * part) << shift;
            return c;
        }
    }

    /// <summary>
    /// Paints pixel art from shapes. The shapes are filled finely and then reduced to dots that have
    /// one colour of a ramp each, with light from the upper left and a dark outline.
    /// </summary>
    internal sealed class Painter
    {
        const int Fine = 4;                     // samples per dot, in each direction
        const double LightX = -0.45, LightY = -0.89;

        public readonly int Left, Top, Width, Height;      // in dots; the feet are at 0, 0
        readonly int across;
        readonly short[] part, ramp;            // of every sample, 0 for none; the others only count where there is a part
        readonly float[] tone;
        // They take several MB, so the next picture uses them again.
        [ThreadStatic] static short[] sparePart, spareRamp;
        [ThreadStatic] static float[] spareTone;
        readonly List<Ramp> ramps = new List<Ramp> { null };
        readonly List<bool> edged = new List<bool> { false }, outlined = new List<bool> { false };

        short[] dotPart, dotRamp;
        int[] dotTone;
        readonly int[] colors;                  // -1 for none
        /// <summary>How round the parts look.</summary>
        public double Depth = 1;
        /// <summary>Mixes the shades in a pattern where they meet.</summary>
        public bool Dither;
        static readonly int[] pattern = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };      // 4 x 4 dots, evenly spread
        double cos = 1, sin, moveX, moveY;

        public Painter(int left, int top, int right, int bottom)
        {
            Left = left;
            Top = top;
            Width = right - left;
            Height = bottom - top;
            across = Width * Fine;
            int samples = across * Height * Fine;
            if (sparePart != null && sparePart.Length >= samples)
            {
                part = sparePart;
                ramp = spareRamp;
                tone = spareTone;
                Array.Clear(part, 0, samples);
            }
            else
            {
                part = new short[samples];
                ramp = new short[samples];
                tone = new float[samples];
            }
            sparePart = null;                   // in use until the dots are done
            colors = new int[Width * Height];
            for (int i = 0; i < colors.Length; i++) colors[i] = -1;
        }

        /// <summary>What is drawn from now on is moved there and turned, with the front up for a positive angle.</summary>
        public void SetFrame(double x, double y, double degrees)
        {
            moveX = x;
            moveY = y;
            cos = Math.Cos(degrees * Math.PI / 180);
            sin = -Math.Sin(degrees * Math.PI / 180);
        }

        public double[] At(double x, double y) { return new[] { moveX + x * cos - y * sin, moveY + x * sin + y * cos }; }

        /// <summary>Adds a part on top of the others.</summary>
        /// <param name="edge">Whether to set it off from what is behind it.</param>
        /// <param name="outline">Whether it gets the dark outline.</param>
        public int Add(Ramp color, double[] shape, bool smooth = true, bool edge = false, bool outline = true, double brighter = 0)
        {
            edged.Add(edge);
            outlined.Add(outline);
            Fill(shape, smooth, edged.Count - 1, RampNumber(color), -1, brighter);
            return edged.Count - 1;
        }

        /// <summary>Makes the last part larger.</summary>
        public void Extend(Ramp color, double[] shape, double brighter = 0) { Fill(shape, true, edged.Count - 1, RampNumber(color), -1, brighter); }

        /// <summary>Colours a region of a part.</summary>
        public void Patch(int of, Ramp color, double[] shape, bool smooth = true, double brighter = 0)
        {
            Fill(shape, smooth, of, RampNumber(color), of, brighter);
        }

        short RampNumber(Ramp r)
        {
            int i = ramps.IndexOf(r);
            if (i < 0) { ramps.Add(r); i = ramps.Count - 1; }
            return (short)i;
        }

        public static double[] Oval(double x, double y, double rx, double ry)
        {
            var p = new double[32];
            for (int i = 0; i < 16; i++)
            {
                p[2 * i] = x + rx * Math.Cos(i * Math.PI / 8);
                p[2 * i + 1] = y + ry * Math.Sin(i * Math.PI / 8);
            }
            return p;
        }

        void Fill(double[] shape, bool smooth, int number, short color, int only, double brighter)
        {
            int n = shape.Length / 2;
            var px = new List<double>();
            var py = new List<double>();
            for (int i = 0; i < n; i++)
            {
                double[] a = Point(shape, i - 1), b = Point(shape, i), c = Point(shape, i + 1), d = Point(shape, i + 2);
                int steps = smooth ? 6 : 1;
                for (int k = 0; k < steps; k++)
                {
                    double t = k / (double)steps, t2 = t * t, t3 = t2 * t;
                    // A curve through all the points.
                    double[] q = new double[2];
                    for (int j = 0; j < 2; j++)
                        q[j] = !smooth ? b[j] : 0.5 * (2 * b[j] + (c[j] - a[j]) * t + (2 * a[j] - 5 * b[j] + 4 * c[j] - d[j]) * t2 + (3 * b[j] - a[j] - 3 * c[j] + d[j]) * t3);
                    q = At(q[0], q[1]);
                    px.Add((q[0] - Left) * Fine);
                    py.Add((q[1] - Top) * Fine);
                }
            }
            double x0 = double.MaxValue, x1 = double.MinValue, y0 = double.MaxValue, y1 = double.MinValue;
            for (int i = 0; i < px.Count; i++)
            {
                x0 = Math.Min(x0, px[i]); x1 = Math.Max(x1, px[i]);
                y0 = Math.Min(y0, py[i]); y1 = Math.Max(y1, py[i]);
            }
            double cx = (x0 + x1) / 2, cy = (y0 + y1) / 2, rx = Math.Max(1, (x1 - x0) / 2), ry = Math.Max(1, (y1 - y0) / 2);
            var cuts = new List<KeyValuePair<double, int>>();
            for (int y = Math.Max(0, (int)y0); y < Height * Fine && y <= y1; y++)
            {
                cuts.Clear();
                double line = y + 0.5;
                for (int i = 0; i < px.Count; i++)
                {
                    int j = (i + 1) % px.Count;
                    if (py[i] <= line == py[j] <= line) continue;
                    cuts.Add(new KeyValuePair<double, int>(px[i] + (line - py[i]) / (py[j] - py[i]) * (px[j] - px[i]), py[i] < py[j] ? 1 : -1));
                }
                cuts.Sort((a, b) => a.Key.CompareTo(b.Key));
                int inside = 0;
                for (int i = 0; i + 1 < cuts.Count; i++)
                {
                    inside += cuts[i].Value;
                    if (inside == 0) continue;
                    for (int x = Math.Max(0, (int)Math.Ceiling(cuts[i].Key - 0.5)); x < across && x + 0.5 < cuts[i + 1].Key; x++)
                    {
                        int s = y * across + x;
                        if (only >= 0)
                        {
                            if (part[s] != only) continue;
                            ramp[s] = color;
                            tone[s] += (float)brighter;
                            continue;
                        }
                        part[s] = (short)number;
                        ramp[s] = color;
                        double nx = (x - cx) / rx, ny = (y - cy) / ry;
                        tone[s] = (float)(0.52 + 0.42 * Depth * (nx * LightX + ny * LightY) + brighter);
                    }
                }
            }
        }

        static double[] Point(double[] shape, int i)
        {
            int n = shape.Length / 2;
            i = (i + n) % n;
            return new[] { shape[2 * i], shape[2 * i + 1] };
        }

        /// <summary>Turns the shapes into dots. Only lines and dots can be added after that.</summary>
        /// <param name="body">Single dots that stick out of it or of the head go away.</param>
        /// <param name="others">Other parts that lose such dots.</param>
        public void Reduce(int body = -1, int head = -1, params int[] others)
        {
            dotPart = new short[colors.Length];
            dotRamp = new short[colors.Length];
            dotTone = new int[colors.Length];
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int best = 0, bestCount = 0, filled = 0;
                    for (int i = 0; i < Fine * Fine; i++)
                    {
                        int s = Sample(x, y, i);
                        if (part[s] == 0) continue;
                        filled++;
                        int count = 0;
                        for (int j = 0; j < Fine * Fine; j++)
                        {
                            int o = Sample(x, y, j);
                            if (part[o] == part[s] && ramp[o] == ramp[s]) count++;
                        }
                        if (count > bestCount) { best = s; bestCount = count; }
                    }
                    if (filled * 2 < Fine * Fine) continue;
                    double sum = 0;
                    for (int j = 0; j < Fine * Fine; j++)
                    {
                        int o = Sample(x, y, j);
                        if (part[o] == part[best] && ramp[o] == ramp[best]) sum += tone[o];
                    }
                    int d = y * Width + x;
                    dotPart[d] = part[best];
                    dotRamp[d] = ramp[best];
                    double t = sum / bestCount + (Dither ? (pattern[y % 4 * 4 + x % 4] - 7.5) * 0.015 : 0);
                    dotTone[d] = t < 0.34 ? Ramp.Shadow : t < 0.70 ? Ramp.Middle : t < 0.88 ? Ramp.Light : Ramp.Highlight;
                }
            for (int y = 1; y < Height - 1; y++)
                for (int x = 1; x < Width - 1; x++)
                {
                    int d = y * Width + x;
                    if (dotPart[d] == 0 || dotPart[d] != body && dotPart[d] != head && Array.IndexOf(others, dotPart[d]) < 0) continue;
                    int beside = 0, same = 0, other = 0;
                    foreach (int o in new[] { d - 1, d + 1, d - Width, d + Width })
                    {
                        if (dotPart[o] == 0) continue;
                        beside++;
                        if (dotPart[o] == dotPart[d]) same++; else if (dotPart[o] == body) other = o;
                    }
                    if (beside < 2) dotPart[d] = 0;
                    else if (dotPart[d] == head && same < 2 && other > 0) { dotPart[d] = dotPart[other]; dotRamp[d] = dotRamp[other]; dotTone[d] = dotTone[other]; }
                }
            sparePart = part;
            spareRamp = ramp;
            spareTone = tone;
            var edge = new bool[colors.Length];
            for (int d = 0; d < edge.Length; d++) edge[d] = dotPart[d] != 0 && edged[dotPart[d]] && (Behind(d, d % Width, d / Width + 1) || Behind(d, d % Width - 1, d / Width));
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int d = y * Width + x;
                    if (dotPart[d] == 0) continue;
                    if (edge[d] && (Array.IndexOf(others, dotPart[d]) < 0 || IsLine(edge, x, y))) dotTone[d] = Math.Max(Ramp.Outline, dotTone[d] - 2);
                    // On the lit side a soft line is enough, and only where both have the same colour.
                    else if (Array.IndexOf(others, dotPart[d]) >= 0 && Behind(d, x + 1, y) && dotRamp[d + 1] == dotRamp[d]) dotTone[d] = Ramp.Shadow;
                    colors[d] = ramps[dotRamp[d]].Colors[dotTone[d]];
                }
        }

        // A single dark dot would look like a hole.
        bool IsLine(bool[] edge, int x, int y)
        {
            for (int j = Math.Max(0, y - 1); j <= Math.Min(Height - 1, y + 1); j++)
                for (int i = Math.Max(0, x - 1); i <= Math.Min(Width - 1, x + 1); i++)
                    if ((i != x || j != y) && edge[j * Width + i] && dotPart[j * Width + i] == dotPart[y * Width + x]) return true;
            return false;
        }

        int Sample(int x, int y, int i) { return (y * Fine + i / Fine) * across + x * Fine + i % Fine; }

        bool Behind(int d, int x, int y)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height) return false;
            int o = dotPart[y * Width + x];
            return o != 0 && o < dotPart[d];
        }

        /// <summary>Makes the dots along a line darker or lighter, as far as they belong to a part.</summary>
        public void Crease(int of, double x0, double y0, double x1, double y1, int step)
        {
            Along(x0, y0, x1, y1, d =>
            {
                if (dotPart[d] != of) return;
                dotTone[d] = Math.Max(Ramp.Outline, Math.Min(Ramp.Highlight, dotTone[d] + step));
                colors[d] = ramps[dotRamp[d]].Colors[dotTone[d]];
            });
        }

        /// <summary>A line of one dot in width.</summary>
        /// <param name="of">Only on this part, or -1.</param>
        public void Line(double x0, double y0, double x1, double y1, int color, int of = -1)
        {
            Along(x0, y0, x1, y1, d => { if (of < 0 || dotPart[d] == of) colors[d] = color; });
        }

        public void Dot(double x, double y, int color, int of = -1) { Line(x, y, x, y, color, of); }

        /// <summary>Mixes a colour into a dot of a part.</summary>
        public void Tint(double x, double y, int color, double much) { Along(x, y, x, y, d => { if (colors[d] >= 0) colors[d] = Ramp.Mix(colors[d], color, much); }); }

        /// <summary>Changes the dots of a part one by one.</summary>
        /// <param name="change">Gets the middle of the dot, its shade and its colour, and returns the new colour.</param>
        public void Each(int of, Func<double, double, int, int, int> change)
        {
            for (int d = 0; d < colors.Length; d++)
                if (dotPart[d] == of) colors[d] = change(d % Width + Left + 0.5, d / Width + Top + 0.5, dotTone[d], colors[d]);
        }

        void Along(double x0, double y0, double x1, double y1, Action<int> each)
        {
            double[] a = At(x0, y0), b = At(x1, y1);
            int steps = (int)Math.Ceiling(Math.Max(Math.Abs(b[0] - a[0]), Math.Abs(b[1] - a[1])));
            int last = -1;
            for (int i = 0; i <= steps; i++)
            {
                double t = steps == 0 ? 0 : i / (double)steps;
                int x = (int)Math.Floor(a[0] + (b[0] - a[0]) * t) - Left, y = (int)Math.Floor(a[1] + (b[1] - a[1]) * t) - Top;
                if (x < 0 || y < 0 || x >= Width || y >= Height || y * Width + x == last) continue;
                each(last = y * Width + x);
            }
        }

        /// <summary>Puts the dark line around everything drawn so far.</summary>
        public void Surround()
        {
            var add = new List<KeyValuePair<int, int>>();
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    if (colors[y * Width + x] >= 0) continue;
                    for (int k = 0; k < 4; k++)
                    {
                        int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), ny = y + (k == 2 ? 1 : k == 3 ? -1 : 0);
                        if (nx < 0 || ny < 0 || nx >= Width || ny >= Height) continue;
                        int o = ny * Width + nx;
                        if (dotPart[o] == 0 || !outlined[dotPart[o]]) continue;
                        add.Add(new KeyValuePair<int, int>(y * Width + x, ramps[dotRamp[o]].Colors[Ramp.Outline]));
                        break;
                    }
                }
            foreach (KeyValuePair<int, int> p in add) colors[p.Key] = p.Value;
        }

        /// <summary>The picture, with this many pixels per dot.</summary>
        /// <param name="feetX">Where the point 0, 0 is in the picture.</param>
        public Sprite ToSprite(int scale, out int feetX, out int feetY)
        {
            int x0 = Width, x1 = -1, y0 = Height, y1 = -1;
            for (int i = 0; i < colors.Length; i++)
            {
                if (colors[i] < 0) continue;
                x0 = Math.Min(x0, i % Width); x1 = Math.Max(x1, i % Width);
                y0 = Math.Min(y0, i / Width); y1 = Math.Max(y1, i / Width);
            }
            if (x1 < 0) { x0 = y0 = x1 = y1 = 0; }
            feetX = (-Left - x0) * scale;
            feetY = (-Top - y0) * scale;
            var s = new Sprite((x1 - x0 + 1) * scale, (y1 - y0 + 1) * scale, g => { });
            for (int y = 0; y < s.Height; y++)
                for (int x = 0; x < s.Width; x++)
                {
                    int c = colors[(y / scale + y0) * Width + x / scale + x0];
                    if (c >= 0) s.Pixels[y * s.Width + x] = 0xFF000000 | (uint)c;
                }
            return s;
        }
    }
}
