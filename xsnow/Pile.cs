// Copyright (c) 2026 Carsten Friedrich
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Drawing;

namespace WindoX11Toys.XSnow
{
    /// <summary>Snow lying on the top edge of a window, on a desktop icon or on the ground. One height per pixel column.</summary>
    internal sealed class Pile
    {
        public IntPtr Window;               // zero for the ground, and just a number for an icon
        public readonly bool IsIcon;
        public int Left, Top;
        public float[] Height;
        float[] limit;
        readonly double depth, scale;
        readonly int seed;
        // Columns that need redrawing, and how high they have been drawn.
        int dirtyFrom = int.MaxValue, dirtyTo = -1;
        float drawnMax;

        // How it moves with its window: where it was at the last step, how fast the window goes,
        // smoothed a little, and the speed of the snow, which takes a moment to follow.
        public int FromLeft, FromTop;
        public double PushX, PushY, Vx, Vy;

        public Pile(IntPtr window, int left, int top, int width, double depth, double scale, int seed, bool isIcon = false)
        {
            Window = window;
            IsIcon = isIcon;
            Left = FromLeft = left;
            Top = FromTop = top;
            this.depth = depth;
            this.scale = scale;
            this.seed = seed;
            Height = new float[width];
            limit = Limits(width);
        }

        public bool IsGround { get { return Window == IntPtr.Zero; } }
        public bool IsWindow { get { return !IsGround && !IsIcon; } }
        public int Width { get { return Height.Length; } }

        // The greatest depth varies gently, and tapers off at the ends of a window.
        float[] Limits(int width)
        {
            var result = new float[width];
            double a = seed % 97, taper = Math.Min(width / 2.0, depth * 1.2 + 1);
            for (int i = 0; i < width; i++)
            {
                double x = i / scale;
                double wave = 0.8 + 0.1 * Math.Sin(x / 61 + a) + 0.07 * Math.Sin(x / 23 + a * 2) + 0.03 * Math.Sin(x / 9 + a * 3);
                double edge = IsGround ? 1 : Math.Min(1, (Math.Min(i, width - 1 - i) + 1) / taper);
                result[i] = (float)(depth * wave * Math.Sqrt(edge * (2 - edge)));
            }
            return result;
        }

        public float SurfaceAt(int x) { return Top - Height[x - Left]; }

        /// <summary>Adds snow around a column.</summary>
        /// <param name="reach">How far it spreads to each side, if that is more than for a flake.</param>
        public void Deposit(int x, double volume, double reach)
        {
            int c = x - Left, r = Math.Max(2, (int)Math.Max(reach, 10 * scale));
            double unit = volume / (r * r);
            for (int i = Math.Max(0, c - r + 1); i < Math.Min(Width, c + r); i++)
                Height[i] = Math.Min(limit[i], Height[i] + (float)(unit * (r - Math.Abs(i - c))));
            // Level out steep steps.
            for (int i = Math.Max(1, c - 2 * r); i < Math.Min(Width - 1, c + 2 * r); i++)
                Height[i] = Math.Min(limit[i], (Height[i - 1] + 2 * Height[i] + Height[i + 1]) / 4);
            MarkDirty(c - 2 * r, c + 2 * r);
        }

        /// <summary>Lets snow slide down where it is too steep.</summary>
        public void Settle()
        {
            float steepest = IsIcon ? 0.8f : 0.3f;       // a small cap may be rounder
            for (int pass = 0; pass < 2; pass++)
                for (int n = 1; n < Width; n++)
                {
                    int i = pass == 0 ? n : Width - n;      // both ways, so it does not drift to one side
                    float diff = Height[i] - Height[i - 1];
                    if (Math.Abs(diff) <= steepest) continue;
                    int to = diff > 0 ? i - 1 : i, from = diff > 0 ? i : i - 1;
                    float slide = Math.Min((Math.Abs(diff) - steepest) / 2, limit[to] - Height[to]);
                    if (slide < 0.02f) continue;
                    Height[from] -= slide;
                    Height[to] += slide;
                    MarkDirty(i - 1, i);
                }
        }

