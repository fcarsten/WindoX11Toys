// Copyright (c) 2026 Carsten Friedrich
// SPDX-License-Identifier: GPL-3.0-or-later

using System;

namespace WindoX11Toys.XSnow
{
    /// <summary>
    /// What all screens have in common: the wind, and Santa, who flies from one to the next.
    /// Places are screen pixels.
    /// </summary>
    internal sealed class Sky
    {
        readonly Options opt;
        readonly Random rnd;
        double wind, windGoal, gustIn, gustLeft, time;

        double from, to, speed, santaTime, santaScale;

        public Sky(Options opt, Random rnd)
        {
            this.opt = opt;
            this.rnd = rnd;
            gustIn = NextGust();
        }

        double Between(double lo, double hi) { return lo + rnd.NextDouble() * (hi - lo); }

        double NextGust() { return opt.WindTimer * Between(0.5, 1.5); }

        /// <summary>In pixels per second at 100% scaling. It changes a little, and gradually, from place to place.</summary>
        public double WindAt(double x) { return wind * (1 + 0.18 * Math.Sin(x / 1400 - time * 0.25)); }

        public void Step(double dt)
        {
            time += dt;
            if (!opt.Wind) { windGoal = 0; gustLeft = 0; }
            else if (gustLeft > 0)
            {
                if ((gustLeft -= dt) <= 0) { windGoal = Between(-15, 15); gustIn = NextGust(); }
            }
            else if ((gustIn -= dt) <= 0)
            {
                windGoal = Between(130, 330) * (rnd.Next(2) == 0 ? -1 : 1);
                gustLeft = Between(3, 7);
            }
            wind += (windGoal - wind) * Math.Min(1, dt * 1.2);

            if (!SantaFlying) return;
            santaTime += dt;
            SantaX += speed * dt;
            if (speed > 0 ? SantaX > to : SantaX < from) SantaFlying = false;
        }

        // ---- Santa ----

        public bool SantaFlying { get; private set; }
        /// <summary>His middle.</summary>
        public double SantaX { get; private set; }
        double santaY;
        public double SantaY { get { return santaY + Math.Sin(santaTime * 1.1) * 14 * santaScale; } }
        public bool SantaGoesLeft { get { return speed < 0; } }
        public int SantaFrame { get { return (int)(santaTime * 9) % Art.SantaFrames; } }

        /// <param name="left">Where he appears or disappears, just out of sight.</param>
        public void LaunchSanta(double left, double right, double y, double scale)
        {
            from = left;
            to = right;
            santaY = y;
            santaScale = scale;
            santaTime = 0;
            speed = Between(110, 190) * scale * (rnd.Next(2) == 0 ? 1 : -1);
            SantaX = speed > 0 ? from : to;
            SantaFlying = true;
        }

        public void DismissSanta() { SantaFlying = false; }
    }
}
