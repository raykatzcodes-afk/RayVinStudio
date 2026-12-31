using System;
using UnityEngine;

namespace GravityDebt.Board
{
    public enum LandingGrade { Clean, Sketchy, Bail }

    [Serializable]
    public sealed class LandingLimits
    {
        public float HeadingSlack = 15f;    // extra degrees allowed sideways to travel
        public float FlipSlack = 5f;        // extra degrees allowed on an unfinished flip
        public float MaxImpact = 17f;       // m/s into the surface
        public float CleanAbove = 0.6f;     // cleanliness needed for a clean landing
    }

    public struct LandingInput
    {
        /// <summary>Board up against surface normal, degrees.</summary>
        public float SurfaceAngle;
        /// <summary>Board nose against travel, degrees. Backwards counts as straight; see FoldHeading.</summary>
        public float HeadingAngle;
        /// <summary>Degrees of flip still to go.</summary>
        public float FlipRemaining;
        /// <summary>Speed into the surface, m/s.</summary>
        public float ImpactSpeed;
        public bool HoldingGrab;
    }

    public readonly struct LandingVerdict
    {
        public readonly LandingGrade Grade;
        public readonly float Cleanliness;
        public LandingVerdict(LandingGrade grade, float cleanliness) { Grade = grade; Cleanliness = cleanliness; }
    }

    public static class LandingJudge
    {
        /// <summary>Riding backwards is fine, so 180 degrees off is the same as 0. Returns 0..90.</summary>
        public static float FoldHeading(float degrees)
        {
            float a = Mathf.Abs(Mathf.DeltaAngle(0f, degrees));
            return a > 90f ? 180f - a : a;
        }

        public static LandingVerdict Judge(LandingInput landing, float tolerance, LandingLimits limits)
        {
            tolerance = Mathf.Max(1f, tolerance);
            float surface = Mathf.Abs(landing.SurfaceAngle) / tolerance;
            float heading = FoldHeading(landing.HeadingAngle) / (tolerance + limits.HeadingSlack);
            float flip = Mathf.Abs(landing.FlipRemaining) / (tolerance + limits.FlipSlack);
            float impact = Mathf.Max(0f, landing.ImpactSpeed) / limits.MaxImpact;

            float worst = Mathf.Max(Mathf.Max(surface, heading), Mathf.Max(flip, impact));
            if (worst > 1f) return new LandingVerdict(LandingGrade.Bail, 0f);

            // Small errors are free, and a drop alone never ruins an otherwise good landing much.
            float angleError = Mathf.Max(surface, Mathf.Max(heading, flip));
            float clean = 1f - Mathf.Clamp01((angleError - 0.15f) / 0.85f);
            clean -= 0.3f * Mathf.Clamp01((impact - 0.6f) / 0.4f);
            if (landing.HoldingGrab) clean = Mathf.Min(clean, 0.4f);
            clean = Mathf.Clamp01(clean);
            return new LandingVerdict(clean >= limits.CleanAbove ? LandingGrade.Clean : LandingGrade.Sketchy, clean);
        }
    }
}
