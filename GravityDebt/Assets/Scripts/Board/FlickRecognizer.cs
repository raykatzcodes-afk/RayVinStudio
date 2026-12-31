using UnityEngine;

namespace GravityDebt.Board
{
    public readonly struct Flick
    {
        /// <summary>0..1, scales pop height.</summary>
        public readonly float Strength;
        public readonly FlipType Flip;
        public Flick(float strength, FlipType flip) { Strength = strength; Flip = flip; }
    }

    /// <summary>
    /// Pull the stick down to load, then snap it to another edge. A quicker snap pops higher; the edge picks the flip.
    /// The direction is read once the stick settles, so a curved flick is judged on where it ends.
    /// </summary>
    public sealed class FlickRecognizer
    {
        const float LoadMagnitude = 0.6f;
        const float EdgeMagnitude = 0.7f;
        const float DownSector = 140f;      // degrees away from up
        const float MaxFlickTime = 0.3f;
        const float FastFlickTime = 0.05f;
        const float SettleTime = 0.03f;
        const float SettleLimit = 0.1f;
        const float SettleAngle = 15f;
        const float FullLoadTime = 0.12f;
        const float FullKeyboardHold = 0.45f;

        enum Phase { Idle, Loaded, Flicking }

        Phase phase;
        float loadedAt, leftAt, edgeAt, angle;
        bool atEdge;

        public bool Loaded => phase == Phase.Loaded;

        public void Reset()
        {
            phase = Phase.Idle;
            atEdge = false;
        }

        /// <summary>Feed every sample in time order. True on the sample that completes a flick.</summary>
        public bool Feed(Vector2 stick, float time, out Flick flick)
        {
            flick = default;
            float magnitude = stick.magnitude;
            float now = magnitude > 0.01f ? Mathf.Atan2(stick.x, stick.y) * Mathf.Rad2Deg : 0f;
            bool down = magnitude >= LoadMagnitude && Mathf.Abs(now) >= DownSector;

            if (phase == Phase.Idle)
            {
                if (down) { phase = Phase.Loaded; loadedAt = time; }
                return false;
            }
            if (down)
            {
                phase = Phase.Loaded;
                atEdge = false;
                return false;
            }
            if (phase == Phase.Loaded)
            {
                phase = Phase.Flicking;
                leftAt = time;
                atEdge = false;
            }

            if (!atEdge)
            {
                if (time - leftAt > MaxFlickTime) { Reset(); return false; }
                if (magnitude < EdgeMagnitude) return false;
                atEdge = true;
                edgeAt = time;
                angle = now;
                return false;
            }

            bool released = magnitude < EdgeMagnitude;
            bool steady = !released && Mathf.Abs(Mathf.DeltaAngle(angle, now)) <= SettleAngle;
            if (!released) angle = now;
            float waited = time - edgeAt;
            if (!released && !(steady && waited >= SettleTime) && waited < SettleLimit) return false;

            flick = new Flick(StrengthOf(edgeAt - leftAt, leftAt - loadedAt), FlipFor(angle));
            Reset();
            return true;
        }

        static float StrengthOf(float flickTime, float loadTime)
        {
            float snap = Mathf.Lerp(1f, 0.35f, Mathf.InverseLerp(FastFlickTime, MaxFlickTime, flickTime));
            float load = Mathf.Lerp(0.7f, 1f, Mathf.Clamp01(loadTime / FullLoadTime));
            return snap * load;
        }

        /// <summary>Degrees from straight up, positive to the right.</summary>
        public static FlipType FlipFor(float degreesFromUp)
        {
            float a = Mathf.Abs(degreesFromUp);
            bool left = degreesFromUp < 0f;
            if (a < 22.5f) return FlipType.None;
            if (a < 67.5f) return left ? FlipType.Kickflip : FlipType.Heelflip;
            if (a < 112.5f) return left ? FlipType.ShoveIt : FlipType.FrontsideShoveIt;
            return left ? FlipType.VarialKickflip : FlipType.VarialHeelflip;
        }

        /// <summary>
        /// Space held then released, with arrows choosing the flip: left kickflip, right heelflip, down shove-it,
        /// down and a side varial, up and right frontside shove-it.
        /// </summary>
        public static Flick FromKeyboard(float holdSeconds, Vector2 arrows)
            => new Flick(Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(holdSeconds / FullKeyboardHold)), KeyboardFlip(arrows));

        public static FlipType KeyboardFlip(Vector2 arrows)
        {
            bool left = arrows.x < -0.3f, right = arrows.x > 0.3f, down = arrows.y < -0.3f, up = arrows.y > 0.3f;
            if (down) return left ? FlipType.VarialKickflip : right ? FlipType.VarialHeelflip : FlipType.ShoveIt;
            if (left) return FlipType.Kickflip;
            if (right) return up ? FlipType.FrontsideShoveIt : FlipType.Heelflip;
            return FlipType.None;
        }
    }
}
