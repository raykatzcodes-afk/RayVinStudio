using System;
using GravityDebt.Core;

namespace GravityDebt.UI
{
    /// <summary>Notes, tone and pace for a place. The same biome always sounds the same.</summary>
    internal sealed class BiomeMood
    {
        public const int Steps = 16, Rest = int.MinValue;

        /// <summary>Semitones above the root, within one octave.</summary>
        public int[] Scale;
        public int Root;
        /// <summary>0 warm, 1 glass, 2 reed, 3 hollow.</summary>
        public int Timbre;
        public float BeatSeconds;
        /// <summary>A phrase of semitone offsets, made up from the biome's name.</summary>
        public int[] Phrase;

        static readonly int[] bright = { 0, 2, 4, 7, 9 }, floating = { 0, 2, 4, 6, 7, 11 }, wistful = { 0, 2, 3, 7, 9, 10 },
            dusty = { 0, 1, 4, 5, 7, 8 }, night = { 0, 3, 5, 7, 10 }, strange = { 0, 2, 4, 6, 8, 10 }, grave = { 0, 2, 3, 5, 7, 8 };

        static readonly (string Word, int[] Scale, int Timbre, float Beat)[] themes =
        {
            ("future", night, 3, 0.24f), ("neon", night, 3, 0.24f), ("mega", night, 3, 0.25f), ("circuit", night, 3, 0.24f), ("chrome", night, 3, 0.26f),
            ("lava", grave, 2, 0.3f), ("ember", grave, 2, 0.31f), ("ash", grave, 2, 0.34f), ("volcan", grave, 2, 0.3f), ("fire", grave, 2, 0.3f),
            ("cave", strange, 3, 0.36f), ("deep", strange, 3, 0.37f), ("fung", strange, 1, 0.34f), ("mushroom", strange, 1, 0.34f),
            ("spore", strange, 1, 0.34f), ("crystal", floating, 1, 0.33f), ("sky", floating, 1, 0.32f), ("cloud", floating, 1, 0.33f),
            ("beach", bright, 0, 0.3f), ("shore", bright, 0, 0.3f), ("tide", bright, 0, 0.32f), ("reef", bright, 1, 0.32f), ("lagoon", bright, 0, 0.32f),
            ("canyon", dusty, 2, 0.32f), ("mesa", dusty, 2, 0.32f), ("ruin", grave, 0, 0.36f), ("bone", grave, 3, 0.36f), ("swamp", wistful, 2, 0.35f),
            ("jungle", bright, 2, 0.28f), ("forest", wistful, 0, 0.32f), ("grove", wistful, 0, 0.32f), ("meadow", bright, 0, 0.3f), ("city", night, 0, 0.3f)
        };

        static readonly int[][] others = { bright, wistful, night, floating, grave };

        public static BiomeMood For(string biomeId, RideKind ride)
        {
            string id = biomeId ?? "";
            uint hash = Hash(id);
            var mood = new BiomeMood
            {
                Root = (int)(hash % 8) - 4, Scale = others[hash / 8 % (uint)others.Length], Timbre = (int)(hash / 64 % 4),
                BeatSeconds = 0.29f + hash / 256 % 8 * 0.01f
            };
            if (ride == RideKind.Snow) { mood.Scale = hash % 2 == 0 ? floating : wistful; mood.Timbre = 1; mood.BeatSeconds = 0.35f; }
            else if (ride == RideKind.Sand) { mood.Scale = dusty; mood.Timbre = 2; mood.BeatSeconds = 0.31f; }
            else
                foreach (var theme in themes)
                {
                    if (id.IndexOf(theme.Word, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    mood.Scale = theme.Scale; mood.Timbre = theme.Timbre; mood.BeatSeconds = theme.Beat;
                    break;
                }
            mood.Phrase = MakePhrase(mood.Scale, new Random((int)(hash & 0x7fffffff)));
            return mood;
        }

        /// <summary>A walk up and down the scale with gaps. The second half answers the first with a changed ending.</summary>
        static int[] MakePhrase(int[] scale, Random random)
        {
            var phrase = new int[Steps];
            int half = Steps / 2, degree = random.Next(scale.Length);
            for (int i = 0; i < half; i++)
            {
                degree = Math.Max(0, Math.Min(scale.Length * 2 - 1, degree + random.Next(-2, 3)));
                bool plays = i == 0 || random.NextDouble() < (i % 2 == 0 ? 0.6 : 0.3);
                phrase[i] = plays ? Semitones(scale, degree) : Rest;
                phrase[i + half] = i < half - 3 ? phrase[i] : Rest;
            }
            phrase[Steps - 3] = Semitones(scale, random.Next(scale.Length));
            return phrase;
        }

        static int Semitones(int[] scale, int degree) => scale[degree % scale.Length] + 12 * (degree / scale.Length);

        /// <summary>FNV-1a. string.GetHashCode may differ between launches.</summary>
        static uint Hash(string text)
        {
            uint hash = 2166136261;
            foreach (char c in text) hash = unchecked((hash ^ c) * 16777619);
            return hash;
        }
    }
}
