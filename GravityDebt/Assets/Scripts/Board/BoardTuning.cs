using System;
using GravityDebt.Core;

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
        public float PushSnap = 0f;             // 0 drives evenly, 1 puts all of a stroke's force at its start
        public float PushFade = 0.25f;          // share of top speed over which a stroke fades out
        public float PushMinNormalY = 0.85f;    // too steep to push above this slope
        public float HighSpeedTurn = 0.4f;      // share of TurnRate left at top speed
        public float TurnG = 0f;                // most sideways m/s^2 a turn leans into; 0 turns at any speed by TurnRate alone
        public float LeanTime = 0f;             // s, how quickly the turn builds up to the stick (two thirds of the way); 0 turns at once
        public float CarveLoss = 0.02f;         // speed fraction lost per radian turned
        public float GripToLateralG = 1.8f;     // Grip * this = most sideways m/s^2 a carve can hold
        public float MaxSpeed = 45f;
        public float SlideFriction = 5.5f;      // m/s^2
        public float SlideGrip = 0.8f;
        public float SlideMaxAngle = 80f;
        public float SlideMinSpeed = 3f;
        public float CrouchRate = 8f;           // 1/s
        public float PumpTravel = 0.7f;         // effective metres of leg extension
        public float AutoPump = 0.35f;          // pump rate while holding push in a transition
        public float PumpSpeedLimit = 1.35f;    // times TopSpeed

        // Air
        public float GravityScale = 1f;
        public float FallGravity = 1.35f;       // times gravity on the way down from a pop
        public float PopScale = 1.1f;           // times PopSpeed
        public float MinPop = 0.72f;            // pop share at zero strength; enough air for any single flip
        public float FlickAccuracy = 0f;        // share of the pop lost by a flick between two directions
        public float PopTime = 0f;              // s the legs push for; 0 is a single kick
        public float FlipTime = 1f;             // times each flip's natural time
        public float CoyoteTime = 0.18f;
        public float PopBuffer = 0.25f;          // no shorter than the quickest flip, so a late flick always does something
        public float VertNormalY = 0.4f;        // steeper launch surfaces send you straight up
        public bool LipByFrontWheels = false;   // judge that by the wheels that lead over the lip, not by all four
        public float VertDrift = 0.35f;         // m/s away from the wall, so you come back onto it
        public float AirPitchMax = 18f;
        public float SpinDeadZone = 0.25f;      // less steering than this only drifts
        public float SpinAcceleration = 2600f;  // deg/s^2
        public float SettleTime = 0.18f;        // s of straightening out after a clean landing
        public float SloppySettleTime = 0.18f;  // and after the worst one that is not a fall
        public float LandingGrip = 0.25f;       // times Grip while it settles
        public float SketchySpeedKeep = 0.78f;
        public float UnstickTime = 1f;

        // Grinding
        public float RailSnapRadius = 0.6f;     // metres to the side
        public float RailSnapAbove = 0.55f;
        public float RailSnapBelow = 0.35f;
        public float RailPullRadius = 1.3f;     // falling this close to a rail bends the path toward it
        public float RailPull = 14f;            // m/s^2
        public float RailMaxRise = 0.5f;        // moving up from the rail faster than this never snaps
        public float RailCooldown = 0.35f;
        public float RailRideHeight = 0.06f;
        public float RailMinSpeed = 0.6f;
        public float RailCorner = 0.4f;         // metres either side of a bend over which the rider swings round it
        public float RailJoint = 0.7f;          // rails whose ends are this close carry the grind on
        public float BalanceControl = 3.2f;
        public float BalanceInstability = 0.6f;
        public float BalanceInstabilityGrowth = 0.3f;

        // Manuals
        public float ManualControl = 2.6f;
        public float ManualInstability = 0.3f;
        public float ManualInstabilityGrowth = 0.12f;
        public float ManualMinSpeed = 1.2f;

        // Abilities
        public float DoublePopShare = 0.95f;    // of a full pop
        public float DashSpeed = 6f;            // m/s added
        public float DashImmunity = 0.45f;
        public float ShieldRecharge = 12f;
        public float SpawnImmunity = 1.5f;
        public float HitImmunity = 1.2f;
        public float SlamImpact = 7.5f;         // m/s into the ground that makes a slam
        public float SlowFallGravity = 0.4f;
        public float SlowFallSpeed = 5f;
        public float WallRideTime = 1f;
        public float WallRideMinSpeed = 4f;
        public float WallRideGravity = 0.25f;
        public float GrindRushAcceleration = 3f;

        // Rocketboard
        public float BoostTopSpeed = 1.7f;      // times TopSpeed
        public float BoostRechargeTime = 3f;    // seconds for a full tank on the ground
        public float BoostRechargeDelay = 0.5f;
        public float BoostAirLift = 0.35f;

        // Hoverboard
        public float HoverSpring = 70f;         // 1/s^2
        public float HoverDamping = 13f;        // 1/s
        public float HoverGapTime = 0.4f;
        public float HoverGapGravity = 0.3f;

        // Bail and recovery
        public float BailTime = 1.4f;
        public float BailSpeedKeep = 0.55f;
        public float BailFriction = 5f;
        public float SafeSpotInterval = 0.75f;

        public GlideSettings Glide = new GlideSettings();
    }
}
