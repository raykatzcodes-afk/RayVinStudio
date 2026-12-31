using System;
using UnityEngine;

namespace GravityDebt.Hazards
{
    /// <summary>The rider as an enemy knows them, in the spot's space.</summary>
    public struct Sense
    {
        public bool Present;
        public Vector3 Position, Velocity;

        /// <summary>Seconds until the rider passes z; infinity if they never will at this rate.</summary>
        public float TimeTo(float z)
        {
            if (!Present || Mathf.Abs(Velocity.z) < 0.5f) return float.PositiveInfinity;
            float t = (z - Position.z) / Velocity.z;
            return t < 0f ? float.PositiveInfinity : t;
        }
    }

    public enum Stage { Idle, Warn, Strike, Recover }

    /// <summary>Idle, warn, strike, recover. A strike never comes without the whole warning first.</summary>
    public sealed class AttackClock
    {
        readonly float[] lengths = new float[4];
        float time;

        public Stage Stage { get; private set; }
        /// <summary>The stage began in the latest step.</summary>
        public bool Entered { get; private set; }
        public float Progress => lengths[(int)Stage] <= 0f ? 1f : Mathf.Clamp01(time / lengths[(int)Stage]);
        public float Warning => Stage == Stage.Warn ? Mathf.Max(0.02f, Progress) : 0f;

        public AttackClock(float idle, float warn, float strike, float recover, float head = 0f)
        {
            lengths[0] = idle; lengths[1] = warn; lengths[2] = strike; lengths[3] = recover;
            time = Mathf.Clamp01(head) * idle;
        }

        public bool In(Stage stage) => Stage == stage;
        public bool Starts(Stage stage) => Stage == stage && Entered;

        public void Step(float dt, bool mayWarn)
        {
            Entered = false;
            time += dt;
            if (time < lengths[(int)Stage] || (Stage == Stage.Idle && !mayWarn)) return;
            Stage = (Stage)(((int)Stage + 1) % 4);
            time = 0f;
            Entered = true;
        }
    }

    /// <summary>
    /// How one enemy moves and when it is dangerous, with no scene objects. Everything happens between z = 0 and half the
    /// spot's length, which is clear road whether a spot is measured from its middle or its near end.
    /// </summary>
    public abstract class Brain
    {
        const float Reaction = 0.05f;

        public EnemyKind Kind { get; private set; }
        public bool Small { get; private set; }
        public Danger[] Dangers = Array.Empty<Danger>();
        public Marker[] Markers = Array.Empty<Marker>();
        /// <summary>0..1 while an attack is announced.</summary>
        public float Warning { get; protected set; }
        public float StunLeft { get; private set; }

        protected float W, Run, Mid, Depth01, Telegraph, Clock;
        protected HazardRandom Random;

        public float HalfWidth => W;
        public float WarnTime => Telegraph;

        public void Begin(in EnemyRule rule, float halfWidth, float length, int depth, int seed)
        {
            Kind = rule.Kind;
            Small = rule.Small;
            W = Mathf.Clamp(halfWidth, rule.MinHalfWidth, 6f);
            Run = Mathf.Clamp(length * 0.5f, 2f, 14f);
            Mid = Run * 0.5f;
            Depth01 = HazardCatalog.Depth01(depth);
            Telegraph = HazardCatalog.Telegraph(depth);
            Random = new HazardRandom(seed);
            Clock = Random.Range(0f, 10f);
            Setup();
            Tick(0f, default);
        }

        public void Step(float dt, in Sense rider)
        {
            if (StunLeft > 0f)
            {
                StunLeft -= dt;
                Warning = 0f;
                for (int i = 0; i < Dangers.Length; i++) Dangers[i].Live = false;
                for (int i = 0; i < Markers.Length; i++) Markers[i].Level = 0f;
                return;
            }
            Clock += dt;
            Tick(dt, rider);
        }

        public void Stun(float seconds) => StunLeft = Mathf.Max(StunLeft, seconds);

        /// <summary>Takes a flying shot out of play.</summary>
        public virtual void Spend(int index) { Dangers[index].Live = Dangers[index].Shown = false; }

        protected abstract void Setup();
        protected abstract void Tick(float dt, in Sense rider);

        /// <summary>Whether a warning given now leaves the rider time to react before reaching z.</summary>
        protected bool MayStart(in Sense rider, float z)
        {
            float t = rider.TimeTo(z);
            return float.IsPositiveInfinity(t) || t > Telegraph + Reaction;
        }

        /// <summary>The same for a whole stretch: a moving rider must not be inside it already.</summary>
        protected bool MayStart(in Sense rider, float from, float to)
        {
            bool inside = rider.Present && rider.Position.z > from && rider.Position.z < to;
            if (inside && Mathf.Abs(rider.Velocity.z) >= 0.5f) return false;
            return MayStart(rider, from) && MayStart(rider, to);
        }

        /// <summary>The moment to start a warning that ends 'early' to 'early + lead' seconds before the rider reaches z.</summary>
        protected bool Ambush(in Sense rider, float z, float early, float lead)
        {
            if (!rider.Present) return false;
            float t = rider.TimeTo(z) - Telegraph - Mathf.Max(early, Reaction);
            if (float.IsPositiveInfinity(t))
                return rider.Velocity.sqrMagnitude < 0.25f && Mathf.Abs(rider.Position.z - z) < 6f;
            return t > 0f && t <= lead;
        }

        /// <summary>Where the rider will be across the spot when they reach z, kept inside limit.</summary>
        protected static float AimX(in Sense rider, float z, float limit)
        {
            float t = rider.TimeTo(z);
            float x = rider.Position.x + (t < 3f ? rider.Velocity.x * t : 0f);
            return Mathf.Clamp(x, -limit, limit);
        }

        protected static Marker Circle(Vector3 at, float radius, float level) =>
            new Marker { Centre = new Vector3(at.x, 0f, at.z), HalfX = radius, HalfZ = radius, Round = true, Level = level };

        protected static Marker Strip(float x, float z0, float z1, float halfX, float level) =>
            new Marker { Centre = new Vector3(x, 0f, (z0 + z1) * 0.5f), HalfX = halfX, HalfZ = Mathf.Abs(z1 - z0) * 0.5f, Level = level };

        protected static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
    }
}
