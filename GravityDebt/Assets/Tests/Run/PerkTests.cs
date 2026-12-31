using System;
using System.Linq;
using GravityDebt.Core;
using GravityDebt.Run;
using NUnit.Framework;

namespace GravityDebt.Run.Tests
{
    /// <summary>Each conditional effect, seen from the outside: what a player would notice.</summary>
    public class PerkTests
    {
        /// <summary>A run in depth 1 that already owns these upgrades (repeat an id to stack it).</summary>
        static RunLogic With(params string[] ids) => Configured(null, ids);

        static RunLogic Configured(Action<BoardStats> change, params string[] ids)
        {
            var stats = BoardStats.Default();
            change?.Invoke(stats);
            var perks = new PerkSet();
            foreach (string id in ids)
            {
                var upgrade = UpgradeCatalog.Find(id);
                Assert.That(upgrade, Is.Not.Null, id);
                stats = upgrade.ApplyTo(stats);
                foreach (var perk in upgrade.Perks) perks.Add(perk);
            }
            var run = new RunLogic();
            run.StartRun(3, stats, perks);
            return run;
        }

        static int Land(RunLogic run, string name = "Ollie", float clean = 0.5f, int score = 100)
        {
            int before = run.State.Score;
            run.LandTrick(new TrickResult(name, score, clean));
            return run.State.Score - before;
        }

        [Test]
        public void NearMissesPayAndCloserPaysMore()
        {
            var run = With();
            Assert.That(run.NearMiss(1f), Is.True);
            int far = run.State.Score;
            run.NearMiss(0f);
            Assert.That(far, Is.GreaterThan(0));
            Assert.That(run.State.Score - far, Is.EqualTo(far * 2));
            Assert.That(new RunLogic().NearMiss(0f), Is.False);
        }

        [Test]
        public void NearMissUpgradesRaiseTheMultiplierCoinsAndClock()
        {
            var run = With("close_shave", "slipstream");
            float time = run.State.TimeLeft;
            run.NearMiss(0.5f);
            Assert.That(run.Combo.Multiplier, Is.EqualTo(1.5f));
            Assert.That(run.State.Coins, Is.EqualTo(2));
            Assert.That(run.State.TimeLeft, Is.EqualTo(time + 3f));
        }

        [Test]
        public void BoostersExtendTheComboAndDoubleTheNextTrickOnly()
        {
            var run = With("quiet_bearings", "ring_runner", "toll_road");
            int plain = Land(With(), "A");
            Land(run, "A");
            run.UseBooster();
            Assert.That(run.Combo.TimeLeft, Is.EqualTo(ComboTracker.Window + 2f));
            Assert.That(run.State.Coins, Is.EqualTo(3));
            run.Combo.Drop();
            Assert.That(Land(run, "B"), Is.EqualTo(plain * 2));
            run.Combo.Drop();
            Assert.That(Land(run, "C"), Is.EqualTo(plain));
        }

        [Test]
        public void EnemiesGivePointsTimeAndCoins()
        {
            var run = With("ricochet", "bounty_slip");
            float time = run.State.TimeLeft;
            run.DestroyEnemy();
            Assert.That(run.State.Score, Is.EqualTo(RunLogic.EnemyPoints));
            Assert.That(run.State.TimeLeft, Is.EqualTo(time + 6f));
            Assert.That(run.State.Coins, Is.EqualTo(6));
        }

        [Test]
        public void EarnedTimeIsCappedPerDistrict()
        {
            var run = With("coin_clock");
            float time = run.State.TimeLeft;
            for (int i = 0; i < 200; i++) run.CollectCoins(1);
            Assert.That(run.State.TimeLeft, Is.EqualTo(time + RunLogic.MaxEarnedSeconds));
        }

        [Test]
        public void EveryFifthTrickPaysMore()
        {
            RunLogic plain = With(), beat = With("fifth_beat");
            for (int i = 1; i <= 10; i++)
            {
                int expected = Land(plain, "T" + i);
                Assert.That(Land(beat, "T" + i), Is.EqualTo(i % 5 == 0 ? expected * 2.5 : expected).Within(1.0), "trick " + i);
            }
        }

        [Test]
        public void ThreeDifferentTricksInARowPayCoins()
        {
            var run = With("mixed_bag");
            foreach (string name in new[] { "A", "B", "A", "C" }) Land(run, name);
            Assert.That(run.State.Coins, Is.EqualTo(0), "the repeat starts the count again");
            Land(run, "D");
            Assert.That(run.State.Coins, Is.EqualTo(5));
        }

