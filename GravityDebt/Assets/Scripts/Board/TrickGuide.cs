using System.Collections.Generic;
using GravityDebt.Core;

namespace GravityDebt.Board
{
    /// <summary>Where the stick rests while loading, seen by a regular rider: the lower left, bottom or lower right edge.</summary>
    public enum LoadSide { Left, Middle, Right }

    /// <summary>Where the flick ends. Ahead is opposite the load. Nollies mirror up and down only, so left stays left.</summary>
    public enum FlickEnd { Ahead, AheadLeft, AheadRight, Left, Right }

    /// <summary>
    /// The one table of gestures. The flick recogniser, the keyboard and the on-screen guide all read it.
    /// The idea behind it: the end of the flick flips the board (left kickflip, right heelflip), and loading in a corner
    /// scoops it round as well. Goofy mirrors left and right before this table is used.
    ///
    ///   load      | ahead            | ahead-left      | ahead-right     | left      | right
    ///   middle    | Ollie            | Kickflip        | Heelflip        | Shove-it  | Frontside Shove-it
    ///   right     | Impossible       | Varial Kickflip | Inward Heelflip | 360 Flip  | Frontside Shove-it
    ///   left      | Fs 360 Shove-it  | Hardflip        | Varial Heelflip | Shove-it  | 360 Heelflip
    ///
    /// In the air no load is needed: flick straight from the centre, using the middle row.
    /// </summary>
    public static class TrickGuide
    {
        public readonly struct Entry
        {
            public readonly string Name, Gamepad, Keyboard;
            public Entry(string name, string gamepad, string keyboard) { Name = name; Gamepad = gamepad; Keyboard = keyboard; }
        }

        public readonly struct Gesture
        {
            public readonly FlipType Flip;
            public readonly LoadSide Load;
            public readonly FlickEnd End;
            public readonly int KeyX, KeyY;     // arrows held as Space is released
            public readonly bool Scoop;         // with E
            public Gesture(FlipType flip, LoadSide load, FlickEnd end, int keyX, int keyY, bool scoop = false)
            { Flip = flip; Load = load; End = end; KeyX = keyX; KeyY = keyY; Scoop = scoop; }
        }

        static readonly Gesture[] gestures =
        {
            new Gesture(FlipType.None, LoadSide.Middle, FlickEnd.Ahead, 0, 0),
            new Gesture(FlipType.Kickflip, LoadSide.Middle, FlickEnd.AheadLeft, -1, 0),
            new Gesture(FlipType.Heelflip, LoadSide.Middle, FlickEnd.AheadRight, 1, 0),
            new Gesture(FlipType.ShoveIt, LoadSide.Middle, FlickEnd.Left, 0, -1),
            new Gesture(FlipType.FrontsideShoveIt, LoadSide.Middle, FlickEnd.Right, 0, -1, true),
            new Gesture(FlipType.VarialKickflip, LoadSide.Right, FlickEnd.AheadLeft, -1, -1),
            new Gesture(FlipType.VarialHeelflip, LoadSide.Left, FlickEnd.AheadRight, 1, -1),
            new Gesture(FlipType.ThreeSixtyFlip, LoadSide.Right, FlickEnd.Left, -1, 0, true),
            new Gesture(FlipType.ThreeSixtyHeelflip, LoadSide.Left, FlickEnd.Right, 1, 0, true),
            new Gesture(FlipType.Hardflip, LoadSide.Left, FlickEnd.AheadLeft, -1, 1),
            new Gesture(FlipType.InwardHeelflip, LoadSide.Right, FlickEnd.AheadRight, 1, 1),
            new Gesture(FlipType.Impossible, LoadSide.Right, FlickEnd.Ahead, 0, 1),
            new Gesture(FlipType.FrontsideThreeSixtyShoveIt, LoadSide.Left, FlickEnd.Ahead, 0, 1, true),
        };

