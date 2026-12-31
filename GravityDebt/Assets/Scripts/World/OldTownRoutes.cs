using System.Collections.Generic;
using UnityEngine;

namespace GravityDebt.World
{
    /// <summary>Optional roof and canal lines that peel off the safe street and rejoin it at every block.</summary>
    public static class OldTownRoutes
    {
        public const float BaseAirTime = 0.58f, BaseJumpHeight = 0.36f, BasePushSpeed = 5.5f;
        public const float CurrentAirTime = 0.96f, CurrentJumpHeight = 1.30f, CurrentPushSpeed = 13f;
        public const float StreetGapSafety = 0.85f;
        // These are fractions of the lane width and the block length: every transition scales with its module.
        const float RouteHalf = 4.4f, Side = 0.9f, Height = 3.2f;
        const float FadeIn = 0.32f, PlateauEnd = 0.68f;

        public static float FlatJumpRange(float fullPopTime, float pushSpeed) => fullPopTime * pushSpeed;

        /// <summary>Use the smaller of today's and the proposed ordinary flat jump, then leave a safety margin.</summary>
        public static float MainGapLimit(float safety = StreetGapSafety) =>
            Mathf.Min(FlatJumpRange(BaseAirTime, BasePushSpeed), FlatJumpRange(CurrentAirTime, CurrentPushSpeed)) * safety;

        public static float RoofGap(float fullPopTime, float speed, float safety = 0.68f) =>
            fullPopTime * speed * safety;

        public static float OptionalRoofGap() => RoofGap(CurrentAirTime, CurrentPushSpeed);

        public static void Apply(DistrictPlan plan)
        {
            if (plan == null || plan.Depth != 2 || plan.Style != CourseStyle.City) return;
            plan.Name = "Old Town Heights";
            int built = 0;
            foreach (var module in plan.Modules)
            {
                LowerStreetLedges(module);
                if (module.IsHub || module.Strips.Count != 1 || module.Length < 44f
                    || module.Kind == ModuleKind.Spawn || module.Kind == ModuleKind.Exit) continue;
                if (!HasGentleStreetGrade(module)) continue;
                AddBranches(module);
                built++;
            }
            while (built < 2)
            {
                RouteModule next = LongestUnbranched(plan);
                if (next == null) break;
                AddBranches(next); built++;
            }
        }

        static void LowerStreetLedges(RouteModule module)
        {
            float limit = BaseJumpHeight * 0.75f;
            for (int i = 0; i < module.Features.Count; i++)
            {
                Feature f = module.Features[i];
                if (f.Kind != FeatureKind.Ledge && f.Kind != FeatureKind.ManualPad) continue;
                if (f.Height > limit) module.Features[i] = new Feature(f.Kind, f.X, f.Z, f.Length, f.Width, limit);
            }
        }

        static RouteModule LongestUnbranched(DistrictPlan plan)
        {
            RouteModule best = null;
            foreach (var module in plan.Modules)
                if (!module.IsHub && module.Strips.Count == 1 && module.Length >= 44f && HasGentleStreetGrade(module)
                    && module.Kind != ModuleKind.Spawn && module.Kind != ModuleKind.Exit && (best == null || module.Length > best.Length)) best = module;
            return best;
        }

        static bool HasGentleStreetGrade(RouteModule module)
        {
            for (float z = 2f; z < module.Length; z += 2f)
                if (Mathf.Abs(module.HeightAt(z + 1f) - module.HeightAt(z - 1f)) * 0.5f > 0.32f) return false;
            return true;
        }

        static void AddBranches(RouteModule module)
        {
            module.HasOldTownBranches = true;
            module.Strips.Add(Branch(module, Side, Height, true));
            module.Strips.Add(Branch(module, -Side, -Height * 0.82f, false));
            // Coins already on the street stay above whatever now runs over them.
            for (int i = 0; i < module.Coins.Count; i++)
            {
                Vector3 coin = module.Coins[i];
                float ground = module.SurfaceAt(coin.x, coin.z);
                if (!float.IsNaN(ground) && coin.y < ground + 0.5f) module.Coins[i] = new Vector3(coin.x, ground + 1f, coin.z);
            }
            float z = module.Length * 0.34f;
            for (int i = 0; i < 7; i++)
            {
                float at = z + i * 2.8f;
                module.Coins.Add(new Vector3(module.Strips[1].Centre.At(at), module.HeightAt(at) + Height + 1.5f, at));
            }
        }

        static Strip Branch(RouteModule module, float side, float elevation, bool roof)
        {
            float length = module.Length, up = length * FadeIn, down = length * (1f - PlateauEnd);
            float reach = module.Main.Half.Max + RouteHalf + 1f;
            var strip = new Strip { Left = EdgeKind.Parapet, Right = EdgeKind.Parapet };
            strip.Centre = new Guide().Key(0f, 0f).Key(up, side * reach).Key(length - down, side * reach).Key(length, 0f);
            strip.Half = new Guide().Key(0f, module.EntryHalf * 0.5f).Key(up, RouteHalf).Key(length - down, RouteHalf).Key(length, module.ExitHalf * 0.5f);

            float gapStart = length * 0.43f;
            float gapLength = Mathf.Min(OptionalRoofGap(), length * 0.08f);
            float gapEnd = gapStart + gapLength;
            float drop = roof ? 0.25f : 0f;
            if (roof) strip.Gaps.Add(new GapSpan(gapStart, gapLength, drop, 0f));

            Vector2[] Deck(float from, float to)
            {
                int count = Mathf.Max(2, Mathf.CeilToInt((to - from) / 1f));
                var points = new Vector2[count + 1];
                for (int i = 0; i <= count; i++)
                {
                    float z = Mathf.Lerp(from, to, i / (float)count);
                    float routeY = Mathf.SmoothStep(0f, elevation, Mathf.Clamp01(z / up));
                    routeY += z > length - down ? Mathf.SmoothStep(0f, -elevation, Mathf.Clamp01((z - (length - down)) / down)) : 0f;
                    if (roof && z >= gapEnd) routeY -= drop * Mathf.Clamp01((length - z) / down);
                    points[i] = new Vector2(z, module.HeightAt(z) + routeY);
                }
                return points;
            }
            if (roof)
            {
                strip.Decks.Add(Deck(0f, gapStart));
                strip.Decks.Add(Deck(gapEnd, length));
            }
            else strip.Decks.Add(Deck(0f, length));

            return strip;
        }
    }
}
