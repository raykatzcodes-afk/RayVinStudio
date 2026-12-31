using System;
using System.IO;
using System.Linq;
using GravityDebt.Core;
using GravityDebt.Run;
using NUnit.Framework;

namespace GravityDebt.Run.Tests
{
    public class RecordsTests
    {
        static RunLogic Started(PlayerRecords records = null)
        {
            var run = new RunLogic();
            run.StartRun(4, BoardStats.Default(), null, records);
            return run;
        }

        static void Land(RunLogic run, string name, int score, float clean = 1f) =>
            run.LandTrick(new TrickResult(name, score, clean));

        [Test]
        public void TheBestLineIsListedTrickByTrick()
        {
            var run = Started();
            Land(run, "A", 100);
            Land(run, "B", 200, 0.5f);
            Land(run, "C", 100);
            run.Tick(ComboTracker.Window + 1f);
            Land(run, "D", 120);

            var recap = run.Log.Recap;
            Assert.That(recap.BestLine.Select(t => t.Name), Is.EqualTo(new[] { "A", "B", "C" }));
            var b = recap.BestLine[1];
            Assert.That(b.BaseScore, Is.EqualTo(200));
            Assert.That(b.Multiplier, Is.EqualTo(1.25f));
            Assert.That(b.Cleanliness, Is.EqualTo(0.5f));
            Assert.That(b.FinalScore, Is.EqualTo(188).Within(1));
            Assert.That(recap.BestLineScore, Is.EqualTo(recap.BestLine.Sum(t => t.FinalScore)));
            Assert.That(recap.LongestCombo, Is.EqualTo(3));
            Assert.That(recap.BestTrick.Name, Is.EqualTo("B"));
        }

        [Test]
        public void ABailStartsANewLineUnlessTheComboIsKept()
        {
            var run = Started();
            Land(run, "A", 100);
            run.Bail();
            Land(run, "B", 100);
            Assert.That(run.Log.Recap.LongestCombo, Is.EqualTo(1));

            var stats = BoardStats.Default();
            stats.Abilities = Ability.ComboKeeper;
            var keeper = new RunLogic();
            keeper.StartRun(4, stats);
            Land(keeper, "A", 100);
            keeper.Bail();
            Land(keeper, "B", 100);
            Assert.That(keeper.Log.Recap.LongestCombo, Is.EqualTo(2));
        }

        [Test]
        public void NewFlagsCompareWithTheRecordsFromBefore()
        {
            var old = new PlayerRecords
            {
                BestRunScore = 250, LongestCombo = 2, BestLineScore = 100000, DeepestDistrict = 5,
                BestTrick = new TrickEntry { Name = "Old", BaseScore = 150, FinalScore = 150 }
            };
            var run = Started(old);
            Land(run, "A", 150);
            var recap = run.Log.Recap;
            Assert.That(recap.NewBestTrick || recap.NewBestRun || recap.NewLongestCombo || recap.NewBestLine, Is.False, "a tie is not a record");
            Land(run, "B", 150);
            Land(run, "C", 150);
            Assert.That(recap.NewBestTrick && recap.NewBestRun && recap.NewLongestCombo, Is.True);
            Assert.That(recap.NewBestLine, Is.False);

            var live = run.Log.Records;
            Assert.That(live.BestTrick.Name, Is.EqualTo("C"));
            Assert.That(live.BestRunScore, Is.EqualTo(run.State.TotalScore));
            Assert.That(live.LongestCombo, Is.EqualTo(3));
            Assert.That(live.BestLineScore, Is.EqualTo(100000));
            Assert.That(live.DeepestDistrict, Is.EqualTo(5));
            Assert.That(old.LongestCombo, Is.EqualTo(2), "the saved object is left alone");
        }

