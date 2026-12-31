using System;
using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Run
{
    /// <summary>
    /// Scores landed tricks. Landing again within the window raises the multiplier; repeating a recent trick pays less.
    /// </summary>
    public sealed class ComboTracker
    {
        /// <summary>Seconds to land the next trick, before upgrades.</summary>
        public const float Window = 4.5f;
        public const float StepPerTrick = 0.25f;
        public const float MaxMultiplier = 5f;
        const int Memory = 6;
        const float StalePerRepeat = 0.7f;
        const float StaleFloor = 0.2f;

        readonly Queue<string> recent = new Queue<string>();
        readonly PerkSet perks;
        float bonus, timeMax;

        public ComboTracker(PerkSet perks = null) { this.perks = perks ?? new PerkSet(); }

        /// <summary>Steps in the current combo; 0 when there is none.</summary>
        public int Chain { get; private set; }
        /// <summary>Tricks landed in the current combo. Below Chain when an upgrade hands out extra steps.</summary>
        public int Tricks { get; private set; }
        public float TimeLeft { get; private set; }
        /// <summary>What TimeLeft was when it was last topped up; the full window without a combo.</summary>
        public float TimeMax => TimeLeft > 0f ? timeMax : FullWindow;
        public float FullWindow => Window + perks[Perk.ComboSeconds];

        public float Multiplier
        {
            get
            {
                float value = 1f + bonus;
                if (Chain > 0) value += perks[Perk.ComboStart] + (Chain - 1) * (StepPerTrick + perks[Perk.ComboStep]);
                return Mathf.Min(value, MaxMultiplier + perks[Perk.ComboCap]);
            }
        }

        /// <summary>What a trick is worth now because of recent repeats: 1 when fresh.</summary>
        public float Freshness(string trickName)
        {
            string name = trickName ?? "";
            float value = 1f;
            foreach (string past in recent)
                if (past == name) value *= StalePerRepeat;
            return Mathf.Lerp(Mathf.Max(value, StaleFloor), 1f, perks[Perk.FreshPercent] / 100f);
        }

        /// <summary>Adds the trick to the combo and returns the points it earned.</summary>
        public int Land(TrickResult trick, float scoreMultiplier)
        {
            float clean = float.IsNaN(trick.Cleanliness) ? 0f : Mathf.Clamp01(trick.Cleanliness);
            float freshness = Freshness(trick.Name);

            AddSteps(1);
            Tricks++;
            timeMax = TimeLeft = Mathf.Max(TimeLeft, FullWindow);
            recent.Enqueue(trick.Name ?? "");
            if (recent.Count > Memory) recent.Dequeue();

            // The sloppiest landing still pays half.
            double points = (double)Mathf.Max(0, trick.BaseScore) * (0.5f + 0.5f * clean)
                * freshness * Multiplier * Mathf.Max(0f, scoreMultiplier);
            return points >= int.MaxValue ? int.MaxValue : (int)Math.Round(points);
        }

        public void AddSteps(int steps) => Chain = (int)Math.Min(int.MaxValue, (long)Chain + Math.Max(0, steps));

        /// <summary>
        /// Raises the multiplier until the combo ends. Without a combo it waits one window for the first trick.
        /// </summary>
        public void AddBonus(float amount)
        {
            if (!(amount > 0f)) return;
            bonus += amount;
            if (TimeLeft <= 0f) timeMax = TimeLeft = FullWindow;
        }

        /// <summary>More time for the next trick, up to twice the window. Does nothing without a combo.</summary>
        public void Extend(float seconds)
        {
            if (TimeLeft <= 0f || !(seconds > 0f)) return;
            TimeLeft = Mathf.Max(TimeLeft, Mathf.Min(TimeLeft + seconds, FullWindow * 2f));
            timeMax = Mathf.Max(timeMax, TimeLeft);
        }

        public void Tick(float deltaTime)
        {
            if (TimeLeft <= 0f || !(deltaTime > 0f)) return;
            TimeLeft -= deltaTime;
            if (TimeLeft <= 0f) Drop();
        }

        /// <summary>Ends the combo. Recent tricks stay stale, so bailing is never a way to refresh them.</summary>
        public void Drop()
        {
            Chain = Tricks = 0;
            TimeLeft = bonus = 0f;
        }

        /// <summary>Forgets everything, for a new district.</summary>
        public void Reset()
        {
            Drop();
            recent.Clear();
        }
    }
}
