using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace WindoX11Toys
{
    /// <summary>Thrown by <see cref="BehindIcons.Make"/> if there is no window to be had behind the icons.</summary>
    internal sealed class BehindIconsException : Exception
    {
        public BehindIconsException(string message) : base(message) { }
    }

    /// <summary>
    /// Decides whether to draw behind the desktop icons, and keeps checking that it works. That
    /// needs undocumented parts of Windows, so it gives up when they are not as expected, and
    /// the toy draws in front of the icons.
    /// </summary>
    internal sealed class BehindIcons
    {
        const int MostBreaks = 3;            // times that it stopped working
        const int QuickTries = 3;            // at the start, as nothing is to be seen until then
        const int MostOdd = 12, MostUnseen = 3;
        const double RetryMs = 1000, CheckMs = 250, StableMs = 300000, LookMs = 1000, LaterLookMs = 30000;

        readonly List<DesktopChild> children = new List<DesktopChild>();
        DesktopHost host;
        IntPtr asked;                        // the desktop that we have asked for the window with the wallpaper
        bool on, worked, seen, remembered;
        string givenUp;
        int tries, breaks, odd, unseen;
        double retryAt, checkAt, lookAt, since;

        /// <summary>Told what happens, for the test program.</summary>
        public Action<string> Report = delegate { };

        public BehindIcons(bool on) { this.on = on; }

        /// <summary>What the user wants. Setting it also forgets earlier problems.</summary>
        public bool On
        {
            get { return on; }
            set { on = value; givenUp = null; tries = breaks = 0; retryAt = 0; worked = false; asked = IntPtr.Zero; }
        }

        /// <summary>True as long as there is hope.</summary>
        public bool Wanted { get { return on && givenUp == null; } }

        /// <summary>True while there are windows behind the icons.</summary>
        public bool Active { get { return children.Count > 0; } }

        /// <summary>For the tray menu, or null.</summary>
        public string Note
        {
            get
            {
                return !on ? null : givenUp != null ? "In front of the icons: " + givenUp :
                    !Active && tries > 2 ? "Waiting for the desktop icons" : null;
            }
        }

        /// <summary>For the log.</summary>
        public string State { get { return !on ? "front" : givenUp != null ? "gave up: " + givenUp : !Active ? "searching" : seen ? "behind" : "behind, not confirmed"; } }

        /// <summary>False until it is time for the next try.</summary>
        public bool IsTime(double nowMs) { return nowMs >= retryAt; }

        /// <summary>Looks at the desktop before windows are made. False if that is no use now.</summary>
        public bool Prepare(double nowMs)
        {
            string problem = DesktopHost.Find(out host);
            if (problem != null && host.MayAsk && asked != host.Window)
            {
                asked = host.Window;
                tries = 0;
                Report(problem + ", asking Explorer for it");
                if (!host.AskForWallpaper()) Report("no answer");
                problem = DesktopHost.Find(out host);
            }
            if (problem != null) Failed(problem, nowMs);
            return problem == null;
        }

        /// <summary>Makes a hidden window for a part of the screen.</summary>
        public ISurface Make(string caption, Rectangle area)
        {
            string problem;
            DesktopChild c = DesktopChild.Attach(host, area, out problem);
            if (c == null) throw new BehindIconsException(problem);
            children.Add(c);
            return c;
        }

        /// <summary>To be called when all windows have been made.</summary>
        public void Started(double nowMs)
        {
            tries = odd = unseen = 0;
            seen = remembered = false;
            worked = true;
            asked = IntPtr.Zero;
            since = nowMs;
            checkAt = lookAt = 0;
            Report("attached " + children.Count + " window(s), drawing with the " + (children.Count > 0 && children[0].UsesHardware ? "graphics card" : "processor"));
        }

        /// <summary>To be called when the windows are disposed of.</summary>
        public void Ended() { children.Clear(); }

        /// <summary>To be called if making the windows did not work.</summary>
        public void Failed(string problem, double nowMs)
        {
            retryAt = nowMs + RetryMs;
            if (!host.Exists) { Report("no desktop"); return; }       // nothing wrong, just wait
            tries++;
            Report("try " + tries + ": " + problem);
            if (tries >= host.WorthTries || (tries >= QuickTries && (asked == host.Window || (!worked && host.Settled)))) GiveUp(problem);
        }

        void GiveUp(string problem)
        {
            givenUp = problem;
            Report("giving up: " + problem);
        }

        /// <summary>
        /// False if the windows have to go. Call it for every frame, before drawing. Counts
        /// checks instead of time, because the time asleep must not count.
        /// </summary>
        public bool Check(double nowMs)
        {
            if (!Active || nowMs < checkAt) return true;
            checkAt = nowMs + CheckMs;
            string problem = null;
            bool lost = false;
            foreach (DesktopChild c in children)
                if (problem == null) problem = c.Check(out lost);
            odd = problem == null ? 0 : odd + 1;
            if (odd == 1) Report("odd: " + problem);
            if (problem != null && !lost && odd < MostOdd) return true;        // Windows may be in the middle of a change
            if (problem == null && nowMs >= lookAt) problem = LookForPicture(nowMs);
            if (problem == null)
            {
                if (nowMs - since > StableMs) breaks = 0;
                return true;
            }
            retryAt = nowMs + RetryMs;
            if (!host.Exists) { Report("the desktop is gone"); return false; }
            breaks++;
            Report("problem " + breaks + ": " + problem);
            if (breaks >= MostBreaks) GiveUp(problem);
            return false;
        }

        // Everything can seem right while Windows shows nothing.
        string LookForPicture(double nowMs)
        {
            if (!remembered)
            {
                foreach (DesktopChild c in children) c.Remember();
                remembered = true;
                lookAt = nowMs + LookMs;
                return null;
            }
            remembered = false;
            List<bool?> all = children.Select(c => c.IsSeen()).ToList();
            if (all.Contains(false)) unseen++;
            else if (all.Contains(true))
            {
                if (!seen) Report("the picture is really on the screen");
                seen = true;
                unseen = 0;
            }
            lookAt = seen && unseen == 0 ? nowMs + LaterLookMs : 0;
            return unseen >= MostUnseen ? "the picture does not appear" : null;
        }
    }
}