        static Entry[] regular, goofy;

        public static IReadOnlyList<Gesture> Gestures => gestures;

        /// <summary>For the trick guide on screen. Follows GameSettings.Goofy, so read it again when settings change.</summary>
        public static IReadOnlyList<Entry> All
            => GameSettings.Goofy ? goofy ?? (goofy = Describe(true)) : regular ?? (regular = Describe(false));

        public static FlipType FromStick(LoadSide load, FlickEnd end)
        {
            foreach (Gesture g in gestures) if (g.Load == load && g.End == end) return g.Flip;
            // A corner load swept out to its own side is the same plain shove-it.
            return end == FlickEnd.Left ? FlipType.ShoveIt : FlipType.FrontsideShoveIt;
        }

        public static FlipType FromKeys(int x, int y, bool scoop)
        {
            foreach (Gesture g in gestures) if (g.KeyX == x && g.KeyY == y && g.Scoop == scoop) return g.Flip;
            if (y < 0) return FromKeys(x, 0, true);     // E with a lower diagonal: the bigger version
            return FromKeys(x, y, false);               // E adds nothing here
        }

        static Entry[] Describe(bool mirrored)
        {
            var list = new List<Entry>();
            foreach (Gesture g in gestures)
                list.Add(new Entry(TrickNamer.FlipName(g.Flip), StickText(g, mirrored), KeyText(g, mirrored)));
            list.Add(new Entry("Nollie tricks", "Same flicks upside down: up, flick down", "Hold Q as well"));
            list.Add(new Entry("Double flip", "Repeat the flick in the air", "Tap the arrow again in the air"));
            list.Add(new Entry("Late flip", "In the air, flick from the centre", "In the air, tap an arrow"));
            list.Add(new Entry("Manual", "Rolling: right stick slightly down", "Rolling: hold Down"));
            list.Add(new Entry("Nose Manual", "Rolling: right stick slightly up", "Rolling: hold Up"));
            list.Add(new Entry("Manual balance", "Left stick up or down", "W or S"));
            list.Add(new Entry("Spin", "In the air: left stick", "In the air: A or D"));
            list.Add(new Entry("Grabs", "LT or RT, left stick picks", "C or V, WASD picks"));
            list.Add(new Entry("Grinds", "Land on an edge, left stick picks", "Land on an edge, WASD picks"));
            list.Add(new Entry("Powerslide", "B and steer", "S and steer"));
            return list.ToArray();
        }

        static string StickText(Gesture g, bool mirrored)
        {
            LoadSide load = g.Load;
            FlickEnd end = g.End;
            if (mirrored)
            {
                if (load != LoadSide.Middle) load = load == LoadSide.Left ? LoadSide.Right : LoadSide.Left;
                switch (end)
                {
                    case FlickEnd.AheadLeft: end = FlickEnd.AheadRight; break;
                    case FlickEnd.AheadRight: end = FlickEnd.AheadLeft; break;
                    case FlickEnd.Left: end = FlickEnd.Right; break;
                    case FlickEnd.Right: end = FlickEnd.Left; break;
                }
            }
            string from = load == LoadSide.Middle ? "Down" : load == LoadSide.Left ? "Down-left" : "Down-right";
            string to = end == FlickEnd.Ahead ? "up" : end == FlickEnd.AheadLeft ? "up-left" : end == FlickEnd.AheadRight ? "up-right"
                : end == FlickEnd.Left ? "left" : "right";
            return from + ", flick " + to;
        }

        static string KeyText(Gesture g, bool mirrored)
        {
            int x = mirrored ? -g.KeyX : g.KeyX;
            string text = "Space";
            if (g.Scoop) text += " + E";
            if (g.KeyY != 0) text += g.KeyY > 0 ? " + Up" : " + Down";
            if (x != 0) text += x > 0 ? " + Right" : " + Left";
            return text + ", release Space";
        }
    }
}
