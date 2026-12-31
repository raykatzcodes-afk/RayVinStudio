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

        /// <summary>Run seed, depth, board tier. Build the district and respawn the rider here.</summary>
        public event Action<int, int, BoardTier> DistrictRequested;
        /// <summary>A copy of the new stats. Raised before DistrictRequested.</summary>
        public event Action<BoardStats> StatsChanged;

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
        public int ComboChain => logic.Combo.Chain;
        public float ComboMultiplier => logic.Combo.Multiplier;
        public float ComboTimeLeft => logic.Combo.TimeLeft;

        /// <summary>For reading. Buy through BuyUnlock so that it is saved.</summary>
        public MetaProgress Meta
        {
            get
            {
                if (meta == null)
                {
                    store = MetaStore.Default();
                    meta = store.Load();
                }
                return meta;
            }
        }

        public void StartRun(int seed)
        {
            if (logic.StartRun(seed, Meta.StartingStats())) AnnounceDistrict();
        }

        public void ChooseUpgrade(int index)
        {
            if (logic.ChooseUpgrade(index)) AnnounceDistrict();
        }

        public void ReturnToMenu() => Do(logic.ReturnToMenu);

        /// <summary>Spends banked coins and saves. Takes effect from the next run.</summary>
        public bool BuyUnlock(string id)
        {
            if (!Meta.TryBuy(id)) return false;
            store.Save(meta);
            return true;
        }

        void OnEnable()
        {
            GameEvents.TrickLanded += OnTrickLanded;
            GameEvents.Bailed += OnBailed;
            GameEvents.ExitReached += OnExitReached;
            GameEvents.CoinCollected += OnCoinCollected;
        }

        void OnDisable()
        {
            GameEvents.TrickLanded -= OnTrickLanded;
            GameEvents.Bailed -= OnBailed;
            GameEvents.ExitReached -= OnExitReached;
            GameEvents.CoinCollected -= OnCoinCollected;
        }

        void Update()
        {
            var before = Phase;
            logic.Tick(Time.deltaTime);
            AnnouncePhase(before);
        }

        void OnTrickLanded(TrickResult trick) => logic.LandTrick(trick);
        void OnCoinCollected(int amount) => logic.CollectCoins(amount);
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
            bool wasInRun = before == RunPhase.Riding || before == RunPhase.ChoosingUpgrade;
            if (wasInRun && Phase != RunPhase.ChoosingUpgrade) BankCoins();
            GameEvents.RaisePhaseChanged(Phase);
        }

        void BankCoins()
        {
            if (Coins <= 0) return;
            Meta.Bank(Coins);
            store.Save(meta);
        }
    }
}
