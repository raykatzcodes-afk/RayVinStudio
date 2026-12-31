using System;

namespace GravityDebt.Core
{
    /// <summary>What the board has become. Each tier keeps the abilities of the ones before it.</summary>
    public enum BoardTier { Skateboard = 0, Rocketboard = 1, Hoverboard = 2, Glider = 3 }

    public enum StatId
    {
        PushAcceleration, TopSpeed, TurnRate, Grip, PopSpeed, AirControl, SpinSpeed, GrindFriction,
        BailTolerance, BoostThrust, BoostCapacity, HoverHeight, GlideLift, ScoreMultiplier, MaxHealth
    }

    /// <summary>SI units throughout: metres, seconds, degrees. Treated as a value: copy before changing.</summary>
    [Serializable]
    public sealed class BoardStats
    {
        public BoardTier Tier = BoardTier.Skateboard;
        readonly float[] values = new float[Enum.GetValues(typeof(StatId)).Length];

        public float this[StatId id]
        {
            get => values[(int)id];
            set => values[(int)id] = value;
        }

        public static BoardStats Default()
        {
            var s = new BoardStats();
            s[StatId.PushAcceleration] = 5f;    // m/s^2 during a push
            s[StatId.TopSpeed] = 13f;           // m/s from pushing alone; hills may exceed it
            s[StatId.TurnRate] = 110f;          // deg/s at low speed
            s[StatId.Grip] = 9f;                // sideways velocity removed, 1/s
            s[StatId.PopSpeed] = 4.6f;          // m/s upward on a full ollie
            s[StatId.AirControl] = 2f;          // m/s^2
            s[StatId.SpinSpeed] = 300f;         // deg/s
            s[StatId.GrindFriction] = 0.35f;    // m/s^2 lost on a rail
            s[StatId.BailTolerance] = 40f;      // deg of landing error that is survivable
            s[StatId.BoostThrust] = 14f;        // m/s^2, Rocketboard and up
            s[StatId.BoostCapacity] = 1.5f;     // seconds
            s[StatId.HoverHeight] = 0.6f;       // metres, Hoverboard and up
            s[StatId.GlideLift] = 0.8f;         // fraction of gravity cancelled at speed, Glider
            s[StatId.ScoreMultiplier] = 1f;
            s[StatId.MaxHealth] = 3f;           // bails before the run ends
            return s;
        }

        public BoardStats Copy()
        {
            var c = new BoardStats { Tier = Tier };
            Array.Copy(values, c.values, values.Length);
            return c;
        }
    }
}
