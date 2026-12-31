using System;
using UnityEngine;

namespace GravityDebt.Core
{
    public readonly struct TrickResult
    {
        /// <summary>The skate name, which scoring and challenges read.</summary>
        public readonly string Name;
        /// <summary>What to print: BMX and Moonboard riders have their own words.</summary>
        public readonly string Shown;
        public readonly int BaseScore;
        /// <summary>0..1, 1 is a perfectly clean landing.</summary>
        public readonly float Cleanliness;
        public TrickResult(string name, int baseScore, float cleanliness, string shown = null)
        { Name = name; Shown = shown ?? name; BaseScore = baseScore; Cleanliness = cleanliness; }
    }

    /// <summary>The only way modules talk sideways. Unsubscribe in OnDisable.</summary>
    public static class GameEvents
    {
        public static event Action<TrickResult> TrickLanded;
        public static event Action<string> TrickStarted;
        /// <summary>The rider popped off the ground or a rail.</summary>
        public static event Action Popped;
        public static event Action Bailed;
        public static event Action ExitReached;
        public static event Action<int> CoinCollected;
        public static event Action<Transform> CheckpointReached;
        public static event Action<RunPhase> PhaseChanged;

        /// <summary>Position, and how close it was: 0 a graze, 1 only just near.</summary>
        public static event Action<Vector3, float> NearMiss;
        public static event Action<Vector3> EnemyDestroyed;
        public static event Action<Vector3> BoosterUsed;
        /// <summary>A heavy clean landing with SlamWave: centre and radius.</summary>
        public static event Action<Vector3, float> SlamLanded;

        public static void RaiseNearMiss(Vector3 at, float distance) => NearMiss?.Invoke(at, distance);
        public static void RaiseEnemyDestroyed(Vector3 at) => EnemyDestroyed?.Invoke(at);
        public static void RaiseBoosterUsed(Vector3 at) => BoosterUsed?.Invoke(at);
        public static void RaiseSlamLanded(Vector3 at, float radius) => SlamLanded?.Invoke(at, radius);
        public static void RaiseTrickLanded(TrickResult t) => TrickLanded?.Invoke(t);
        public static void RaiseTrickStarted(string name) => TrickStarted?.Invoke(name);
        public static void RaisePopped() => Popped?.Invoke();
        public static void RaiseBailed() => Bailed?.Invoke();
        public static void RaiseExitReached() => ExitReached?.Invoke();
        public static void RaiseCoinCollected(int amount) => CoinCollected?.Invoke(amount);
        public static void RaiseCheckpointReached(Transform t) => CheckpointReached?.Invoke(t);
        public static void RaisePhaseChanged(RunPhase p) => PhaseChanged?.Invoke(p);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            TrickLanded = null; TrickStarted = null; Popped = null; Bailed = null; ExitReached = null;
            CoinCollected = null; CheckpointReached = null; PhaseChanged = null;
            NearMiss = null; EnemyDestroyed = null; BoosterUsed = null; SlamLanded = null;
        }
    }
}
