using GravityDebt.Core;

namespace GravityDebt.Board
{
    /// <summary>What the last jump measured.</summary>
    public struct JumpReport
    {
        /// <summary>Highest point above the take-off, metres.</summary>
        public float Height;
        /// <summary>From the flick to the wheels touching, seconds.</summary>
        public float AirTime;
        /// <summary>Speed into the ground, m/s.</summary>
        public float LandingSpeed;
        /// <summary>From the device reporting the flick to the first picture with the jump in it, seconds.</summary>
        public float InputDelay;
        /// <summary>0..1, how good the flick was.</summary>
        public float Strength;
    }

    /// <summary>How a base is shown: body, board and camera. None of it feeds back into physics.</summary>
    public sealed class RideLook
    {
        // Body and board
        public float SteerFollow = 9f;          // 1/s, how fast the drawn steering follows the real one
        public float LeanHertz = 3.2f;          // the body's lean is a spring; higher answers sooner
        public float LeanShare = 0f;            // share of the angle that balances the turn; 0 leans by the stick alone
        public float SquashPerImpact = 0.13f;   // for each m/s into the ground
        public float SquashFade = 6.5f;         // 1/s
        public float AirPitch = 2.2f;           // degrees the board tips for each m/s up or down
        public float SnapTime = 0.3f;           // s the tail stays cracked
        public float DustPerImpact = 1.6f;

        // Camera
        public float Closer = 1f;               // times the distance setting
        public float FastSpeed = 22f;           // where the lens is widest
        public float TurnTime = 0.16f, AirTurnTime = 0.45f;     // a jump keeps the view it took off with
        public float FollowTime = 0.09f, Trail = 0.035f;        // Trail: seconds of travel the filmer lags behind
        public float HopTime = 0f;              // s to follow a jump upward; 0 rises with the rider, which hides small jumps
        public float LandingKick = 0.22f;
    }

    /// <summary>
    /// How the plain board rides on plain ground: the numbers everything else builds on. Nothing changes them in play.
    /// Anything unreal is a RideModifier on top.
    /// </summary>
    public sealed class BasePhysics
    {
        public string Name;
        /// <summary>Physics steps a second.</summary>
        public int StepRate = 50;
        public BoardStats Stats = BoardStats.Default();
        public BoardTuning Tuning = new BoardTuning();
        public RideLook Look = new RideLook();
        /// <summary>m/s that pushing settles at.</summary>
        public float Cruise = 13f;

        /// <summary>
        /// A real skateboard: small honest pops, about 20 km/h from pushing, and big air only from ramps and speed.
        /// Ollie, air time, gravity and push speed aim at the table in DESIGN.md; the rest starts from real skateboarding.
        /// </summary>
        public static BasePhysics Real()
        {
            var b = new BasePhysics { Name = "Base", StepRate = 120, Cruise = 5.5f };
            BoardStats s = b.Stats;
            s[StatId.PushAcceleration] = 4.4f;
            s[StatId.TopSpeed] = 5.95f;         // pushes fade out toward this; drag settles a little below
            s[StatId.TurnRate] = 125f;          // the tightest turn, when slow
            s[StatId.Grip] = 14f;
            s[StatId.PopSpeed] = 2.34f;
            s[StatId.AirControl] = 0.4f;
            s[StatId.SpinSpeed] = 390f;
            BoardTuning t = b.Tuning;
            t.GravityScale = 1.07f;             // 10.5 m/s^2, up and down alike
            t.FallGravity = 1f;
            t.PopScale = 1f;
            t.PopTime = 0.1f;
            t.MinPop = 0.8f;
            t.FlickAccuracy = 0.12f;
            t.FlipTime = 0.72f;
            t.SpinAcceleration = 5200f;
            t.RollingDrag = 0.13f;
            t.AirDrag = 0.004f;
            t.PushPeriod = 0.78f;
            t.PushSnap = 0.8f;
            t.PushFade = 0.6f;
            t.BrakeDeceleration = 5.5f;
            t.TurnG = 7.5f;
            t.LeanTime = 0.035f;
            t.HighSpeedTurn = 1f;               // TurnG does this job
            t.CarveLoss = 0.03f;
            t.CrouchRate = 11f;
            t.VertNormalY = 0.5f;               // a quarter pipe 60 degrees steep at the lip already sends you back onto it
            t.LipByFrontWheels = true;
            t.StickDistance = 0.14f;
            t.CrestLaunchSpeed = 3.5f;
            t.SettleTime = 0.07f;
            t.SloppySettleTime = 0.35f;
            t.LandingGrip = 0.35f;
            t.SketchySpeedKeep = 0.7f;
            t.RailSnapRadius = 0.4f;
            t.RailSnapAbove = 0.35f;
            t.RailSnapBelow = 0.25f;
            t.RailPullRadius = 0.8f;
            t.WallRideMinSpeed = 3f;
            RideLook look = b.Look;
            look.SteerFollow = 40f;
            look.LeanHertz = 6.5f;
            look.LeanShare = 0.8f;
            look.SquashPerImpact = 0.26f;
            look.SquashFade = 11f;
            look.AirPitch = 4.4f;
            look.SnapTime = 0.24f;
            look.DustPerImpact = 3f;
            look.Closer = 0.84f;
            look.FastSpeed = 11f;
            look.TurnTime = 0.11f;
            look.AirTurnTime = 0.3f;
            look.FollowTime = 0.06f;
            look.Trail = 0.03f;
            look.HopTime = 0.35f;
            look.LandingKick = 0.5f;
            return b;
        }

        /// <summary>The numbers the game had up to v5: high, long jumps and fast pushing.</summary>
        public static BasePhysics Arcade() => new BasePhysics { Name = "Arcade" };
    }
}
