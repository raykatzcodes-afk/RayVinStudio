using System.Collections.Generic;
using UnityEngine;

namespace GravityDebt.Core
{
    public enum RiderState { Grounded, Airborne, Grinding, Gliding, Bailed }

    public interface IRider
    {
        Transform Transform { get; }
        Vector3 Velocity { get; }
        RiderState State { get; }
        BoardStats Stats { get; }
        /// <summary>0..1 boost fuel left; 0 below Rocketboard.</summary>
        float BoostFraction { get; }
        bool InputEnabled { get; set; }
        /// <summary>Takes effect at once, including the board's look.</summary>
        void ApplyStats(BoardStats stats);
        void Respawn(Vector3 position, Quaternion rotation);
    }

    public sealed class LevelInfo
    {
        public Vector3 SpawnPosition;
        public Quaternion SpawnRotation = Quaternion.identity;
        public Vector3 ExitPosition;
        /// <summary>Falling below this height counts as a bail.</summary>
        public float KillHeight;
        public string DistrictName;
        public List<Transform> Checkpoints = new List<Transform>();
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
