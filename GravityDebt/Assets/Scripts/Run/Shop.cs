using System;
using System.Collections.Generic;
using GravityDebt.Core;

namespace GravityDebt.Run
{
    /// <summary>
    /// The menu shop on top of MetaProgress. Every change is saved before Changed is raised. The items are the same
    /// objects for the shop's lifetime, updated in place.
    /// </summary>
    public sealed class Shop : IShop
    {
        readonly MetaProgress meta;
        readonly Action<MetaProgress> save;
        readonly List<ShopItem> items = new List<ShopItem>();

        /// <summary>save is called after every change, and may be null for a shop that is not kept.</summary>
        public Shop(MetaProgress meta, Action<MetaProgress> save = null)
        {
            this.meta = meta ?? throw new ArgumentNullException(nameof(meta));
            this.save = save;
            foreach (var unlock in MetaProgress.Unlocks)
                items.Add(new ShopItem
                {
                    Id = unlock.Id, Title = unlock.Title, Description = unlock.Description,
                    Category = ShopCategory.Upgrade, MaxLevel = unlock.MaxLevel
                });
            foreach (var look in BoardLooks.All)
                items.Add(new ShopItem
                {
                    Id = look.Id, Title = look.Title, Description = look.Description,
                    Category = look.Category, Swatch = look.Color, Value = look.Value
                });
            Refresh();
        }

        public event Action Changed;
        public int BankedCoins => meta.BankedCoins;
        public IReadOnlyList<ShopItem> Items => items;

        /// <summary>The equipped looks. A new object each time, so callers may keep or change it.</summary>
        public BoardStyle Style
        {
            get
            {
                var style = new BoardStyle();
                foreach (var category in BoardLooks.Categories) meta.EquippedLook(category).ApplyTo(style);
                return style;
            }
        }

        /// <summary>Buys the next level of an upgrade, or a look, which is then equipped.</summary>
        public bool Buy(string id) => Commit(meta.TryBuy(id) || meta.TryBuyLook(id));

        /// <summary>Only for owned looks; upgrades always count.</summary>
        public bool Equip(string id) => Commit(meta.TryEquip(id));

        /// <summary>Banks a run's coins and keeps its bests, saving once.</summary>
        internal void FinishRun(int coins, PlayerRecords records)
        {
            meta.Records = records;
            if (coins > 0) Bank(coins);
            else save?.Invoke(meta);
        }

        internal void Bank(int coins)
        {
            if (coins <= 0) return;
            meta.Bank(coins);
            Commit(true);
        }

        bool Commit(bool changed)
        {
            if (!changed) return false;
            Refresh();
            save?.Invoke(meta);
            Changed?.Invoke();
            return true;
        }

        void Refresh()
        {
            foreach (var item in items)
            {
                if (item.Category == ShopCategory.Upgrade)
                {
                    item.Level = meta.LevelOf(item.Id);
                    item.Owned = item.Equipped = item.Level > 0;
                    item.Cost = Math.Max(0, MetaProgress.Find(item.Id).CostAfter(item.Level));
                    continue;
                }
                item.Owned = meta.OwnsLook(item.Id);
                item.Equipped = meta.EquippedLook(item.Category).Id == item.Id;
                item.Level = item.Owned ? 1 : 0;
                item.Cost = item.Owned ? 0 : BoardLooks.Find(item.Id).Cost;
            }
        }
    }
}