        /// <summary>Takes away a share of the snow on some columns and returns how high it was.</summary>
        public float[] Take(int from, int to, double share)
        {
            var taken = new float[to - from];
            for (int i = from; i < to; i++)
            {
                taken[i - from] = (float)(Height[i] * share);
                Height[i] -= taken[i - from];
            }
            MarkDirty(from, to - 1);
            return taken;
        }

        /// <summary>Blows a little snow off one column. False if there is none.</summary>
        public bool Scrape(int x, double volume)
        {
            int c = x - Left;
            if (Height[c] < 2) return false;
            for (int i = Math.Max(0, c - 2); i <= Math.Min(Width - 1, c + 2); i++)
                Height[i] = Math.Max(0, Height[i] - (float)(volume / 5));
            MarkDirty(c - 2, c + 2);
            return true;
        }

        /// <summary>Follows the window. Returns the area to clear.</summary>
        public Rectangle MoveTo(int left, int top, int width)
        {
            Rectangle old = Bounds;
            if (width != Width)
            {
                var h = new float[width];
                limit = Limits(width);
                for (int i = 0; i < width; i++)
                {
                    int from = i + left - Left;
                    if (from >= 0 && from < Width) h[i] = Math.Min(limit[i], Height[from]);
                }
                Height = h;
            }
            Left = left;
            Top = top;
            MarkDirty(0, Width - 1);
            return old;
        }

        public Rectangle Bounds
        {
            get { int h = (int)Math.Ceiling(drawnMax) + 1; return new Rectangle(Left, Top - h, Width, h); }
        }

        public void MarkDirty(int from, int to)
        {
            dirtyFrom = Math.Min(dirtyFrom, Math.Max(0, from));
            dirtyTo = Math.Max(dirtyTo, Math.Min(Width - 1, to));
        }

        /// <summary>The area to redraw since the last call, or an empty one.</summary>
        public Rectangle TakeDirty()
        {
            if (dirtyTo < dirtyFrom) return Rectangle.Empty;
            for (int i = dirtyFrom; i <= dirtyTo; i++) drawnMax = Math.Max(drawnMax, Height[i]);
            int h = (int)Math.Ceiling(drawnMax) + 1;
            var r = new Rectangle(Left + dirtyFrom, Top - h, dirtyTo - dirtyFrom + 1, h);
            dirtyFrom = int.MaxValue;
            dirtyTo = -1;
            return r;
        }

        public void Draw(Canvas canvas, Rectangle clip, Color c)
        {
            clip.Intersect(canvas.Area);
            clip.Intersect(Bounds);
            for (int x = clip.Left; x < clip.Right; x++)
            {
                float h = Height[x - Left];
                if (h < 0.05f) continue;
                int first = Top - (int)Math.Ceiling(h), end = clip.Bottom;
                if (IsIcon)
                {
                    // Round below as well, like a cushion, as not every picture is as wide as the snow.
                    double u = Math.Abs(2 * (x - Left + 0.5) / Width - 1);
                    end = Math.Min(end, Top - (int)(u * u * u * depth * 0.4));
                }
                for (int y = Math.Max(first, clip.Top); y < end; y++)
                {
                    // Bluish towards the bottom, soft at the surface.
                    double shade = Math.Min(1, (y - first) / (18 * scale));
                    double alpha = y == first ? h - Math.Floor(h == Math.Floor(h) ? h - 1 : h) : 1;
                    canvas.Set(x, y, Canvas.Color((int)(c.R * (1 - 0.16 * shade)), (int)(c.G * (1 - 0.10 * shade)),
                        (int)(c.B * (1 - 0.02 * shade)), alpha * 0.97));
                }
            }
        }
    }
}
