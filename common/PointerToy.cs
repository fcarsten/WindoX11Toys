using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace WindoX11Toys
{
    /// <summary>
    /// A toy in a small window that reacts to the mouse pointer. Takes care of the clock and
    /// of -delay, and hides the window while an application uses the full screen.
    /// </summary>
    internal abstract class PointerToy : Toy
    {
        readonly Timer timer = new Timer();
        readonly Stopwatch clock = Stopwatch.StartNew();
        double last, lastCheck = -1e9, delayLeft;
        bool hidden = true, started;

        protected bool Paused { get; set; }
        protected Layer Window { get; set; }

        protected PointerToy(ToyOptions opt)
        {
            delayLeft = opt.DelayMinutes * 60;
            timer.Interval = 30;
            timer.Tick += delegate { Frame(); };
            timer.Start();
        }

        /// <summary>Creates <see cref="Window"/>. Called once, after the delay.</summary>
        protected abstract void Begin(Point pointer);

        /// <summary>Moves and draws. Returns the milliseconds until the next call.</summary>
        protected abstract int Update(Point pointer, double seconds);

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
                bool hide = FullScreenAppActive();
                if (hide != hidden)
                {
                    hidden = hide;
                    if (hide) Window.Hide();
                    else { Update(pointer, 0); Window.Show(); }
                }
            }
            SetInterval(hidden ? 500 : Update(pointer, Math.Min(passed, 0.1)));
        }

        void SetInterval(int ms) { if (timer.Interval != ms) timer.Interval = ms; }

        // Games, videos and presentations.
        static bool FullScreenAppActive()
        {
            int state;
            return Native.SHQueryUserNotificationState(out state) == 0 && state >= 2 && state <= 4;
        }

        protected static double ScaleAt(Point p) { return Native.DpiAt(p.X, p.Y) / 96.0; }

        protected static bool OnAnyScreen(Point p) { return Screen.AllScreens.Any(s => s.Bounds.Contains(p)); }

        public override void Dispose()
        {
            timer.Dispose();
            if (Window != null) Window.Dispose();
        }
    }
}
