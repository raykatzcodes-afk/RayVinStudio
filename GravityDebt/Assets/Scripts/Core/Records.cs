using System;
using System.Collections.Generic;

namespace GravityDebt.Core
{
    /// <summary>One landed trick as the player saw it paid.</summary>
    [Serializable]
    public sealed class TrickEntry
    {
        public string Name = "";
        /// <summary>The name to print, empty when it is the same.</summary>
        public string Shown = "";
        public string Title => string.IsNullOrEmpty(Shown) ? Name ?? "" : Shown;
        /// <summary>Before and after the combo multiplier. Keep them apart on screen.</summary>
        public int BaseScore, FinalScore;
        public float Cleanliness;
        public float Multiplier = 1f;
    }

    /// <summary>Bests across all runs, saved with the player's progress.</summary>
    [Serializable]
    public sealed class PlayerRecords
    {
        public TrickEntry BestTrick = new TrickEntry();
        public int BestRunScore, LongestCombo, DeepestDistrict, BestLineScore;
    }

    /// <summary>What the end screen shows. A line is one unbroken combo.</summary>
    public sealed class RunRecap
    {
        public TrickEntry BestTrick;
        public IReadOnlyList<TrickEntry> BestLine = Array.Empty<TrickEntry>();
        public int BestLineScore, LongestCombo;
        public bool NewBestTrick, NewBestRun, NewLongestCombo, NewBestLine;
    }

    /// <summary>A short goal for the current district, such as three different flips in one combo.</summary>
    public sealed class Challenge
    {
        public string Id, Title, Reward;
        public int Progress, Goal;
        public bool Done => Progress >= Goal;
    }
}
