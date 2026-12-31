using System;
using System.IO;
using System.Linq;
using GravityDebt.Core;
using GravityDebt.Run;
using NUnit.Framework;

namespace GravityDebt.Run.Tests
{
    public class ShopTests
    {
        static Shop Rich(out MetaProgress meta, int coins = 100000)
        {
            meta = new MetaProgress();
            meta.Bank(coins);
            return new Shop(meta);
        }

        static ShopItem Item(IShop shop, string id) => shop.Items.Single(i => i.Id == id);

        [Test]
        public void StockIsCompleteWithFreeLooksEquipped()
        {
            var shop = new Shop(new MetaProgress());
            Assert.That(shop.Items.Select(i => i.Id).Distinct().Count(), Is.EqualTo(shop.Items.Count));
            Assert.That(shop.Items.Count(i => i.Category == ShopCategory.Upgrade), Is.GreaterThanOrEqualTo(10));
            foreach (var category in BoardLooks.Categories)
            {
                var items = shop.Items.Where(i => i.Category == category).ToList();
                Assert.That(items.Count(i => i.Equipped), Is.EqualTo(1), category.ToString());
                Assert.That(items.Any(i => i.Owned) && items.Any(i => !i.Owned), Is.True, category.ToString());
                if (category < ShopCategory.Pattern) Assert.That(items.Select(i => i.Swatch).Distinct().Count(), Is.GreaterThanOrEqualTo(10));
            }
            Assert.That(shop.Items.Where(i => i.Category == ShopCategory.Pattern).Select(i => i.Value), Is.EquivalentTo(Enumerable.Range(0, 7)));
            Assert.That(shop.Items.Where(i => i.Category == ShopCategory.Shape).Select(i => i.Value), Is.EquivalentTo(Enumerable.Range(0, 5)));

            var plain = new BoardStyle();
            Assert.That(shop.Style.Deck, Is.EqualTo(plain.Deck));
            Assert.That(shop.Style.Trail, Is.EqualTo(plain.Trail));
            Assert.That(shop.Style.Pattern, Is.EqualTo(plain.Pattern));
        }

        [Test]
        public void BuyingALookEquipsItAndTakesTheCoins()
        {
            var shop = Rich(out _, 200);
            int cost = Item(shop, "pattern_flames").Cost;
            Assert.That(shop.Equip("pattern_flames"), Is.False, "not owned yet");
            Assert.That(shop.Buy("pattern_flames"), Is.True);
            Assert.That(shop.BankedCoins, Is.EqualTo(200 - cost));
            Assert.That(shop.Style.Pattern, Is.EqualTo(5));
            Assert.That(Item(shop, "pattern_flames").Equipped, Is.True);
            Assert.That(Item(shop, "pattern_flames").Cost, Is.EqualTo(0));
            Assert.That(shop.Buy("pattern_flames"), Is.False, "already owned");
            Assert.That(shop.Buy("shape_coffin"), Is.False, "too expensive");
            Assert.That(shop.Equip("pattern_plain"), Is.True);
            Assert.That(shop.Style.Pattern, Is.EqualTo(0));
            Assert.That(shop.Buy(null) || shop.Buy("nonsense") || shop.Equip(null) || shop.Equip("meta_warm_legs"), Is.False);
        }

        [Test]
        public void EveryUpgradeLevelDoesSomething()
        {
            var shop = Rich(out var meta);
            foreach (var item in shop.Items.Where(i => i.Category == ShopCategory.Upgrade))
                for (int level = 1; level <= item.MaxLevel; level++)
                {
                    var stats = meta.StartingStats();
                    var perks = meta.StartingPerks();
                    Assert.That(item.Cost, Is.GreaterThan(0), item.Id);
                    Assert.That(shop.Buy(item.Id), Is.True, item.Id);
                    Assert.That(item.Level, Is.EqualTo(level));
                    var newStats = meta.StartingStats();
                    var newPerks = meta.StartingPerks();
                    bool changed = newStats.Abilities != stats.Abilities
                        || Enum.GetValues(typeof(StatId)).Cast<StatId>().Any(s => newStats[s] != stats[s])
                        || Enum.GetValues(typeof(Perk)).Cast<Perk>().Any(p => newPerks[p] != perks[p]);
                    Assert.That(changed, Is.True, item.Id + " level " + level);
                    if (level == item.MaxLevel) Assert.That(item.Cost, Is.EqualTo(0), item.Id);
                }
        }

