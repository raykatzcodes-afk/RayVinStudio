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
        readonly StatChange change;

        public string Id { get; }
        public string Title { get; }
        /// <summary>What each level gives.</summary>
        public string Description { get; }
        public int MaxLevel => costs.Length;

        internal MetaUnlock(string id, string title, string flavour, StatChange change, params int[] costs)
        {
            Id = id; Title = title; this.change = change; this.costs = costs;
            Description = flavour + " " + StatText.Describe(change) + " per level.";
        }

        /// <summary>Price of the level after this one, or -1 when there is none.</summary>
        public int CostAfter(int level) => level >= 0 && level < costs.Length ? costs[level] : -1;

        internal void Apply(BoardStats stats, int level)
        {
            for (int i = 0; i < level; i++)
            {
                float value = change.Op == StatOp.Add
                    ? stats[change.Stat] + change.Value
                    : stats[change.Stat] * change.Value;
                stats[change.Stat] = StatText.Limit(change.Stat, value);
            }
        }
    }

    /// <summary>Banked coins and permanent unlocks. Knows JSON but not the disk; see MetaStore.</summary>
    public sealed class MetaProgress
    {
        const int CurrentVersion = 1;

        public static IReadOnlyList<MetaUnlock> Unlocks { get; } = new[]
        {
            new MetaUnlock("meta_thick_skin", "Thick Skin", "Start each run harder to stop.",
                new StatChange(StatId.MaxHealth, StatOp.Add, 1f), 150, 500),
            new MetaUnlock("meta_warm_legs", "Warm Legs", "Stretching pays off.",
                new StatChange(StatId.PushAcceleration, StatOp.Multiply, 1.05f), 40, 90, 180),
            new MetaUnlock("meta_good_shoes", "Good Shoes", "Resoled and ready.",
                new StatChange(StatId.PopSpeed, StatOp.Multiply, 1.03f), 50, 110, 220),
            new MetaUnlock("meta_steady_eye", "Steady Eye", "You see the landing sooner.",
                new StatChange(StatId.BailTolerance, StatOp.Add, 2f), 50, 110, 220),
            new MetaUnlock("meta_local_name", "Local Name", "They know you around here.",
                new StatChange(StatId.ScoreMultiplier, StatOp.Add, 0.05f), 80, 200, 400),
        };

        readonly Dictionary<string, int> levels = new Dictionary<string, int>();

        public int BankedCoins { get; private set; }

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

        /// <summary>Default stats with every bought unlock applied. A new object each time.</summary>
        public BoardStats StartingStats()
        {
            var stats = BoardStats.Default();
            foreach (var unlock in Unlocks) unlock.Apply(stats, LevelOf(unlock.Id));
            return stats;
        }

        public string ToJson()
        {
            var data = new SaveData { Version = CurrentVersion, Coins = BankedCoins };
            foreach (var pair in levels)
                data.Unlocks.Add(new SavedUnlock { Id = pair.Key, Level = pair.Value });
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
            if (data.Unlocks == null) return true;
            foreach (var saved in data.Unlocks)
            {
                var unlock = saved == null ? null : Find(saved.Id);
                if (unlock == null) continue;
                int level = Mathf.Clamp(saved.Level, 0, unlock.MaxLevel);
                if (level > 0) progress.levels[unlock.Id] = level;
            }
            return true;
        }

        [Serializable]
        sealed class SaveData
        {
            public int Version;
            public int Coins;
            public List<SavedUnlock> Unlocks = new List<SavedUnlock>();
        }

        [Serializable]
        sealed class SavedUnlock
        {
            public string Id;
            public int Level;
        }
    }
}
