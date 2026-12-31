using System;
using System.Collections.Generic;
using GravityDebt.Core;

namespace GravityDebt.Run
{
    /// <summary>Everything about the current run. Only RunLogic changes it.</summary>
    public sealed class RunState
    {
        static readonly IReadOnlyList<UpgradeOffer> NoOffers = Array.Empty<UpgradeOffer>();

        internal readonly Dictionary<string, int> OwnedStacks = new Dictionary<string, int>();

        public RunPhase Phase { get; internal set; } = RunPhase.Menu;
        public int Seed { get; internal set; }
        /// <summary>1 to 8 during a run, 0 before the first.</summary>
        public int Depth { get; internal set; }
        /// <summary>Points in this district, counted against ScoreGoal.</summary>
        public int Score { get; internal set; }
        /// <summary>Points over the whole run.</summary>
        public int TotalScore { get; internal set; }
        public int ScoreGoal { get; internal set; }
        public int Health { get; internal set; }
        public int Coins { get; internal set; }
        public float TimeLeft { get; internal set; }
        public BoardStats Stats { get; internal set; } = BoardStats.Default();
        public IReadOnlyList<UpgradeOffer> Offers { get; internal set; } = NoOffers;
        /// <summary>Upgrade id to stacks taken this run.</summary>
        public IReadOnlyDictionary<string, int> Owned => OwnedStacks;

        /// <summary>Everything the owned upgrades, set bonuses and shop perks add to the rules.</summary>
        public PerkSet Perks { get; } = new PerkSet();
        /// <summary>Families whose set bonus is active.</summary>
        public IReadOnlyList<Family> Sets => CompletedSets;
        internal readonly List<Family> CompletedSets = new List<Family>();

        /// <summary>Extra score in percent, earned by clearing districts without a bail.</summary>
        public float CleanDistrictBonus { get; internal set; }

        /// <summary>This district's challenges. They stay readable until the next district or run.</summary>
        public IReadOnlyList<Challenge> Challenges { get; internal set; } = Array.Empty<Challenge>();

        internal void ClearOffers() => Offers = NoOffers;
    }
}
