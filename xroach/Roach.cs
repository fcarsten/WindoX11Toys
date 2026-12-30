using System;
using System.Drawing;

namespace WindoX11Toys.XRoach
{
    /// <summary>A roach (or its remains): a small click-through window on the desktop.</summary>
    internal sealed class Roach : ToyWindow
    {
        const double Step = 2 * Math.PI / SpriteSet.Facings, TwitchSeconds = 1.8;

        public double X, Y;             // centre, in physical pixels
        public int Heading;             // direction of the movement, in steps of 15 degrees
        public int Target;              // heading being turned towards
        public bool TurnLeft;
        public int Steps;               // ticks until the next random turn
        public bool Hidden, Squished, Stranded;
        public readonly Gait Gait = new Gait();   // not used by -classic
        public SpriteSet Sprites;

        Pose pose, drawnPose;
        Rectangle drawnAt;
        double stride;                  // of the legs, in full steps
        double angle;                   // the way it is shown to face
        double time, rush;              // for the feelers; rush goes from 0, standing, to 1, running
        double dead;                    // seconds since it was squished

        public event Action<Roach> Clicked;

        public Roach(bool clickable, double angle, Random rnd) : base("xroach", clickable)
        {
            this.angle = angle;
            pose.Clickable = clickable;
            pose.Splat = rnd.Next(RoachArt.Splats);
            stride = rnd.NextDouble();
            time = rnd.NextDouble() * 1000;
            Animate(angle, 0, 0);
            pose.Facing = Nearest(angle);
        }

        public Rectangle BoundsAt(double x, double y)
        {
            int s = Sprites.Size;
            return new Rectangle((int)Math.Round(x) - s / 2, (int)Math.Round(y) - s / 2, s, s);
        }

        public Rectangle Bounds { get { return BoundsAt(X, Y); } }

        public void MakeClickable(bool on)
        {
            SetClickable(on);
            pose.Clickable = on;
        }

        static int Nearest(double angle)
        {
            int f = (int)Math.Round(angle / Step) % SpriteSet.Facings;
            return f < 0 ? f + SpriteSet.Facings : f;
        }

        /// <summary>Moves its limbs to suit what it has just done.</summary>
        /// <param name="to">The direction it goes, in radians.</param>
        /// <param name="distance">In pixels.</param>
        public void Animate(double to, double distance, double seconds)
        {
            double most = 12 * seconds, turn = Math.Max(-most, Math.Min(most, Math.IEEERemainder(to - angle, 2 * Math.PI)));
            angle += turn;
            // Only a new picture once clearly past the halfway point, to avoid flicker.
            if (Math.Abs(Math.IEEERemainder(angle - pose.Facing * Step, 2 * Math.PI)) > Step * 0.6) pose.Facing = Nearest(angle);

            double sizes = seconds > 0 ? distance / Sprites.Size : 0, speed = seconds > 0 ? sizes / seconds : 0;
            // So long that the feet hardly slide. At high speed the steps get longer, or else the
            // legs would move too fast for the screen.
            stride += sizes / Math.Min(0.9, 0.45 + 0.015 * speed) + Math.Abs(turn) * 0.2;
            stride -= Math.Floor(stride);
            pose.Stride = (int)(stride * RoachArt.Strides) % RoachArt.Strides;

            // Running it holds the feelers to the front. Standing it feels around with them.
            time += seconds;
            rush += (Math.Min(1, speed / 4) - rush) * Math.Min(1, seconds * 8);
            pose.Left = Sweep(time, 0);
            pose.Right = Sweep(time * 1.13, 2);
        }

        int Sweep(double t, double phase)
        {
            double feel = 0.5 + 0.36 * Math.Sin(t * 3.1 + phase) + 0.18 * Math.Sin(t * 7.7 + phase * 2);
            double run = 0.4 + 0.1 * Math.Sin(t * 15 + phase);
            return Math.Max(0, Math.Min(RoachArt.Sweeps - 1, (int)Math.Round((feel + (run - feel) * rush) * (RoachArt.Sweeps - 1))));
        }

        public void Squash()
        {
            Squished = pose.Squished = true;
            MakeClickable(false);
            Die(0);
        }

        /// <summary>True while there is still some movement in the remains.</summary>
        public bool Dying { get { return Squished && dead < TwitchSeconds; } }

        public void Die(double seconds)
        {
            dead += seconds;
            pose.Spread = dead < 0.04 ? 0 : dead < 0.1 ? 1 : 2;
            // Less and less often.
            pose.Twitch = !Dying || Math.Sin(dead * dead * 2 + dead * 9) < dead * 0.8 - 0.6 ? 0 : 1 + (int)(dead * 14) % 2;
        }

        /// <summary>Makes the next <see cref="Draw"/> use new sprites, even if nothing has moved.</summary>
        public void Use(SpriteSet sprites)
        {
            Sprites = sprites;
            drawnAt = Rectangle.Empty;
        }

        public void Draw()
        {
            Rectangle b = Bounds;
            if (b == drawnAt && pose.Equals(drawnPose)) return;
            var pos = new Native.POINT { X = b.X, Y = b.Y };
            var size = new Native.SIZE { CX = b.Width, CY = b.Height };
            var src = new Native.POINT();
            var blend = new Native.BLENDFUNCTION { SourceConstantAlpha = 255, AlphaFormat = 1 };
            if (!Native.UpdateLayeredWindow(Handle, IntPtr.Zero, ref pos, ref size, Sprites.Draw(pose), ref src, 0, ref blend, Native.ULW_ALPHA)) return;
            drawnAt = b;
            drawnPose = pose;
        }

        protected override void OnMouseDown() { if (Clicked != null) Clicked(this); }
    }
}
