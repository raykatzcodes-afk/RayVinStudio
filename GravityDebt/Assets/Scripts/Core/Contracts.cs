using System.Collections.Generic;
using UnityEngine;

namespace GravityDebt.Core
{
    public enum RiderState { Grounded, Airborne, Grinding, Gliding, Bailed }
    public enum RiderClass { Skater, BMX, Moonboard }

    public static class RiderClasses
    {
        public static RiderClass Next(RiderClass value) => value == RiderClass.Skater ? RiderClass.BMX
            : value == RiderClass.BMX ? RiderClass.Moonboard : RiderClass.Skater;
    }

    public interface IRider
    {
        Transform Transform { get; }
        Vector3 Velocity { get; }
        RiderState State { get; }
        BoardStats Stats { get; }
        /// <summary>How fast a fall speeds up right now, m/s^2, modifiers included.</summary>
        float FallAcceleration { get; }
        /// <summary>0..1 boost fuel left; 0 below Rocketboard.</summary>
        float BoostFraction { get; }
        bool InputEnabled { get; set; }
        /// <summary>Takes effect at once, including the board's look.</summary>
        void ApplyStats(BoardStats stats);
        void Respawn(Vector3 position, Quaternion rotation);
        /// <summary>Raises speed along direction to at least speed (m/s). Used by boosters; never slows the rider.</summary>
        void Launch(Vector3 direction, float speed);
        /// <summary>An enemy touched the rider. False if it was shrugged off (shield, dash, already bailed, just respawned).</summary>
        bool TakeHit(Vector3 knockback);
        void SetRideKind(RideKind kind);
        void SetStyle(BoardStyle style);
    }

    public sealed class LevelInfo
    {
        public Vector3 SpawnPosition;
        public Quaternion SpawnRotation = Quaternion.identity;
        public Vector3 ExitPosition;
        /// <summary>Falling below this height counts as a bail.</summary>
        public float KillHeight;
        public string DistrictName;
        public string BiomeId, BiomeName;
        public RideKind RideKind;
        /// <summary>Clear places for enemies and boosters, in world space, chosen by the level.</summary>
        public List<Spot> EnemySpots = new List<Spot>();
        public List<Spot> BoosterSpots = new List<Spot>();
        public List<Transform> Checkpoints = new List<Transform>();
    }

    /// <summary>Street = wheels, Snow = snowboard, Sand = sandboard. Changes the board's look and grip, not its tier.</summary>
    public enum RideKind { Street, Snow, Sand }

    public struct Spot
    {
        public Vector3 Position;        // on the surface
        public Quaternion Rotation;     // forward = direction of travel, up = surface normal
        public float HalfWidth;         // clear space to each side, metres
        public float Length;            // clear space along forward, metres
    }

    public interface ILevelGenerator
    {
        /// <summary>Same seed, depth and tier gives the same level. Everything goes under parent.</summary>
        LevelInfo Build(int seed, int depth, BoardTier tier, Transform parent);
    }

    public sealed class UpgradeOffer
    {
        public string Id, Title, Description, Rarity;
        public bool IsTierUp;
    }

    public enum RunPhase { Menu, Riding, ChoosingUpgrade, GameOver, Victory }

    public interface IRunDirector
    {
        RunPhase Phase { get; }
        int Depth { get; }
        int Score { get; }
        int ScoreGoal { get; }
        int Health { get; }
        int Coins { get; }
        float TimeLeft { get; }
        IReadOnlyList<UpgradeOffer> Offers { get; }
        BoardStats Stats { get; }
        int TotalScore { get; }
        int DistrictCount { get; }
        int ComboChain { get; }
        float ComboMultiplier { get; }
        float ComboTimeLeft { get; }
        /// <summary>Length of a full combo timer right now, for drawing it as a bar.</summary>
        float ComboTimeMax { get; }
        PlayerRecords Records { get; }
        /// <summary>The run so far; final once the phase is GameOver or Victory.</summary>
        RunRecap Recap { get; }
        /// <summary>Two or three goals for this district.</summary>
        IReadOnlyList<Challenge> Challenges { get; }
        void StartRun(int seed);
        void ChooseUpgrade(int index);
        void ReturnToMenu();
    }

    /// <summary>A grindable polyline in world space. Put on rails, ledges and coping.</summary>
    public sealed class GrindRail : MonoBehaviour
    {
        static readonly List<GrindRail> active = new List<GrindRail>();
        public static IReadOnlyList<GrindRail> Active => active;
        public Vector3[] Points = new Vector3[0];
        void OnEnable() => active.Add(this);
        void OnDisable() => active.Remove(this);
    }
}
