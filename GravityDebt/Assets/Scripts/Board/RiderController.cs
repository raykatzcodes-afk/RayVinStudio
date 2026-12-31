using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Board
{
    /// <summary>
    /// The rider and board as one rigidbody. The transform sits where the wheels touch (or at hover height), and we own
    /// rotation and gravity; the physics engine only handles collisions. Ground, air, grind and abilities live in partial files.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed partial class RiderController : MonoBehaviour, IRider
    {
        const int RiderLayer = 2;   // built-in "Ignore Raycast", so our own probes and the camera skip us
        const int WaterLayer = 4;   // built-in "Water"

        public BoardTuning Tuning = new BoardTuning();

        /// <summary>Falling below this counts as a bail. Set from LevelInfo.KillHeight for every level.</summary>
        public float KillHeight { get; set; } = -1000f;

        public Transform Transform => transform;
        public Vector3 Velocity => velocity;
        public RiderState State => state;
        public BoardStats Stats => stats;
        public float BoostFraction => stats.Tier >= BoardTier.Rocketboard ? fuel : 0f;
        public bool InputEnabled
        {
            get => input.Listening;
            set => input.Listening = value;
        }

        /// <summary>-1..1 while grinding; the rider falls at either end. 0 otherwise.</summary>
        public float GrindBalance => state == RiderState.Grinding ? balance : 0f;
        /// <summary>-1..1 during a manual: -1 the tail drags, 1 the nose drops. 0 otherwise.</summary>
        public float ManualBalance => manual != 0 ? manualBalance : 0f;
        public bool IsBoosting => boosting && state != RiderState.Bailed;
        public RideKind RideKind => kind;

        Rigidbody body;
        RiderInput input;
        BoardVisual visual;
        BmxVisual bmxVisual;
        MoonboardVisual moonboardVisual;
        PhysicsMaterial slippery;
        BoardStats stats = BoardStats.Default();
        readonly TrickCombo combo = new TrickCombo();

        RideKind kind = RideKind.Street;
        SurfaceFeel feel = SurfaceFeel.For(RideKind.Street);
        RideHelp help = RideHelp.For(LandingHelp.Relaxed);
        RiderState state = RiderState.Airborne;
        RiderCommand command;
        Vector3 velocity;
        Quaternion rotation = Quaternion.identity;
        int epoch;              // rises on every placement, so a step interrupted by Respawn writes nothing back
        int facing = 1;         // -1 when rolling tail first
        float crouch, crouchSpeed;
        float fuel = 1f, sinceBoost;
        bool boosting;

        bool touching;          // the body capsule touched something since the last step
        Vector3 touchNormal;

        Vector3 safePosition, candidatePosition;
        Quaternion safeRotation = Quaternion.identity, candidateRotation = Quaternion.identity;
        bool hasCandidate;
        float candidateAge;
        float bailTimer;

        bool Hovering => stats.Class == RiderClass.Moonboard || stats.Tier >= BoardTier.Hoverboard;
        float RideHeight => Hovering ? Mathf.Max(0.1f, stats[StatId.HoverHeight]) : 0f;
        Vector3 Gravity => Physics.gravity * Tuning.GravityScale;
        Vector3 Up => rotation * Vector3.up;
        Vector3 Nose => rotation * Vector3.forward;

        void Awake()
        {
            gameObject.layer = RiderLayer;
            gameObject.tag = "Player";

            body = GetComponent<Rigidbody>();
            if (body == null) body = gameObject.AddComponent<Rigidbody>();
            body.mass = 70f;
            body.useGravity = false;
            body.linearDamping = 0f;
            body.angularDamping = 0f;
            body.constraints = RigidbodyConstraints.FreezeRotation;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.interpolation = RigidbodyInterpolation.Interpolate;

            slippery = new PhysicsMaterial("Rider")
            {
                staticFriction = 0f,
                dynamicFriction = 0f,
                bounciness = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
            // Starts above kerb height so kerbs meet the wheel probes, not the body.
            var capsule = gameObject.AddComponent<CapsuleCollider>();
            capsule.radius = 0.28f;
            capsule.height = 1.25f;
            capsule.center = new Vector3(0f, 0.95f, 0f);
            capsule.sharedMaterial = slippery;

            input = gameObject.AddComponent<RiderInput>();

            var look = new GameObject("Visual");
            look.layer = RiderLayer;
            look.transform.SetParent(transform, false);
            visual = look.AddComponent<BoardVisual>();
            visual.ApplyTier(stats.Tier);
            var bike = new GameObject("BMX");
            bike.transform.SetParent(transform, false);
            bmxVisual = bike.AddComponent<BmxVisual>();
            bmxVisual.SetActive(false);
            var moonboard = new GameObject("Moonboard");
            moonboard.transform.SetParent(transform, false);
            moonboardVisual = moonboard.AddComponent<MoonboardVisual>();
            moonboardVisual.SetActive(false);

            safePosition = transform.position;
            safeRotation = Upright(transform.rotation);
            rotation = safeRotation;
        }

        void OnDestroy() { if (slippery != null) Destroy(slippery); }

        public void ApplyStats(BoardStats newStats)
        {
            if (newStats == null) return;
            bool tierUp = newStats.Tier > stats.Tier;
            stats = newStats.Copy();
            bool bmx = stats.Class == RiderClass.BMX;
            bool moonboard = stats.Class == RiderClass.Moonboard;
            if (bmx)
            {
                stats[StatId.TopSpeed] = Mathf.Min(45f, stats[StatId.TopSpeed] * 1.04f);
                stats[StatId.PopSpeed] = Mathf.Min(14f, stats[StatId.PopSpeed] * 1.12f);
                stats[StatId.AirControl] = Mathf.Min(15f, stats[StatId.AirControl] * 1.12f);
                stats[StatId.SpinSpeed] = Mathf.Min(900f, stats[StatId.SpinSpeed] * 1.08f);
                stats[StatId.BailTolerance] = Mathf.Min(80f, stats[StatId.BailTolerance] + 4f);
            }
            if (moonboard)
            {
                stats[StatId.TopSpeed] = Mathf.Min(45f, stats[StatId.TopSpeed] * 1.08f);
                stats[StatId.TurnRate] = Mathf.Min(320f, stats[StatId.TurnRate] * 1.1f);
                stats[StatId.AirControl] = Mathf.Min(15f, stats[StatId.AirControl] * 1.16f);
                stats[StatId.SpinSpeed] = Mathf.Min(900f, stats[StatId.SpinSpeed] * 1.12f);
                stats[StatId.HoverHeight] = Mathf.Max(0.72f, stats[StatId.HoverHeight]);
            }
            if (tierUp) fuel = 1f;
            if (state == RiderState.Gliding && stats.Tier < BoardTier.Glider) state = RiderState.Airborne;
            visual.ApplyTier(stats.Tier);
            visual.SetRiderClass(stats.Class);
            bmxVisual.SetActive(bmx);
            bmxVisual.ApplyTier(stats.Tier);
            moonboardVisual.SetActive(moonboard);
            moonboardVisual.ApplyTier(stats.Tier);
        }

        public void Respawn(Vector3 position, Quaternion spawnRotation)
        {
            safePosition = position;
            safeRotation = Upright(spawnRotation);
            fuel = 1f;
            shieldWait = 0f;
            Place(position, safeRotation);
        }

        /// <summary>Where the next bail puts the rider, for example a checkpoint. Newer safe ground replaces it.</summary>
        public void SetSafeSpot(Vector3 position, Quaternion spotRotation)
        {
            safePosition = position;
            safeRotation = Upright(spotRotation);
            hasCandidate = false;
        }

        static Quaternion Upright(Quaternion q)
        {
            Vector3 flat = Vector3.ProjectOnPlane(q * Vector3.forward, Vector3.up);
            return flat.sqrMagnitude < 1e-4f ? Quaternion.identity : Quaternion.LookRotation(flat, Vector3.up);
        }

        void Place(Vector3 position, Quaternion placed)
        {
            epoch++;
            rotation = placed;
            velocity = Vector3.zero;
            // Interpolation off and on again, or the rider would smear across the map for a frame.
            body.interpolation = RigidbodyInterpolation.None;
            transform.SetPositionAndRotation(position, placed);
            body.position = position;
            body.rotation = placed;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.interpolation = RigidbodyInterpolation.Interpolate;

            state = RiderState.Airborne;    // settles onto the ground in the next step
            command = default;
            facing = 1;
            crouch = crouchSpeed = 0f;
            boosting = false;
            sinceBoost = 0f;
            touching = false;
            hasCandidate = false;
            candidateAge = 0f;
            bailTimer = 0f;
            combo.Clear();
            ResetGround();
            ResetAir();
            ResetGrind();
            ResetAbilities();
            input.Airborne = true;
            input.Clear();
            visual.ResetPose();
            bmxVisual.ResetPose();
            moonboardVisual.ResetPose();
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            command = input.Consume();
            help = RideHelp.For(GameSettings.LandingHelp);
            StepTimers(dt);
            if (state != RiderState.Grinding) velocity = body.linearVelocity;

            if (state == RiderState.Bailed)
            {
                StepBailed(dt);
                touching = false;
                return;
            }
            if (body.position.y < KillHeight)
            {
                Bail();
                return;
            }
            if (command.Reset)
            {
                Place(safePosition, safeRotation);
                return;
            }

            int startEpoch = epoch;
            float oldCrouch = crouch;
            float crouchGoal = command.Crouch || command.Loading ? 1f : 0f;
            crouch = Mathf.MoveTowards(crouch, crouchGoal, Tuning.CrouchRate * dt);
            crouchSpeed = (crouch - oldCrouch) / dt;
            StepFuel(dt);

            if (state == RiderState.Grounded) StepGround(dt);
            else if (state == RiderState.Grinding) StepGrind(dt);
            else StepAir(dt);

            touching = false;
            input.Airborne = state == RiderState.Airborne || state == RiderState.Gliding;
            if (epoch != startEpoch || state == RiderState.Bailed) return;

            velocity = Vector3.ClampMagnitude(velocity, Tuning.MaxSpeed);
            body.linearVelocity = state == RiderState.Grinding ? grindDrive : velocity;
            body.MoveRotation(rotation);
        }

        void StepFuel(float dt)
        {
            bool canBoost = stats.Tier >= BoardTier.Rocketboard && command.Boost && fuel > 0f;
            boosting = canBoost;
            if (boosting)
            {
                fuel = Mathf.Max(0f, fuel - dt / Mathf.Max(0.1f, stats[StatId.BoostCapacity]));
                sinceBoost = 0f;
                return;
            }
            sinceBoost += dt;
            // Holding the button on an empty tank must not sputter, so refilling waits for release.
            if (state == RiderState.Grounded && !command.Boost && sinceBoost >= Tuning.BoostRechargeDelay)
                fuel = Mathf.Min(1f, fuel + dt / Tuning.BoostRechargeTime);
        }

        /// <summary>Thrust that fades out toward the boosted top speed.</summary>
        void ApplyBoost(Vector3 direction, float dt)
        {
            if (!boosting) return;
            float limit = Mathf.Max(1f, stats[StatId.TopSpeed] * Tuning.BoostTopSpeed);
            float along = Vector3.Dot(velocity, direction);
            float room = Mathf.Clamp01((limit - along) / (0.25f * limit));
            velocity += direction * (stats[StatId.BoostThrust] * room * dt);
        }

        // ---- Bailing -------------------------------------------------------------------------------------------------

        void Bail()
        {
            if (state == RiderState.Bailed) return;
            state = RiderState.Bailed;
            bailTimer = Tuning.BailTime;
            velocity *= Tuning.BailSpeedKeep;
            body.linearVelocity = velocity;
            boosting = false;
            combo.Clear();
            flip.Clear();
            queued = FlipType.None;
            wallRiding = false;
            manual = 0;
            rail = null;
            hasCandidate = false;
            input.Clear();
            visual.BeginTumble();
            bmxVisual.BeginTumble();
            moonboardVisual.BeginTumble();
            GameEvents.RaiseBailed();   // last: a listener may respawn us or switch input off
        }

        void StepBailed(float dt)
        {
            velocity += Gravity * dt;
            if (touching)
            {
                Vector3 flat = Vector3.ProjectOnPlane(velocity, Vector3.up);
                velocity += Vector3.MoveTowards(flat, Vector3.zero, Tuning.BailFriction * dt) - flat;
            }
            velocity = Vector3.ClampMagnitude(velocity, Tuning.MaxSpeed);
            body.linearVelocity = velocity;
            bailTimer -= dt;
            // Impatient players may get straight back up.
            bool skip = command.Reset && bailTimer < Tuning.BailTime - 0.3f;
            if (bailTimer <= 0f || skip) Place(safePosition, safeRotation);
        }

        /// <summary>Remembers flat ground only once the rider has kept rolling safely for a while after it.</summary>
        void TrackSafeSpot(float dt, bool safeGround)
        {
            if (!safeGround) return;
            candidateAge += dt;
            if (hasCandidate && candidateAge < Tuning.SafeSpotInterval) return;
            if (hasCandidate)
            {
                safePosition = candidatePosition;
                safeRotation = candidateRotation;
            }
            Vector3 travel = Vector3.ProjectOnPlane(Nose * facing, Vector3.up);
            candidatePosition = body.position + Vector3.up * 0.1f;
            candidateRotation = travel.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(travel, Vector3.up) : safeRotation;
            hasCandidate = true;
            candidateAge = 0f;
        }

        // ---- Collisions ----------------------------------------------------------------------------------------------

        void OnCollisionEnter(Collision collision)
        {
            NoteContact(collision);
            if (state == RiderState.Bailed) return;
            if (collision.gameObject.layer == WaterLayer && !Hovering) { Bail(); return; }
            if (state == RiderState.Grinding || collision.contactCount == 0) return;
            Vector3 normal = collision.GetContact(0).normal;
            bool wall = Vector3.Dot(normal, Up) < 0.5f && normal.y < 0.5f;
            if (!wall || TryWallRide(normal)) return;
            if (Mathf.Abs(Vector3.Dot(collision.relativeVelocity, normal)) > help.WallBailSpeed && !Dashing) Bail();
        }

        void OnCollisionStay(Collision collision) => NoteContact(collision);

        void NoteContact(Collision collision)
        {
            for (int i = 0; i < collision.contactCount; i++)
            {
                Vector3 normal = collision.GetContact(i).normal;
                if (!touching || normal.y > touchNormal.y) touchNormal = normal;
                touching = true;
            }
        }

        void OnTriggerEnter(Collider other)
        {
            if (other.gameObject.layer == WaterLayer && !Hovering) Bail();
        }

        // ---- Looks ---------------------------------------------------------------------------------------------------

        void Update()
        {
            var pose = new BoardPose
            {
                Speed = velocity.magnitude * facing,
                Steer = command.Steer * facing,
                Crouch = crouch,
                Flip = flip.Type,
                FlipProgress = flip.Progress,
                Flipping = flip.Turning,
                Grab = state == RiderState.Airborne || state == RiderState.Gliding ? heldGrab : GrabType.None,
                PushCycle = pushing ? pushPhase : -1f,
                PushLeft = pushLeftFoot,
                Balance = GrindBalance,
                Grind = grindType,
                Grinding = state == RiderState.Grinding,
                Manual = manual,
                ManualBalance = ManualBalance,
                Airborne = state == RiderState.Airborne,
                Grounded = state == RiderState.Grounded,
                Gliding = state == RiderState.Gliding,
                Boosting = IsBoosting,
                Sliding = sliding,
                Shielded = ShieldUp,
                VerticalSpeed = velocity.y,
                Facing = facing
            };
            visual.SetPose(pose);
            bmxVisual.SetPose(pose);
            moonboardVisual.SetPose(pose);
        }

        void RaiseTrickStarted(string name) => GameEvents.RaiseTrickStarted(TranslateTrickName(name));

        string TranslateTrickName(string name)
        {
            if (stats.Class == RiderClass.BMX) return BmxTrickNamer.Translate(name);
            if (stats.Class == RiderClass.Moonboard) return MoonboardTrickNamer.Translate(name);
            return name;
        }
    }
}
