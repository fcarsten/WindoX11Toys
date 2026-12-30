using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WindoX11Toys
{
    internal delegate ISurface SurfaceMaker(string caption, Rectangle area);

    /// <summary>What a <see cref="LayerToy{T}"/> shows on one screen.</summary>
    internal class ScreenLayer : IDisposable
    {
        public readonly ISurface Layer;
        /// <summary>What the user sees.</summary>
        public readonly Canvas Front;
        /// <summary>The usable part of the screen, which the layer covers all or part of.</summary>
        public readonly Rectangle Floor;
        public readonly uint Dpi;
        /// <summary>True while windows hide all of the layer.</summary>
        public bool Covered;
        IntPtr buffer;
        Canvas back;

        public ScreenLayer(string caption, Rectangle floor, Rectangle area, uint dpi, SurfaceMaker make)
        {
            Floor = floor;
            Dpi = dpi;
            Layer = make(caption, area);
            Front = new Canvas(Layer.Pixels, area.Width, area.Height);
        }

        /// <summary>A second buffer of the same size, for those who need it.</summary>
        public Canvas Back
        {
            get
            {
                if (back != null) return back;
                buffer = Marshal.AllocHGlobal((IntPtr)((long)Front.Width * Front.Height * 4));
                return back = new Canvas(buffer, Front.Width, Front.Height);
            }
        }

        public virtual void Dispose()
        {
            Layer.Dispose();
            Marshal.FreeHGlobal(buffer);
        }
    }

    /// <summary>
    /// Base for toys that draw on a layer per screen, just above the desktop and below every
    /// application, or behind the desktop icons. Takes care of the clock, -delay, the z-order
    /// and changes of the screens.
    /// </summary>
    internal abstract class LayerToy<T> : Toy where T : ScreenLayer
    {
        const int WorkMs = 200, StillMs = 500, WaitMs = 1000, AwayMs = 5000, ScanMs = 100, HurryMs = 15;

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
        readonly BehindIcons behind;
        readonly int frameMs;
        double last;
        bool rebuild;

        protected LayerToy(ToyOptions opt, int frameMs)
        {
            this.opt = opt;
            behind = new BehindIcons(opt.BehindIcons);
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

        /// <summary>True while something moves fast, or in front of the windows.</summary>
        protected virtual bool Hurries { get { return false; } }

        public override string Problem { get { return Desk.Problem; } }

        /// <summary>Whether to draw behind the desktop icons, if possible.</summary>
        protected bool Behind
        {
            get { return behind.On; }
            set
            {
                opt.BehindIcons = behind.On = value;
                RebuildScreens();
                Wake();
            }
        }

        /// <summary>Why it does not draw behind the icons, or null.</summary>
        protected string BehindNote { get { return behind.Note; } }

        /// <summary>Adds the setting for drawing behind the icons.</summary>
        /// <param name="what">What stays there.</param>
        protected void AddBehindIcons(SettingsDialog dialog, string what)
        {
            dialog.Toggle(() => what + " behind desktop icons", () => Behind, on => Behind = on, () => BehindNote);
        }

        /// <summary>Makes the layer for a screen, with something already drawn on it.</summary>
        /// <param name="make">Makes the surface to draw on, or throws an exception to be passed on.</param>
        protected abstract T CreateScreen(int index, Rectangle floor, uint dpi, SurfaceMaker make);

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
            if (behind.Active && !behind.Check(now)) DisposeScreens();       // the scans bring them back
            bool searching = WantBehind && !behind.Active && DelayLeft <= 0;
            if (rebuild || Desk.IsDue(now, ScanMs) || (searching && behind.IsTime(now))) Scan(now);
            else if (Desk.Watch.Moved) { Desk.Watch.Moved = false; WindowsMoved(); }
            Update(passed);
            int idle = Desk.IdleMs(now, ScanMs);
            SetInterval(Hurries ? HurryMs : Screens.All(s => s.Covered) ? (WorksHidden && !Still ? Math.Min(WorkMs, idle) : idle) :
                Still ? Math.Min(StillMs, idle) : frameMs);
            if (searching && Screens.Count == 0) SetInterval(Math.Min(StillMs, idle));
        }

        void SetInterval(int ms) { if (timer.Interval != ms) timer.Interval = ms; }

        void Scan(double now)
        {
            Desk.Scan(handles, now);
            if (Desk.Found && (rebuild || ScreensChanged())) SetUpScreens(now);    // not while Explorer restarts
            Desk.KeepPlace(now);
            foreach (T s in Screens) s.Covered = !Desk.Watch.Previewing && Desktop.Contains(Desk.Covers, s.Layer.Area);
            Scanned();
            Desk.Log(opt.LogFile, now, () => LogLine + " " + behind.State);
        }

        static uint DpiOf(Rectangle area) { return Native.DpiAt(area.X + area.Width / 2, area.Y + area.Height / 2); }

        // Without a desktop to go behind, the lowest place among the windows has to do.
        bool WantBehind { get { return behind.Wanted && !Desk.AtBottom; } }

        bool ScreensChanged()
        {
            return Screens.Count != Desk.Floor.Count || WantBehind != behind.Active ||
                Screens.Where((s, i) => s.Floor != Desk.Floor[i] || s.Dpi != DpiOf(Desk.Floor[i])).Any();
        }

        void SetUpScreens(double now)
        {
            rebuild = false;
            if (WantBehind && !behind.IsTime(now)) return;
            DisposeScreens();
            if (WantBehind && !SetUpBehind(now) && WantBehind) return;       // tries again soon
            if (!behind.Active)
            {
                CreateScreens((caption, area) =>
                {
                    var layer = new Layer(caption, area);
                    handles.Add(layer.Handle);
                    return layer;
                });
                Desk.Place(handles);       // before showing, so they never flash over a window
            }
            foreach (T s in Screens) s.Layer.Show();
        }

        void CreateScreens(SurfaceMaker make)
        {
            for (int i = 0; i < Desk.Floor.Count; i++) Screens.Add(CreateScreen(i, Desk.Floor[i], DpiOf(Desk.Floor[i]), make));
        }

        // All screens or none.
        bool SetUpBehind(double now)
        {
            if (!behind.Prepare(now)) return false;
            try { CreateScreens(behind.Make); }
            catch (BehindIconsException e)
            {
                DisposeScreens();
                behind.Failed(e.Message, now);
                return false;
            }
            behind.Started(now);
            return true;
        }

        void DisposeScreens()
        {
            foreach (T s in Screens) s.Dispose();
            Screens.Clear();
            handles.Clear();
            behind.Ended();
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
