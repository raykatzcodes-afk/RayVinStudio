using System;
using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Run
{
    /// <summary>A permanent bonus bought with banked coins, one level at a time.</summary>
    public sealed class MetaUnlock
    {
        readonly int[] costs;
        readonly StatChange? change;
        readonly PerkChange? perk;
        readonly Ability ability;

        public string Id { get; }
        public string Title { get; }
        /// <summary>What each level gives.</summary>
        public string Description { get; }
        public int MaxLevel => costs.Length;

        internal MetaUnlock(string id, string title, StatChange change, params int[] costs)
            : this(id, title, StatText.Describe(change) + " per level.", costs) { this.change = change; }

        internal MetaUnlock(string id, string title, string description, PerkChange perk, params int[] costs)
            : this(id, title, description, costs) { this.perk = perk; }

        internal MetaUnlock(string id, string title, string description, Ability ability, params int[] costs)
            : this(id, title, description, costs) { this.ability = ability; }

        MetaUnlock(string id, string title, string description, int[] costs)
        { Id = id; Title = title; Description = description; this.costs = costs; }

        /// <summary>Price of the level after this one, or -1 when there is none.</summary>
        public int CostAfter(int level) => level >= 0 && level < costs.Length ? costs[level] : -1;

        internal void Apply(BoardStats stats, int level)
        {
            for (int i = 0; i < level; i++) change?.ApplyTo(stats);
            if (level > 0) stats.Abilities |= ability;
        }

        internal void Apply(PerkSet perks, int level)
        {
            for (int i = 0; i < level; i++)
                if (perk.HasValue) perks.Add(perk.Value);
        }
    }

    /// <summary>Banked coins, permanent unlocks and board looks. Knows JSON but not the disk; see MetaStore.</summary>
    public sealed class MetaProgress
    {
        /// <summary>1 had coins and unlocks only; 2 added looks; 3 added records.</summary>
        const int CurrentVersion = 3;

        public static IReadOnlyList<MetaUnlock> Unlocks { get; } = new[]
        {
            // These five ids are in version 1 saves. Never lower their number of levels.
            new MetaUnlock("meta_thick_skin", "Thick Skin", new StatChange(StatId.MaxHealth, StatOp.Add, 1f), 120, 350),
            new MetaUnlock("meta_warm_legs", "Warm Legs", new StatChange(StatId.PushAcceleration, StatOp.Multiply, 1.12f), 30, 80, 180),
            new MetaUnlock("meta_good_shoes", "Good Shoes", new StatChange(StatId.PopSpeed, StatOp.Multiply, 1.08f), 40, 110, 220),
            new MetaUnlock("meta_steady_eye", "Steady Eye", new StatChange(StatId.BailTolerance, StatOp.Multiply, 1.1f), 40, 100, 200),
            new MetaUnlock("meta_local_name", "Local Name", new StatChange(StatId.ScoreMultiplier, StatOp.Add, 0.1f), 60, 160, 320),

            new MetaUnlock("meta_smooth_bearings", "Smooth Bearings", new StatChange(StatId.TopSpeed, StatOp.Multiply, 1.08f), 40, 100, 200),
            new MetaUnlock("meta_rail_wax", "Rail Wax", new StatChange(StatId.GrindFriction, StatOp.Multiply, 0.75f), 30, 80, 160),
            new MetaUnlock("meta_pocket_watch", "Pocket Watch", "Every district starts with 8 more seconds per level.",
                new PerkChange(Perk.ClockSeconds, 8f), 50, 130, 260),
            new MetaUnlock("meta_long_breath", "Long Breath", "Combos last 0.5 s longer per level.",
                new PerkChange(Perk.ComboSeconds, 0.5f), 50, 120, 240),
            new MetaUnlock("meta_deep_pockets", "Deep Pockets", "Coins are worth 20% more per level.",
                new PerkChange(Perk.CoinPercent, 20f), 60, 150, 300),
            new MetaUnlock("meta_better_dealer", "Better Dealer", "Upgrade offers are rarer, as if one district deeper per level.",
                new PerkChange(Perk.OfferLuck, 1f), 80, 180, 360),
            new MetaUnlock("meta_hand_me_down", "Hand-me-down", "Start each run with a random Common upgrade; level 2 makes it Rare.",
                new PerkChange(Perk.StartingUpgrade, 1f), 150, 350),
            new MetaUnlock("meta_coin_magnet", "Lucky Magnet", "Start each run with nearby coins flying to you.",
                Ability.CoinMagnet, 250),
            new MetaUnlock("meta_second_wind", "Good Neighbours", "Start each run with Second Wind: the first bail in each district costs no health.",
                Ability.SecondWind, 500),
        };

        readonly Dictionary<string, int> levels = new Dictionary<string, int>();

        readonly HashSet<string> looks = new HashSet<string>();
        readonly Dictionary<ShopCategory, string> equipped = new Dictionary<ShopCategory, string>();

        public int BankedCoins { get; private set; }

        PlayerRecords records = new PlayerRecords();

        /// <summary>Bests across all runs. Setting stores a corrected copy.</summary>
        public PlayerRecords Records
        {
            get => records;
            internal set => records = RunLog.Clean(value);
        }

        public static MetaUnlock Find(string id)
        {
            foreach (var unlock in Unlocks)
                if (unlock.Id == id) return unlock;
            return null;
        }

        public int LevelOf(string id) => id != null && levels.TryGetValue(id, out int level) ? level : 0;

        public void Bank(int coins)
        {
            if (coins > 0) BankedCoins = (int)Math.Min(int.MaxValue, (long)BankedCoins + coins);
        }

        public bool CanBuy(string id)
        {
            var unlock = Find(id);
            if (unlock == null) return false;
            int cost = unlock.CostAfter(LevelOf(id));
            return cost >= 0 && BankedCoins >= cost;
        }

        public bool TryBuy(string id)
        {
            if (!CanBuy(id)) return false;
            int level = LevelOf(id);
            BankedCoins -= Find(id).CostAfter(level);
            levels[id] = level + 1;
            return true;
        }

        /// <summary>Default stats with every bought unlock and the equipped deck shape applied. A new object each time.</summary>
        public BoardStats StartingStats()
        {
            var stats = BoardStats.Default();
            foreach (var unlock in Unlocks) unlock.Apply(stats, LevelOf(unlock.Id));
            EquippedLook(ShopCategory.Shape).ApplyTo(stats);
            return stats;
        }

        /// <summary>Rule changes from bought unlocks, for RunLogic.StartRun. A new object each time.</summary>
        public PerkSet StartingPerks()
        {
            var perks = new PerkSet();
            foreach (var unlock in Unlocks) unlock.Apply(perks, LevelOf(unlock.Id));
            return perks;
        }

        public bool OwnsLook(string id)
        {
            var look = BoardLooks.Find(id);
            return look != null && (look.Cost == 0 || looks.Contains(id));
        }

        /// <summary>The look worn in a category: the first free one until something else is equipped.</summary>
        public BoardLook EquippedLook(ShopCategory category) =>
            (equipped.TryGetValue(category, out string id) ? BoardLooks.Find(id) : null) ?? BoardLooks.DefaultFor(category);

        /// <summary>Buys a look and puts it on.</summary>
        public bool TryBuyLook(string id)
        {
            var look = BoardLooks.Find(id);
            if (look == null || OwnsLook(id) || BankedCoins < look.Cost) return false;
            BankedCoins -= look.Cost;
            looks.Add(id);
            return TryEquip(id);
        }

        public bool TryEquip(string id)
        {
            if (!OwnsLook(id)) return false;
            equipped[BoardLooks.Find(id).Category] = id;
            return true;
        }

        public string ToJson()
        {
            var data = new SaveData { Version = CurrentVersion, Coins = BankedCoins, Records = records };
            foreach (var pair in levels)
                data.Unlocks.Add(new SavedUnlock { Id = pair.Key, Level = pair.Value });
            data.Looks.AddRange(looks);
            data.Equipped.AddRange(equipped.Values);
            return JsonUtility.ToJson(data, true);
        }

        /// <summary>False, with fresh progress, if the text is not a save. Out-of-range values are corrected.</summary>
        public static bool TryFromJson(string json, out MetaProgress progress)
        {
            progress = new MetaProgress();
            if (string.IsNullOrWhiteSpace(json)) return false;

            SaveData data;
            try { data = JsonUtility.FromJson<SaveData>(json); }
            catch (ArgumentException) { return false; }
            if (data == null || data.Version < 1) return false;

            progress.BankedCoins = Mathf.Max(0, data.Coins);
            foreach (var saved in data.Unlocks ?? new List<SavedUnlock>())
            {
                var unlock = saved == null ? null : Find(saved.Id);
                if (unlock == null) continue;
                int level = Mathf.Clamp(saved.Level, 0, unlock.MaxLevel);
                if (level > 0) progress.levels[unlock.Id] = level;
            }
            // Version 1 saves have neither list, which leaves the free looks on.
            foreach (string id in data.Looks ?? new List<string>())
                if (BoardLooks.Find(id) != null) progress.looks.Add(id);
            foreach (string id in data.Equipped ?? new List<string>()) progress.TryEquip(id);
            progress.Records = data.Records;    // older saves have none, which leaves them empty
            return true;
        }

        [Serializable]
        sealed class SaveData
        {
            public int Version;
            public int Coins;
            public List<SavedUnlock> Unlocks = new List<SavedUnlock>();
            public List<string> Looks = new List<string>();
            public List<string> Equipped = new List<string>();
            public PlayerRecords Records = new PlayerRecords();
        }

        [Serializable]
        sealed class SavedUnlock
        {
            public string Id;
            public int Level;
        }
    }
}
