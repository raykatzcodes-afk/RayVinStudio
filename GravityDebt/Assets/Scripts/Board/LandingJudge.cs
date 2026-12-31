using System;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Board
{
    public enum LandingGrade { Clean, Sketchy, Bail }

    /// <summary>The defaults are Strict.</summary>
    [Serializable]
    public sealed class LandingLimits
    {
        public float ToleranceScale = 1f;   // times the BailTolerance stat
        public float HeadingSlack = 15f;    // extra degrees allowed sideways to travel
        public float FlipSlack = 5f;        // extra degrees allowed on an unfinished flip
        public float MaxImpact = 17f;       // m/s into the surface
        public float CleanAbove = 0.6f;     // cleanliness needed for a clean landing
    }

    /// <summary>What GameSettings.LandingHelp changes.</summary>
    public sealed class RideHelp
    {
        public LandingLimits Landing = new LandingLimits();
        public float AlignRate = 200f;          // deg/s, board toward the landing surface
        public float HeadingRate = 150f;        // deg/s, nose toward travel
        public float FinishSpinWithin = 0f;     // s before landing when a spin is rounded off for you
        public float SettleRate = 0f;           // deg/s, straightening out just after landing
        public float WallBailSpeed = 8f;
        public float Wobble = 1f;               // times balance instability
        public float RailFlipLimit = 100f;      // degrees of flip that may be left when a grind starts
        public bool FallsOffBalance = true;     // losing balance bails, otherwise the trick just ends
        public float HeadingReach = 20f;        // only a nose this close to straight is eased straight in the air
        public float FlipRush = 1f;             // how much faster than natural a flip may turn to beat the ground
        public bool RefusesLateFlips = false;   // ignore flicks that cannot be caught any more
        public bool GrabBails = true;           // landing with a hand still on the board

        static readonly RideHelp strict = new RideHelp();
        static readonly RideHelp standard = new RideHelp
        {
            Landing = new LandingLimits { ToleranceScale = 1.1f, HeadingSlack = 20f, FlipSlack = 25f, MaxImpact = 19f },
            AlignRate = 280f, HeadingRate = 240f, SettleRate = 250f, WallBailSpeed = 10f,
            Wobble = 0.9f, RailFlipLimit = 120f, HeadingReach = 40f, FlipRush = 1.15f
        };
        static readonly RideHelp relaxed = new RideHelp
        {
            // Sideways never bails here: it only costs speed and points.
            Landing = new LandingLimits { ToleranceScale = 1.75f, HeadingSlack = 60f, FlipSlack = 150f, MaxImpact = 27f },
            AlignRate = 480f, HeadingRate = 420f, FinishSpinWithin = 0.22f, SettleRate = 480f, WallBailSpeed = 14f,
            Wobble = 0.55f, RailFlipLimit = 260f, FallsOffBalance = false,
            HeadingReach = 90f, FlipRush = 100f, RefusesLateFlips = true, GrabBails = false
        };

        public static RideHelp For(LandingHelp level)
            => level == LandingHelp.Strict ? strict : level == LandingHelp.Standard ? standard : relaxed;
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
            tolerance = Mathf.Max(1f, tolerance * limits.ToleranceScale);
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
