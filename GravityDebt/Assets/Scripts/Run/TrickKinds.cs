using System;
using System.Globalization;

namespace GravityDebt.Run
{
    [Flags]
    public enum TrickKind { None = 0, Spin = 1, Grab = 2, Flip = 4, Grind = 8, Manual = 16 }

    /// <summary>Works out what a trick was from its name, the only description a TrickResult carries.</summary>
    public static class TrickKinds
    {
        static readonly string[] Grinds = { "grind", "slide", "50-50", "5-0", "smith", "feeble", "crook", "stall" };
        static readonly string[] Grabs = { "grab", "indy", "melon", "mute", "stalefish", "method" };
        static readonly string[] Flips = { "flip", "shove", "heel", "impossible" };

        public static TrickKind Of(string name)
        {
            if (string.IsNullOrEmpty(name)) return TrickKind.None;
            string text = name.ToLowerInvariant().Replace("powerslide", "")
                .Replace("360 shove", "shove").Replace("360 flip", "flip");   // the board turns there, not the rider
            var kind = TrickKind.None;
            if (ContainsAny(text, Grinds)) kind |= TrickKind.Grind;
            if (ContainsAny(text, Grabs)) kind |= TrickKind.Grab;
            if (ContainsAny(text, Flips)) kind |= TrickKind.Flip;
            if (text.Contains("manual")) kind |= TrickKind.Manual;
            foreach (string word in text.Split(' '))
                if (int.TryParse(word, NumberStyles.None, CultureInfo.InvariantCulture, out int turn)
                    && turn >= 180 && turn % 180 == 0) kind |= TrickKind.Spin;
            return kind;
        }

        /// <summary>Tricks joined into one line, such as "Kickflip + 50-50": 2.</summary>
        public static int PartsOf(string name) =>
            Split(name).Length;

        /// <summary>The names of the tricks in a line, in order.</summary>
        public static string[] Split(string name) => (name ?? "").Split(new[] { " + " }, StringSplitOptions.None);

        static bool ContainsAny(string text, string[] words)
        {
            foreach (string word in words)
                if (text.Contains(word)) return true;
            return false;
        }
    }
}
