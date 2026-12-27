using System;
using System.Collections.Generic;
using System.Linq;

namespace WindoX11Toys.XBirds.Tests
{
    /// <summary>What a program can tell about the drawings. Whether they look good is for people, see xbirds/sheets.</summary>
    internal static class DrawingTests
    {
        public static void AddTo(IDictionary<string, Action> tests)
        {
            tests.Add("dithering", Dithering);
            tests.Add("sizes", Sizes);
        }

        static IEnumerable<Pose> SomePoses(Kind k)
        {
            yield return new Pose(Act.Stand);
            yield return new Pose(Act.Peck, 1);
            yield return new Pose(Act.Walk, 60);
            if (!k.Flies) yield break;
            yield return new Pose(Act.Perch, 0, Look.Front);
            yield return new Pose(Act.Fly, 80);
            if (k.Soars) yield return new Pose(Act.Soar, BirdArt.FromAbove);
        }

        static void ForAll(Action<string, Kind, bool, Pose> test)
        {
            foreach (Kind k in Kind.Known)
                foreach (bool female in k.Differs ? new[] { false, true } : new[] { false })
                    foreach (Pose p in SomePoses(k)) test((female ? "female " : "") + k.Name + ", " + p.Act, k, female, p);
        }

        static void Dithering()
        {
            ForAll((name, k, female, pose) =>
            {
                Kind.Dithered = false;
                Picture flat = k.ArtAt(2, female).Get(pose);
                Kind.Dithered = true;
                Picture dithered = k.ArtAt(2, female).Get(pose);
                Kind.Dithered = false;
                Picture again = k.ArtAt(2, female).Get(pose);
                uint[] a = flat.Sprite.Pixels, b = dithered.Sprite.Pixels;
                bool sameShape = flat.Sprite.Width == dithered.Sprite.Width && flat.FeetX == dithered.FeetX && flat.FeetY == dithered.FeetY && a.Length == b.Length && !a.Where((q, i) => (q != 0) != (b[i] != 0)).Any();
                Check.That(sameShape, name + ": dithering changes the outline");
                Check.That(!a.SequenceEqual(b), name + ": dithering changes nothing");
                Check.That(a.SequenceEqual(again.Sprite.Pixels), name + ": it stays dithered when that is switched off");
            });
        }

        // Dots are whole pixels, so a larger bird is the same picture with larger dots.
        static void Sizes()
        {
            ForAll((name, k, female, pose) =>
            {
                Picture one = k.ArtAt(1, female).Get(pose), three = k.ArtAt(3, female).Get(pose);
                Check.That(three.Sprite.Width == 3 * one.Sprite.Width && three.Sprite.Height == 3 * one.Sprite.Height, name + ": the sizes do not match");
                Check.That(three.Sprite.Pixels.Where((q, i) => q != one.Sprite.Pixels[i / three.Sprite.Width / 3 * one.Sprite.Width + i % three.Sprite.Width / 3]).Count() == 0, name + ": it looks different when it is larger");
                Check.That(one.Sprite.Pixels.All(q => q >> 24 == 0 || q >> 24 == 255), name + ": it has see-through dots");
            });
        }
    }
}
