using System;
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

        /// <summary>
        /// Relative chance of a rarity at this depth. Later depths favour the better ones; each point of luck counts
        /// as one depth more.
        /// </summary>
        public static float Weight(Rarity rarity, int depth, int luck = 0)
        {
            float t = Mathf.Clamp01((depth + luck - 1) / (float)(DepthRules.DepthCount - 1));
            switch (rarity)
            {
                case Rarity.Common: return Mathf.Lerp(42f, 14f, t);
                case Rarity.Rare: return 38f;
                case Rarity.Epic: return Mathf.Lerp(16f, 33f, t);
                default: return Mathf.Lerp(4f, 15f, t);
            }
        }

        /// <summary>
        /// Three distinct, valid upgrades. If the rider's tier is behind what the cleared depth has earned, the first
        /// is the next tier-up, so a skipped one comes back every time until taken. At least one of the others changes
        /// how you play, and families you already own turn up more often so that sets can be finished.
        /// </summary>
        public static List<Upgrade> Roll(int seed, int clearedDepth, BoardStats stats,
            IReadOnlyDictionary<string, int> owned, int luck = 0)
        {
            var offers = new List<Upgrade>(OfferCount);
            if (stats.Tier < TierEarned(clearedDepth)) offers.Add(UpgradeCatalog.NextTierUp(stats.Tier));

            var available = new List<Upgrade>();
            foreach (var upgrade in UpgradeCatalog.Upgrades)
                if (UpgradeCatalog.IsAvailable(upgrade, clearedDepth, stats, owned)) available.Add(upgrade);

            var random = new SeededRandom(seed, clearedDepth);
            bool changesPlay = false;
            while (offers.Count < OfferCount)
            {
                bool lastChance = offers.Count == OfferCount - 1 && !changesPlay;
                var pick = Pick(available, u => !lastChance || u.ChangesPlay,
                    r => Weight(r, clearedDepth, luck), owned, random);
                if (pick == null) break; // catalog exhausted; cannot happen within one run
                offers.Add(pick);
                available.Remove(pick);
                changesPlay |= pick.ChangesPlay;
            }
            return offers;
        }

        /// <summary>One upgrade of exactly this rarity to begin a run with.</summary>
        public static Upgrade RollStarter(int seed, Rarity rarity, BoardStats stats)
        {
            var available = new List<Upgrade>();
            var nothing = new Dictionary<string, int>();
            foreach (var upgrade in UpgradeCatalog.Upgrades)
                if (upgrade.Rarity == rarity && UpgradeCatalog.IsAvailable(upgrade, 1, stats, nothing)) available.Add(upgrade);
            return available.Count == 0 ? null : available[new SeededRandom(seed, 0).Next(available.Count)];
        }

        /// <summary>Rolls a rarity, then an upgrade of it, with owned families two or three times as likely.</summary>
        static Upgrade Pick(List<Upgrade> available, Predicate<Upgrade> allowed, Func<Rarity, float> weight,
            IReadOnlyDictionary<string, int> owned, SeededRandom random)
        {
            var pools = new List<Upgrade>[4];
            float total = 0f;
            for (int i = 0; i < pools.Length; i++)
            {
                pools[i] = available.FindAll(u => (int)u.Rarity == i && allowed(u));
                if (pools[i].Count > 0) total += weight((Rarity)i);
            }

            float roll = random.NextFloat() * total;
            List<Upgrade> pool = null;
            for (int i = 0; i < pools.Length; i++)
            {
                if (pools[i].Count == 0) continue;
                pool = pools[i];
                roll -= weight((Rarity)i);
                if (roll < 0f) break;
            }
            if (pool == null) return null;

            var tickets = new List<Upgrade>();
            foreach (var upgrade in pool)
            {
                int count = 1 + Mathf.Min(2, UpgradeCatalog.FamilyCount(upgrade.Family.Value, owned));
                for (int i = 0; i < count; i++) tickets.Add(upgrade);
            }
            return tickets[random.Next(tickets.Count)];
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