        [Test]
        public void LowTimeAndLastHealthPayMore()
        {
            int plain = Land(With());
            var late = With("last_light");
            Assert.That(Land(late), Is.EqualTo(plain));
            late.Tick(DepthRules.TimeLimit(1) - 20f);
            Assert.That(Land(late, "B"), Is.EqualTo(plain * 2));

            var ice = Configured(s => s[StatId.MaxHealth] = 1f, "thin_ice");
            Assert.That(Land(ice), Is.EqualTo(plain * 2.2).Within(1.0));
        }

        [Test]
        public void TrickKindsArePaidSeparately()
        {
            int plain = Land(With());
            Assert.That(Land(With("frictionless_lease"), "Boardslide"), Is.EqualTo(plain * 1.8).Within(1.0));
            Assert.That(Land(With("frictionless_lease"), "Kickflip"), Is.EqualTo(plain));
            Assert.That(Land(With("gyro_core"), "360 Ollie"), Is.EqualTo(plain * 1.8).Within(1.0));
            Assert.That(Land(With("line_worker"), "Kickflip + 50-50 + Ollie"), Is.EqualTo(plain * 1.8).Within(1.0));
        }

        [Test]
        public void GrindsAddStepsCoinsAndTime()
        {
            var run = With("iron_handshake", "copper_thief", "clockwork_rails");
            float time = run.State.TimeLeft;
            Land(run, "50-50");
            Assert.That(run.Combo.Chain, Is.EqualTo(3));
            Assert.That(run.State.Coins, Is.EqualTo(3));
            Assert.That(run.State.TimeLeft, Is.EqualTo(time + 3f));
        }

        [Test]
        public void ComboCoinsNeedACleanFinish()
        {
            var run = With("payday_line");
            for (int i = 0; i < 4; i++) Land(run, "T" + i);
            run.Tick(ComboTracker.Window + 1f);
            Assert.That(run.State.Coins, Is.EqualTo(4));
            for (int i = 0; i < 4; i++) Land(run, "T" + i);
            run.Bail();
            run.Tick(1f);
            Assert.That(run.State.Coins, Is.EqualTo(4));
        }

        [Test]
        public void TenthTrickHeals()
        {
            var run = With("ten_count");
            run.Bail();
            for (int i = 0; i < 9; i++) Land(run, "T" + i);
            Assert.That(run.State.Health, Is.EqualTo(2));
            Land(run, "T9");
            Assert.That(run.State.Health, Is.EqualTo(3));
        }

        [Test]
        public void SecondWindAndComboKeeperWorkOncePerDistrict()
        {
            var run = Configured(s => s.Abilities = Ability.SecondWind | Ability.ComboKeeper);
            Land(run);
            run.Bail();
            Assert.That(run.State.Health, Is.EqualTo(3));
            Assert.That(run.Combo.Chain, Is.EqualTo(1));
            run.Tick(RunLogic.BailGrace);
            run.Bail();
            Assert.That(run.State.Health, Is.EqualTo(2));
            Assert.That(run.Combo.Chain, Is.EqualTo(0));

            Land(run, "Goal", 1f, 100000);
            run.ReachExit();
            run.ChooseUpgrade(0);
            int health = run.State.Health;
            run.Bail();
            Assert.That(run.State.Health, Is.EqualTo(health), "ready again in the next district");
        }

        [Test]
        public void SpareLifeNeedsCoins()
        {
            var poor = Configured(s => s[StatId.MaxHealth] = 1f, "spare_life");
            poor.CollectCoins(24);
            poor.Bail();
            Assert.That(poor.State.Phase, Is.EqualTo(RunPhase.GameOver));

            var rich = Configured(s => s[StatId.MaxHealth] = 1f, "spare_life");
            rich.CollectCoins(100);
            rich.Bail();
            Assert.That(rich.State.Phase, Is.EqualTo(RunPhase.Riding));
            Assert.That(rich.State.Coins, Is.EqualTo(75));
            Assert.That(rich.State.Health, Is.EqualTo(1));
            rich.Tick(RunLogic.BailGrace);
            rich.Bail();
            Assert.That(rich.State.Phase, Is.EqualTo(RunPhase.GameOver), "once per district");
        }

        [Test]
        public void OverdraftWorksOnce()
        {
            var run = With("overdraft");
            run.Tick(1000f);
            Assert.That(run.State.Phase, Is.EqualTo(RunPhase.Riding));
            Assert.That(run.State.TimeLeft, Is.EqualTo(30f));
            run.Tick(31f);
            Assert.That(run.State.Phase, Is.EqualTo(RunPhase.GameOver));
        }

