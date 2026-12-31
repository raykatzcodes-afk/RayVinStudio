using System.Collections.Generic;
using System.Globalization;
using System.Text;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Run
{
    public enum Rarity { Common = 0, Rare = 1, Epic = 2, Legendary = 3 }

    public enum StatOp { Add, Multiply }

    public readonly struct StatChange
    {
        public readonly StatId Stat;
        public readonly StatOp Op;
        public readonly float Value;
        public StatChange(StatId stat, StatOp op, float value) { Stat = stat; Op = op; Value = value; }
    }

    /// <summary>One immutable catalog entry.</summary>
    public sealed class Upgrade
    {
        public string Id { get; }
        public string Title { get; }
        public string Flavour { get; }
        public Rarity Rarity { get; }
        public BoardTier MinTier { get; }
        public int MaxStacks { get; }
        /// <summary>Set only on tier-ups: the tier this one grants.</summary>
        public BoardTier? GrantsTier { get; }
        public IReadOnlyList<StatChange> Changes { get; }
        public bool IsTierUp => GrantsTier.HasValue;

        public Upgrade(string id, string title, string flavour, Rarity rarity, int maxStacks,
            BoardTier minTier, BoardTier? grantsTier, params StatChange[] changes)
        {
            Id = id; Title = title; Flavour = flavour; Rarity = rarity; MaxStacks = maxStacks;
            MinTier = minTier; GrantsTier = grantsTier; Changes = changes;
        }

        /// <summary>Flavour plus the exact numbers, so the text can never disagree with the effect.</summary>
        public string Description
        {
            get
            {
                var text = new StringBuilder(Flavour);
                for (int i = 0; i < Changes.Count; i++)
                    text.Append(i == 0 ? " " : ", ").Append(StatText.Describe(Changes[i]));
                return text.Append('.').ToString();
            }
        }

        /// <summary>Returns a changed copy; the input is left alone.</summary>
        public BoardStats ApplyTo(BoardStats stats)
        {
            var result = stats.Copy();
            foreach (var change in Changes)
            {
                float value = change.Op == StatOp.Add
                    ? result[change.Stat] + change.Value
                    : result[change.Stat] * change.Value;
                result[change.Stat] = StatText.Limit(change.Stat, value);
            }
            if (GrantsTier.HasValue) result.Tier = GrantsTier.Value;
            return result;
        }

        public UpgradeOffer ToOffer() => new UpgradeOffer
        {
            Id = Id, Title = Title, Description = Description, Rarity = Rarity.ToString(), IsTierUp = IsTierUp
        };
    }

    /// <summary>Display names and safe ranges for stats.</summary>
    public static class StatText
    {
        public static string Describe(StatChange change)
        {
            bool add = change.Op == StatOp.Add;
            float amount = add ? change.Value : (change.Value - 1f) * 100f;
            return (amount >= 0f ? "+" : "-")
                + Mathf.Abs(amount).ToString(add ? "0.##" : "0", CultureInfo.InvariantCulture)
                + (add ? Unit(change.Stat) : "%") + " " + Name(change.Stat);
        }

        public static string Name(StatId stat)
        {
            switch (stat)
            {
                case StatId.PushAcceleration: return "push power";
                case StatId.TopSpeed: return "top speed";
                case StatId.TurnRate: return "turn rate";
                case StatId.Grip: return "grip";
                case StatId.PopSpeed: return "pop";
                case StatId.AirControl: return "air control";
                case StatId.SpinSpeed: return "spin speed";
                case StatId.GrindFriction: return "grind friction";
                case StatId.BailTolerance: return "landing forgiveness";
                case StatId.BoostThrust: return "boost thrust";
                case StatId.BoostCapacity: return "boost fuel";
                case StatId.HoverHeight: return "hover height";
                case StatId.GlideLift: return "glide lift";
                case StatId.ScoreMultiplier: return "score";
                case StatId.MaxHealth: return "max health";
                default: return stat.ToString();
            }
        }

        static string Unit(StatId stat)
        {
            switch (stat)
            {
                case StatId.BailTolerance: return "°";
                case StatId.BoostCapacity: return "s";
                case StatId.HoverHeight: return "m";
                case StatId.ScoreMultiplier: return "x";
                default: return "";
            }
        }

        /// <summary>Keeps stacked upgrades inside a range the board physics can live with.</summary>
        public static float Limit(StatId stat, float value)
        {
            switch (stat)
            {
                case StatId.PushAcceleration: return Mathf.Clamp(value, 1f, 25f);
                case StatId.TopSpeed: return Mathf.Clamp(value, 6f, 45f);
                case StatId.TurnRate: return Mathf.Clamp(value, 40f, 320f);
                case StatId.Grip: return Mathf.Clamp(value, 2f, 30f);
                case StatId.PopSpeed: return Mathf.Clamp(value, 2f, 14f);
                case StatId.AirControl: return Mathf.Clamp(value, 0f, 15f);
                case StatId.SpinSpeed: return Mathf.Clamp(value, 120f, 900f);
                case StatId.GrindFriction: return Mathf.Clamp(value, 0f, 2f);
                case StatId.BailTolerance: return Mathf.Clamp(value, 15f, 80f);
                case StatId.BoostThrust: return Mathf.Clamp(value, 0f, 50f);
                case StatId.BoostCapacity: return Mathf.Clamp(value, 0f, 8f);
                case StatId.HoverHeight: return Mathf.Clamp(value, 0.3f, 2f);
                case StatId.GlideLift: return Mathf.Clamp(value, 0f, 0.98f);
                case StatId.ScoreMultiplier: return Mathf.Clamp(value, 0.25f, 10f);
                case StatId.MaxHealth: return Mathf.Clamp(Mathf.Round(value), 1f, 10f);
                default: return value;
            }
        }
    }
}
