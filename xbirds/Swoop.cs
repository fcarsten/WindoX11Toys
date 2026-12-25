using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace WindoX11Toys.XBirds
{
    /// <summary>
    /// The small window in front of all others in which the bird of prey swoops at the pointer.
    /// Clicks go through it, and it is there only for those few seconds.
    /// </summary>
    internal sealed class Swoop : IDisposable
    {
        const int Side = 116;                // in dots, enough for open wings in any direction

        readonly Func<double, double, int> dotAt;
        readonly Dictionary<int, BirdArt> art = new Dictionary<int, BirdArt>();      // by size
        Layer window;
        bool shown;
        Picture lastPicture;
        Rectangle lastArea;
        bool lastMirror, lastCarries;

        /// <param name="dotAt">How many pixels a dot has at a place on the screen.</param>
        public Swoop(Func<double, double, int> dotAt) { this.dotAt = dotAt; }

        /// <summary>Shows the bird that is in front, or nothing.</summary>
        public void Render(World world)
        {
            Bird b = world.Birds.FirstOrDefault(x => x.InFront && !x.IsAway);
            if (b == null) { Hide(); return; }
            int dot = dotAt(b.X, b.Y), size = Side * dot;
            BirdArt a;
            if (!art.TryGetValue(dot, out a)) art.Add(dot, a = new BirdArt(b.Kind.Figure(), dot));
            Picture p = a.Get(b.Pose);
            var area = new Rectangle((int)Math.Round(b.X) - size / 2, (int)Math.Round(b.Y) - size / 2, size, size);
            if (shown && p == lastPicture && area == lastArea && b.FacesLeft == lastMirror && b.Carries == lastCarries) return;
            if (window == null) window = new Layer("xbirds swoop", area);
            window.SetArea(area);
            var c = new Canvas(window.Pixels, size, size);
            c.Clear(c.Area);
            if (b.Carries)
            {
                Picture m = Lure.Get(dot, b.Pose.Act);
                c.Draw(m.Sprite, m.LeftOf(size / 2, b.FacesLeft), size / 2 - m.FeetY, c.Area, b.FacesLeft);
            }
            c.Draw(p.Sprite, p.LeftOf(size / 2, b.FacesLeft), size / 2 - p.FeetY, c.Area, b.FacesLeft);
            window.Present(c.Area);
            lastPicture = p;
            lastArea = area;
            lastMirror = b.FacesLeft;
            lastCarries = b.Carries;
            if (shown) return;
            shown = true;
            window.SetTopmost(true);
            window.Show();
        }

        public void Hide()
        {
            if (!shown) return;
            shown = false;
            window.Hide();
        }

        public void Dispose() { if (window != null) window.Dispose(); }
    }
}