        [Test]
        public void ANewRunStartsAFreshRecap()
        {
            var run = Started();
            Land(run, "A", 100);
            run.ReturnToMenu();
            Assert.That(run.Log.Recap.BestTrick.Name, Is.EqualTo("A"), "readable on the end screen");
            run.StartRun(5, BoardStats.Default());
            Assert.That(run.Log.Recap.BestTrick, Is.Null);
            Assert.That(run.Log.Recap.BestLine, Is.Empty);
        }

        [Test]
        public void RecordsSurviveASaveEvenWithoutCoins()
        {
            string folder = Path.Combine(Path.GetTempPath(), "gravity-debt-test-" + Guid.NewGuid().ToString("N"));
            try
            {
                var store = new MetaStore(Path.Combine(folder, "progress.json"));
                var shop = new Shop(store.Load(), m => store.Save(m));
                var run = Started();
                Land(run, "Kickflip + 50-50", 400, 0.75f);
                shop.FinishRun(0, run.Log.Records);

                var loaded = store.Load().Records;
                Assert.That(loaded.BestTrick.Name, Is.EqualTo("Kickflip + 50-50"));
                Assert.That(loaded.BestTrick.BaseScore, Is.EqualTo(400));
                Assert.That(loaded.BestTrick.Cleanliness, Is.EqualTo(0.75f));
                Assert.That(loaded.BestRunScore, Is.EqualTo(run.State.TotalScore));
                Assert.That(loaded.LongestCombo, Is.EqualTo(1));
                Assert.That(loaded.DeepestDistrict, Is.EqualTo(1));
            }
            finally
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [Test]
        public void VersionTwoSavesKeepEverything()
        {
            const string old = "{\"Version\":2,\"Coins\":77,\"Unlocks\":[{\"Id\":\"meta_rail_wax\",\"Level\":2}]," +
                "\"Looks\":[\"deck_plum\",\"shape_fish\"],\"Equipped\":[\"deck_plum\",\"shape_fish\"]}";
            Assert.That(MetaProgress.TryFromJson(old, out var meta), Is.True);
            Assert.That(meta.BankedCoins, Is.EqualTo(77));
            Assert.That(meta.LevelOf("meta_rail_wax"), Is.EqualTo(2));
            Assert.That(meta.EquippedLook(ShopCategory.Deck).Id, Is.EqualTo("deck_plum"));
            Assert.That(meta.EquippedLook(ShopCategory.Shape).Id, Is.EqualTo("shape_fish"));
            Assert.That(meta.Records.BestRunScore, Is.EqualTo(0));
            Assert.That(meta.Records.BestTrick, Is.Not.Null);
        }

        [Test]
        public void DamagedRecordsAreCorrected()
        {
            const string json = "{\"Version\":3,\"Coins\":1,\"Records\":{\"BestRunScore\":-4,\"DeepestDistrict\":99," +
                "\"BestTrick\":{\"BaseScore\":-1,\"Cleanliness\":7,\"Multiplier\":0}}}";
            Assert.That(MetaProgress.TryFromJson(json, out var meta), Is.True);
            Assert.That(meta.Records.BestRunScore, Is.EqualTo(0));
            Assert.That(meta.Records.DeepestDistrict, Is.EqualTo(DepthRules.DepthCount));
            Assert.That(meta.Records.BestTrick.Cleanliness, Is.EqualTo(1f));
            Assert.That(meta.Records.BestTrick.Multiplier, Is.EqualTo(1f));
        }

        [Test]
        public void TheComboBarIsNeverMoreThanFull()
        {
            var combo = new ComboTracker();
            Assert.That(combo.TimeMax, Is.EqualTo(ComboTracker.Window));
            combo.Land(new TrickResult("A", 100, 1f), 1f);
            combo.Extend(2f);
            Assert.That(combo.TimeMax, Is.EqualTo(combo.TimeLeft));
            combo.Tick(1f);
            Assert.That(combo.TimeLeft, Is.LessThan(combo.TimeMax));
        }
    }
}
