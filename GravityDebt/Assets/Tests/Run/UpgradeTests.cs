using System;
using System.Collections.Generic;
using System.Linq;
using GravityDebt.Core;
using GravityDebt.Run;
using NUnit.Framework;

namespace GravityDebt.Run.Tests
{
    public class UpgradeTests
    {
        static readonly Dictionary<string, int> Nothing = new Dictionary<string, int>();

        static string[] Ids(IEnumerable<Upgrade> upgrades) => upgrades.Select(u => u.Id).ToArray();

        [Test]
        public void CatalogIsLargeUniqueAndComplete()
        {
            var all = UpgradeCatalog.Upgrades.Concat(UpgradeCatalog.TierUps).ToList();
            Assert.That(UpgradeCatalog.Upgrades.Count, Is.GreaterThanOrEqualTo(36));
            Assert.That(all.Select(u => u.Id).Distinct().Count(), Is.EqualTo(all.Count));
            Assert.That(all.Select(u => u.Title).Distinct().Count(), Is.EqualTo(all.Count));
            foreach (Rarity rarity in Enum.GetValues(typeof(Rarity)))
                Assert.That(UpgradeCatalog.Upgrades.Any(u => u.Rarity == rarity), Is.True, rarity.ToString());
            foreach (var upgrade in all)
            {
                Assert.That(upgrade.Changes, Is.Not.Empty, upgrade.Id);
                Assert.That(upgrade.MaxStacks, Is.GreaterThan(0), upgrade.Id);
            }
        }

        [Test]
        public void EveryUpgradeChangesACopyOfTheStats()
        {
            foreach (var upgrade in UpgradeCatalog.Upgrades.Concat(UpgradeCatalog.TierUps))
            {
                var before = BoardStats.Default();
                var after = upgrade.ApplyTo(before);
                foreach (var change in upgrade.Changes)
                {
                    Assert.That(after[change.Stat], Is.Not.EqualTo(before[change.Stat]), upgrade.Id);
                    Assert.That(before[change.Stat], Is.EqualTo(BoardStats.Default()[change.Stat]), upgrade.Id);
                }
            }
        }

        [Test]
        public void TierOnlyStatsNeedTheirTier()
        {
            foreach (var upgrade in UpgradeCatalog.Upgrades)
                foreach (var change in upgrade.Changes)
                {
                    var needed = BoardTier.Skateboard;
                    if (change.Stat == StatId.BoostThrust || change.Stat == StatId.BoostCapacity) needed = BoardTier.Rocketboard;
                    if (change.Stat == StatId.HoverHeight) needed = BoardTier.Hoverboard;
                    if (change.Stat == StatId.GlideLift) needed = BoardTier.Glider;
                    Assert.That(upgrade.MinTier, Is.GreaterThanOrEqualTo(needed), upgrade.Id);
                }
        }

        [Test]
        public void TierUpsGoOneStepAtATime()
        {
            for (int i = 0; i < 3; i++)
            {
                var next = UpgradeCatalog.NextTierUp((BoardTier)i);
                Assert.That(next.GrantsTier, Is.EqualTo((BoardTier)(i + 1)));
                Assert.That(next.ApplyTo(BoardStats.Default()).Tier, Is.EqualTo((BoardTier)(i + 1)));
            }
            Assert.That(UpgradeCatalog.NextTierUp(BoardTier.Glider), Is.Null);
        }

        [Test]
        public void FullStacksAreNoLongerAvailable()
        {
            var upgrade = UpgradeCatalog.Upgrades.First(u => u.MaxStacks > 1);
            var owned = new Dictionary<string, int> { [upgrade.Id] = upgrade.MaxStacks - 1 };
            Assert.That(UpgradeCatalog.IsAvailable(upgrade, BoardTier.Glider, owned), Is.True);
            owned[upgrade.Id]++;
            Assert.That(UpgradeCatalog.IsAvailable(upgrade, BoardTier.Glider, owned), Is.False);
        }