        [Test]
        public void ContractsChangeGoalsClocksAndCoins()
        {
            var run = With("double_or_nothing", "short_lease");
            Assert.That(run.State.ScoreGoal, Is.EqualTo(DepthRules.ScoreGoal(1) * 1.4).Within(26.0));
            Assert.That(run.State.TimeLeft, Is.EqualTo(DepthRules.TimeLimit(1) * 0.8f).Within(0.01f));
            run.CollectCoins(7);
            Assert.That(run.State.Coins, Is.EqualTo(14));
            Assert.That(With("debt_forgiven").State.ScoreGoal, Is.LessThan(DepthRules.ScoreGoal(1) * 0.8f));
        }

        [Test]
        public void PartCoinsAreCarriedOver()
        {
            var perks = new PerkSet();
            perks.Add(new PerkChange(Perk.CoinPercent, 20f));
            var run = new RunLogic();
            run.StartRun(1, BoardStats.Default(), perks);
            for (int i = 0; i < 50; i++) run.CollectCoins(1);
            Assert.That(run.State.Coins, Is.EqualTo(60));
        }

        [Test]
        public void ExitPaysAndCleanDistrictsRaiseScore()
        {
            var run = With("early_checkout", "clean_record");
            Land(run, "Goal", 1f, run.State.ScoreGoal);
            run.Tick(20f);
            run.ReachExit();
            Assert.That(run.State.Coins, Is.EqualTo((int)((DepthRules.TimeLimit(1) - 20f) / 4f)));
            Assert.That(run.State.CleanDistrictBonus, Is.EqualTo(30f));
        }

        [Test]
        public void AFinishedDistrictLeavesNoPerksForTheNextRun()
        {
            var run = With("steep_stairs", "no_ceiling");
            run.ReturnToMenu();
            run.StartRun(1, BoardStats.Default());
            Assert.That(Enum.GetValues(typeof(Perk)).Cast<Perk>().All(p => run.State.Perks[p] == 0f), Is.True);
        }

        [Test]
        public void ThirdPickOfAFamilyEarnsItsSetOnce()
        {
            int completed = 0;
            for (int seed = 0; seed < 300 && completed < 20; seed++)
            {
                var run = new RunLogic();
                run.StartRun(seed, BoardStats.Default());
                for (int depth = 1; depth < DepthRules.DepthCount; depth++)
                {
                    Land(run, "Goal", 1f, 1000000);
                    run.ReachExit();
                    // Follow whichever family is furthest along.
                    var offers = run.State.Offers.Select(o => UpgradeCatalog.Find(o.Id)).ToList();
                    int best = Enumerable.Range(0, 3).OrderByDescending(i => offers[i].Family.HasValue
                        ? UpgradeCatalog.FamilyCount(offers[i].Family.Value, run.State.Owned) : -1).First();
                    run.ChooseUpgrade(best);
                }
                foreach (Family family in Enum.GetValues(typeof(Family)))
                {
                    bool earned = UpgradeCatalog.FamilyCount(family, run.State.Owned) >= Upgrade.SetSize;
                    Assert.That(run.State.Sets.Count(f => f == family), Is.EqualTo(earned ? 1 : 0), "seed " + seed + " " + family);
                    if (earned) completed++;
                }

                // Stats must be exactly the picks, in order, plus the set bonuses; perks add up in any order.
                foreach (Perk perk in Enum.GetValues(typeof(Perk)))
                {
                    float expected = run.State.Owned.Sum(o => o.Value * Sum(UpgradeCatalog.Find(o.Key), perk))
                        + run.State.Sets.Sum(f => Sum(UpgradeCatalog.SetBonus(f), perk));
                    Assert.That(run.State.Perks[perk], Is.EqualTo(expected).Within(0.001f), perk.ToString());
                }
            }
            Assert.That(completed, Is.GreaterThanOrEqualTo(20));
        }

        static float Sum(Upgrade upgrade, Perk perk) => upgrade.Perks.Where(p => p.Perk == perk).Sum(p => p.Value);

        [Test]
        public void HandMeDownStartsWithAnUpgradeOfTheRightRarity()
        {
            for (int level = 1; level <= 2; level++)
                for (int seed = 0; seed < 50; seed++)
                {
                    var perks = new PerkSet();
                    perks.Add(new PerkChange(Perk.StartingUpgrade, level));
                    var run = new RunLogic();
                    run.StartRun(seed, BoardStats.Default(), perks);
                    Assert.That(run.State.Owned.Count, Is.EqualTo(1));
                    Assert.That(UpgradeCatalog.Find(run.State.Owned.Keys.First()).Rarity,
                        Is.EqualTo(level == 1 ? Rarity.Common : Rarity.Rare));
                    Assert.That(run.State.Health, Is.EqualTo((int)run.State.Stats[StatId.MaxHealth]));
                }
        }
    }
}
