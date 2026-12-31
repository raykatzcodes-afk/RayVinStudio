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

        static BoardStats On(BoardTier tier) { var stats = BoardStats.Default(); stats.Tier = tier; return stats; }

        static Upgrade Get(string id) { var u = UpgradeCatalog.Find(id); Assert.That(u, Is.Not.Null, id); return u; }

        [Test]
        public void CatalogIsLargeUniqueAndComplete()
        {
            var all = UpgradeCatalog.Upgrades.Concat(UpgradeCatalog.TierUps).ToList();
            Assert.That(UpgradeCatalog.Upgrades.Count, Is.GreaterThanOrEqualTo(50));
            Assert.That(all.Select(u => u.Id).Distinct().Count(), Is.EqualTo(all.Count));
            Assert.That(all.Select(u => u.Title).Distinct().Count(), Is.EqualTo(all.Count));
            foreach (Rarity rarity in Enum.GetValues(typeof(Rarity)))
                Assert.That(UpgradeCatalog.Upgrades.Any(u => u.Rarity == rarity), Is.True, rarity.ToString());
            foreach (Family family in Enum.GetValues(typeof(Family)))
            {
                Assert.That(UpgradeCatalog.SetBonus(family).Family, Is.EqualTo(family));
                int early = UpgradeCatalog.Upgrades.Where(u => u.Family == family
                    && UpgradeCatalog.IsAvailable(u, 1, BoardStats.Default(), Nothing)).Sum(u => u.MaxStacks);
                Assert.That(early, Is.GreaterThanOrEqualTo(6), "too few early picks: " + family);
            }
            foreach (var upgrade in all)
            {
                Assert.That(upgrade.Changes.Count + upgrade.Perks.Count + (int)upgrade.Grants, Is.GreaterThan(0), upgrade.Id);
                Assert.That(upgrade.MaxStacks, Is.GreaterThan(0), upgrade.Id);
            }
        }

        [Test]
        public void EveryAbilityHasExactlyOneUpgrade()
        {
            foreach (Ability ability in Enum.GetValues(typeof(Ability)))
                if (ability != Ability.None)
                    Assert.That(UpgradeCatalog.Upgrades.Count(u => (u.Grants & ability) != 0), Is.EqualTo(1), ability.ToString());
        }

        [Test]
        public void StatBoostsAreBigEnoughToFeelAndComeWithATwist()
        {
            foreach (var upgrade in UpgradeCatalog.Upgrades.Where(u => u.Changes.Count > 0))
            {
                var headline = upgrade.Changes[0];
                if (headline.Op == StatOp.Multiply)
                    Assert.That(Math.Abs(headline.Value - 1f), Is.GreaterThan(0.199f), upgrade.Id);
                Assert.That(upgrade.Changes.Count + upgrade.Perks.Count, Is.GreaterThan(1), upgrade.Id);
            }
        }

        [Test]
        public void DescriptionsAreShortFilledInAndMatchTheNumbers()
        {
            foreach (var upgrade in UpgradeCatalog.Upgrades.Concat(UpgradeCatalog.TierUps))
            {
                string text = upgrade.Description;
                Assert.That(text, Does.Not.Contain("{"), upgrade.Id);
                Assert.That(text, Does.EndWith("."), upgrade.Id);
                Assert.That(text.Length, Is.LessThanOrEqualTo(125), upgrade.Id + ": " + text);
                foreach (var change in upgrade.Changes)
                    Assert.That(text, Does.Contain(StatText.Describe(change)), upgrade.Id);
            }
            Assert.That(Get("downhill_debt").Description, Does.Contain("+30% top speed"));
            Assert.That(Get("downhill_debt").Description, Does.Contain("-15% turn rate"));
            Assert.That(Get("coin_clock").Description, Does.Contain("max 60 s per district"));
        }

        [Test]
        public void OffersShowSetProgress()
        {
            Assert.That(Get("slipstream").ToOffer(0).Description, Does.Contain("Speed set 1/3"));
            Assert.That(Get("slipstream").ToOffer(2).Description,
                Does.Contain("Speed set complete: " + UpgradeCatalog.SetBonus(Family.Speed).Description));
        }

        [Test]
        public void EveryUpgradeChangesACopyOfTheStats()
        {
            foreach (var upgrade in UpgradeCatalog.Upgrades.Concat(UpgradeCatalog.TierUps))
            {
                var before = BoardStats.Default();
                var after = upgrade.ApplyTo(before);
                Assert.That(after.Has(upgrade.Grants), Is.True, upgrade.Id);
                Assert.That(before.Abilities, Is.EqualTo(Ability.None), upgrade.Id);
                foreach (var change in upgrade.Changes)
                {
                    Assert.That(after[change.Stat], Is.Not.EqualTo(before[change.Stat]), upgrade.Id);
                    Assert.That(before[change.Stat], Is.EqualTo(BoardStats.Default()[change.Stat]), upgrade.Id);
                }
            }
        }

        [Test]
        public void TierOnlyEffectsNeedTheirTier()
        {
            foreach (var upgrade in UpgradeCatalog.Upgrades)
            {
                if ((upgrade.Grants & (Ability.AirDash | Ability.TrickFuel)) != 0)
                    Assert.That(upgrade.MinTier, Is.GreaterThanOrEqualTo(BoardTier.Rocketboard), upgrade.Id);
                foreach (var change in upgrade.Changes)
                {
                    var needed = BoardTier.Skateboard;
                    if (change.Stat == StatId.BoostThrust || change.Stat == StatId.BoostCapacity) needed = BoardTier.Rocketboard;
                    if (change.Stat == StatId.HoverHeight) needed = BoardTier.Hoverboard;
                    if (change.Stat == StatId.GlideLift) needed = BoardTier.Glider;
                    Assert.That(upgrade.MinTier, Is.GreaterThanOrEqualTo(needed), upgrade.Id);
                }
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
        public void UselessUpgradesAreNotAvailable()
        {
            var stats = On(BoardTier.Glider);
            Assert.That(UpgradeCatalog.IsAvailable(Get("bounty_slip"), 1, stats, Nothing), Is.False, "nothing destroys enemies yet");
            stats.Abilities = Ability.Ricochet | Ability.Shield;
            Assert.That(UpgradeCatalog.IsAvailable(Get("bounty_slip"), 1, stats, Nothing), Is.True);
            Assert.That(UpgradeCatalog.IsAvailable(Get("shield"), 1, stats, Nothing), Is.False, "already have it");
            Assert.That(UpgradeCatalog.IsAvailable(Get("clean_record"), 7, stats, Nothing), Is.False, "too late to pay");

            stats[StatId.TopSpeed] = StatText.Limit(StatId.TopSpeed, 1000f);
            Assert.That(UpgradeCatalog.IsAvailable(Get("quiet_bearings"), 1, stats, Nothing), Is.False, "at its limit");
            stats[StatId.MaxHealth] = 2f;
            Assert.That(UpgradeCatalog.IsAvailable(Get("last_coin"), 1, stats, Nothing), Is.False, "cannot afford the health");

            var owned = new Dictionary<string, int> { ["bent_knees"] = 1 };
            Assert.That(UpgradeCatalog.IsAvailable(Get("bent_knees"), 1, stats, owned), Is.True);
            owned["bent_knees"] = 2;
            Assert.That(UpgradeCatalog.IsAvailable(Get("bent_knees"), 1, stats, owned), Is.False);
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
        public void SameSeedGivesSameOffers()
        {
            for (int seed = -50; seed < 50; seed++)
                Assert.That(Ids(OfferRoller.Roll(seed, 3, On(BoardTier.Rocketboard), Nothing)),
                    Is.EqualTo(Ids(OfferRoller.Roll(seed, 3, On(BoardTier.Rocketboard), Nothing))));
        }

        [Test]
        public void SeedsAndDepthsVaryTheOffers()
        {
            var bySeed = Enumerable.Range(0, 50)
                .Select(s => string.Join(",", Ids(OfferRoller.Roll(s, 1, On(BoardTier.Skateboard), Nothing)))).Distinct();
            Assert.That(bySeed.Count(), Is.GreaterThan(40));
            var byDepth = Enumerable.Range(1, 7)
                .Select(d => string.Join(",", Ids(OfferRoller.Roll(5, d, On(BoardTier.Glider), Nothing)))).Distinct();
            Assert.That(byDepth.Count(), Is.GreaterThan(4));
        }

        [Test]
        public void OffersAreAlwaysValidAcrossManySeeds()
        {
            for (int seed = 0; seed < 1500; seed++)
            {
                var stats = BoardStats.Default();
                var owned = new Dictionary<string, int>();
                for (int depth = 1; depth < DepthRules.DepthCount; depth++)
                {
                    var offers = OfferRoller.Roll(seed, depth, stats, owned, seed % 4);
                    string context = "seed " + seed + ", depth " + depth;
                    if (offers.Count != 3 || Ids(offers).Distinct().Count() != 3) Assert.Fail("Not 3 distinct: " + context);
                    if (!offers.All(o => UpgradeCatalog.IsAvailable(o, depth, stats, owned))) Assert.Fail("Invalid: " + context);
                    if (!offers.Any(o => !o.IsTierUp && o.ChangesPlay)) Assert.Fail("Nothing changes play: " + context);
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
        public void EveryUpgradeTurnsUp()
        {
            var seen = new HashSet<string>();
            var stats = On(BoardTier.Glider);
            stats.Abilities = Ability.Ricochet;
            for (int seed = 0; seed < 2000; seed++) seen.UnionWith(Ids(OfferRoller.Roll(seed, 4, stats, Nothing)));
            seen.Add("ricochet"); // already owned here
            Assert.That(UpgradeCatalog.Upgrades.Select(u => u.Id).Except(seen), Is.Empty);
        }

        [Test]
        public void OwnedFamiliesTurnUpMoreOften()
        {
            var grinder = new Dictionary<string, int> { ["copper_thief"] = 1, ["candle_stub"] = 1 };
            int Count(Dictionary<string, int> owned) => Enumerable.Range(0, 1000)
                .Sum(s => OfferRoller.Roll(s, 1, On(BoardTier.Skateboard), owned).Count(u => u.Family == Family.Grind));
            Assert.That(Count(grinder), Is.GreaterThan(Count(Nothing) * 1.4));
        }

        [Test]
        public void LaterDepthsAndLuckOfferBetterRarities()
        {
            int Good(int depth, int luck) => Enumerable.Range(0, 1000)
                .Sum(s => OfferRoller.Roll(s, depth, On(BoardTier.Glider), Nothing, luck).Count(u => u.Rarity >= Rarity.Epic));
            Assert.That(Good(7, 0), Is.GreaterThan(Good(1, 0) * 1.5));
            Assert.That(Good(1, 3), Is.GreaterThan(Good(1, 0) * 1.15));
        }
    }
}
