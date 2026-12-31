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
        public const float Window = 4f;
        public const float StepPerTrick = 0.25f;
        public const float MaxMultiplier = 5f;
        const int Memory = 6;
        const float StalePerRepeat = 0.7f;
        const float StaleFloor = 0.2f;

        readonly Queue<string> recent = new Queue<string>();

        /// <summary>Tricks in the current combo; 0 when there is none.</summary>
        public int Chain { get; private set; }
        public float TimeLeft { get; private set; }
        public float Multiplier => Chain == 0 ? 1f : Mathf.Min(1f + (Chain - 1) * StepPerTrick, MaxMultiplier);

        /// <summary>What a trick is worth now because of recent repeats: 1 when fresh.</summary>
        public float Freshness(string trickName)
        {
            string name = trickName ?? "";
            float value = 1f;
            foreach (string past in recent)
                if (past == name) value *= StalePerRepeat;
            return Mathf.Max(value, StaleFloor);
        }

        /// <summary>Adds the trick to the combo and returns the points it earned.</summary>
        public int Land(TrickResult trick, float scoreMultiplier)
        {
            float clean = float.IsNaN(trick.Cleanliness) ? 0f : Mathf.Clamp01(trick.Cleanliness);
            float freshness = Freshness(trick.Name);

            if (Chain < int.MaxValue) Chain++;
            TimeLeft = Window;
            recent.Enqueue(trick.Name ?? "");
            if (recent.Count > Memory) recent.Dequeue();

            // The sloppiest landing still pays half.
            double points = (double)Mathf.Max(0, trick.BaseScore) * (0.5f + 0.5f * clean)
                * freshness * Multiplier * Mathf.Max(0f, scoreMultiplier);
            return points >= int.MaxValue ? int.MaxValue : (int)System.Math.Round(points);
        }

        public void Tick(float deltaTime)
        {
            if (Chain == 0 || !(deltaTime > 0f)) return;
            TimeLeft -= deltaTime;
            if (TimeLeft <= 0f) Drop();
        }

        /// <summary>Ends the combo. Recent tricks stay stale, so bailing is never a way to refresh them.</summary>
        public void Drop()
        {
            Chain = 0;
            TimeLeft = 0f;
        }

        /// <summary>Forgets everything, for a new district.</summary>
        public void Reset()
        {
            Drop();
            recent.Clear();
        }
    }
}
