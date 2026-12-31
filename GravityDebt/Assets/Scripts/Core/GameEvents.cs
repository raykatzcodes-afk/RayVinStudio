using System;
using UnityEngine;

namespace GravityDebt.Core
{
    public readonly struct TrickResult
    {
        public readonly string Name;
        public readonly int BaseScore;
        /// <summary>0..1, 1 is a perfectly clean landing.</summary>
        public readonly float Cleanliness;
        public TrickResult(string name, int baseScore, float cleanliness)
        { Name = name; BaseScore = baseScore; Cleanliness = cleanliness; }
    }

    /// <summary>The only way modules talk sideways. Unsubscribe in OnDisable.</summary>
    public static class GameEvents
    {
        public static event Action<TrickResult> TrickLanded;
        public static event Action<string> TrickStarted;
        public static event Action Bailed;
        public static event Action ExitReached;
        public static event Action<int> CoinCollected;
        public static event Action<Transform> CheckpointReached;
        public static event Action<RunPhase> PhaseChanged;

        public static void RaiseTrickLanded(TrickResult t) => TrickLanded?.Invoke(t);
        public static void RaiseTrickStarted(string name) => TrickStarted?.Invoke(name);
        public static void RaiseBailed() => Bailed?.Invoke();
        public static void RaiseExitReached() => ExitReached?.Invoke();
        public static void RaiseCoinCollected(int amount) => CoinCollected?.Invoke(amount);
        public static void RaiseCheckpointReached(Transform t) => CheckpointReached?.Invoke(t);
        public static void RaisePhaseChanged(RunPhase p) => PhaseChanged?.Invoke(p);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            TrickLanded = null; TrickStarted = null; Bailed = null; ExitReached = null;
            CoinCollected = null; CheckpointReached = null; PhaseChanged = null;
        }
    }
}