        [Test]
        public void TheFirstPurchaseIsWithinReach()
        {
            var shop = new Shop(new MetaProgress());
            Assert.That(shop.Items.Where(i => i.Category == ShopCategory.Upgrade).Min(i => i.Cost), Is.LessThanOrEqualTo(30));
        }

        [Test]
        public void ChangedFiresAfterBuyEquipAndBankingOnly()
        {
            int saves = 0, changes = 0;
            var shop = new Shop(new MetaProgress(), _ => saves++);
            shop.Changed += () => { changes++; Assert.That(saves, Is.EqualTo(changes), "saved first"); };
            shop.Buy("deck_voltage");
            Assert.That(changes, Is.EqualTo(0), "could not afford it");
            shop.Bank(500);
            shop.Buy("deck_voltage");
            shop.Equip("deck_slate");
            shop.Bank(0);
            Assert.That(changes, Is.EqualTo(3));
        }

        [Test]
        public void EverythingSurvivesASaveFile()
        {
            string folder = Path.Combine(Path.GetTempPath(), "gravity-debt-test-" + Guid.NewGuid().ToString("N"));
            try
            {
                var store = new MetaStore(Path.Combine(folder, "progress.json"));
                var shop = new Shop(store.Load(), m => store.Save(m));
                shop.Bank(1000);
                shop.Buy("wheels_steel");
                shop.Buy("shape_fish");
                shop.Buy("trail_acid");
                shop.Equip("trail_frost");
                shop.Buy("meta_pocket_watch");

                var again = new Shop(store.Load());
                Assert.That(again.BankedCoins, Is.EqualTo(shop.BankedCoins));
                Assert.That(Item(again, "wheels_steel").Equipped, Is.True);
                Assert.That(Item(again, "trail_acid").Owned, Is.True);
                Assert.That(Item(again, "trail_frost").Equipped, Is.True);
                Assert.That(again.Style.Shape, Is.EqualTo(2));
                Assert.That(Item(again, "meta_pocket_watch").Level, Is.EqualTo(1));
            }
            finally
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [Test]
        public void OldSavesKeepCoinsAndUnlocks()
        {
            const string old = "{\"Version\":1,\"Coins\":321,\"Unlocks\":[{\"Id\":\"meta_thick_skin\",\"Level\":2}," +
                "{\"Id\":\"meta_warm_legs\",\"Level\":3},{\"Id\":\"meta_good_shoes\",\"Level\":3}," +
                "{\"Id\":\"meta_steady_eye\",\"Level\":3},{\"Id\":\"meta_local_name\",\"Level\":3}]}";
            Assert.That(MetaProgress.TryFromJson(old, out var meta), Is.True);
            Assert.That(meta.BankedCoins, Is.EqualTo(321));
            Assert.That(meta.LevelOf("meta_thick_skin"), Is.EqualTo(2));
            foreach (string id in new[] { "meta_warm_legs", "meta_good_shoes", "meta_steady_eye", "meta_local_name" })
                Assert.That(meta.LevelOf(id), Is.EqualTo(3), id);
            Assert.That(new Shop(meta).Style.Deck, Is.EqualTo(new BoardStyle().Deck));
            Assert.That(meta.ToJson().Replace(" ", ""), Does.Contain("\"Version\":2"));
        }

        [Test]
        public void UnownedOrUnknownEquippedLooksAreIgnored()
        {
            const string json = "{\"Version\":2,\"Coins\":0,\"Looks\":[\"gone\"],\"Equipped\":[\"deck_voltage\",\"gone\",\"deck_slate\"]}";
            Assert.That(MetaProgress.TryFromJson(json, out var meta), Is.True);
            Assert.That(meta.EquippedLook(ShopCategory.Deck).Id, Is.EqualTo("deck_slate"));
        }
    }
}
