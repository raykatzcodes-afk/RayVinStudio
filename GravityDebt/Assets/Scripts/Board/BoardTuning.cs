using System;

namespace GravityDebt.Board
{
    /// <summary>Feel values that upgrades do not touch. SI units, degrees.</summary>
    [Serializable]
    public sealed class BoardTuning
    {
        // Ground contact
        public float ProbeLift = 0.6f;          // rays start this far above the board
        public float WheelHalfWidth = 0.12f;
        public float WheelHalfBase = 0.38f;
        public float StickDistance = 0.25f;     // drops smaller than this are followed (kerbs)
        public float AlignRate = 18f;           // 1/s
        public float CrestLaunchAngle = 18f;    // sharper crests than this launch the rider
        public float CrestLaunchSpeed = 5f;
        public float InvertedMinSpeed = 4f;

        // Rolling
        public float RollingDrag = 0.15f;       // m/s^2
        public float AirDrag = 0.0015f;         // 1/m
        public float BrakeDeceleration = 9f;
        public float PushPeriod = 0.7f;
        public float PushMinNormalY = 0.85f;    // too steep to push above this slope
        public float HighSpeedTurn = 0.4f;      // share of TurnRate left at top speed
        public float CarveLoss = 0.02f;         // speed fraction lost per radian turned
        public float GripToLateralG = 1.8f;     // Grip * this = most sideways m/s^2 a carve can hold
        public float MaxSpeed = 45f;
        public float SlideFriction = 5.5f;
        public float SlideGrip = 0.8f;
        public float SlideMaxAngle = 80f;
        public float SlideMinSpeed = 3f;
        public float CrouchRate = 8f;           // 1/s
        public float PumpTravel = 0.7f;         // effective metres of leg extension
        public float AutoPump = 0.35f;          // pump rate while holding push in a transition
        public float PumpSpeedLimit = 1.35f;    // times TopSpeed

        // Air
        public float GravityScale = 1f;
        public float MinPop = 0.45f;            // pop share at zero strength
        public float CoyoteTime = 0.1f;
        public float PopBuffer = 0.15f;
        public float VertNormalY = 0.4f;        // steeper launch surfaces send you straight up
        public float VertDrift = 0.35f;         // m/s away from the wall, so you come back onto it
        public float AirAlignRate = 150f;       // deg/s toward the expected landing surface
        public float AirPitchMax = 24f;
        public float HeadingAssist = 120f;      // deg/s when not spinning
        public float SpinAcceleration = 1500f;  // deg/s^2
        public float WallBailSpeed = 8f;
        public float SketchySpeedKeep = 0.78f;
        public float UnstickTime = 1f;

        // Grinding
        public float RailSnapRadius = 0.55f;
        public float RailMaxRise = 1.5f;        // rising faster than this never snaps
        public float RailCooldown = 0.35f;
        public float RailRideHeight = 0.06f;
        public float RailMinSpeed = 0.6f;
        public float BalanceControl = 3.2f;
        public float BalanceInstability = 0.6f;
        public float BalanceInstabilityGrowth = 0.3f;

        // Rocketboard
        public float BoostTopSpeed = 1.7f;      // times TopSpeed
        public float BoostRechargeTime = 3f;    // seconds for a full tank on the ground
        public float BoostRechargeDelay = 0.5f;
        public float BoostAirLift = 0.35f;

        // Hoverboard
        public float HoverSpring = 70f;         // 1/s^2
        public float HoverDamping = 13f;        // 1/s
        public float HoverGrip = 0.5f;          // times Grip
        public float HoverGapTime = 0.4f;
        public float HoverGapGravity = 0.3f;

        // Bail and recovery
        public float BailTime = 1.4f;
        public float BailSpeedKeep = 0.55f;
        public float BailFriction = 5f;
        public float SafeSpotInterval = 0.75f;

        public LandingLimits Landing = new LandingLimits();
        public GlideSettings Glide = new GlideSettings();
    }
}
