using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Board
{
    /// <summary>Everything the look needs to know this frame. Signs are relative to the board's nose.</summary>
    public struct BoardPose
    {
        /// <summary>Degrees the rider would lean to balance the turn, right is positive.</summary>
        public float TurnLean;
        public float Speed, Steer, Crouch, Balance, ManualBalance, VerticalSpeed;
        public FlipType Flip;
        /// <summary>0..1 through the flip.</summary>
        public float FlipProgress;
        /// <summary>0..1 through a push stroke, or below 0 when not pushing.</summary>
        public float PushCycle;
        public GrabType Grab;
        public GrindType Grind;
        /// <summary>-1 on the tail, 1 on the nose.</summary>
        public int Manual;
        public bool Flipping, Airborne, Grounded, Grinding, Gliding, Boosting, Sliding, Shielded, PushLeft;
        public int Facing;
    }

    /// <summary>
    /// Poses the board and the rider. Purely cosmetic: no colliders, and nothing here feeds back into physics.
    /// The board goes first and the feet follow it exactly. Hips, chest and hands ride on springs, so every change of pose
    /// has weight, and a foot that changes its job (push, flick, catch) glides there from where it was.
    /// </summary>
    public sealed partial class BoardVisual : MonoBehaviour
    {
        const float FrontSpot = 0.25f, RearSpot = -0.28f;
        const float WholeTurnHeight = 0.75f;

        enum FeetJob { Planted, Flicking, PushFront, PushRear, Falling }

        LookKit kit;
        BoardModel board;
        RiderFigure figure;
        Transform whole, boardPivot;
        RideKind kind;
        RiderClass rider;
        bool built, tumbling;
        RideLook look = new RideLook();
        float strokeTime = 0.7f;
        BoardPose pose;

        float tumbleTime, sincePop = 10f, sinceCatch = 10f, sinceDash = 10f, sinceSlam = 10f, sinceLand = 10f, bubbleFlash;
        float squash;               // landing compression, springs back
        float slamRadius, sink, idle, steer, leanNow, leanSpeed;
        float gripFront, gripRear;  // 0..1, a hand closing on the board
        bool nolliePop;
        Quaternion boardLean = Quaternion.identity;
        FigurePose shown, motion;   // springs: where the body is and how fast each part moves
        bool hasShown, fallsFromRide;
        FigurePose fallFrom;        // the pose the fall started in
        Vector3 fallBoardAt;
        Quaternion fallBoardTurn;
        FeetJob job;
        Vector3 slipFront, slipRear;                    // how far a foot was from its new place when it changed job
        float slipAge;
        Quaternion twistFront = Quaternion.identity, twistRear = Quaternion.identity;
        Vector3 grabFront, grabRear;

        void Awake() => Build();

        void Build()
        {
            if (built) return;
            built = true;
            kit = new LookKit(gameObject.layer);
            whole = kit.Empty("Whole", transform);
            boardPivot = kit.Empty("Board", whole);
            board = new BoardModel(kit, boardPivot);
            figure = new RiderFigure(kit, whole);
            BuildEffects();
            SetStyle(new BoardStyle());
        }

        void OnDestroy() { if (kit != null) kit.ReleaseAll(); }

        public void Use(BasePhysics basis)
        {
            look = basis.Look;
            strokeTime = basis.Tuning.PushPeriod;
        }

        // ---- What it looks like --------------------------------------------------------------------------------------

        public void ApplyTier(BoardTier tier) { Build(); board.SetTier(tier); PlaceTail(); }

        public void SetRiderClass(RiderClass value)
        {
            Build();
            if (rider == value) return;
            rider = value;
            board.SetRider(value);
            PlaceTail();
            ResetPose();
        }

        public void SetRideKind(RideKind newKind)
        {
            Build();
            kind = newKind;
            board.SetKind(newKind);
            PlaceTail();
            ColourGround();
        }

        public void SetStyle(BoardStyle style)
        {
            Build();
            board.SetStyle(style);
            Color c = board.TrailColor;
            trail.startColor = new Color(c.r, c.g, c.b, 0.85f);
            trail.endColor = new Color(c.r, c.g, c.b, 0f);
        }

        // ---- Moments -------------------------------------------------------------------------------------------------

        public void SetPose(BoardPose newPose) => pose = newPose;

        public void Pop(bool nollie)
        {
            sincePop = 0f;
            nolliePop = nollie;
            squash = 0f;
            Puff(new Vector3(0f, 0.05f, nollie ? 0.4f : -0.4f), 7, 1.6f);
        }

        public void Catch(FlipType flip)
        {
            sinceCatch = 0f;
            float yaw = Mathf.Abs(TrickNamer.FlipRotation(flip).y);
            if (!board.Strapped && !board.IsBike && Mathf.Abs(yaw - 180f) < 1f) board.Reverse();
        }

        public void Land(float impact)
        {
            squash = Mathf.Max(squash, Mathf.Clamp(impact * look.SquashPerImpact, 0.25f, 1f));
            sinceLand = 0f;
            int count = Mathf.RoundToInt(Mathf.Clamp(impact * look.DustPerImpact, 4f, 18f));
            Puff(new Vector3(0f, 0.05f, 0.25f), count, 1.2f + impact * 0.18f);
            Puff(new Vector3(0f, 0.05f, -0.25f), count, 1.2f + impact * 0.18f);
        }

        public void Dash() => sinceDash = 0f;

        public void Slam(float radius)
        {
            sinceSlam = 0f;
            slamRadius = radius;
            Puff(new Vector3(0f, 0.05f, 0f), 30, 6f);
        }

        public void BreakShield() => bubbleFlash = 1f;

        public void BeginTumble()
        {
            if (!tumbling)
            {
                tumbleTime = 0f;
                fallFrom = shown;
                fallBoardAt = boardPivot.localPosition;
                fallBoardTurn = boardPivot.localRotation;
                fallsFromRide = hasShown;
            }
            tumbling = true;
        }

        /// <summary>Back to standing, with no trail drawn across a teleport.</summary>
        public void ResetPose()
        {
            tumbling = hasShown = false;
            pose = default;
            pose.PushCycle = -1f;
            pose.Facing = 1;
            squash = sink = steer = leanNow = leanSpeed = gripFront = gripRear = 0f;
            sincePop = sinceCatch = sinceDash = sinceLand = 10f;
            boardLean = Quaternion.identity;
            board.Straighten();
            crankAngle = barAngle = tableLean = 0f;
            board.TurnBike(0f, 0f, 0f);
            whole.localPosition = boardPivot.localPosition = Vector3.zero;
            whole.localRotation = boardPivot.localRotation = Quaternion.identity;
            figure.ResetCloth();
            trail.Clear();
            exhaust.Clear();
            spray.Clear();
            dust.Clear();
            sparks.Clear();
        }

        // ---- Every frame ---------------------------------------------------------------------------------------------

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            sincePop += dt;
            sinceCatch += dt;
            sinceDash += dt;
            sinceSlam += dt;
            sinceLand += dt;
            idle += dt;
            // Held for a moment at the bottom, then let go.
            squash = Mathf.MoveTowards(squash * Mathf.Exp((sinceLand < 0.07f ? -1f : -look.SquashFade) * dt), 0f, 0.15f * dt);
            steer = Mathf.Lerp(steer, pose.Steer, 1f - Mathf.Exp(-look.SteerFollow * dt));
            board.Steer(pose.Grounded && !tumbling ? steer * 13f : 0f);
            board.Animate(pose.Speed, pose.Gliding && !tumbling, pose.Boosting && !tumbling, dt);
            MoveEffects(dt);
            if (tumbling) Tumble(dt); else Ride(dt);
        }

        // ---- Falling -------------------------------------------------------------------------------------------------

        /// <summary>Over the front in one loose somersault, a flat landing, a bounce, and one leg that comes down late.</summary>
        void Tumble(float dt)
        {
            float before = tumbleTime;
            tumbleTime += dt;
            float t = tumbleTime, face = pose.Facing < 0 ? -1f : 1f;
            whole.localPosition = Vector3.zero;
            whole.localRotation = Quaternion.identity;

            // The board has its own plans.
            float gone = 1f - Mathf.Exp(-2.6f * t), hop = Mathf.Abs(Mathf.Sin(Mathf.Min(t * 3.4f, Mathf.PI * 2f))) * Mathf.Exp(-1.8f * t);
            float boardRoll = Mathf.Min(t / 0.9f, 1f);
            boardPivot.localRotation = Quaternion.Euler(0f, 230f * gone, 0f) * Quaternion.Euler(0f, 0f, 540f * (1f - (1f - boardRoll) * (1f - boardRoll)));
            boardPivot.localPosition = new Vector3(1.15f * gone, 0.75f * hop + board.DeckTop * boardRoll, (-0.5f * gone) * face);

            float into = fallsFromRide ? Mathf.SmoothStep(0f, 1f, t / 0.16f) : 1f;
            if (into < 1f)
            {
                boardPivot.localPosition = Vector3.Lerp(fallBoardAt, boardPivot.localPosition, into);
                boardPivot.localRotation = Quaternion.Slerp(fallBoardTurn, boardPivot.localRotation, into);
            }

            const float fall = 0.58f;
            float drop = Mathf.Clamp01(t / fall), after = Mathf.Max(0f, t - fall);
            float bounce = after > 0f && after < 0.3f ? Mathf.Sin(after / 0.3f * Mathf.PI) * 0.17f : 0f;
            float spin = 450f * Mathf.SmoothStep(0f, 1f, drop * 0.85f + 0.15f * drop * drop) + 7f * bounce / 0.17f;
            float height = Mathf.Lerp(0.62f, 0.19f, drop * drop) + 0.55f * Mathf.Sin(drop * Mathf.PI) + bounce;
            if (before < fall && t >= fall) Thud(face, 16);
            if (before < fall + 0.3f && t >= fall + 0.3f) Thud(face, 8);

            float loose = Mathf.Exp(-3.2f * after);     // limbs keep flapping a little after the landing
            float w1 = Mathf.Sin(t * 15f) * loose, w2 = Mathf.Sin(t * 12f + 1.7f) * loose, w3 = Mathf.Sin(t * 18f + 0.6f) * loose;
            float late = after > 0f ? Mathf.Exp(-4.5f * after) : drop;       // bent legs flop down last
            float twitch = after > 0.55f ? Mathf.Max(0f, Mathf.Sin((after - 0.55f) * 15f)) * 0.09f : 0f;
            // Seen as if standing: chest toward the way ahead, feet below. The spin then lays it on its face.
            var p = new FigurePose
            {
                HipHeight = 0f, HipTwist = 72f * face, Twist = (80f + 14f * w1) * face, Look = (80f + 26f * w2) * face, Nod = -22f + 14f * w3,
                Tilt = (-12f + 50f * Mathf.Sin(drop * Mathf.PI) + 8f * w1) * face, Splay = 0.9f, Loose = true,
                FootFront = new Vector3(-0.24f + 0.1f * w2, -0.62f + 0.34f * late + 0.12f * w1, (-0.42f * late + 0.18f * w3) * face),
                FootRear = new Vector3(0.24f - 0.08f * w3, -0.66f + 0.2f * late - 0.12f * w2, (-0.2f * late - 0.2f * w1) * face),
                HandFront = new Vector3(-0.52f + 0.12f * w3, 0.62f + 0.22f * w1, (0.12f + 0.28f * w2) * face),
                HandRear = new Vector3(0.5f - 0.1f * w1, 0.72f - 0.24f * w2 + twitch, (0.12f - 0.26f * w3) * face)
            };
            p.TurnFront = Quaternion.Euler(40f * face * late, -90f * face - 25f, 0f);
            p.TurnRear = Quaternion.Euler(30f * face * late, -90f * face + 30f, 0f);
            Quaternion turn = Quaternion.Euler(spin * face, 0f, 0f) * Quaternion.Euler(0f, 0f, 14f * w2 * (1f - drop));
            var at = new Vector3(-0.1f * gone, height, 0.25f * gone * face);
            if (into < 1f)
            {
                // Falls out of whatever the rider was doing, turning about the hips from the first frame.
                Quaternion lean = Quaternion.Euler(0f, 0f, leanNow);
                float mirror = MirrorNow;
                at = Vector3.Lerp(lean * new Vector3(fallFrom.HipBack * mirror, fallFrom.HipHeight, fallFrom.HipShift), at, into);
                if (before <= 0f) figure.MoveOrigin(at);
                turn = Quaternion.Slerp(lean, turn, into);
                p = FigurePose.Lerp(fallFrom.FromHips(), p, into);
            }
            figure.Apply(p, GameSettings.Goofy, at, turn, dt);
            hasShown = false;
        }

        void Thud(float face, int count) => Puff(new Vector3(0f, 0.08f, 0.45f * face), count, 2.4f);

        // ---- Riding --------------------------------------------------------------------------------------------------

        void Ride(float dt)
        {
            bool goofy = GameSettings.Goofy, air = pose.Airborne || pose.Gliding;
            float mirror = goofy ? -1f : 1f;
            float lean = steer * (air ? 6f : 19f);
            // Leaning by force: hard into a fast turn, hardly at all when creeping round.
            if (!air && look.LeanShare > 0f) lean = Mathf.Abs(pose.TurnLean) * look.LeanShare > Mathf.Abs(steer) * 7f ? pose.TurnLean * look.LeanShare : steer * 7f;
            for (float left = Mathf.Min(dt, 0.12f); left > 0f; left -= 0.01f)
                Spring(ref leanNow, ref leanSpeed, -lean - pose.Balance * 27f, look.LeanHertz, 0.72f, Mathf.Min(left, 0.01f));
            if (board.IsBike) PoseBike(mirror, air, dt); else PoseBoard(mirror, air, dt);

            FeetJob newJob = FeetJob.Planted;
            if (board.IsBike) newJob = FeetJob.Planted;
            else if (pose.PushCycle >= 0f && PushesWithAFoot) newJob = (mirror > 0f ? pose.PushLeft : !pose.PushLeft) ? FeetJob.PushFront : FeetJob.PushRear;
            else if (pose.Flipping && !board.Strapped) newJob = FeetJob.Flicking;

            FigurePose p = board.IsBike ? BikePose(mirror, air) : WantedPose(mirror, air, newJob);
            if (!hasShown)
            {
                shown = p;
                motion = default;
                slipFront = slipRear = Vector3.zero;
                twistFront = twistRear = Quaternion.identity;
                job = newJob;
                hasShown = true;
            }
            if (newJob != job)
            {
                job = newJob;
                slipAge = 0f;
                slipFront = shown.FootFront - p.FootFront;
                slipRear = shown.FootRear - p.FootRear;
                twistFront = shown.TurnFront * Quaternion.Inverse(p.TurnFront);
                twistRear = shown.TurnRear * Quaternion.Inverse(p.TurnRear);
            }
            // Eases away from the old place as well as into the new one.
            slipAge += dt;
            float haste = (job == FeetJob.Flicking ? 42f : 24f) * slipAge, glide = (1f + haste) * Mathf.Exp(-haste);

            float quick = air || squash > 0.1f ? 5.2f : 3.6f;
            for (float left = Mathf.Min(dt, 0.12f); left > 0f; left -= 0.01f)
            {
                float step = Mathf.Min(left, 0.01f);
                Spring(ref shown.HipHeight, ref motion.HipHeight, p.HipHeight, quick, 0.78f, step);
                Spring(ref shown.HipShift, ref motion.HipShift, p.HipShift, 3.6f, 0.85f, step);
                Spring(ref shown.HipBack, ref motion.HipBack, p.HipBack, 3.6f, 0.85f, step);
                Spring(ref shown.HipTwist, ref motion.HipTwist, p.HipTwist, 3.2f, 0.85f, step);
                Spring(ref shown.Bend, ref motion.Bend, p.Bend, 3.6f, 0.75f, step);
                Spring(ref shown.Twist, ref motion.Twist, p.Twist, 3f, 0.72f, step);
                Spring(ref shown.Look, ref motion.Look, p.Look, 3.4f, 0.9f, step);
                Spring(ref shown.Nod, ref motion.Nod, p.Nod, 3f, 0.75f, step);
                Spring(ref shown.Tilt, ref motion.Tilt, p.Tilt, 3.4f, 0.75f, step);
                Spring(ref shown.Splay, ref motion.Splay, p.Splay, 3f, 1f, step);
                Spring(ref shown.HandFront, ref motion.HandFront, p.HandFront, 3.1f, 0.62f, step);
                Spring(ref shown.HandRear, ref motion.HandRear, p.HandRear, 2.8f, 0.62f, step);
            }
            shown.FootFront = p.FootFront + slipFront * glide;
            shown.FootRear = p.FootRear + slipRear * glide;
            shown.TurnFront = Quaternion.Slerp(Quaternion.identity, twistFront, glide) * p.TurnFront;
            shown.TurnRear = Quaternion.Slerp(Quaternion.identity, twistRear, glide) * p.TurnRear;

            bool frontGrab = pose.Grab == GrabType.Melon || pose.Grab == GrabType.Mute || pose.Grab == GrabType.Nose;
            gripFront = Mathf.MoveTowards(gripFront, frontGrab ? 1f : 0f, dt * 7f);
            gripRear = Mathf.MoveTowards(gripRear, pose.Grab != GrabType.None && !frontGrab ? 1f : 0f, dt * 7f);
            FigurePose drawn = shown;
            if (board.IsBike) { drawn.HandFront = p.HandFront; drawn.HandRear = p.HandRear; }     // hands never lag behind the grips
            else drawn.HandFront = Vector3.Lerp(shown.HandFront, grabFront, Mathf.SmoothStep(0f, 1f, gripFront));
            if (!board.IsBike) drawn.HandRear = Vector3.Lerp(shown.HandRear, grabRear, Mathf.SmoothStep(0f, 1f, gripRear));
            figure.Apply(drawn, goofy, Vector3.zero, Quaternion.Euler(0f, 0f, leanNow), dt);
        }

        static void Spring(ref float x, ref float v, float goal, float hertz, float damping, float step)
        {
            float w = hertz * Mathf.PI * 2f;
            v = (v + (goal - x) * w * w * step) / (1f + 2f * damping * w * step + w * w * step * step);
            x += v * step;
        }

        static void Spring(ref Vector3 x, ref Vector3 v, Vector3 goal, float hertz, float damping, float step)
        {
            float w = hertz * Mathf.PI * 2f;
            v = (v + (goal - x) * (w * w * step)) / (1f + 2f * damping * w * step + w * w * step * step);
            x += v * step;
        }
    }
}
