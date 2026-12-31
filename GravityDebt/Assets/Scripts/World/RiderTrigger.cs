using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.World
{
    /// <summary>
    /// A trigger volume that reacts to the rider once. The rider needs a Rigidbody or CharacterController for Unity
    /// to report the overlap.
    /// </summary>
    public abstract class RiderTrigger : MonoBehaviour
    {
        bool fired;

        void OnTriggerEnter(Collider other)
        {
            if (fired) return;
            var rider = other.GetComponentInParent<IRider>();
            if (rider == null || rider.State == RiderState.Bailed) return;
            fired = true;
            OnRider(rider);
        }

        protected abstract void OnRider(IRider rider);
    }
}
