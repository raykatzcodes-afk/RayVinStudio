using System;
using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.World
{
    /// <summary>What a tier can be asked to clear at a given depth.</summary>
    public readonly struct TierBudget
    {
        public readonly float MinGap, MaxGap, MinDrop, MaxDrop, Lip, LipLength;

        TierBudget(float minGap, float maxGap, float minDrop, float maxDrop, float lip, float lipLength)
        { MinGap = minGap; MaxGap = maxGap; MinDrop = minDrop; MaxDrop = maxDrop; Lip = lip; LipLength = lipLength; }

        /// <summary>No required gap is ever longer than this for the tier, at any depth.</summary>
        public static float HardLimit(BoardTier tier)
        {
            switch (tier)
            {
                case BoardTier.Rocketboard: return 9f;
                case BoardTier.Hoverboard: return 8f;
                case BoardTier.Glider: return 24f;
                default: return 4.5f;
            }
        }

        public static TierBudget For(BoardTier tier, int depth)
        {
            float t = LayoutPlanner.Hardness(depth), limit = HardLimit(tier);
            switch (tier)
            {
                case BoardTier.Rocketboard:
                    return new TierBudget(3.5f + t, Mathf.Lerp(6f, limit, t), 0.7f, Mathf.Lerp(1.2f, 2.5f, t), 0.8f, 5f);
                case BoardTier.Hoverboard:
                    return new TierBudget(3f + t, Mathf.Lerp(5f, limit, t), 0.5f, Mathf.Lerp(1.2f, 2f, t), 0.5f, 4f);
                case BoardTier.Glider:
                    return new TierBudget(10f + 3f * t, Mathf.Lerp(16f, limit, t), 5f, Mathf.Lerp(6f, 8f, t), 1.1f, 7f);
                default:
                    return new TierBudget(1.6f + 0.6f * t, Mathf.Lerp(2.6f, limit, t), 0.2f, Mathf.Lerp(0.5f, 1.4f, t), 0.45f, 3.5f);
            }
        }
    }

    /// <summary>Plans a district from numbers alone: the same inputs always give the same plan.</summary>
    public static class LayoutPlanner
    {
        public const float LaneHalf = 6f, PlazaHalf = 12f;
        public const float StepRun = 0.5f, StepRise = 0.17f;
        public const float TerraceHeight = 0.9f, TerraceRamp = 8f, TerraceWidth = 4f;
        public const float MaxSlope = 0.72f;
        /// <summary>Two pieces of route may pass over one another with at least this much height between them.</summary>
        public const float CrossingHeight = 7f;
        const int Attempts = 60;

        // Run.DepthRules has the same time limits; World may not reference Run.
        static readonly float[] TimeLimits = { 120f, 130f, 140f, 150f, 160f, 165f, 170f, 180f };

        /// <summary>The longest a route may be: 55% of the depth's time at 9 m/s.</summary>
        public static float MaxRoute(int depth) => TimeLimits[Mathf.Clamp(depth, 1, 8) - 1] * 0.55f * 9f;

        /// <summary>0 at depth 1, 1 at depth 8.</summary>
        public static float Hardness(int depth) => Mathf.Clamp01((depth - 1) / 7f);

        /// <summary>Level distance covered by a full pop at a given speed onto ground that is lower by drop.</summary>
        public static float JumpRange(float speed, float popSpeed, float drop, float gravity = 9.81f) =>
            speed * (popSpeed + Mathf.Sqrt(popSpeed * popSpeed + 2f * gravity * Mathf.Max(0f, drop))) / gravity;

        /// <summary>0 to 1 at an even rate, with only the first and last share of the way eased.</summary>
        public static float Ramp(float s, float ease)
        {
            s = Mathf.Clamp01(s);
            if (s < ease) return s * s / (2f * ease * (1f - ease));
            if (s > 1f - ease) return 1f - (1f - s) * (1f - s) / (2f * ease * (1f - ease));
            return (s - ease * 0.5f) / (1f - ease);
        }

        public static int MixSeed(int seed, int depth, BoardTier tier, int salt = 0)
        {
            unchecked
            {
                uint h = 2166136261u;
                h = (h ^ (uint)seed) * 16777619u;
                h = (h ^ (uint)depth) * 16777619u;
                h = (h ^ (uint)tier) * 16777619u;
                h = (h ^ (uint)salt) * 16777619u;
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
                return (int)(h & 0x7fffffff);
            }
        }

        /// <summary>In the style of the biome a run would meet here.</summary>
        public static DistrictPlan Plan(int seed, int depth, BoardTier tier) => Plan(seed, depth, tier, BiomeCatalog.Pick(seed, depth, tier).Style);

        public static DistrictPlan Plan(int seed, int depth, BoardTier tier, CourseStyle style)
        {
            depth = Mathf.Clamp(depth, 1, 8);
            // A route now and then boxes itself in; the next attempt is as repeatable as the first.
            for (int attempt = 0; attempt < Attempts; attempt++)
            {
                var random = new System.Random(MixSeed(seed, depth, tier, (int)style * 1000 + attempt));
                if (new Planner(random, depth, tier, style).TryRun(out var plan))
                {
                    if (depth == 2 && style == CourseStyle.City) OldTownRoutes.Apply(plan);
                    return plan;
                }
            }
            throw new InvalidOperationException($"No route for seed {seed}, depth {depth}, {tier}, {style}");
        }
    }

    /// <summary>Lays down one strip's ground, front to back.</summary>
    sealed class GroundLine
    {
        readonly Strip strip;
        List<Vector2> points;
        float z, y, lip;

        public GroundLine(Strip strip, float z = 0f, float y = 0f)
        {
            this.strip = strip; this.z = z; this.y = y;
            points = new List<Vector2> { new Vector2(z, y) };
        }

        public float Z => z;
        public float Y => y;

        public GroundLine Flat(float length)
        {
            z += length;
            points.Add(new Vector2(z, y));
            return this;
        }

        GroundLine Curve(float length, float rise, Func<float, float> shape)
        {
            int n = Mathf.Max(6, Mathf.CeilToInt(length / 0.8f));
            float z0 = z, y0 = y;
            for (int i = 1; i <= n; i++) points.Add(new Vector2(z0 + length * i / n, y0 + rise * shape(i / (float)n)));
            z = z0 + length; y = y0 + rise;
            return this;
        }

        /// <summary>A slope that starts and ends level, so there is no crease to catch a wheel.</summary>
        public GroundLine Ease(float length, float rise) => Curve(length, rise, s => s * s * (3f - 2f * s));

        /// <summary>A long even slope, eased only at its ends.</summary>
        public GroundLine Grade(float length, float rise) => Curve(length, rise, s => LayoutPlanner.Ramp(s, 0.18f));

        public GroundLine Kick(float length, float height)
        {
            Curve(length, height, s => s * s);
            lip = height;
            return this;
        }

        public GroundLine Break(float gap, float drop)
        {
            strip.Gaps.Add(new GapSpan(z, gap, drop, lip));
            strip.Decks.Add(points.ToArray());
            z += gap; y -= lip + drop; lip = 0f;
            points = new List<Vector2> { new Vector2(z, y) };
            return this;
        }

        public void Done() => strip.Decks.Add(points.ToArray());
    }
}
