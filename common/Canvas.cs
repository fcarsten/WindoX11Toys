using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace WindoX11Toys
{
    /// <summary>A small image with premultiplied alpha.</summary>
    internal sealed class Sprite
    {
        public readonly int Width, Height;
        public readonly uint[] Pixels;

        public Sprite(int width, int height, Action<Graphics> draw)
        {
            Width = width;
            Height = height;
            Pixels = new uint[width * height];
            using (var bmp = new Bitmap(width, height, PixelFormat.Format32bppPArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    draw(g);
                }
                BitmapData d = bmp.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
                var row = new int[width];
                for (int y = 0; y < height; y++)
                {
                    Marshal.Copy(d.Scan0 + y * d.Stride, row, 0, width);
                    Buffer.BlockCopy(row, 0, Pixels, y * width * 4, width * 4);
                }
                bmp.UnlockBits(d);
            }
        }

        public Sprite(Sprite other)
        {
            Width = other.Width;
            Height = other.Height;
            Pixels = (uint[])other.Pixels.Clone();
        }

        Sprite(int width, int height)
        {
            Width = width;
            Height = height;
            Pixels = new uint[width * height];
        }

        /// <summary>A copy without the empty edges.</summary>
        /// <param name="at">Where the copy belongs in this sprite.</param>
        public Sprite Trim(out Point at)
        {
            int left = Width, top = Height, right = 0, bottom = 0;
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    if (Pixels[y * Width + x] != 0)
                    {
                        left = Math.Min(left, x);
                        right = Math.Max(right, x + 1);
                        top = Math.Min(top, y);
                        bottom = y + 1;
                    }
            at = right == 0 ? Point.Empty : new Point(left, top);
            var s = new Sprite(Math.Max(0, right - at.X), bottom - at.Y);
            for (int y = 0; y < s.Height; y++) Array.Copy(Pixels, (y + at.Y) * Width + at.X, s.Pixels, y * s.Width, s.Width);
            return s;
        }

        public uint AlphaAt(int x, int y)
        {
            return x < 0 || y < 0 || x >= Width || y >= Height ? 0 : Pixels[y * Width + x] >> 24;
        }

        /// <summary>Draws another sprite onto the parts of this one that are already opaque.</summary>
        public void Stick(Sprite s, int left, int top)
        {
            for (int y = Math.Max(0, -top); y < s.Height && y + top < Height; y++)
                for (int x = Math.Max(0, -left); x < s.Width && x + left < Width; x++)
                {
                    int i = (y + top) * Width + x + left;
                    if (Pixels[i] >> 24 > 128) Pixels[i] = Canvas.Over(s.Pixels[y * s.Width + x], Pixels[i]);
                }
        }
    }

    /// <summary>Draws on a block of premultiplied pixels. Everything is clipped.</summary>
    internal sealed unsafe class Canvas
    {
        public readonly int Width, Height;
        readonly uint* pixels;

        public Canvas(IntPtr pixels, int width, int height)
        {
            this.pixels = (uint*)pixels;
            Width = width;
            Height = height;
        }

        public Rectangle Area { get { return new Rectangle(0, 0, Width, Height); } }

        public static uint Over(uint src, uint dst)
        {
            uint keep = 255 - (src >> 24);
            if (keep == 0) return src;
            if (keep == 255) return dst;
            // Red+blue and alpha+green, two channels at a time.
            uint rb = (dst & 0xFF00FF) * keep + 0x800080;
            uint ag = ((dst >> 8) & 0xFF00FF) * keep + 0x800080;
            rb = ((rb + ((rb >> 8) & 0xFF00FF)) >> 8) & 0xFF00FF;
            ag = (ag + ((ag >> 8) & 0xFF00FF)) & 0xFF00FF00;
            return src + (rb | ag);
        }

        /// <summary>Premultiplies a color.</summary>
        public static uint Color(int r, int g, int b, double alpha)
        {
            uint a = (uint)(Math.Max(0, Math.Min(1, alpha)) * 255 + 0.5);
            return a << 24 | (uint)r * a / 255 << 16 | (uint)g * a / 255 << 8 | (uint)b * a / 255;
        }

        public void Clear(Rectangle r)
        {
            r.Intersect(Area);
            for (int y = r.Top; y < r.Bottom; y++)
            {
                uint* p = pixels + (long)y * Width + r.Left;
                for (int x = 0; x < r.Width; x++) p[x] = 0;
            }
        }

        public void CopyFrom(Canvas other, Rectangle r)
        {
            r.Intersect(Area);
            for (int y = r.Top; y < r.Bottom; y++)
            {
                uint* d = pixels + (long)y * Width + r.Left, s = other.pixels + (long)y * Width + r.Left;
                for (int x = 0; x < r.Width; x++) d[x] = s[x];
            }
        }

        /// <param name="under">Draws it behind what is already there.</param>
        public void Draw(Sprite s, int left, int top, Rectangle clip, bool mirror = false, bool under = false)
        {
            clip.Intersect(Area);
            clip.Intersect(new Rectangle(left, top, s.Width, s.Height));
            fixed (uint* src = s.Pixels)
                for (int y = clip.Top; y < clip.Bottom; y++)
                {
                    uint* d = pixels + (long)y * Width, row = src + (y - top) * s.Width;
                    for (int x = clip.Left; x < clip.Right; x++)
                    {
                        uint c = row[mirror ? s.Width - 1 - (x - left) : x - left];
                        if (c != 0) d[x] = under ? Over(d[x], c) : Over(c, d[x]);
                    }
                }
        }

        /// <summary>Replaces a pixel, without blending or clipping.</summary>
        public void Put(int x, int y, uint color) { pixels[(long)y * Width + x] = color; }

        public void Set(int x, int y, uint color)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height) return;
            uint* p = pixels + (long)y * Width + x;
            *p = Over(color, *p);
        }
    }
}
