using System.Collections.Generic;
using System.Globalization;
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

        internal void ApplyTo(BoardStats stats)
        {
            float value = Op == StatOp.Add ? stats[Stat] + Value : stats[Stat] * Value;
            stats[Stat] = StatText.Limit(Stat, value);
        }
    }

    /// <summary>One immutable catalog entry: an ordinary upgrade, a tier-up or a set bonus.</summary>
    public sealed class Upgrade
    {
        /// <summary>Picks from one family that earn its set bonus.</summary>
        public const int SetSize = 3;

        readonly string text;

        public string Id { get; }
        public string Title { get; }
        /// <summary>Null on tier-ups.</summary>
        public Family? Family { get; }
        public Rarity Rarity { get; }
        public int MaxStacks { get; internal set; } = 1;
        public BoardTier MinTier { get; internal set; }
        /// <summary>Not offered after a later depth, because it would have no time to pay off.</summary>
        public int LastDepth { get; internal set; } = int.MaxValue;
        /// <summary>Set only on tier-ups: the tier this one grants.</summary>
        public BoardTier? GrantsTier { get; internal set; }
        public Ability Grants { get; internal set; }
        /// <summary>Only offered to a rider who already has this.</summary>
        public Ability Needs { get; internal set; }
        /// <summary>The first one is the selling point; trade-offs come after it.</summary>
        public IReadOnlyList<StatChange> Changes => changes;
        public IReadOnlyList<PerkChange> Perks => perks;
        public bool IsTierUp => GrantsTier.HasValue;
        /// <summary>True for a new ability or rule, false for a common stat boost with a small twist.</summary>
        public bool ChangesPlay => IsTierUp || Grants != Ability.None || (perks.Count > 0 && Rarity > Rarity.Common);

        internal readonly List<StatChange> changes = new List<StatChange>();
        internal readonly List<PerkChange> perks = new List<PerkChange>();

        /// <summary>The text's {0}, {1}... are the stat changes, then the perk values, in the order they were added.</summary>
        internal Upgrade(string id, string title, Family? family, Rarity rarity, string text)
        {
            Id = id; Title = title; Family = family; Rarity = rarity; this.text = text;
        }

        /// <summary>One sentence. The numbers come from the effects themselves, so the two can never disagree.</summary>
        public string Description
        {
            get
            {
                var values = new object[changes.Count + perks.Count];
                for (int i = 0; i < changes.Count; i++) values[i] = StatText.Describe(changes[i]);
                bool addsTime = false;
                for (int i = 0; i < perks.Count; i++)
                {
                    values[changes.Count + i] = perks[i].Value.ToString("0.##", CultureInfo.InvariantCulture);
                    addsTime |= RunLogic.IsEarnedTime(perks[i].Perk);
                }
                string sentence = string.Format(CultureInfo.InvariantCulture, text, values);
                return addsTime ? sentence + " (max " + RunLogic.MaxEarnedSeconds.ToString("0", CultureInfo.InvariantCulture)
                    + " s per district)." : sentence + ".";
            }
        }

        /// <summary>Returns a changed copy; the input is left alone. Perks are not stats: see PerkSet.</summary>
        public BoardStats ApplyTo(BoardStats stats)
        {
            var result = stats.Copy();
            foreach (var change in changes) change.ApplyTo(result);
            result.Abilities |= Grants;
            if (GrantsTier.HasValue) result.Tier = GrantsTier.Value;
            return result;
        }

        /// <summary>The offer to show, with the family's set progress on a second line.</summary>
        public UpgradeOffer ToOffer(int familyCount = 0)
        {
            string description = Description;
            if (Family.HasValue)
            {
                int after = familyCount + 1;
                description += "\n" + Family.Value + (after < SetSize ? " set " + after + "/" + SetSize
                    : after == SetSize ? " set complete: " + UpgradeCatalog.SetBonus(Family.Value).Description
                    : " set owned");
            }
            return new UpgradeOffer
            {
                Id = Id, Title = Title, Description = description, Rarity = Rarity.ToString(), IsTierUp = IsTierUp
            };
        }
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
