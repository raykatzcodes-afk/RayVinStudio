using UnityEngine;

namespace GravityDebt.Board
{
    public static class RiderFactory
    {
        /// <summary>A complete rider standing at position. It adds its own body, input and look on Awake.</summary>
        public static RiderController Create(Vector3 position, Quaternion rotation)
        {
            var go = new GameObject("Rider");
            go.transform.SetPositionAndRotation(position, rotation);
            var rider = go.AddComponent<RiderController>();
            rider.Respawn(position, rotation);
            return rider;
        }
    }
}
