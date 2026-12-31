using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.World
{
    public sealed class Coin : RiderTrigger
    {
        const float PopSeconds = 0.16f;
        public int Amount = 1;
        Vector3 home;
        float phase, taken = -1f;

        void Start()
        {
            home = transform.localPosition;
            // A line of coins turns as one wave.
            phase = home.x * 0.35f + home.z * 0.35f;
        }

        void Update()
        {
            float t = Time.time;
            transform.localRotation = Quaternion.Euler(0f, t * 170f + phase * 57f, 0f);
            if (taken < 0f) { transform.localPosition = home + Vector3.up * (Mathf.Sin(t * 2.6f + phase) * 0.07f); return; }
            // Taken: jumps up and shrinks away.
            float k = (t - taken) / PopSeconds;
            if (k >= 1f) { gameObject.SetActive(false); return; }
            transform.localPosition = home + Vector3.up * (0.9f * k);
            transform.localScale = Vector3.one * (k < 0.35f ? 1f + k * 1.4f : Mathf.Lerp(1.5f, 0f, (k - 0.35f) / 0.65f));
        }

        protected override void OnRider(IRider rider)
        {
            if (taken >= 0f) return;
            taken = Time.time;
            if (TryGetComponent(out Collider trigger)) trigger.enabled = false;
            GameEvents.RaiseCoinCollected(Amount);
        }
    }
}
