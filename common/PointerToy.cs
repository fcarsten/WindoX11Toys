using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace WindoX11Toys
{
    /// <summary>
    /// A toy in a small window that reacts to the mouse pointer. Takes care of the clock and
    /// of -delay, and hides the window while an application uses all of the screen it is on.
    /// </summary>
    internal abstract class PointerToy : Toy
    {
        readonly Timer timer = new Timer();
        readonly Stopwatch clock = Stopwatch.StartNew();
        double last, lastCheck = -1e9, delayLeft;
        bool hidden = true, started;
        List<Rectangle> busy = new List<Rectangle>();     // screens in full-screen use
        Rectangle lastScreen;

        protected bool Paused { get; set; }
        /// <summary>True while nothing should move.</summary>
        protected bool Still { get { return Paused || Rest.Saving; } }
        protected Layer Window { get; set; }

        protected PointerToy(ToyOptions opt)
        {
            delayLeft = opt.DelayMinutes * 60;
            timer.Interval = 30;
            timer.Tick += delegate { Frame(); };
            timer.Start();
            Rest.Changed += Wake;
        }

        void Wake() { if (!Rest.Away) SetInterval(30); }

        /// <summary>Creates <see cref="Window"/>. Called once, after the delay.</summary>
        protected abstract void Begin(Point pointer);

        /// <summary>Moves and draws. Returns the milliseconds until the next call.</summary>
        protected abstract int Update(Point pointer, double seconds);

        /// <summary>True if it moves on its own, and so can leave a screen that is in full-screen use.</summary>
        protected virtual bool Roams { get { return false; } }

        /// <summary>Called about once a second, for example to notice that a screen has gone.</summary>
        protected virtual void CheckScreens() { }

        protected string DelayStatus
        {
            get { return delayLeft > 0 ? "Starts in " + Math.Ceiling(delayLeft / 60) + " min" : null; }
        }

        void Frame()
        {
            double now = clock.Elapsed.TotalMilliseconds, passed = (now - last) / 1000;
            last = now;
            if (Rest.Away) { SetInterval(5000); return; }
            if (delayLeft > 0)
            {
                delayLeft -= Math.Min(passed, 3);      // time asleep does not count
                if (delayLeft > 0) { SetInterval(1000); return; }
            }
            Native.POINT p;
            if (!Native.GetCursorPos(out p)) { SetInterval(500); return; }    // locked, or a password prompt
            var pointer = new Point(p.X, p.Y);

            if (!started) { started = true; Begin(pointer); }
            if (now - lastCheck >= 1000)
            {
                lastCheck = now;
                CheckScreens();
                busy = FullScreen.BusyScreens();
                HideOrShow(pointer);
            }
            // While hidden, a cat may still follow the pointer to a screen that is free.
            bool update = !hidden || (Roams && !busy.Contains(Screen.FromPoint(pointer).Bounds));
            SetInterval(update ? Update(pointer, Math.Min(passed, 0.1)) : 500);
            if (update && ScreenOf(Window) != lastScreen) HideOrShow(pointer);
        }

        void SetInterval(int ms) { if (timer.Interval != ms) timer.Interval = ms; }

        static Rectangle ScreenOf(Layer w) { return Screen.FromRectangle(w.Area).Bounds; }

        void HideOrShow(Point pointer)
        {
            lastScreen = ScreenOf(Window);
            bool hide = busy.Contains(lastScreen);
            if (hide == hidden) return;
            hidden = hide;
            if (hide) Window.Hide();
            else { Update(pointer, 0); Window.Show(); }
        }

        protected static double ScaleAt(Point p) { return Native.DpiAt(p.X, p.Y) / 96.0; }

        protected static bool OnAnyScreen(Point p) { return Screen.AllScreens.Any(s => s.Bounds.Contains(p)); }

        public override void Dispose()
        {
            Rest.Changed -= Wake;
            timer.Dispose();
            if (Window != null) Window.Dispose();
        }
    }
}
