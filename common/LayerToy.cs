using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WindoX11Toys
{
    /// <summary>What a <see cref="LayerToy{T}"/> shows on one screen.</summary>
    internal class ScreenLayer : IDisposable
    {
        public readonly Layer Layer;
        /// <summary>Front is what the user sees. Back is a second buffer of the same size.</summary>
        public readonly Canvas Front, Back;
        /// <summary>The usable part of the screen, which the layer covers all or part of.</summary>
        public readonly Rectangle Floor;
        public readonly uint Dpi;
        /// <summary>True while windows hide all of the layer.</summary>
        public bool Covered;
        readonly IntPtr buffer;

        public ScreenLayer(string caption, Rectangle floor, Rectangle area, uint dpi)
        {
            Floor = floor;
            Dpi = dpi;
            Layer = new Layer(caption, area);
            buffer = Marshal.AllocHGlobal((IntPtr)((long)area.Width * area.Height * 4));
            Front = new Canvas(Layer.Pixels, area.Width, area.Height);
            Back = new Canvas(buffer, area.Width, area.Height);
        }

        public void Dispose()
        {
            Layer.Dispose();
            Marshal.FreeHGlobal(buffer);
        }
    }

    /// <summary>
    /// Base for toys that draw on a layer per screen, just above the desktop and below every
    /// application. Takes care of the clock, -delay, the z-order and changes of the screens.
    /// </summary>
    internal abstract class LayerToy<T> : Toy where T : ScreenLayer
    {
        const int WorkMs = 200, StillMs = 500, WaitMs = 1000, AwayMs = 5000, ScanMs = 100;

        protected readonly Desktop Desk = new Desktop();
        protected readonly List<T> Screens = new List<T>();
        protected bool Paused { get; set; }
        /// <summary>True while nothing should move.</summary>
        protected bool Still { get { return Paused || Rest.Saving; } }
        /// <summary>Seconds until the toy starts.</summary>
        protected double DelayLeft { get; private set; }

        readonly HashSet<IntPtr> handles = new HashSet<IntPtr>();
        readonly Timer timer = new Timer();
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly ToyOptions opt;
        readonly int frameMs;
        double last;
        bool rebuild;

        protected LayerToy(ToyOptions opt, int frameMs)
        {
            this.opt = opt;
            this.frameMs = frameMs;
            DelayLeft = opt.DelayMinutes * 60;
            timer.Interval = frameMs;
            timer.Tick += delegate { Frame(); };
            timer.Start();
            Rest.Changed += Wake;
            Desk.Watch.Stirred += Wake;
        }

        // Must not start the timer again if it is running fast already, or many events in a row
        // would keep it from ever firing.
        void Wake() { if (!Rest.Away && DelayLeft <= 0 && timer.Interval > frameMs) SetInterval(frameMs); }

        /// <summary>True if there is something to do even while windows hide it.</summary>
        protected virtual bool WorksHidden { get { return false; } }

        public override string Problem { get { return Desk.Problem; } }

        /// <summary>Makes the layer for a screen, with something already drawn on it.</summary>
        protected abstract T CreateScreen(int index, Rectangle floor, uint dpi);

        /// <summary>Called for every frame, with the seconds since the last one.</summary>
        protected abstract void Update(double passed);

        /// <summary>Called after a look at all windows, at most ten times a second.</summary>
        protected virtual void Scanned() { }

        /// <summary>Called for the frames in between if a window has moved.</summary>
        protected virtual void WindowsMoved() { }

        protected virtual string LogLine { get { return ""; } }

        /// <summary>Makes all the layers again, for example after a change of size.</summary>
        protected void RebuildScreens() { rebuild = true; }

        void Frame()
        {
            double now = clock.Elapsed.TotalMilliseconds, passed = (now - last) / 1000;
            last = now;
            if (Rest.Away) { SetInterval(AwayMs); return; }
            if (DelayLeft > 0)
            {
                DelayLeft -= Math.Min(passed, 3);     // time asleep does not count
                if (DelayLeft > 0) { SetInterval(WaitMs); return; }
            }
            if (rebuild || Desk.IsDue(now, ScanMs)) Scan(now);
            else if (Desk.Watch.Moved) { Desk.Watch.Moved = false; WindowsMoved(); }
            Update(passed);
            int idle = Desk.IdleMs(now, ScanMs);
            SetInterval(Screens.All(s => s.Covered) ? (WorksHidden && !Still ? Math.Min(WorkMs, idle) : idle) :
                Still ? Math.Min(StillMs, idle) : frameMs);
        }

        void SetInterval(int ms) { if (timer.Interval != ms) timer.Interval = ms; }

        void Scan(double now)
        {
            Desk.Scan(handles, now);
            if (Desk.Found && (rebuild || ScreensChanged())) SetUpScreens();    // not while Explorer restarts
            Desk.KeepPlace(now);
            foreach (T s in Screens) s.Covered = Desktop.Contains(Desk.Covers, s.Layer.Area);
            Scanned();
            Desk.Log(opt.LogFile, now, () => LogLine);
        }

        static uint DpiOf(Rectangle area) { return Native.DpiAt(area.X + area.Width / 2, area.Y + area.Height / 2); }

        bool ScreensChanged()
        {
            return Screens.Count != Desk.Floor.Count ||
                Screens.Where((s, i) => s.Floor != Desk.Floor[i] || s.Dpi != DpiOf(Desk.Floor[i])).Any();
        }

        void SetUpScreens()
        {
            rebuild = false;
            DisposeScreens();
            handles.Clear();
            for (int i = 0; i < Desk.Floor.Count; i++)
            {
                T s = CreateScreen(i, Desk.Floor[i], DpiOf(Desk.Floor[i]));
                Screens.Add(s);
                handles.Add(s.Layer.Handle);
            }
            Desk.Place(handles);       // before showing, so they never flash over a window
            foreach (T s in Screens) s.Layer.Show();
        }

        void DisposeScreens()
        {
            foreach (T s in Screens) s.Dispose();
            Screens.Clear();
        }

        public override void Dispose()
        {
            Rest.Changed -= Wake;
            Desk.Dispose();
            timer.Dispose();
            DisposeScreens();
        }
    }
}
