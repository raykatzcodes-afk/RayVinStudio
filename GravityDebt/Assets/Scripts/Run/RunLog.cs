using System;
using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Run
{
    /// <summary>
    /// Keeps a run's bests. Records and Recap are the same objects for the whole run, updated in place, so the HUD can
    /// read them every frame.
    /// </summary>
    public sealed class RunLog
    {
        readonly PlayerRecords before;
        readonly List<TrickEntry> line = new List<TrickEntry>();

        public PlayerRecords Records { get; }
        public RunRecap Recap { get; } = new RunRecap();
        /// <summary>Points from the tricks of the combo in progress.</summary>
        public int LineScore { get; private set; }

        public RunLog(PlayerRecords before)
        {
            this.before = Clean(before);
            Records = Clean(before);
        }

        /// <summary>Adds a landed trick to the current line. The entry must not be changed afterwards.</summary>
        public void AddTrick(TrickEntry trick)
        {
            line.Add(trick);
            LineScore = (int)Math.Min(int.MaxValue, (long)LineScore + trick.FinalScore);

            if (Recap.BestTrick == null || trick.FinalScore > Recap.BestTrick.FinalScore) Recap.BestTrick = trick;
            if (trick.FinalScore > Records.BestTrick.FinalScore) Records.BestTrick = trick;
            Recap.NewBestTrick = Recap.BestTrick.FinalScore > before.BestTrick.FinalScore;

            Recap.LongestCombo = Math.Max(Recap.LongestCombo, line.Count);
            Records.LongestCombo = Math.Max(Records.LongestCombo, line.Count);
            Recap.NewLongestCombo = Recap.LongestCombo > before.LongestCombo;

            if (LineScore > Recap.BestLineScore)
            {
                Recap.BestLineScore = LineScore;
                Recap.BestLine = line.ToArray();
            }
            Records.BestLineScore = Math.Max(Records.BestLineScore, LineScore);
            Recap.NewBestLine = Recap.BestLineScore > before.BestLineScore;
        }

        /// <summary>The combo is over; the next trick starts a new line.</summary>
        public void EndLine()
        {
            line.Clear();
            LineScore = 0;
        }

        public void SetRunScore(int total)
        {
            Records.BestRunScore = Math.Max(Records.BestRunScore, total);
            Recap.NewBestRun = total > before.BestRunScore;
        }

        public void ReachDistrict(int depth) => Records.DeepestDistrict = Math.Max(Records.DeepestDistrict, depth);

        /// <summary>A copy with nothing missing or out of range, whatever the save held.</summary>
        internal static PlayerRecords Clean(PlayerRecords from)
        {
            from = from ?? new PlayerRecords();
            var trick = from.BestTrick ?? new TrickEntry();
            return new PlayerRecords
            {
                BestRunScore = Math.Max(0, from.BestRunScore),
                LongestCombo = Math.Max(0, from.LongestCombo),
                BestLineScore = Math.Max(0, from.BestLineScore),
                DeepestDistrict = Mathf.Clamp(from.DeepestDistrict, 0, DepthRules.DepthCount),
                BestTrick = new TrickEntry
                {
                    Name = trick.Name ?? "",
                    Shown = trick.Shown ?? "",
                    BaseScore = Math.Max(0, trick.BaseScore),
                    FinalScore = Math.Max(0, trick.FinalScore),
                    Cleanliness = float.IsNaN(trick.Cleanliness) ? 0f : Mathf.Clamp01(trick.Cleanliness),
                    Multiplier = trick.Multiplier >= 1f ? trick.Multiplier : 1f
                }
            };
        }
    }
}
