using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Hazards
{
    public struct EnemyPlacement { public EnemyKind Kind; public Spot Spot; public int Seed; }
    public struct BoosterPlacement { public BoosterKind Kind; public Spot Spot; public int Seed; }

    public sealed class HazardPlan
    {
        public readonly List<EnemyPlacement> Enemies = new List<EnemyPlacement>();
        public readonly List<BoosterPlacement> Boosters = new List<BoosterPlacement>();
    }

    /// <summary>Decides what stands where. The same input always gives the same plan.</summary>
    public static class HazardPlanner
    {
        public const int MaxEnemies = 48;
        public const float SpawnClearance = 24f, ExitClearance = 10f, CheckpointClearance = 7f, BoosterClearance = 8f;

        public static HazardPlan Make(LevelInfo level, int seed, int depth, BoardTier tier)
        {
            var plan = new HazardPlan();
            var random = new HazardRandom(seed ^ (depth * 7919) ^ ((int)tier * 104729));
            AddBoosters(plan, level, depth, ref random);
            AddEnemies(plan, level, depth, tier, ref random);
            return plan;
        }

        /// <summary>Share of the usable spots that get an enemy.</summary>
        public static float Density(int depth) => Mathf.Lerp(0.55f, 1f, HazardCatalog.Depth01(depth));

        /// <summary>Faster boards need more road between enemies.</summary>
        public static float Spacing(BoardTier tier) => 14f + 4f * (int)tier;

        static void AddBoosters(HazardPlan plan, LevelInfo level, int depth, ref HazardRandom random)
        {
            var used = new int[HazardCatalog.Boosters.Count];
            var weights = new float[used.Length];
            int last = -1;
            foreach (var spot in level.BoosterSpots)
            {
                for (int i = 0; i < weights.Length; i++)
                {
                    var rule = HazardCatalog.Boosters[i];
                    bool fits = depth >= rule.FromDepth && spot.HalfWidth >= rule.MinHalfWidth && spot.Length >= rule.MinLength;
                    weights[i] = !fits ? 0f : (i == last ? 0.1f : 1f) / (1 + used[i]);
                }
                int pick = Pick(weights, ref random);
                int itemSeed = random.Seed();
                if (pick < 0) continue;
                last = pick;
                used[pick]++;
                plan.Boosters.Add(new BoosterPlacement { Kind = HazardCatalog.Boosters[pick].Kind, Spot = spot, Seed = itemSeed });
            }
        }

        static void AddEnemies(HazardPlan plan, LevelInfo level, int depth, BoardTier tier, ref HazardRandom random)
        {
            var used = new int[HazardCatalog.Enemies.Count];
            var weights = new float[used.Length];
            int last = -1;
            bool any = false;
            float density = Density(depth), spacing = Spacing(tier);
            for (int s = 0; s < level.EnemySpots.Count && plan.Enemies.Count < MaxEnemies; s++)
            {
                var spot = level.EnemySpots[s];
                bool wanted = random.Value() < density;
                int itemSeed = random.Seed();
                float roll = random.Value();
                if (!IsClear(plan, level, spot.Position, spacing)) continue;
                if (!wanted && (any || s < level.EnemySpots.Count - 1)) continue;

                for (int i = 0; i < weights.Length; i++)
                {
                    var rule = HazardCatalog.Enemies[i];
                    bool fits = depth >= rule.FromDepth && spot.HalfWidth >= rule.MinHalfWidth && spot.Length >= rule.MinLength;
                    bool fresh = rule.FromDepth >= depth - 1;
                    weights[i] = !fits || i == last ? 0f : (fresh ? 2f : 1f) / (1 + used[i]);
                }
                int pick = Pick(weights, roll);
                if (pick < 0) continue;
                last = pick;
                used[pick]++;
                any = true;
                plan.Enemies.Add(new EnemyPlacement { Kind = HazardCatalog.Enemies[pick].Kind, Spot = spot, Seed = itemSeed });
            }
        }

        static bool IsClear(HazardPlan plan, LevelInfo level, Vector3 at, float spacing)
        {
            if (Near(at, level.SpawnPosition, SpawnClearance) || Near(at, level.ExitPosition, ExitClearance)) return false;
            foreach (var point in level.Checkpoints)
                if (point != null && Near(at, point.position, CheckpointClearance)) return false;
            foreach (var spot in level.BoosterSpots) if (Near(at, spot.Position, BoosterClearance)) return false;
            foreach (var other in plan.Enemies) if (Near(at, other.Spot.Position, spacing)) return false;
            return true;
        }

        static bool Near(Vector3 a, Vector3 b, float distance) => (a - b).sqrMagnitude < distance * distance;

        static int Pick(float[] weights, ref HazardRandom random) => Pick(weights, random.Value());

        static int Pick(float[] weights, float roll)
        {
            float total = 0f;
            foreach (float w in weights) total += w;
            if (total <= 0f) return -1;
            roll *= total;
            int best = -1;
            for (int i = 0; i < weights.Length; i++)
            {
                if (weights[i] <= 0f) continue;
                best = i;
                roll -= weights[i];
                if (roll < 0f) break;
            }
            return best;
        }
    }
}
