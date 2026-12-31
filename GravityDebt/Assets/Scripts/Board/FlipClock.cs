using UnityEngine;

namespace GravityDebt.Board
{
    /// <summary>
    /// Turns the board through one flip. It runs at its natural speed while there is air to spare and faster when the ground
    /// is close, so a flip that was started is caught before the wheels touch.
    /// </summary>
    public sealed class FlipClock
    {
        public const float StartDelay = 0.05f;      // the tail snaps first; also covers late corrections of the flick
        public const float CatchTime = 0.08f;       // feet on the board this long before landing
        const float Fastest = 0.16f, FastestDouble = 0.26f;
        const float Snap = 1.5f;                    // above 1 the board turns quickest at the start

        float raw, delay, pace = 1f;

        public FlipType Type { get; private set; }
        public bool Late { get; private set; }
        public bool Active => Type != FlipType.None;
        public bool Turning => Active && delay <= 0f;
        /// <summary>0..1 share of the rotation done.</summary>
        public float Progress => Ease(raw);

        /// <summary>Degrees still to turn.</summary>
        public float Remaining
        {
            get
            {
                Vector3 turn = TrickNamer.FlipRotation(Type);
                return (1f - Progress) * Mathf.Max(Mathf.Abs(turn.x), Mathf.Max(Mathf.Abs(turn.y), Mathf.Abs(turn.z)));
            }
        }

        static float Ease(float p) => 1f - Mathf.Pow(1f - Mathf.Clamp01(p), Snap);
        static bool IsDouble(FlipType type) => type == FlipType.DoubleKickflip || type == FlipType.DoubleHeelflip;
        static float Shortest(FlipType type) => IsDouble(type) ? FastestDouble : Fastest;

        /// <summary>Whether there is still time to start this and catch it.</summary>
        public static bool Fits(FlipType type, float timeToLand) => timeToLand >= Shortest(type) + CatchTime;

        public void Clear()
        {
            Type = FlipType.None;
            raw = delay = 0f;
        }

        /// <param name="time">Times the flip's natural time: below 1 is quicker.</param>
        public void Start(FlipType type, bool late, float startDelay = StartDelay, float time = 1f)
        {
            pace = 1f / time;
            Type = type;
            Late = late;
            raw = 0f;
            delay = startDelay;
        }

        /// <summary>Changes a flip that has hardly begun.</summary>
        public void Replace(FlipType type) => Type = type;

        /// <summary>The same flick again makes a kickflip or heelflip a double, if there is time.</summary>
        public bool TryDouble(FlipType again, float timeToLand)
        {
            if (again != Type) return false;
            FlipType twice = Type == FlipType.Kickflip ? FlipType.DoubleKickflip
                : Type == FlipType.Heelflip ? FlipType.DoubleHeelflip : FlipType.None;
            if (twice == FlipType.None) return false;
            // The board keeps its angle: half the share of twice the turn.
            float same = 1f - Mathf.Pow(1f - Progress * 0.5f, 1f / Snap);
            if (timeToLand - CatchTime < (1f - same) * FastestDouble) return false;
            Type = twice;
            raw = same;
            return true;
        }

        /// <param name="rush">The most times its natural speed the flip may turn to beat the ground.</param>
        /// <returns>True on the step that completes the flip.</returns>
        public bool Step(float dt, float timeToLand, float rush = 100f)
        {
            if (!Active) return false;
            float left = timeToLand - CatchTime;
            if (delay > 0f && left > Shortest(Type) + delay) { delay -= dt; return false; }
            delay = 0f;
            float natural = pace / TrickNamer.FlipDuration(Type);
            float needed = (1f - raw) / Mathf.Max(left, dt);
            raw += Mathf.Min(Mathf.Max(natural, needed), Mathf.Min(natural * rush, Mathf.Max(natural, 1f / Shortest(Type)))) * dt;
            return raw >= 0.9999f;
        }
    }

    /// <summary>Take-off speed and hang time. Popped jumps rise under normal gravity and come down a little faster.</summary>
    public static class PopMath
    {
        public static float Speed(float popStat, float strength, BoardTuning tuning)
            => popStat * tuning.PopScale * Mathf.Lerp(tuning.MinPop, 1f, Mathf.Clamp01(strength));

        /// <summary>0..1: how quick the flick was, less what it missed its direction by.</summary>
        public static float Strength(Flick flick, BoardTuning tuning)
            => Mathf.Clamp01(flick.Strength * (1f - tuning.FlickAccuracy * (1f - flick.Accuracy)));

        /// <summary>Highest point over flat ground, metres.</summary>
        public static float Height(float speed, float gravity, BoardTuning tuning)
            => speed * tuning.PopTime * 0.5f + speed * speed / (2f * gravity);

        /// <summary>Seconds in the air over flat ground, from the flick to the wheels touching.</summary>
        public static float AirTime(float speed, float gravity, BoardTuning tuning)
            => tuning.PopTime + speed / gravity + Mathf.Sqrt(2f * Height(speed, gravity, tuning) / (gravity * tuning.FallGravity));
    }
}
