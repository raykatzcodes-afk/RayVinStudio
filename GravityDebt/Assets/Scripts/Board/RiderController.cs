using System.Collections.Generic;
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

        BoardTuning Tuning => basis.Tuning;

        /// <summary>The numbers everything else is a modifier of.</summary>
        public BasePhysics Base => basis;
        /// <summary>What the base has become with every modifier that is on now.</summary>
        public RideNumbers Ride => ride;
        /// <summary>The last popped jump that came back down on its wheels.</summary>
        public JumpReport LastJump { get; private set; }
        public IReadOnlyList<RideModifier> Modifiers => modifiers.Active;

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
        PhysicsMaterial slippery;
        BoardStats stats = BoardStats.Default();    // from the run: tier, class, abilities and upgraded numbers
        BasePhysics basis = BasePhysics.Real();
        readonly RideModifiers modifiers = new RideModifiers();
        RideNumbers ride = new RideNumbers(BoardStats.Default());
        readonly TrickCombo combo = new TrickCombo();

        RideKind kind = RideKind.Street;
        RideHelp help = RideHelp.For(LandingHelp.Relaxed);
        RiderState state = RiderState.Airborne;
        RiderCommand command;
        Vector3 velocity;
        Quaternion rotation = Quaternion.identity;
        int epoch;              // rises on every placement, so a step interrupted by Respawn writes nothing back
        int facing = 1;         // -1 when rolling tail first
        float crouch, crouchSpeed;
        float turnLean;         // degrees off upright that would balance the turn, right is positive
        float steering;         // how far the rider has leaned into the stick, -1..1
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
        float RideHeight => Hovering ? Mathf.Max(0.1f, ride[StatId.HoverHeight]) : 0f;
        public float FallAcceleration => Gravity.magnitude;
        Vector3 Gravity => Physics.gravity * (Tuning.GravityScale * ride.Gravity);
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
            SetBase(basis);

            safePosition = transform.position;
            safeRotation = Upright(transform.rotation);
            rotation = safeRotation;
        }

        void OnDestroy() { if (slippery != null) Destroy(slippery); }

        /// <summary>Rides on another set of base numbers from the next step on. Modifiers stay.</summary>
        public void SetBase(BasePhysics value)
        {
            basis = value;
            Time.fixedDeltaTime = 1f / value.StepRate;
            RidePace.Cruise = value.Cruise;
            visual.Use(value);
            Refresh();
        }

        /// <summary>Puts a modifier on, in place of one with the same name.</summary>
        public void AddModifier(RideModifier modifier) { modifiers.Set(modifier); ride = modifiers.Resolve(basis); }
        public void RemoveModifier(string name) { if (modifiers.Remove(name)) ride = modifiers.Resolve(basis); }

        /// <summary>Call after changing base numbers, or anything the rider's own modifiers come from.</summary>
        public void Refresh()
        {
            Swap("upgrades", RideModifiers.Upgrades(stats));
            Swap("rider class", RideModifiers.Class(stats.Class));
            Swap("hover", Hovering ? RideModifiers.Hover() : null);
            Swap("surface", RideModifiers.Surface(kind, Hovering));
            ride = modifiers.Resolve(basis);
        }

        void Swap(string name, RideModifier modifier)
        {
            modifiers.Remove(name);
            if (modifier != null) modifiers.Set(modifier);
        }

        public void ApplyStats(BoardStats newStats)
        {
            if (newStats == null) return;
            bool tierUp = newStats.Tier > stats.Tier;
            stats = newStats.Copy();
            Refresh();
            if (tierUp) fuel = 1f;
            if (state == RiderState.Gliding && stats.Tier < BoardTier.Glider) state = RiderState.Airborne;
            visual.ApplyTier(stats.Tier);
            visual.SetRiderClass(stats.Class);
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
            crouch = crouchSpeed = steering = turnLean = 0f;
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
            steering = Tuning.LeanTime > 0f ? Mathf.Lerp(steering, command.Steer, 1f - Mathf.Exp(-dt / Tuning.LeanTime)) : command.Steer;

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
                fuel = Mathf.Max(0f, fuel - dt / Mathf.Max(0.1f, ride[StatId.BoostCapacity]));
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
            float limit = Mathf.Max(1f, ride[StatId.TopSpeed] * Tuning.BoostTopSpeed);
            float along = Vector3.Dot(velocity, direction);
            float room = Mathf.Clamp01((limit - along) / (0.25f * limit));
            velocity += direction * (ride[StatId.BoostThrust] * room * dt);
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
            visual.SetPose(new BoardPose
            {
                Speed = velocity.magnitude * facing,
                Steer = (state == RiderState.Grounded ? steering : command.Steer) * facing,
                TurnLean = (state == RiderState.Grounded ? turnLean : 0f) * facing,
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
            });
        }

        void LateUpdate()
        {
            if (!awaitingPicture) return;
            awaitingPicture = false;
            thisJump.InputDelay = Time.realtimeSinceStartup - input.FlickAt;
        }

        void RaiseTrickStarted(string name) => GameEvents.RaiseTrickStarted(RideNames.Show(name, stats.Class));
    }
}
