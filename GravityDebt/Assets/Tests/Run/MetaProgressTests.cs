using System;
using System.IO;
using GravityDebt.Core;
using GravityDebt.Run;
using NUnit.Framework;

namespace GravityDebt.Run.Tests
{
    public class MetaProgressTests
    {
        const string Shoes = "meta_good_shoes";

        [Test]
        public void BuyingSpendsCoinsAndImprovesStartingStats()
        {
            var meta = new MetaProgress();
            Assert.That(meta.TryBuy(Shoes), Is.False);
            meta.Bank(60);
            Assert.That(meta.TryBuy(Shoes), Is.True);
            Assert.That(meta.BankedCoins, Is.EqualTo(10));
            Assert.That(meta.TryBuy(Shoes), Is.False);
            Assert.That(meta.StartingStats()[StatId.PopSpeed], Is.GreaterThan(BoardStats.Default()[StatId.PopSpeed]));
        }

        [Test]
        public void UnlocksStopAtTheirMaximum()
        {
            var meta = new MetaProgress();
            meta.Bank(100000);
            foreach (var unlock in MetaProgress.Unlocks)
            {
                for (int i = 0; i < unlock.MaxLevel; i++) Assert.That(meta.TryBuy(unlock.Id), Is.True);
                Assert.That(meta.TryBuy(unlock.Id), Is.False);
            }
            Assert.That(meta.TryBuy("no_such_unlock"), Is.False);
            Assert.That(meta.TryBuy(null), Is.False);
        }

        [Test]
        public void BankingIgnoresNegativesAndCannotOverflow()
        {
            var meta = new MetaProgress();
            meta.Bank(-5);
            Assert.That(meta.BankedCoins, Is.EqualTo(0));
            meta.Bank(int.MaxValue);
            meta.Bank(10);
            Assert.That(meta.BankedCoins, Is.EqualTo(int.MaxValue));
        }

        [Test]
        public void JsonRoundTrips()
        {
            var meta = new MetaProgress();
            meta.Bank(75);
            meta.TryBuy(Shoes);
            Assert.That(MetaProgress.TryFromJson(meta.ToJson(), out var loaded), Is.True);
            Assert.That(loaded.BankedCoins, Is.EqualTo(25));
            Assert.That(loaded.LevelOf(Shoes), Is.EqualTo(1));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("not json")]
        [TestCase("{\"Version\":1,\"Coins\":")]
        [TestCase("{}")]
        public void CorruptJsonGivesFreshProgress(string json)
        {
            Assert.That(MetaProgress.TryFromJson(json, out var loaded), Is.False);
            Assert.That(loaded.BankedCoins, Is.EqualTo(0));
        }

        [Test]
        public void OutOfRangeValuesAreCorrected()
        {
            const string json = "{\"Version\":1,\"Coins\":-9,\"Unlocks\":[" +
                "{\"Id\":\"meta_good_shoes\",\"Level\":99},{\"Id\":\"gone\",\"Level\":1}]}";
            Assert.That(MetaProgress.TryFromJson(json, out var loaded), Is.True);
            Assert.That(loaded.BankedCoins, Is.EqualTo(0));
            Assert.That(loaded.LevelOf(Shoes), Is.EqualTo(3));
            Assert.That(loaded.LevelOf("gone"), Is.EqualTo(0));
        }

        [Test]
        public void StoreSurvivesMissingAndCorruptFiles()
        {
            string folder = Path.Combine(Path.GetTempPath(), "gravity-debt-test-" + Guid.NewGuid().ToString("N"));
            string file = Path.Combine(folder, "progress.json");
            try
            {
                var store = new MetaStore(file);
                Assert.That(store.Load().BankedCoins, Is.EqualTo(0));

                var meta = new MetaProgress();
                meta.Bank(5);
                Assert.That(store.Save(meta), Is.True);
                meta.Bank(5);
                Assert.That(store.Save(meta), Is.True);
                Assert.That(store.Load().BankedCoins, Is.EqualTo(10));
                Assert.That(File.Exists(file + ".tmp"), Is.False);

                File.WriteAllText(file, "{ broken");
                Assert.That(store.Load().BankedCoins, Is.EqualTo(5), "falls back to the previous save");
            }
            finally
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }
    }
}
