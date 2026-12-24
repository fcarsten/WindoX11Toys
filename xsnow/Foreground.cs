// Copyright (c) 2026 Carsten Friedrich
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;

namespace WindoX11Toys.XSnow
{
    /// <summary>
    /// A layer in front of all windows, for snow that falls off one of them. It is only there
    /// while there is something on it, and clicks go through it.
    /// </summary>
    internal sealed class Foreground : IDisposable
    {
        const double KeepSeconds = 10;       // the memory, in case there is more snow to come

        readonly Rectangle area;
        readonly List<Rectangle> drawn = new List<Rectangle>();
        Layer layer;
        Canvas canvas;
        Bitmap bitmap;
        Graphics graphics;
        bool shown;
        double idle;

        /// <param name="area">Of the screen, without the taskbar.</param>
        public Foreground(Rectangle area)
        {
            // Windows would take a layer that covers a whole screen for a program in full-screen
            // mode, and hold back notifications, for example. So it leaves out the last rows.
            this.area = new Rectangle(area.X, area.Y, area.Width, area.Height - 2);
        }

        public void Render(Avalanche snow)
        {
            idle = 0;
            if (layer == null)
            {
                layer = new Layer("xsnow", area);
                canvas = new Canvas(layer.Pixels, area.Width, area.Height);
                bitmap = new Bitmap(area.Width, area.Height, area.Width * 4, PixelFormat.Format32bppPArgb, layer.Pixels);
                graphics = Graphics.FromImage(bitmap);
            }
            Rectangle changed = Rectangle.Empty;
            foreach (Rectangle r in drawn) { canvas.Clear(r); changed = Join(changed, r); }
            drawn.Clear();
            snow.Draw(graphics, drawn);
            graphics.Flush(System.Drawing.Drawing2D.FlushIntention.Sync);
            foreach (Rectangle r in drawn) changed = Join(changed, r);
            layer.Present(changed);
            if (shown) return;
            layer.SetTopmost(true);
            layer.Show();
            shown = true;
        }

        static Rectangle Join(Rectangle a, Rectangle b) { return a.IsEmpty ? b : Rectangle.Union(a, b); }

        /// <summary>Call this while there is nothing to show.</summary>
        public void Rest(double seconds)
        {
            if (layer == null) return;
            if (shown) { layer.Hide(); shown = false; }
            if ((idle += seconds) > KeepSeconds) Dispose();
        }

        public void Dispose()
        {
            if (layer == null) return;
            graphics.Dispose();
            bitmap.Dispose();
            layer.Dispose();
            layer = null;
            shown = false;
            drawn.Clear();
        }
    }
}
