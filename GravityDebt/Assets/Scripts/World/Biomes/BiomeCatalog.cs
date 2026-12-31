using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.World
{
    /// <summary>Prop colours and skyline that the shared Biome data has no field for.</summary>
    internal sealed class BiomeLook
    {
        public Color Stone, Wood, Leaf, Bloom, Roof, Glow;
        /// <summary>One or two Skylines names joined by "+"; the first is the common one.</summary>
        public string Skyline;
        public float SkylineHeight;
    }

    /// <summary>Every place a run can visit, and which one comes at each depth.</summary>
    public static partial class BiomeCatalog
    {
        static readonly List<Biome> all = new List<Biome>();
        static readonly Dictionary<string, Biome> byId = new Dictionary<string, Biome>();
        static readonly Dictionary<string, BiomeLook> looks = new Dictionary<string, BiomeLook>();
        static readonly BiomeLook plain = new BiomeLook
        {
            Stone = Hex("8f8c86"), Wood = Hex("75573c"), Leaf = Hex("5f9a45"), Bloom = Hex("e0a94c"), Roof = Hex("a85a42"), Glow = Hex("ffdc8a"),
            Skyline = "fells", SkylineHeight = 60f
        };

        static BiomeCatalog() { AddAll(); }

        public static IReadOnlyList<Biome> All => all;
        public static Biome Find(string id) => id != null && byId.TryGetValue(id, out var b) ? b : null;

        /// <summary>
        /// The biome for one depth of a run. The whole run follows from the seed, so tier changes nothing: a place
        /// already visited cannot come back because the board was upgraded.
        /// </summary>
        public static Biome Pick(int seed, int depth, BoardTier tier)
        {
            depth = Mathf.Clamp(depth, 1, 8);
            var rng = new System.Random(LayoutPlanner.MixSeed(seed, 0, BoardTier.Skateboard));
            var used = new HashSet<Biome>();
            Biome last = null;
            for (int d = 1; d <= depth; d++)
            {
                var choices = all.FindAll(b => b.MinDepth <= d && b.MaxDepth >= d && !used.Contains(b) && (last == null || b.Style != last.Style));
                last = choices[rng.Next(choices.Count)];
                used.Add(last);
            }
            return last;
        }

        internal static BiomeLook LookOf(Biome biome) => biome.Id != null && looks.TryGetValue(biome.Id, out var l) ? l : plain;

        internal static Color ColourOf(Biome biome, Swatch swatch)
        {
            var t = biome.Theme;
            var l = LookOf(biome);
            switch (swatch)
            {
                case Swatch.Ground: return t.Ground;
                case Swatch.Soil: return Color.Lerp(t.Masonry, l.Stone, 0.35f);
                case Swatch.Stone: return l.Stone;
                case Swatch.Dark: return Color.Lerp(t.Masonry, Color.black, 0.55f);
                case Swatch.Wood: return l.Wood;
                case Swatch.Plank: return Color.Lerp(l.Wood, new Color(0.95f, 0.8f, 0.58f), 0.35f);
                case Swatch.Leaf: return l.Leaf;
                case Swatch.Bloom: return l.Bloom;
                case Swatch.Roof: return l.Roof;
                case Swatch.Accent: return t.Accent;
                case Swatch.Pale: return Color.Lerp(t.Sun, new Color(0.96f, 0.95f, 0.92f), 0.7f);
                case Swatch.Glow: return l.Glow;
                case Swatch.Water: return t.Water;
                case Swatch.Metal: return new Color(0.45f, 0.48f, 0.53f);
                case Swatch.Far: return Color.Lerp(t.Masonry, t.Horizon, 0.45f);
                default: return Color.Lerp(t.Edge, t.Horizon, 0.4f);
            }
        }

        static Color Hex(string hex)
        {
            int n = int.Parse(hex, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture);
            return new Color((n >> 16 & 255) / 255f, (n >> 8 & 255) / 255f, (n & 255) / 255f);
        }

        /// <summary>theme: sky horizon sun ground edge ramp accent masonry water. look: stone wood leaf bloom roof glow.</summary>
        static void Add(string id, string name, RideKind ride, CourseStyle style, Weather weather, int min, int max, float glow,
            string theme, float pitch, float yaw, float fog, string look, string skyline, float height, params string[] props)
        {
            var c = theme.Split(' ');
            var k = look.Split(' ');
            var biome = new Biome
            {
                Id = id, Name = name, Ride = ride, Style = style, Weather = weather, MinDepth = min, MaxDepth = max, Glow = glow, Props = props,
                Theme = new Theme(name, c[0], c[1], c[2], c[3], c[4], c[5], c[6], c[7], c[8], pitch, yaw, fog)
            };
            all.Add(biome);
            byId.Add(id, biome);
            looks.Add(id, new BiomeLook
            {
                Stone = Hex(k[0]), Wood = Hex(k[1]), Leaf = Hex(k[2]), Bloom = Hex(k[3]), Roof = Hex(k[4]), Glow = Hex(k[5]),
                Skyline = skyline, SkylineHeight = height
            });
        }
    }
}
