using System;
using System.Collections.Generic;
using System.Drawing;

namespace WindoX11Toys.XRoach
{
    /// <summary>How a roach looks at the moment.</summary>
    internal struct Pose : IEquatable<Pose>
    {
        public int Facing;                   // counterclockwise from the right, in steps of 360 / Facings degrees
        public int Stride, Left, Right;      // legs and feelers
        public bool Squished;
        public int Splat, Spread, Twitch;
        /// <summary>The whole square receives clicks, and not just the thin body.</summary>
        public bool Clickable;

        public bool Equals(Pose o)
        {
            return Facing == o.Facing && Stride == o.Stride && Left == o.Left && Right == o.Right && Squished == o.Squished &&
                Splat == o.Splat && Spread == o.Spread && Twitch == o.Twitch && Clickable == o.Clickable;
        }
    }

    /// <summary>
    /// Puts together the pictures of roaches of one size. The parts are painted when they are
    /// needed for the first time, and then kept.
    /// </summary>
    internal sealed class SpriteSet : IDisposable
    {
        public const int Headings = 24;      // 15 degree steps, as in the original
        public const int Facings = 72;       // what gets drawn is smoother than that
        const float Unit = 48f;              // see RoachArt
        const int MostPixels = 12 << 20;     // that is 48 MB

        struct Part { public Sprite Sprite; public Point At; }

        public readonly int Size;
        readonly RoachArt art;
        readonly Dictionary<int, Part> parts = new Dictionary<int, Part>();
        readonly IntPtr dc, bitmap, oldBitmap;
        readonly Canvas canvas;
        int kept;

        public SpriteSet(int size, RoachArt art)
        {
            Size = size;
            this.art = art;
            var info = new Native.BITMAPINFO { Size = 40, Width = size, Height = -size, Planes = 1, BitCount = 32 };
            IntPtr bits;
            dc = Native.CreateCompatibleDC(IntPtr.Zero);
            bitmap = Native.CreateDIBSection(dc, ref info, 0, out bits, IntPtr.Zero, 0);
            if (bitmap == IntPtr.Zero) { Native.DeleteDC(dc); throw new OutOfMemoryException("Cannot create a bitmap of size " + size); }
            oldBitmap = Native.SelectObject(dc, bitmap);
            canvas = new Canvas(bits, size, size);
        }

        /// <summary>Draws a roach. Returns where it is, until the next call.</summary>
        public IntPtr Draw(Pose p)
        {
            canvas.Clear(canvas.Area);
            if (p.Clickable)                 // alpha 1 is invisible but still receives clicks
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++) canvas.Put(x, y, 0x01000000);
            float angle = -360f * p.Facing / Facings;
            if (p.Squished)
            {
                Add(0, 0, p.Splat * RoachArt.Spreads + p.Spread, 0, g => art.Guts(g, p.Splat, p.Spread));
                Add(1, p.Facing, p.Splat * RoachArt.Twitches + p.Twitch, angle, g => art.Crushed(g, angle, p.Splat, p.Twitch));
                return dc;
            }
            Add(2, p.Facing, p.Stride, angle, g => art.Legs(g, angle, p.Stride));
            Add(3, p.Facing, p.Left, angle, g => art.Feeler(g, -1, p.Left));
            Add(4, p.Facing, p.Right, angle, g => art.Feeler(g, 1, p.Right));
            Add(5, p.Facing, 0, angle, g => art.Body(g, angle));
            return dc;
        }

        void Add(int kind, int facing, int variant, float angle, Action<Graphics> paint)
        {
            int key = (kind * Facings + facing) * 64 + variant;
            Part part;
            if (!parts.TryGetValue(key, out part))
            {
                if (kept > MostPixels) { parts.Clear(); kept = 0; }
                part.Sprite = new Sprite(Size, Size, g => Paint(g, Size, angle, paint)).Trim(out part.At);
                kept += part.Sprite.Pixels.Length;
                parts[key] = part;
            }
            canvas.Draw(part.Sprite, part.At.X, part.At.Y, canvas.Area);
        }

        static void Paint(Graphics g, int size, float angle, Action<Graphics> paint)
        {
            g.TranslateTransform(size / 2f, size / 2f);
            g.ScaleTransform(size / Unit, size / Unit);
            g.RotateTransform(angle);
            paint(g);
        }

        public void Dispose()
        {
            Native.SelectObject(dc, oldBitmap);
            Native.DeleteObject(bitmap);
            Native.DeleteDC(dc);
        }

        /// <summary>A roach as an ordinary bitmap, for the tray icon.</summary>
        public static Bitmap RoachImage(int size, RoachArt art, float angle)
        {
            var bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                Paint(g, size, angle, x => { art.Legs(x, angle, 1); art.Feeler(x, -1, 3); art.Feeler(x, 1, 3); art.Body(x, angle); });
            }
            return bmp;
        }
    }

    internal sealed class SpriteCache : IDisposable
    {
        readonly Dictionary<int, SpriteSet> sets = new Dictionary<int, SpriteSet>();
        public readonly RoachArt Art;

        public SpriteCache(Options opt) { Art = new RoachArt(opt.RoachColor, opt.GutsColor); }

        public SpriteSet Get(int size)
        {
            SpriteSet s;
            if (!sets.TryGetValue(size, out s)) sets[size] = s = new SpriteSet(size, Art);
            return s;
        }

        public void Dispose()
        {
            foreach (SpriteSet s in sets.Values) s.Dispose();
            sets.Clear();
        }
    }
}
