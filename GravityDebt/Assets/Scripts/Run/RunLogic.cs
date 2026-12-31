using System;
using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Run
{
    /// <summary>
    /// The rules of a run, free of MonoBehaviours. Every call returns whether it did anything; calls that make no
    /// sense in the current phase change nothing.
    /// </summary>
    public sealed class RunLogic
    {
        /// <summary>One crash can be reported twice (a slam, then falling out of the level). It costs one health.</summary>
        public const float BailGrace = 1f;
        /// <summary>Health regained on entering each district after the first.</summary>
        public const int HealPerDistrict = 1;

        List<Upgrade> offered = new List<Upgrade>();
        float bailGraceLeft;

        public RunState State { get; } = new RunState();
        public ComboTracker Combo { get; } = new ComboTracker();

        /// <summary>Starts from the menu or from a finished run.</summary>
        public bool StartRun(int seed, BoardStats startingStats)
        {
            if (startingStats == null) throw new ArgumentNullException(nameof(startingStats));
            if (State.Phase == RunPhase.Riding || State.Phase == RunPhase.ChoosingUpgrade) return false;

            State.Seed = seed;
            State.TotalScore = 0;
            State.Coins = 0;
            State.OwnedStacks.Clear();
            State.Stats = startingStats.Copy();
            State.Health = MaxHealth;
            EnterDistrict(1);
            return true;
        }

        public bool Tick(float deltaTime)
        {
            if (State.Phase != RunPhase.Riding || !(deltaTime > 0f)) return false;

            bailGraceLeft = Mathf.Max(0f, bailGraceLeft - deltaTime);
            Combo.Tick(deltaTime);
            State.TimeLeft = Mathf.Max(0f, State.TimeLeft - deltaTime);
            if (State.TimeLeft <= 0f) Finish(RunPhase.GameOver);
            return true;
        }

        public bool LandTrick(TrickResult trick)
        {
            if (State.Phase != RunPhase.Riding) return false;
            int points = Combo.Land(trick, State.Stats[StatId.ScoreMultiplier]);
            State.Score = AddClamped(State.Score, points);
            State.TotalScore = AddClamped(State.TotalScore, points);
            return true;
        }

        public bool Bail()
        {
            if (State.Phase != RunPhase.Riding || bailGraceLeft > 0f) return false;
            bailGraceLeft = BailGrace;
            Combo.Drop();
            State.Health--;
            if (State.Health <= 0) Finish(RunPhase.GameOver);
            return true;
        }

        public bool CollectCoins(int amount)
        {
            if (State.Phase != RunPhase.Riding || amount <= 0) return false;
            State.Coins = AddClamped(State.Coins, amount);
            return true;
        }

        /// <summary>Does nothing until the score goal is met.</summary>
        public bool ReachExit()
        {
            if (State.Phase != RunPhase.Riding || State.Score < State.ScoreGoal) return false;
            if (State.Depth >= DepthRules.DepthCount)
            {
                Finish(RunPhase.Victory);
                return true;
            }

            Combo.Reset();
            offered = OfferRoller.Roll(State.Seed, State.Depth, State.Stats.Tier, State.Owned);
            State.Offers = offered.ConvertAll(u => u.ToOffer()).AsReadOnly();
            State.Phase = RunPhase.ChoosingUpgrade;
            return true;
        }

        public bool ChooseUpgrade(int index)
        {
            if (State.Phase != RunPhase.ChoosingUpgrade || index < 0 || index >= offered.Count) return false;

            var upgrade = offered[index];
            State.OwnedStacks.TryGetValue(upgrade.Id, out int stacks);
            State.OwnedStacks[upgrade.Id] = stacks + 1;

            int oldMax = MaxHealth;
            State.Stats = upgrade.ApplyTo(State.Stats);
            int gained = Mathf.Max(0, MaxHealth - oldMax);
            State.Health = Mathf.Clamp(State.Health + gained + HealPerDistrict, 1, MaxHealth);

            EnterDistrict(State.Depth + 1);
            return true;
        }

        /// <summary>Also abandons a run in progress. Coins stay readable until the next run starts.</summary>
        public bool ReturnToMenu()
        {
            if (State.Phase == RunPhase.Menu) return false;
            Finish(RunPhase.Menu);
            return true;
        }

        int MaxHealth => Mathf.Max(1, Mathf.RoundToInt(State.Stats[StatId.MaxHealth]));

        void EnterDistrict(int depth)
        {
            offered.Clear();
            State.ClearOffers();
            Combo.Reset();
            bailGraceLeft = 0f;
            State.Depth = depth;
            State.Score = 0;
            State.ScoreGoal = DepthRules.ScoreGoal(depth);
            State.TimeLeft = DepthRules.TimeLimit(depth);
            State.Phase = RunPhase.Riding;
        }

        void Finish(RunPhase phase)
        {
            offered.Clear();
            State.ClearOffers();
            Combo.Reset();
            State.Phase = phase;
        }

        static int AddClamped(int a, int b) => (int)Math.Min(int.MaxValue, (long)a + b);
    }
}
