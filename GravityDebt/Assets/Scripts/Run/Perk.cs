using System;

namespace GravityDebt.Run
{
    /// <summary>Build families. Three picks from one family earn its set bonus.</summary>
    public enum Family { Speed, Air, Grind, Combo, Risk, Tech }

    /// <summary>Rules of the run that an upgrade can bend. "Percent" values are whole numbers: 50 means half as much again.</summary>
    public enum Perk
    {
        // Riding past, through and over things.
        NearMissPercent, NearMissMultiplier, NearMissCoins, NearMissSeconds,
        BoosterComboSeconds, BoosterNextTrickPercent, BoosterCoins, BoosterPoints,
        EnemySeconds, EnemyCoins,
        // What kind of trick it was.
        SpinPercent, GrabPercent, FlipPercent, GrindPercent, ManualPercent, LinePercent,
        GrindMultiplier, GrindCoins, GrindSeconds, GrindExtraSteps,
        // How and when it was landed.
        CleanPercent, CleanMultiplier, CleanSeconds,
        EarlyPercent, LowTimePercent, LastHealthPercent, FirstTrickPercent, FifthTrickPercent,
        VarietyCoins, AfterGoalCoins,
        // The combo itself.
        ComboSeconds, ComboStep, ComboCap, ComboStart, ComboCoins, TenthTrickHealth, FreshPercent,
        // Money, time and survival.
        CoinPercent, CoinPoints, CoinSeconds, ExitCoins, SecondsPerCoinLeft,
        GoalRaisePercent, GoalCutPercent, ClockCutPercent, ClockSeconds,
        SpareLifeCost, OverdraftSeconds, CleanDistrictPercent, BailCoins, BailSeconds, ExtraHealing,
        // Starting perks from the shop.
        StartingUpgrade, OfferLuck
    }

    public readonly struct PerkChange
    {
        public readonly Perk Perk;
        public readonly float Value;
        public PerkChange(Perk perk, float value) { Perk = perk; Value = value; }
    }

    /// <summary>The sum of every perk in play. Anything not owned is 0.</summary>
    public sealed class PerkSet
    {
        readonly float[] values = new float[Enum.GetValues(typeof(Perk)).Length];

        public float this[Perk perk] => values[(int)perk];
        public int Int(Perk perk) => (int)Math.Round(values[(int)perk]);

        internal void Add(PerkChange change) => values[(int)change.Perk] += change.Value;

        internal void CopyFrom(PerkSet other)
        {
            if (other == null) Array.Clear(values, 0, values.Length);
            else Array.Copy(other.values, values, values.Length);
        }
    }
}
