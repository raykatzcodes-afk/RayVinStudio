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
        public const float MinimumClearStreetWidth = 4f, LaneEdgeClearance = 0.7f, RoofGapLimit = 2.7f;
        // These are fractions of the lane width and the block length: every transition scales with its module.
        const float RouteHalf = 4.4f, Side = 0.9f, Height = 2.9f;
        const float DepartureFraction = 0.2f, VerticalRampLength = 12f, MaximumStreetGrade = 0.34f;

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
                if (!HasClearStreetWidth(module)) continue;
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
                if (!module.IsHub && module.Strips.Count == 1 && module.Length >= 44f && HasGentleStreetGrade(module) && HasClearStreetWidth(module)
                    && module.Kind != ModuleKind.Spawn && module.Kind != ModuleKind.Exit && (best == null || module.Length > best.Length)) best = module;
            return best;
        }

        static bool HasGentleStreetGrade(RouteModule module)
        {
            for (float z = 2f; z < module.Length; z += 2f)
                if (Mathf.Abs(module.HeightAt(z + 1f) - module.HeightAt(z - 1f)) * 0.5f > MaximumStreetGrade) return false;
            return true;
        }

        static bool HasClearStreetWidth(RouteModule module)
        {
            for (float z = 0f; z <= module.Length; z += 1f)
                if (module.Main.Half.At(z) * 2f < MinimumClearStreetWidth) return false;
            return true;
        }

        static void AddBranches(RouteModule module)
        {
            module.HasOldTownBranches = true;
            Strip roof = Branch(module, Side, Height, true);
            module.Strips.Add(roof);
            module.Strips.Add(Branch(module, -Side, -Height * 0.82f, false));
            // Coins already on the street stay above whatever now runs over them.
            for (int i = 0; i < module.Coins.Count; i++)
            {
                Vector3 coin = module.Coins[i];
                float ground = module.SurfaceAt(coin.x, coin.z);
                if (!float.IsNaN(ground) && coin.y < ground + 0.5f) module.Coins[i] = new Vector3(coin.x, ground + 1f, coin.z);
            }
            Strip bonus = RoofJumpBonus(module, roof);
            if (bonus != null) { module.Strips.Add(bonus); module.HasOldTownJumpBonus = true; }
            float z = module.Length * 0.34f;
            for (int i = 0; i < 7; i++)
            {
                float at = z + i * 2.8f;
                module.Coins.Add(new Vector3(module.Strips[1].Centre.At(at), module.HeightAt(at) + Height + 1.5f, at));
            }
        }

        static Strip RoofJumpBonus(RouteModule module, Strip roof)
        {
            float length = module.Length, leave = Mathf.Max(8f, length * DepartureFraction);
            float start = leave, end = length - leave;
            float plateauEnd = end - VerticalRampLength;
            float gapLength = Mathf.Min(OptionalRoofGap(), length * 0.08f);
            float mainGapStart = Mathf.Max(length * 0.43f, start + 0.5f);
            float safeGapEnd = mainGapStart + RoofGapLimit;
            float gapStart = Mathf.Max(start + 0.5f, safeGapEnd + 0.8f);
            if (plateauEnd - gapStart - gapLength < 0.5f) return null;

            float side = Mathf.Sign(roof.Centre.At((start + end) * 0.5f));
            float split = start + VerticalRampLength, merge = end - VerticalRampLength, lateral = side * (RouteHalf + 2.2f + LaneEdgeClearance);
            var bonus = new Strip { Left = EdgeKind.Open, Right = EdgeKind.Open };
            bonus.Centre = new Guide().Key(start, roof.Centre.At(start)).Key(split, roof.Centre.At(split) + lateral)
                .Key(merge, roof.Centre.At(merge) + lateral).Key(end, roof.Centre.At(end));
            bonus.Half = new Guide().Key(start, 2.2f).Key(split, 2.2f).Key(merge, 2.2f).Key(end, 2.2f);
            bonus.Gaps.Add(new GapSpan(gapStart, gapLength, 0f, 0f));
            Vector2[] Deck(float from, float to)
            {
                int count = Mathf.Max(2, Mathf.CeilToInt((to - from) / 1f));
                var points = new Vector2[count + 1];
                for (int i = 0; i <= count; i++)
                {
                    float z = Mathf.Lerp(from, to, i / (float)count);
                    points[i] = new Vector2(z, BranchHeight(module, z, Height, leave, VerticalRampLength,
                        Mathf.Max(length * 0.43f, leave + VerticalRampLength + 0.5f) + RoofGapLimit, 0.25f));
                }
                return points;
            }
            bonus.Decks.Add(Deck(start, gapStart));
            bonus.Decks.Add(Deck(gapStart + gapLength, end));
            for (int i = 0; i < 7; i++)
            {
                float z = gapStart + gapLength * (i + 0.5f) / 7f;
                module.Coins.Add(new Vector3(bonus.Centre.At(z), roof.ProfileAt(z) + 1.1f, z));
            }
            return bonus;
        }

        static Strip Branch(RouteModule module, float side, float elevation, bool roof)
        {
            float length = module.Length, leave = Mathf.Max(8f, length * DepartureFraction), ramp = VerticalRampLength;
            float down = leave + ramp;
            float reach = module.Main.Half.Max + RouteHalf + LaneEdgeClearance;
            var strip = new Strip { Left = EdgeKind.Open, Right = EdgeKind.Open };
            strip.Centre = new Guide().Key(0f, 0f).Key(leave, side * reach).Key(length - leave, side * reach).Key(length, 0f);
            strip.Half = new Guide().Key(0f, module.EntryHalf * 0.5f).Key(leave, RouteHalf).Key(length - leave, RouteHalf).Key(length, module.ExitHalf * 0.5f);

            float gapStart = Mathf.Max(length * 0.43f, leave + ramp + 0.5f);
            float gapLength = Mathf.Min(RoofGapLimit, length * 0.08f);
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
                    points[i] = new Vector2(z, BranchHeight(module, z, elevation, leave, ramp, gapEnd, drop));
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

        static float BranchHeight(RouteModule module, float z, float elevation, float leave, float ramp, float gapEnd, float drop)
        {
            float length = module.Length;
            float routeY = Mathf.SmoothStep(0f, elevation, Mathf.Clamp01((z - leave) / ramp));
            routeY += z > length - leave - ramp
                ? Mathf.SmoothStep(0f, -elevation, Mathf.Clamp01((z - (length - leave - ramp)) / ramp)) : 0f;
            if (drop > 0f && z >= gapEnd) routeY -= drop * Mathf.Clamp01((length - z) / (leave + ramp));
            return module.HeightAt(z) + routeY;
        }

        public static bool LaneIsOutsideStreet(RouteModule module, Strip lane, float z) =>
            Mathf.Abs(lane.Centre.At(z)) - lane.Half.At(z) >= module.Main.Half.At(z) + LaneEdgeClearance - 0.02f;

        public static float ClearStreetWidth(RouteModule module, float z) => 2f * module.Main.Half.At(z);
    }
}
