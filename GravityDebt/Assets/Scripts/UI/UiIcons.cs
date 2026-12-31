using System;
using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.UI
{
    internal enum UiIcon
    {
        Board, Rocket, Hover, Glide, Speed, Turn, Spin, Pop, DoublePop, Dash, Shield, Magnet, Slam, Rail, Heart, Fuel,
        Wall, Parachute, Bounce, Link, Star, Coin, Clock, Tick, HeartFull
    }

    /// <summary>White symbols made from straight, chunky strokes the first time each is needed. Tint with Image.color.</summary>
    internal static class UiIcons
    {
        const int Size = 96, PatternCount = 7, ShapeCount = 5;
        static readonly Sprite[] icons = new Sprite[Enum.GetValues(typeof(UiIcon)).Length];
        static readonly Sprite[] patterns = new Sprite[PatternCount], shapes = new Sprite[ShapeCount];

        /// <summary>Strokes in a -1..1 square.</summary>
        sealed class Pen
        {
            readonly List<Vector4> strokes = new List<Vector4>();
            readonly List<float> radii = new List<float>();

            public Pen Line(float radius, params float[] xy)
            {
                for (int i = 0; i + 3 < xy.Length; i += 2)
                {
                    strokes.Add(new Vector4(xy[i], xy[i + 1], xy[i + 2], xy[i + 3]));
                    radii.Add(radius);
                }
                return this;
            }

            public Pen Dot(float radius, float x, float y) => Line(radius, x, y, x, y);

            /// <summary>Straight pieces around a circle, in degrees; eight or fewer keep it faceted.</summary>
            public Pen Arc(float radius, float cx, float cy, float size, float from, float to, int pieces)
            {
                var xy = new float[(pieces + 1) * 2];
                for (int i = 0; i <= pieces; i++)
                {
                    float angle = Mathf.Lerp(from, to, (float)i / pieces) * Mathf.Deg2Rad;
                    xy[i * 2] = cx + Mathf.Cos(angle) * size;
                    xy[i * 2 + 1] = cy + Mathf.Sin(angle) * size;
                }
                return Line(radius, xy);
            }

            public float Distance(float x, float y)
            {
                float best = float.MaxValue;
                for (int i = 0; i < strokes.Count; i++)
                {
                    Vector4 s = strokes[i];
                    float dx = s.z - s.x, dy = s.w - s.y, length = dx * dx + dy * dy;
                    float t = length > 0f ? Mathf.Clamp01(((x - s.x) * dx + (y - s.y) * dy) / length) : 0f;
                    float ox = x - s.x - t * dx, oy = y - s.y - t * dy;
                    best = Mathf.Min(best, Mathf.Sqrt(ox * ox + oy * oy) - radii[i]);
                }
                return best;
            }
        }

        public static Sprite Get(UiIcon icon)
        {
            int index = (int)icon;
            if (icons[index] == null)
            {
                Pen pen = Draw(icon);
                icons[index] = Make(icon.ToString(), (x, y) => pen.Distance(x, y));
            }
            return icons[index];
        }

        /// <summary>For BoardStyle.Pattern; unknown numbers look plain.</summary>
        public static Sprite Pattern(int value)
        {
            if (value < 0 || value >= PatternCount) value = 0;
            if (patterns[value] == null) patterns[value] = Make("Pattern" + value, (x, y) =>
                Mathf.Max(DeckDistance(0, x, y) + 0.08f, PatternDistance(value, x, y)));
            return patterns[value];
        }

        /// <summary>For BoardStyle.Shape: the deck seen from above.</summary>
        public static Sprite Shape(int value)
        {
            if (value < 0 || value >= ShapeCount) value = 0;
            if (shapes[value] == null) shapes[value] = Make("Shape" + value, (x, y) => DeckDistance(value, x, y));
            return shapes[value];
        }

        static Sprite Make(string name, Func<float, float, float> distance) => UiFactory.MakeSprite(name, Size, Vector4.zero,
            (x, y) => Mathf.Clamp01(0.5f - distance(x / Size * 2f - 1f, y / Size * 2f - 1f) * Size * 0.5f));

        /// <summary>Rough distance to a deck outline whose half width changes along its length.</summary>
        static float DeckDistance(int shape, float x, float y)
        {
            float half;
            switch (shape)
            {
                case 1: half = y < -0.5f ? 0.34f : Taper(y, 0.45f, 0.36f); break;                                // square tail
                case 2: half = y < 0f ? Mathf.Lerp(0.4f, 0.3f, -y) : Taper(y, 0.1f, 0.4f); break;                // fish
                case 3: half = Mathf.Min(Taper(y, 0.2f, 0.46f), Taper(-y, 0.6f, 0.46f)); break;                  // cruiser
                case 4: half = y > 0.35f ? Mathf.Lerp(0.44f, 0.2f, (y - 0.35f) / 0.58f) : Mathf.Lerp(0.44f, 0.24f, (0.35f - y) / 1.28f); break;
                default: half = Mathf.Min(Taper(y, 0.6f, 0.34f), Taper(-y, 0.6f, 0.34f)); break;
            }
            float d = Mathf.Max(Mathf.Abs(x) - half, Mathf.Abs(y) - 0.93f);
            if (shape == 2) d = Mathf.Max(d, 0.26f - Mathf.Abs(x) * 0.9f - (y + 0.93f));   // the notch in a fish tail
            return d;
        }

        /// <summary>Full width up to start, then narrowing in one straight facet and a blunt end.</summary>
        static float Taper(float y, float start, float width) =>
            y <= start ? width : Mathf.Lerp(width, width * 0.4f, (y - start) / (0.93f - start));

        static float PatternDistance(int pattern, float x, float y)
        {
            switch (pattern)
            {
                case 1: return Mathf.Abs(Mathf.Repeat(x + y, 0.36f) - 0.18f) - 0.09f;
                case 2: return x + y * 0.25f;
                case 3: return Mathf.Abs(Mathf.Repeat(y - Mathf.Abs(x), 0.4f) - 0.2f) - 0.1f;
                case 4:
                    float dx = Mathf.Repeat(x + 0.15f, 0.3f) - 0.15f, dy = Mathf.Repeat(y + 0.15f, 0.3f) - 0.15f;
                    return Mathf.Abs(dx) + Mathf.Abs(dy) - 0.1f;
                case 5: return y + 0.25f - 0.75f * Mathf.Abs(Mathf.Repeat(x * 3.2f + 0.5f, 1f) - 0.5f) * 1.6f;
                case 6: return Mathf.Min(Mathf.Abs(Mathf.Repeat(x + 0.12f, 0.24f) - 0.12f), Mathf.Abs(Mathf.Repeat(y + 0.12f, 0.24f) - 0.12f)) - 0.035f;
                default: return -1f;
            }
        }

        static Pen Draw(UiIcon icon)
        {
            const float w = 0.1f;
            var pen = new Pen();
            switch (icon)
            {
                case UiIcon.Board: return pen.Line(w, -0.85f, 0.35f, -0.55f, 0.08f, 0.55f, 0.08f, 0.85f, 0.35f).Dot(0.17f, -0.42f, -0.28f).Dot(0.17f, 0.42f, -0.28f);
                case UiIcon.Rocket: return pen.Line(w, -0.4f, 0.2f, 0.55f, 0.2f, 0.85f, 0.5f).Line(0.13f, -0.45f, -0.1f, 0.25f, -0.1f).Line(0.07f, -0.68f, 0.06f, -0.92f, 0.12f).Line(0.07f, -0.68f, -0.12f, -0.95f, -0.14f).Line(0.07f, -0.66f, -0.3f, -0.88f, -0.42f);
                case UiIcon.Hover: return pen.Line(w, -0.85f, 0.55f, -0.55f, 0.3f, 0.55f, 0.3f, 0.85f, 0.55f).Line(0.07f, -0.5f, -0.1f, 0.5f, -0.1f).Line(0.07f, -0.32f, -0.4f, 0.32f, -0.4f).Line(0.07f, -0.14f, -0.7f, 0.14f, -0.7f);
                case UiIcon.Glide: return pen.Line(w, -0.88f, -0.1f, 0f, 0.6f, 0.88f, -0.1f, 0f, 0.15f, -0.88f, -0.1f).Line(0.08f, 0f, 0.15f, 0f, -0.35f).Line(w, -0.3f, -0.5f, 0.3f, -0.5f);
                case UiIcon.Speed: return pen.Line(0.13f, -0.7f, 0.55f, -0.15f, 0f, -0.7f, -0.55f).Line(0.13f, 0.05f, 0.55f, 0.6f, 0f, 0.05f, -0.55f);
                case UiIcon.Turn: return pen.Line(w, -0.6f, -0.75f, -0.6f, 0f).Arc(w, 0f, 0f, 0.6f, 180f, 0f, 4).Line(w, 0.6f, 0f, 0.6f, -0.45f).Line(w, 0.28f, -0.15f, 0.6f, -0.5f, 0.9f, -0.15f);
                case UiIcon.Spin: return pen.Arc(w, 0f, 0f, 0.62f, 20f, 160f, 4).Arc(w, 0f, 0f, 0.62f, 200f, 340f, 4).Line(w, -0.88f, 0.5f, -0.6f, 0.2f, -0.25f, 0.35f).Line(w, 0.88f, -0.5f, 0.6f, -0.2f, 0.25f, -0.35f);
                case UiIcon.Pop: return pen.Line(0.12f, 0f, -0.3f, 0f, 0.7f).Line(0.12f, -0.42f, 0.3f, 0f, 0.72f, 0.42f, 0.3f).Line(w, -0.7f, -0.68f, 0.7f, -0.68f);
                case UiIcon.DoublePop: return pen.Line(0.13f, -0.55f, 0.15f, 0f, 0.7f, 0.55f, 0.15f).Line(0.13f, -0.55f, -0.55f, 0f, 0f, 0.55f, -0.55f);
                case UiIcon.Dash: return pen.Line(0.12f, -0.05f, 0f, 0.8f, 0f).Line(0.12f, 0.4f, 0.42f, 0.82f, 0f, 0.4f, -0.42f).Line(0.07f, -0.8f, 0.36f, -0.2f, 0.36f).Line(0.07f, -0.92f, 0f, -0.4f, 0f).Line(0.07f, -0.8f, -0.36f, -0.2f, -0.36f);
                case UiIcon.Shield: return pen.Line(w, 0f, 0.82f, 0.66f, 0.55f, 0.58f, -0.2f, 0f, -0.82f, -0.58f, -0.2f, -0.66f, 0.55f, 0f, 0.82f).Line(w, 0f, 0.35f, 0f, -0.3f);
                case UiIcon.Magnet: return pen.Line(0.16f, -0.5f, 0.6f, -0.5f, 0f).Arc(0.16f, 0f, 0f, 0.5f, 180f, 360f, 4).Line(0.16f, 0.5f, 0f, 0.5f, 0.6f).Line(0.05f, -0.75f, 0.22f, -0.25f, 0.22f).Line(0.05f, 0.25f, 0.22f, 0.75f, 0.22f);
                case UiIcon.Slam: return pen.Line(0.12f, 0f, 0.85f, 0f, 0f).Line(0.12f, -0.38f, 0.32f, 0f, -0.06f, 0.38f, 0.32f).Line(w, -0.88f, -0.25f, -0.45f, -0.6f, 0.45f, -0.6f, 0.88f, -0.25f);
                case UiIcon.Rail: return pen.Line(0.12f, -0.88f, -0.1f, 0.88f, 0.25f).Line(0.08f, -0.5f, 0f, -0.5f, -0.78f).Line(0.08f, 0.5f, 0.15f, 0.5f, -0.78f).Line(0.05f, 0f, 0.35f, -0.1f, 0.7f).Line(0.05f, 0.2f, 0.42f, 0.3f, 0.8f).Line(0.05f, -0.22f, 0.28f, -0.5f, 0.5f);
                case UiIcon.Heart: return pen.Line(w, 0f, -0.75f, -0.78f, 0.1f, -0.7f, 0.55f, -0.32f, 0.68f, 0f, 0.35f, 0.32f, 0.68f, 0.7f, 0.55f, 0.78f, 0.1f, 0f, -0.75f);
                case UiIcon.Fuel: return pen.Arc(w, 0f, -0.2f, 0.52f, 155f, 385f, 6).Line(w, -0.47f, 0.02f, 0f, 0.82f, 0.47f, 0.02f).Line(0.07f, -0.2f, -0.25f, -0.05f, -0.42f);
                case UiIcon.Wall: return pen.Line(0.14f, -0.72f, 0.82f, -0.72f, -0.82f).Line(w, -0.35f, 0.5f, -0.35f, -0.5f).Line(w, 0.35f, -0.6f, 0.35f, 0.5f).Line(w, 0.05f, 0.25f, 0.35f, 0.58f, 0.65f, 0.25f);
                case UiIcon.Parachute: return pen.Arc(w, 0f, 0.15f, 0.72f, 0f, 180f, 5).Line(w, -0.72f, 0.15f, 0.72f, 0.15f).Line(0.06f, -0.72f, 0.15f, 0f, -0.7f, 0.72f, 0.15f).Dot(0.15f, 0f, -0.7f);
                case UiIcon.Bounce: return pen.Line(w, -0.8f, 0.45f, -0.25f, -0.4f, 0.65f, 0.62f).Line(w, 0.25f, 0.65f, 0.68f, 0.65f, 0.68f, 0.22f).Line(w, -0.75f, -0.75f, 0.3f, -0.75f);
                case UiIcon.Link: return pen.Arc(w, -0.33f, 0f, 0.42f, 0f, 360f, 6).Arc(w, 0.33f, 0f, 0.42f, 0f, 360f, 6);
                case UiIcon.Star: return pen.Line(w, 0f, 0.82f, 0.2f, 0.26f, 0.8f, 0.24f, 0.33f, -0.12f, 0.5f, -0.7f, 0f, -0.36f, -0.5f, -0.7f, -0.33f, -0.12f, -0.8f, 0.24f, -0.2f, 0.26f, 0f, 0.82f);
                case UiIcon.Tick: return pen.Line(0.17f, -0.65f, 0f, -0.2f, -0.5f, 0.68f, 0.55f);
                case UiIcon.HeartFull: return pen.Line(0.34f, 0f, -0.4f, -0.4f, 0.12f, -0.42f, 0.3f, -0.3f, 0.34f, 0f, 0f, 0.3f, 0.34f, 0.42f, 0.3f, 0.4f, 0.12f, 0f, -0.4f);
                case UiIcon.Clock: return pen.Arc(w, 0f, 0f, 0.76f, 22.5f, 382.5f, 8).Line(w, 0f, 0.42f, 0f, 0f, 0.3f, -0.18f);
                default: return pen.Arc(0.12f, 0f, 0f, 0.72f, 22.5f, 382.5f, 8).Line(0.12f, 0f, 0.28f, 0f, -0.28f);
            }
        }

        // ---- What stands for what ----

        public static readonly Ability[] Abilities =
        {
            Ability.DoublePop, Ability.AirDash, Ability.Shield, Ability.CoinMagnet, Ability.SlamWave, Ability.GrindRush,
            Ability.SecondWind, Ability.TrickFuel, Ability.WallRide, Ability.SlowFall, Ability.Ricochet, Ability.ComboKeeper
        };

        public static string Label(Ability ability)
        {
            switch (ability)
            {
                case Ability.DoublePop: return "Double pop";
                case Ability.AirDash: return "Air dash";
                case Ability.Shield: return "Shield";
                case Ability.CoinMagnet: return "Coin magnet";
                case Ability.SlamWave: return "Slam wave";
                case Ability.GrindRush: return "Grind rush";
                case Ability.SecondWind: return "Second wind";
                case Ability.TrickFuel: return "Trick fuel";
                case Ability.WallRide: return "Wall ride";
                case Ability.SlowFall: return "Slow fall";
                case Ability.Ricochet: return "Ricochet";
                default: return "Combo keeper";
            }
        }

        public static UiIcon For(Ability ability)
        {
            switch (ability)
            {
                case Ability.DoublePop: return UiIcon.DoublePop;
                case Ability.AirDash: return UiIcon.Dash;
                case Ability.Shield: return UiIcon.Shield;
                case Ability.CoinMagnet: return UiIcon.Magnet;
                case Ability.SlamWave: return UiIcon.Slam;
                case Ability.GrindRush: return UiIcon.Rail;
                case Ability.SecondWind: return UiIcon.Heart;
                case Ability.TrickFuel: return UiIcon.Fuel;
                case Ability.WallRide: return UiIcon.Wall;
                case Ability.SlowFall: return UiIcon.Parachute;
                case Ability.Ricochet: return UiIcon.Bounce;
                default: return UiIcon.Link;
            }
        }

        // Looked for in an upgrade's id.
        static readonly (string Word, UiIcon Icon)[] byId =
        {
            ("tier_rocketboard", UiIcon.Rocket), ("tier_hoverboard", UiIcon.Hover), ("tier_glider", UiIcon.Glide),
            ("second_step", UiIcon.DoublePop), ("double_pop", UiIcon.DoublePop), ("sky_lunge", UiIcon.Dash), ("dash", UiIcon.Dash),
            ("shield", UiIcon.Shield), ("magnet", UiIcon.Magnet), ("piano", UiIcon.Slam), ("slam", UiIcon.Slam),
            ("grind_rush", UiIcon.Rail), ("second_wind", UiIcon.Heart), ("trick_fuel", UiIcon.Fuel), ("wall", UiIcon.Wall),
            ("parachute", UiIcon.Parachute), ("ricochet", UiIcon.Bounce), ("combo_keeper", UiIcon.Link), ("watch", UiIcon.Clock)
        };

        // Looked for in the description, where the earliest one is what the upgrade is mostly about.
        static readonly (string Word, UiIcon Icon)[] byWord =
        {
            ("near miss", UiIcon.Speed), ("top speed", UiIcon.Speed), ("push power", UiIcon.Speed), ("booster", UiIcon.Rocket),
            ("boost", UiIcon.Fuel), ("turn rate", UiIcon.Turn), ("grip", UiIcon.Turn), ("manual", UiIcon.Board), ("grind", UiIcon.Rail),
            ("spin", UiIcon.Spin), ("flip", UiIcon.Spin), ("grab", UiIcon.Parachute), ("air control", UiIcon.Parachute),
            ("% pop", UiIcon.Pop), ("hover", UiIcon.Hover), ("glide", UiIcon.Glide), ("enemy", UiIcon.Bounce), ("enemies", UiIcon.Bounce),
            ("health", UiIcon.Heart), ("landing forgiveness", UiIcon.Shield), ("bail", UiIcon.Shield), ("combo", UiIcon.Link),
            ("multiplier", UiIcon.Link), ("line", UiIcon.Link), ("coin", UiIcon.Coin), ("clock", UiIcon.Clock), ("district starts", UiIcon.Clock),
            ("clean landing", UiIcon.Star), ("score", UiIcon.Star), ("repeating", UiIcon.Star)
        };

        /// <summary>UpgradeOffer and ShopItem do not name an icon, so it is worked out from their id and words.</summary>
        public static UiIcon Guess(string id, string description)
        {
            if (!string.IsNullOrEmpty(id))
                foreach (var entry in byId)
                    if (id.IndexOf(entry.Word, StringComparison.OrdinalIgnoreCase) >= 0) return entry.Icon;
            var best = UiIcon.Board;
            int earliest = int.MaxValue;
            if (!string.IsNullOrEmpty(description))
                foreach (var entry in byWord)
                {
                    int at = description.IndexOf(entry.Word, StringComparison.OrdinalIgnoreCase);
                    if (at < 0 || at >= earliest) continue;
                    earliest = at;
                    best = entry.Icon;
                }
            return best;
        }

        public static string FamilyOf(UiIcon icon)
        {
            switch (icon)
            {
                case UiIcon.Speed: case UiIcon.Rocket: case UiIcon.Dash: case UiIcon.Turn: return "Speed";
                case UiIcon.Pop: case UiIcon.DoublePop: case UiIcon.Spin: case UiIcon.Parachute: case UiIcon.Glide:
                case UiIcon.Hover: case UiIcon.Bounce: case UiIcon.Slam: case UiIcon.Wall: return "Air";
                case UiIcon.Rail: return "Grind";
                case UiIcon.Link: case UiIcon.Star: return "Combo";
                case UiIcon.Clock: case UiIcon.Coin: return "Risk";
                case UiIcon.Shield: case UiIcon.Heart: case UiIcon.Magnet: case UiIcon.Fuel: return "Tech";
                default: return "Board";
            }
        }

        public static Color FamilyColor(string family)
        {
            switch (family)
            {
                case "Speed": return new Color(1f, 0.6f, 0.18f);
                case "Air": return new Color(0.42f, 0.74f, 1f);
                case "Grind": return new Color(0.72f, 0.75f, 0.8f);
                case "Combo": return new Color(0.8f, 0.55f, 0.98f);
                case "Risk": return new Color(0.96f, 0.42f, 0.36f);
                case "Tech": return new Color(0.42f, 0.84f, 0.5f);
                default: return UiFactory.Gold;
            }
        }
    }
}
