using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.World
{
    public sealed class Coin : RiderTrigger
    {
        public int Amount = 1;

        void Update() => transform.Rotate(0f, 140f * Time.deltaTime, 0f, Space.World);

        protected override void OnRider(IRider rider)
        {
            gameObject.SetActive(false);
            GameEvents.RaiseCoinCollected(Amount);
        }
    }
}
