using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace WindoX11Toys.XEyes
{
    /// <summary>
    /// The window. Drag it to move it, turn the mouse wheel over it to resize it. That works
    /// only while Shift is held down. Otherwise clicks go through.
    /// </summary>
    internal sealed class EyesWindow : Layer
    {
        const int WM_MOUSEMOVE = 0x200, WM_LBUTTONUP = 0x202, WM_MOUSEWHEEL = 0x20A, WM_CAPTURECHANGED = 0x215, WM_SETCURSOR = 0x20;

        Point grabbed;       // the pointer relative to the window
        public bool Dragging { get; private set; }
        public event Action<Point> Moved;
        public event Action<int> Wheel;

        public EyesWindow(Rectangle area) : base("xeyes", area) { }

        protected override void WndProc(ref Message m)
        {
            Native.POINT p;
            switch (m.Msg)
            {
                case Native.WM_LBUTTONDOWN:
                    if (!Native.GetCursorPos(out p)) return;
                    grabbed = new Point(p.X - Area.X, p.Y - Area.Y);
                    Native.SetCapture(Handle);
                    Dragging = true;
                    return;
                case WM_MOUSEMOVE:
                    if (Dragging && Native.GetCursorPos(out p) && Moved != null) Moved(new Point(p.X - grabbed.X, p.Y - grabbed.Y));
                    return;
                case WM_LBUTTONUP:
                    if (Dragging) Native.ReleaseCapture();
                    return;
                case WM_CAPTURECHANGED:
                    Dragging = false;
                    return;
                case WM_MOUSEWHEEL:
                    if (Wheel != null) Wheel((short)((long)m.WParam >> 16));
                    return;
                case WM_SETCURSOR:
                    Cursor.Current = Cursors.SizeAll;
                    m.Result = (IntPtr)1;
                    return;
            }
            base.WndProc(ref m);
        }
    }

    /// <summary>A pair of eyes that follow the mouse pointer.</summary>
    internal sealed class Eyes : PointerToy
    {
        readonly Options opt;
        EyesWindow window;
        Point lastPointer;
        double still;          // seconds since the pointer last moved
        bool redraw = true;

        public Eyes(Options opt) : base(opt) { this.opt = opt; }

        // The size in the options is for 100% display scaling, like that of the other toys.
        protected override void Begin(Point pointer)
        {
            Rectangle s = Screen.PrimaryScreen.Bounds;
            double scale = ScaleAt(new Point(s.X + s.Width / 2, s.Y + s.Height / 2));
            Size size = SizeAt(scale);
            var at = new Point(opt.FromRight ? s.Right - opt.X - size.Width : s.Left + opt.X,
                opt.FromBottom ? s.Bottom - opt.Y - size.Height : s.Top + opt.Y);
            // On another screen the scaling can be different.
            size = SizeAt(ScaleAt(new Point(at.X + size.Width / 2, at.Y + size.Height / 2)));
            Window = window = new EyesWindow(KeepOnScreen(new Rectangle(at, size)));
            window.SetTopmost(opt.OnTop);
            window.Moved += p => Place(new Rectangle(p, window.Area.Size));
            window.Wheel += delta => Resize(Math.Pow(1.1, delta / 120.0));
        }

        Size SizeAt(double scale) { return new Size(Math.Max(16, (int)(opt.Width * scale)), Math.Max(16, (int)(opt.Height * scale))); }

        void Place(Rectangle area)
        {
            Size size = SizeAt(ScaleAt(new Point(area.X + area.Width / 2, area.Y + area.Height / 2)));
            area.Size = size;
            Remember(area);
            window.SetArea(area);
            redraw = true;
        }

        // Keeps the options up to date, so that the eyes are back here next time.
        void Remember(Rectangle area)
        {
            Rectangle s = Screen.PrimaryScreen.Bounds;
            opt.FromRight = opt.FromBottom = false;
            opt.X = area.X - s.Left;
            opt.Y = area.Y - s.Top;
        }

        void Resize(double factor)
        {
            double limit = Options.MaxSize / (double)Math.Max(opt.Width, opt.Height), least = Options.MinSize / (double)Math.Min(opt.Width, opt.Height);
            factor = Math.Max(least, Math.Min(limit, factor));
            Resize((int)Math.Round(opt.Width * factor), (int)Math.Round(opt.Height * factor));
        }

        void Resize(int width, int height)
        {
            opt.Width = Math.Max(Options.MinSize, width);
            opt.Height = Math.Max(Options.MinSize, height);
            if (window == null) return;
            Rectangle a = window.Area;
            Size size = SizeAt(ScaleAt(new Point(a.X + a.Width / 2, a.Y + a.Height / 2)));
            Place(new Rectangle(a.X + (a.Width - size.Width) / 2, a.Y + (a.Height - size.Height) / 2, size.Width, size.Height));
        }

        const int VK_LBUTTON = 1, VK_RBUTTON = 2, VK_SHIFT = 0x10, VK_MENU = 0x12;
        bool clickable;

        static bool IsDown(int key) { return Native.GetAsyncKeyState(key) < 0; }

        // A button that is down already belongs to a drag in another window. Ctrl does not
        // matter: it was needed in version 1.0.0, and on the desktop Ctrl and the wheel resize the icons.
        void TakeClicksIfAsked(Point pointer)
        {
            if (window.Dragging) return;
            bool want = window.Area.Contains(pointer) && IsDown(VK_SHIFT) && !IsDown(VK_MENU) &&
                (clickable || (!IsDown(VK_LBUTTON) && !IsDown(VK_RBUTTON)));
            if (want == clickable) return;
            clickable = want;
            window.SetClickable(want);
        }

        protected override int Update(Point pointer, double dt)
        {
            TakeClicksIfAsked(pointer);
            still = pointer == lastPointer ? still + dt : 0;
            if (Still && !redraw) return 200;
            if (still == 0 || redraw)
            {
                if (!Still) lastPointer = pointer;
                redraw = false;
                Rectangle a = window.Area;
                Point p = lastPointer;
                window.Draw(g => Draw(g, a.Width, a.Height, p.X - a.X, p.Y - a.Y, opt));
                window.Present(new Rectangle(0, 0, a.Width, a.Height));
            }
            return Still ? 200 : still > 1 ? 80 : 30;
        }

        /// <summary>Draws both eyes looking at a point, given relative to the window.</summary>
        public static void Draw(Graphics g, float width, float height, double lookX, double lookY, Options opt)
        {
            float gap = width * 0.04f, w = (width - gap) / 2;
            float rim = Math.Min(w, height) * 0.13f;
            using (var outline = new SolidBrush(opt.OutlineColor))
            using (var white = new SolidBrush(opt.WhiteColor))
            using (var pupil = new SolidBrush(opt.PupilColor))
                for (int i = 0; i < 2; i++)
                {
                    float left = i * (w + gap);
                    g.FillEllipse(outline, left + 0.5f, 0.5f, w - 1, height - 1);
                    g.FillEllipse(white, left + rim, rim, w - 2 * rim, height - 2 * rim);

                    // The pupil stays inside a smaller ellipse, and sits on the pointer if that is within it.
                    double pw = w * 0.2, ph = height * 0.2, cx = left + w / 2, cy = height / 2;
                    double a = w / 2 - rim * 1.35 - pw / 2, b = height / 2 - rim * 1.35 - ph / 2;
                    double dx = lookX - cx, dy = lookY - cy;
                    double beyond = Math.Sqrt(dx * dx / (a * a) + dy * dy / (b * b));
                    if (beyond > 1) { dx /= beyond; dy /= beyond; }
                    g.FillEllipse(pupil, (float)(cx + dx - pw / 2), (float)(cy + dy - ph / 2), (float)pw, (float)ph);
                }
        }

        protected override void CheckScreens()
        {
            if (window.Dragging) return;
            Rectangle a = window.Area, kept = KeepOnScreen(a);
            Size right = SizeAt(ScaleAt(new Point(kept.X + kept.Width / 2, kept.Y + kept.Height / 2)));
            if (kept == a && right == a.Size) return;
            // Do not remember this: the screen may come back, and the entry should still name it.
            window.SetArea(new Rectangle(kept.Location, right));
            redraw = true;
        }

        // Without this, eyes on a screen that has been unplugged could not be reached any more.
        static Rectangle KeepOnScreen(Rectangle a)
        {
            if (Screen.AllScreens.Any(s => { Rectangle r = Rectangle.Intersect(s.Bounds, a); return r.Width >= a.Width / 3 && r.Height >= a.Height / 3; })) return a;
            Rectangle b = Screen.FromRectangle(a).WorkingArea;
            a.X = Math.Max(b.Left, Math.Min(b.Right - a.Width, a.X));
            a.Y = Math.Max(b.Top, Math.Min(b.Bottom - a.Height, a.Y));
            return a;
        }

        public override string Status { get { return DelayStatus ?? (Paused ? "Paused" : "Watching the pointer"); } }

        public override void BuildMenu(ToyMenu menu)
        {
            menu.Toggle("&Pause", () => Paused, on => Paused = on);
            menu.Command("&Bigger", () => Resize(1.3));
            menu.Command("&Smaller", () => Resize(1 / 1.3));
            menu.Note(() => "Hold Shift to drag them, or to resize them with the wheel");
        }

        public override void AddSettings(SettingsDialog dialog)
        {
            dialog.Group("Eyes", false);
            dialog.Number("Width", "pixels", Options.MinSize, Options.MaxSize, 10, () => opt.Width, n => Resize(n, opt.Height));
            dialog.Number("Height", "pixels", Options.MinSize, Options.MaxSize, 10, () => opt.Height, n => Resize(opt.Width, n));
            dialog.Colour("Colour of pupils", () => opt.PupilColor, c => { opt.PupilColor = c ?? new Options().PupilColor; redraw = true; });
            dialog.Colour("Colour of whites", () => opt.WhiteColor, c => { opt.WhiteColor = c ?? new Options().WhiteColor; redraw = true; });
            dialog.Colour("Colour of outline", () => opt.OutlineColor, c => { opt.OutlineColor = c ?? new Options().OutlineColor; redraw = true; });
            dialog.Group("Display", true);
            dialog.Toggle(() => "Always on top", () => opt.OnTop, on => { opt.OnTop = on; if (window != null) window.SetTopmost(on); });
        }

        public override Bitmap IconImage()
        {
            var bmp = new Bitmap(32, 32, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.TranslateTransform(0, 4);
                Draw(g, 32, 24, 60, 30, opt);
            }
            return bmp;
        }
    }
}
