using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Run
{
    /// <summary>Picks upgrade offers. The same arguments always give the same offers.</summary>
    public static class OfferRoller
    {
        public const int OfferCount = 3;

        /// <summary>The tier a rider may have reached once this depth is cleared: one more after 2, 4 and 6.</summary>
        public static BoardTier TierEarned(int clearedDepth) =>
            (BoardTier)Mathf.Clamp(clearedDepth / 2, 0, (int)BoardTier.Glider);

        /// <summary>Relative chance of a rarity at this depth. Later depths favour the better ones.</summary>
        public static float Weight(Rarity rarity, int depth)
        {
            float t = Mathf.Clamp01((depth - 1) / (float)(DepthRules.DepthCount - 1));
            switch (rarity)
            {
                case Rarity.Common: return Mathf.Lerp(70f, 25f, t);
                case Rarity.Rare: return Mathf.Lerp(24f, 38f, t);
                case Rarity.Epic: return Mathf.Lerp(5f, 25f, t);
                default: return Mathf.Lerp(1f, 12f, t);
            }
        }

        /// <summary>
        /// Three distinct, valid upgrades. If the rider's tier is behind what the cleared depth has earned, the first
        /// is the next tier-up, so a skipped one comes back every time until taken.
        /// </summary>
        public static List<Upgrade> Roll(int seed, int clearedDepth, BoardTier tier,
            IReadOnlyDictionary<string, int> owned)
        {
            var offers = new List<Upgrade>(OfferCount);
            if (tier < TierEarned(clearedDepth)) offers.Add(UpgradeCatalog.NextTierUp(tier));

            var pools = new List<Upgrade>[4];
            for (int i = 0; i < pools.Length; i++) pools[i] = new List<Upgrade>();
            foreach (var upgrade in UpgradeCatalog.Upgrades)
                if (UpgradeCatalog.IsAvailable(upgrade, tier, owned))
                    pools[(int)upgrade.Rarity].Add(upgrade);

            var random = new SeededRandom(seed, clearedDepth);
            while (offers.Count < OfferCount)
            {
                var pool = PickPool(pools, clearedDepth, random);
                if (pool == null) break; // catalog exhausted; cannot happen within one run
                int index = random.Next(pool.Count);
                offers.Add(pool[index]);
                pool.RemoveAt(index);
            }
            return offers;
        }

        static List<Upgrade> PickPool(List<Upgrade>[] pools, int depth, SeededRandom random)
        {
            float total = 0f;
            for (int i = 0; i < pools.Length; i++)
                if (pools[i].Count > 0) total += Weight((Rarity)i, depth);

            float roll = random.NextFloat() * total;
            List<Upgrade> last = null;
            for (int i = 0; i < pools.Length; i++)
            {
                if (pools[i].Count == 0) continue;
                last = pools[i];
                roll -= Weight((Rarity)i, depth);
                if (roll < 0f) break;
            }
            return last;
        }

        /// <summary>SplitMix64. System.Random's sequence is not promised to stay the same between runtimes.</summary>
        sealed class SeededRandom
        {
            ulong state;

            public SeededRandom(int seed, int stream)
            {
                state = unchecked(((ulong)(uint)seed << 32) | (uint)stream);
                NextBits();
            }

            ulong NextBits()
            {
                unchecked
                {
                    state += 0x9E3779B97F4A7C15UL;
                    ulong z = state;
                    z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                    z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                    return z ^ (z >> 31);
                }
            }

            public int Next(int exclusiveMax) => (int)(NextBits() % (ulong)exclusiveMax);

            /// <summary>0 inclusive to 1 exclusive.</summary>
            public float NextFloat() => (NextBits() >> 40) / 16777216f;
        }
    }
}