        [Test]
        public void StatsStayInRangeWithEverythingStacked()
        {
            var stats = BoardStats.Default();
            foreach (var upgrade in UpgradeCatalog.Upgrades)
                for (int i = 0; i < upgrade.MaxStacks; i++) stats = upgrade.ApplyTo(stats);
            foreach (StatId stat in Enum.GetValues(typeof(StatId)))
                Assert.That(stats[stat], Is.EqualTo(StatText.Limit(stat, stats[stat])), stat.ToString());
            Assert.That(stats[StatId.GlideLift], Is.LessThan(1f));
        }

        [Test]
        public void DescriptionsStateTheNumbers()
        {
            var upgrade = UpgradeCatalog.Upgrades.First(u => u.Id == "downhill_debt");
            Assert.That(upgrade.Description, Does.Contain("+22% top speed"));
            Assert.That(upgrade.Description, Does.Contain("-10% turn rate"));
        }

        [Test]
        public void SameSeedGivesSameOffers()
        {
            for (int seed = -50; seed < 50; seed++)
                Assert.That(Ids(OfferRoller.Roll(seed, 3, BoardTier.Rocketboard, Nothing)),
                    Is.EqualTo(Ids(OfferRoller.Roll(seed, 3, BoardTier.Rocketboard, Nothing))));
        }

        [Test]
        public void SeedsAndDepthsVaryTheOffers()
        {
            var bySeed = Enumerable.Range(0, 50)
                .Select(s => string.Join(",", Ids(OfferRoller.Roll(s, 1, BoardTier.Skateboard, Nothing)))).Distinct();
            Assert.That(bySeed.Count(), Is.GreaterThan(30));
            var byDepth = Enumerable.Range(1, 7)
                .Select(d => string.Join(",", Ids(OfferRoller.Roll(5, d, BoardTier.Glider, Nothing)))).Distinct();
            Assert.That(byDepth.Count(), Is.GreaterThan(4));
        }

        [Test]
        public void OffersAreAlwaysValidAcrossManySeeds()
        {
            for (int seed = 0; seed < 2000; seed++)
            {
                var stats = BoardStats.Default();
                var owned = new Dictionary<string, int>();
                for (int depth = 1; depth < DepthRules.DepthCount; depth++)
                {
                    var offers = OfferRoller.Roll(seed, depth, stats.Tier, owned);
                    string context = "seed " + seed + ", depth " + depth;
                    if (offers.Count != 3 || Ids(offers).Distinct().Count() != 3) Assert.Fail("Not 3 distinct: " + context);
                    if (!offers.All(o => UpgradeCatalog.IsAvailable(o, stats.Tier, owned))) Assert.Fail("Invalid: " + context);
                    bool behind = stats.Tier < OfferRoller.TierEarned(depth);
                    if (offers.Count(o => o.IsTierUp) != (behind ? 1 : 0)) Assert.Fail("Wrong tier-ups: " + context);

                    // Varies the choice so that taken and skipped tier-ups are both covered.
                    var pick = offers[(int)((uint)(seed * 31 + depth * 17 + seed / 7) % 3)];
                    owned.TryGetValue(pick.Id, out int stacks);
                    owned[pick.Id] = stacks + 1;
                    stats = pick.ApplyTo(stats);
                }
            }
        }

        [Test]
        public void LaterDepthsOfferBetterRarities()
        {
            Assert.That(OfferRoller.Weight(Rarity.Common, 8), Is.LessThan(OfferRoller.Weight(Rarity.Common, 1)));
            foreach (var rarity in new[] { Rarity.Rare, Rarity.Epic, Rarity.Legendary })
                Assert.That(OfferRoller.Weight(rarity, 8), Is.GreaterThan(OfferRoller.Weight(rarity, 1)));

            int early = 0, late = 0;
            for (int seed = 0; seed < 1000; seed++)
            {
                early += OfferRoller.Roll(seed, 1, BoardTier.Glider, Nothing).Count(u => u.Rarity >= Rarity.Epic);
                late += OfferRoller.Roll(seed, 7, BoardTier.Glider, Nothing).Count(u => u.Rarity >= Rarity.Epic);
            }
            Assert.That(late, Is.GreaterThan(early * 2));
        }
    }
}
