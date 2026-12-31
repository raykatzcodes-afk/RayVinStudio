using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.World
{
    /// <summary>
    /// Reports the rider on every entry and about once a second while they stay. The run ignores this until the
    /// score goal is met, so a rider who arrives early must be able to earn the rest and be heard again.
    /// </summary>
    public sealed class ExitGate : MonoBehaviour
    {
        const float RepeatSeconds = 1f;
        readonly HashSet<Collider> inside = new HashSet<Collider>();
        IRider rider;
        float nextReport;

        void OnTriggerEnter(Collider other)
        {
            var arrived = other.GetComponentInParent<IRider>();
            if (arrived == null) return;
            Prune();
            bool newVisit = inside.Count == 0;
            rider = arrived;
            inside.Add(other);
            if (newVisit) Report();
        }

        void OnTriggerExit(Collider other) => inside.Remove(other);

        // Update rather than OnTriggerStay, which falls silent when the rider's body goes to sleep.
        void Update()
        {
            if (inside.Count == 0 || Time.time < nextReport) return;
            Prune();
            if (inside.Count > 0) Report();
        }

        /// <summary>Colliders switched off or destroyed while inside never report leaving.</summary>
        void Prune() => inside.RemoveWhere(c => c == null || !c.enabled || !c.gameObject.activeInHierarchy);

        void Report()
        {
            if (rider.State == RiderState.Bailed) return;
            nextReport = Time.time + RepeatSeconds;
            GameEvents.RaiseExitReached();
        }
    }
}
