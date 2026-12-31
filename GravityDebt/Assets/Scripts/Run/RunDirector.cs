using System;
using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Run
{
    /// <summary>
    /// Connects RunLogic to the game: listens to GameEvents, keeps time and announces changes. It never touches the
    /// level, the rider or timeScale; App does that in response to the events here.
    /// </summary>
    public sealed class RunDirector : MonoBehaviour, IRunDirector
    {
        readonly RunLogic logic = new RunLogic();
        MetaStore store;
        MetaProgress meta;
        Shop shop;

        /// <summary>Run seed, depth, board tier. Build the district and respawn the rider here.</summary>
        public event Action<int, int, BoardTier> DistrictRequested;
        /// <summary>A copy of the new stats. Raised before DistrictRequested.</summary>
        public event Action<BoardStats> StatsChanged;

        /// <summary>A short line to flash up when an upgrade kicks in, such as "Second Wind!".</summary>
        public event Action<string> Notice;

        public RunPhase Phase => logic.State.Phase;
        public int Depth => logic.State.Depth;
        public int Score => logic.State.Score;
        public int ScoreGoal => logic.State.ScoreGoal;
        public int Health => logic.State.Health;
        public int Coins => logic.State.Coins;
        public float TimeLeft => logic.State.TimeLeft;
        public IReadOnlyList<UpgradeOffer> Offers => logic.State.Offers;
        public BoardStats Stats => logic.State.Stats;

        public int TotalScore => logic.State.TotalScore;
        public int DistrictCount => DepthRules.DepthCount;
        public int ComboChain => logic.Combo.Chain;
        public float ComboMultiplier => logic.Combo.Multiplier;
        public float ComboTimeLeft => logic.Combo.TimeLeft;
        public float ComboTimeMax => logic.Combo.TimeMax;
        /// <summary>The saved bests, raised at once by the run in progress. For reading only.</summary>
        public PlayerRecords Records => InRun(Phase) ? logic.Log.Records : Meta.Records;
        /// <summary>Never null, but its BestTrick is null until a trick lands. Kept until the next run starts.</summary>
        public RunRecap Recap => logic.Log.Recap;
        public IReadOnlyList<Challenge> Challenges => logic.State.Challenges;

        /// <summary>Loads the save on first use. Give Rider.SetStyle its Style, and again whenever it changes.</summary>
        public Shop Shop
        {
            get
            {
                if (shop == null) UseSave(MetaStore.Default());
                return shop;
            }
        }

        MetaProgress Meta
        {
            get
            {
                if (meta == null) UseSave(MetaStore.Default());
                return meta;
            }
        }

        static bool InRun(RunPhase phase) => phase == RunPhase.Riding || phase == RunPhase.ChoosingUpgrade;

        /// <summary>Plays from another save file. For tests, before anything reads Shop.</summary>
        public void UseSave(MetaStore other)
        {
            store = other;
            meta = store.Load();
            shop = new Shop(meta, m => store.Save(m));
        }

        /// <summary>This run's build for a pause screen: upgrades and tier-ups, then active set bonuses.</summary>
        public List<UpgradeOffer> Build()
        {
            var list = new List<UpgradeOffer>();
            foreach (var pair in logic.State.Owned)
            {
                var upgrade = UpgradeCatalog.Find(pair.Key);
                list.Add(new UpgradeOffer
                {
                    Id = upgrade.Id, Title = pair.Value > 1 ? upgrade.Title + " x" + pair.Value : upgrade.Title,
                    Description = upgrade.Description, Rarity = upgrade.Rarity.ToString(), IsTierUp = upgrade.IsTierUp
                });
            }
            foreach (var family in logic.State.Sets)
            {
                var bonus = UpgradeCatalog.SetBonus(family);
                list.Add(new UpgradeOffer { Id = bonus.Id, Title = bonus.Title, Description = bonus.Description, Rarity = "Set" });
            }
            return list;
        }

        public void StartRun(int seed)
        {
            if (logic.StartRun(seed, Meta.StartingStats(), Meta.StartingPerks(), Meta.Records)) AnnounceDistrict();
        }

        public void ChooseUpgrade(int index)
        {
            if (logic.ChooseUpgrade(index)) AnnounceDistrict();
        }

        public void ReturnToMenu() => Do(logic.ReturnToMenu);

        void OnEnable()
        {
            GameEvents.TrickLanded += OnTrickLanded;
            GameEvents.Bailed += OnBailed;
            GameEvents.ExitReached += OnExitReached;
            GameEvents.CoinCollected += OnCoinCollected;
            GameEvents.NearMiss += OnNearMiss;
            GameEvents.EnemyDestroyed += OnEnemyDestroyed;
            GameEvents.BoosterUsed += OnBoosterUsed;
            logic.Notice += OnNotice;
        }

        void OnDisable()
        {
            GameEvents.TrickLanded -= OnTrickLanded;
            GameEvents.Bailed -= OnBailed;
            GameEvents.ExitReached -= OnExitReached;
            GameEvents.CoinCollected -= OnCoinCollected;
            GameEvents.NearMiss -= OnNearMiss;
            GameEvents.EnemyDestroyed -= OnEnemyDestroyed;
            GameEvents.BoosterUsed -= OnBoosterUsed;
            logic.Notice -= OnNotice;
        }

        void Update()
        {
            var before = Phase;
            logic.Tick(Time.deltaTime);
            AnnouncePhase(before);
        }

        void OnTrickLanded(TrickResult trick) => logic.LandTrick(trick);
        void OnCoinCollected(int amount) => logic.CollectCoins(amount);
        void OnNearMiss(Vector3 at, float distance) => logic.NearMiss(distance);
        void OnEnemyDestroyed(Vector3 at) => logic.DestroyEnemy();
        void OnBoosterUsed(Vector3 at) => logic.UseBooster();
        void OnNotice(string text) => Notice?.Invoke(text);
        void OnBailed() => Do(logic.Bail);
        void OnExitReached() => Do(logic.ReachExit);

        void Do(Func<bool> action)
        {
            var before = Phase;
            action();
            AnnouncePhase(before);
        }

        void AnnounceDistrict()
        {
            StatsChanged?.Invoke(Stats.Copy());
            DistrictRequested?.Invoke(logic.State.Seed, Depth, Stats.Tier);
            GameEvents.RaisePhaseChanged(Phase);
        }

        void AnnouncePhase(RunPhase before)
        {
            if (Phase == before) return;
            if (InRun(before) && !InRun(Phase)) Shop.FinishRun(Coins, logic.Log.Records);
            GameEvents.RaisePhaseChanged(Phase);
        }
    }
}
