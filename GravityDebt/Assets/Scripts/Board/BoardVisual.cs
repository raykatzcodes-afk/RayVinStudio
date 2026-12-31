using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Board
{
    /// <summary>Everything the look needs to know this frame. Signs are relative to the board's nose.</summary>
    public struct BoardPose
    {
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
    /// The board goes first; the feet then find it, so boots stay planted whatever the deck does.
    /// </summary>
    public sealed class BoardVisual : MonoBehaviour
    {
        const float FootSpread = 0.25f;
        const float WholeTurnHeight = 0.7f;

        LookKit kit;
        BoardModel board;
        RiderFigure figure;
        Transform whole, boardPivot;
        TrailRenderer trail;
        ParticleSystem exhaust, spray;
        Transform bubble, ring;
        Material bubbleColor, ringColor;
        RideKind kind;
        RiderClass riderClass;
        bool built, tumbling;
        BoardPose pose;

        float tumbleTime, sincePop = 10f, sinceCatch = 10f, sinceDash = 10f, sinceSlam = 10f, bubbleFlash;
        float squash;               // landing compression, springs back
        float slamRadius;
        bool nolliePop;
        Quaternion boardLean = Quaternion.identity;
        FigurePose shown;           // eased toward the wanted pose
        bool hasShown;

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

        // ---- What it looks like --------------------------------------------------------------------------------------

        public void ApplyTier(BoardTier tier) { Build(); board.SetTier(tier); PlaceTail(); }

        public void SetRideKind(RideKind newKind)
        {
            Build();
            kind = newKind;
            board.SetKind(newKind);
            PlaceTail();
            ParticleSystem.MainModule main = spray.main;
            main.startColor = newKind == RideKind.Sand ? new Color(0.9f, 0.75f, 0.48f, 0.9f) : new Color(0.97f, 0.99f, 1f, 0.95f);
        }

        public void SetRiderClass(RiderClass value)
        {
            Build();
            riderClass = value;
            bool showDeck = value == RiderClass.Skater;
            if (boardPivot.gameObject.activeSelf != showDeck) boardPivot.gameObject.SetActive(showDeck);
            hasShown = false;
        }

        public void SetStyle(BoardStyle style)
        {
            Build();
            board.SetStyle(style);
            Color c = board.TrailColor;
            trail.startColor = new Color(c.r, c.g, c.b, 0.85f);
            trail.endColor = new Color(c.r, c.g, c.b, 0f);
        }

        void PlaceTail()
        {
            trail.transform.localPosition = new Vector3(0f, 0.09f, -board.HalfLength);
            exhaust.transform.localPosition = new Vector3(0f, 0.075f, -board.HalfLength * 0.8f - 0.16f);
        }

        void BuildEffects()
        {
            Material effect = kit.Effect(Color.white);
            trail = kit.Empty("Trail", boardPivot).gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = effect;
            trail.time = 0.45f;
            trail.startWidth = 0.18f;
            trail.endWidth = 0f;
            trail.minVertexDistance = 0.15f;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.emitting = false;

            exhaust = Particles("Exhaust", boardPivot, effect, 0.35f, 4f, 0.13f, 10f);
            exhaust.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            ParticleSystem.MainModule main = exhaust.main;
            main.startColor = new Color(1f, 0.7f, 0.3f, 0.9f);

            spray = Particles("Spray", whole, effect, 0.5f, 3f, 0.1f, 28f);
            main = spray.main;
            main.gravityModifier = 0.8f;

            var ball = new FacetMesh(90).Loft(7, 0f, new Ring(-0.95f, 0.35f, 0.35f), new Ring(-0.45f, 0.85f, 0.85f),
                new Ring(0.35f, 0.9f, 0.9f), new Ring(0.95f, 0.35f, 0.35f));
            bubbleColor = kit.Effect(new Color(0.5f, 0.85f, 1f, 0.16f));
            bubble = kit.Part("Shield", transform, ball, bubbleColor, new Vector3(0f, 0.85f, 0f));
            var wave = new FacetMesh(91);
            for (int i = 0; i < 12; i++)
            {
                Vector3 Rim(int k, float r) => new Vector3(Mathf.Cos(k * Mathf.PI / 6f) * r, 0f, Mathf.Sin(k * Mathf.PI / 6f) * r);
                wave.Quad(Rim(i, 0.75f), Rim(i, 1f), Rim(i + 1, 1f), Rim(i + 1, 0.75f));
            }
            ringColor = kit.Effect(new Color(1f, 0.85f, 0.5f, 0.6f));
            ring = kit.Part("Slam", transform, wave, ringColor, new Vector3(0f, 0.08f, 0f));
            foreach (Transform t in new[] { bubble, ring })
            {
                t.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                t.gameObject.SetActive(false);
            }
        }

        ParticleSystem Particles(string id, Transform parent, Material material, float life, float speed, float size, float angle)
        {
            var system = kit.Empty(id, parent).gameObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            main.startLifetime = life;
            main.startSpeed = speed;
            main.startSize = size;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 250;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = angle;
            shape.radius = 0.07f;
            ParticleSystem.SizeOverLifetimeModule shrink = system.sizeOverLifetime;
            shrink.enabled = true;
            shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 0f;
            system.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
            return system;
        }

        // ---- Moments -------------------------------------------------------------------------------------------------

        public void SetPose(BoardPose newPose) => pose = newPose;

        public void Pop(bool nollie) { sincePop = 0f; nolliePop = nollie; squash = 0f; }

        public void Catch(FlipType flip)
        {
            sinceCatch = 0f;
            float yaw = Mathf.Abs(TrickNamer.FlipRotation(flip).y);
            if (!board.Strapped && Mathf.Abs(yaw - 180f) < 1f) board.Reverse();
        }

        public void Land(float impact) => squash = Mathf.Max(squash, Mathf.Clamp(impact * 0.1f, 0.15f, 1f));

        public void Dash() => sinceDash = 0f;

        public void Slam(float radius) { sinceSlam = 0f; slamRadius = radius; }

        public void BreakShield() => bubbleFlash = 1f;

        public void BeginTumble()
        {
            tumbling = true;
            tumbleTime = 0f;
        }

        /// <summary>Back to standing, with no trail drawn across a teleport.</summary>
        public void ResetPose()
        {
            tumbling = hasShown = false;
            pose = default;
            pose.PushCycle = -1f;
            pose.Facing = 1;
            squash = 0f;
            sincePop = sinceCatch = sinceDash = 10f;
            boardLean = Quaternion.identity;
            board.Straighten();
            whole.localPosition = boardPivot.localPosition = Vector3.zero;
            whole.localRotation = boardPivot.localRotation = Quaternion.identity;
            trail.Clear();
            exhaust.Clear();
            spray.Clear();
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
            squash = Mathf.MoveTowards(squash * Mathf.Exp(-7f * dt), 0f, 0.15f * dt);
            board.Animate(pose.Speed, pose.Gliding && !tumbling, dt);
            MoveEffects(dt);
            if (tumbling) Tumble(dt); else Ride(dt);
        }

        void MoveEffects(float dt)
        {
            bool boosting = pose.Boosting && !tumbling;
            trail.emitting = !tumbling && (boosting || pose.Gliding || sinceDash < 0.35f);
            ParticleSystem.EmissionModule emission = exhaust.emission;
            emission.rateOverTime = boosting ? 90f : 0f;

            float carve = pose.Sliding ? 1f : Mathf.Abs(pose.Steer);
            float speed = Mathf.Abs(pose.Speed);
            emission = spray.emission;
            emission.rateOverTime = kind != RideKind.Street && pose.Grounded && !tumbling && speed > 2f
                ? Mathf.Min(speed * (2f + 9f * carve) + squash * 80f, 160f) : 0f;
            float side = pose.Steer >= 0f ? 1f : -1f;
            spray.transform.localPosition = new Vector3(side * 0.12f, 0.04f, -0.3f * pose.Facing);
            // Thrown up and out from the edge that is not cutting in.
            spray.transform.localRotation = Quaternion.LookRotation(new Vector3(-side * (0.3f + carve), 0.7f, -0.8f * pose.Facing));

            bubbleFlash = Mathf.MoveTowards(bubbleFlash, 0f, dt * 2.5f);
            bool showBubble = !tumbling && pose.Shielded || bubbleFlash > 0f;
            if (bubble.gameObject.activeSelf != showBubble) bubble.gameObject.SetActive(showBubble);
            if (showBubble)
            {
                bubble.localScale = Vector3.one * (1.05f + 0.6f * bubbleFlash);
                bubble.localRotation = Quaternion.Euler(0f, Time.time * 25f, 0f);
                bubbleColor.color = new Color(0.5f, 0.85f, 1f, bubbleFlash > 0f ? 0.5f * bubbleFlash : 0.13f);
            }
            bool showRing = sinceSlam < 0.35f;
            if (ring.gameObject.activeSelf != showRing) ring.gameObject.SetActive(showRing);
            if (showRing)
            {
                float t = sinceSlam / 0.35f;
                ring.localScale = new Vector3(slamRadius * Mathf.Sqrt(t), 1f, slamRadius * Mathf.Sqrt(t));
                ringColor.color = new Color(1f, 0.85f, 0.5f, 0.7f * (1f - t));
            }
        }

        void Tumble(float dt)
        {
            tumbleTime += dt;
            // Spins fast, then comes to rest lying down.
            float roll = 1f - Mathf.Exp(-3f * tumbleTime), t = tumbleTime;
            whole.localPosition = Vector3.zero;
            whole.localRotation = Quaternion.identity;
            boardPivot.localRotation = Quaternion.Euler(0f, 200f * roll, 540f * roll);
            boardPivot.localPosition = new Vector3(1.1f * roll, 0.5f * Mathf.Sin(Mathf.Clamp01(t * 1.6f) * Mathf.PI) + 0.12f * roll, 0.5f * roll);

            float flail = Mathf.Exp(-1.8f * t);
            var p = new FigurePose
            {
                HipHeight = 0.62f, Bend = 35f + 20f * Mathf.Sin(t * 9f) * flail, Twist = 25f * Mathf.Sin(t * 7f) * flail,
                FootFront = new Vector3(0.12f + 0.2f * Mathf.Sin(t * 13f) * flail, 0.1f, 0.28f),
                FootRear = new Vector3(0.05f - 0.25f * Mathf.Sin(t * 11f) * flail, 0.06f, -0.3f),
                HandFront = new Vector3(0.3f * Mathf.Cos(t * 12f), 1.15f + 0.3f * Mathf.Sin(t * 12f) * flail, 0.6f),
                HandRear = new Vector3(0.3f * Mathf.Sin(t * 10f), 1.15f + 0.3f * Mathf.Cos(t * 10f) * flail, -0.6f),
                FootTurn = Quaternion.identity, Lift = flail, Wind = 0.4f * flail
            };
            figure.Apply(p, GameSettings.Goofy, dt);
            figure.Root.localRotation = Quaternion.Euler(0f, 60f * roll, -450f * roll);
            figure.Root.localPosition = new Vector3(0f, 0.55f * Mathf.Sin(Mathf.Clamp01(t * 2f) * Mathf.PI) + 0.2f * roll, 0f);
            hasShown = false;
        }

        void Ride(float dt)
        {
            float mirror = GameSettings.Goofy ? -1f : 1f;
            bool air = pose.Airborne || pose.Gliding;
            PoseBoard(mirror, air, dt);

            FigurePose p = WantedPose(mirror, air);
            float quick = 1f - Mathf.Exp(-22f * dt), soft = 1f - Mathf.Exp(-12f * dt);
            if (!hasShown) { shown = p; hasShown = true; }
            shown.HipHeight = Mathf.Lerp(shown.HipHeight, p.HipHeight, quick);
            shown.HipShift = Mathf.Lerp(shown.HipShift, p.HipShift, soft);
            shown.HipBack = Mathf.Lerp(shown.HipBack, p.HipBack, soft);
            shown.Bend = Mathf.Lerp(shown.Bend, p.Bend, soft);
            shown.Twist = Mathf.Lerp(shown.Twist, p.Twist, soft);
            shown.Look = Mathf.Lerp(shown.Look, p.Look, soft);
            shown.Tilt = Mathf.Lerp(shown.Tilt, p.Tilt, soft);
            shown.HandFront = Vector3.Lerp(shown.HandFront, p.HandFront, soft);
            shown.HandRear = Vector3.Lerp(shown.HandRear, p.HandRear, soft);
            // Boots do not ease: they are on the board or they are not.
            shown.FootFront = p.FootFront;
            shown.FootRear = p.FootRear;
            shown.FootTurn = p.FootTurn;
            shown.Wind = p.Wind;
            shown.Lift = p.Lift;
            figure.Apply(shown, mirror < 0f, dt);

            float lean = -pose.Steer * (air ? 5f : 15f) - pose.Balance * 26f;
            figure.Root.localPosition = Vector3.zero;
            figure.Root.localRotation = Quaternion.Slerp(figure.Root.localRotation, Quaternion.Euler(0f, 0f, lean), soft);
        }

        void PoseBoard(float mirror, bool air, float dt)
        {
            // Tail (or nose) smacks down, the other end comes up, and the deck levels out as the feet drag it up.
            float snap = air && sincePop < 0.24f ? Mathf.Sin(Mathf.Pow(sincePop / 0.24f, 0.6f) * Mathf.PI) : 0f;
            float pitch = (nolliePop ? 34f : -34f) * snap;
            float roll = -pose.Steer * (air ? 3f : 12f), yaw = 0f, lift = 0f;
            if (pose.Manual != 0) pitch = pose.Manual * 15f + pose.ManualBalance * 9f;
            if (pose.Grinding)
            {
                switch (pose.Grind)
                {
                    case GrindType.Nosegrind: pitch = 15f; break;
                    case GrindType.Crooked: pitch = 14f; roll = 9f; break;
                    case GrindType.FiveO: pitch = -15f; break;
                    case GrindType.Smith: pitch = 11f; roll = -13f; break;
                    case GrindType.Feeble: pitch = 9f; roll = 13f; break;
                    case GrindType.Noseslide: pitch = 9f; break;
                    case GrindType.Tailslide: pitch = -9f; break;
                    default: roll = 0f; break;
                }
            }
            if (sinceCatch < 0.12f) lift = 0.035f * Mathf.Sin(sinceCatch / 0.12f * Mathf.PI);

            Quaternion goal = Quaternion.Euler(pitch, yaw, roll);
            boardLean = snap > 0f || pose.Flipping ? goal : Quaternion.Slerp(boardLean, goal, 1f - Mathf.Exp(-24f * dt));

            Quaternion turn = Quaternion.identity;
            if (pose.Flipping)
            {
                Vector3 total = TrickNamer.FlipRotation(pose.Flip) * pose.FlipProgress;
                turn = Quaternion.Euler(0f, total.y * mirror, 0f) * Quaternion.Euler(total.z, 0f, 0f) * Quaternion.Euler(0f, 0f, total.x * mirror);
            }
            if (board.Strapped)
            {
                // Bound feet: the rider goes round with the board.
                var middle = new Vector3(0f, WholeTurnHeight, 0f);
                whole.localRotation = turn;
                whole.localPosition = middle - turn * middle;
                turn = Quaternion.identity;
            }
            else
            {
                whole.localRotation = Quaternion.identity;
                whole.localPosition = Vector3.zero;
            }

            // Lean about the wheels still on the ground, flip about the deck's middle.
            float end = pitch < 0f ? -0.25f : 0.25f;
            var foot = new Vector3(0f, 0f, Mathf.Abs(pitch) > 1f && !air ? end : 0f);
            Vector3 position = foot - boardLean * foot;
            var center = new Vector3(0f, board.DeckTop, 0f);
            Quaternion all = boardLean * turn;
            if (turn != Quaternion.identity) position = center - all * center;
            boardPivot.localRotation = all;
            boardPivot.localPosition = position + Vector3.up * lift;
        }

        Vector3 OnBoard(float z)
        {
            var spot = new Vector3(0f, board.DeckTop, z);
            return boardPivot.localPosition + boardLean * spot;
        }

        FigurePose WantedPose(float mirror, bool air)
        {
            float speed = Mathf.Abs(pose.Speed);
            bool freeFeet = pose.Flipping && !board.Strapped;
            bool rising = pose.VerticalSpeed > 0f;
            float crouch = Mathf.Max(pose.Crouch, squash * 0.95f);
            if (air) crouch = Mathf.Max(crouch, freeFeet ? 0.85f : rising ? 0.7f : 0.4f);
            if (pose.Boosting) crouch = Mathf.Max(crouch, 0.55f);
            if (pose.Grinding || pose.Manual != 0 || pose.Sliding) crouch = Mathf.Max(crouch, 0.45f);
            if (!air) crouch = Mathf.Max(crouch, 0.16f + 0.14f * Mathf.Clamp01(speed / 14f) + 0.18f * Mathf.Abs(pose.Steer));

            // Springing off the tail stretches the legs for an instant before the knees come up.
            float spring = air && sincePop < 0.07f ? 1f - sincePop / 0.07f : 0f;
            crouch = Mathf.Lerp(crouch, 0f, spring);

            var p = new FigurePose
            {
                HipHeight = Mathf.Lerp(0.9f, 0.46f, crouch) + (air ? 0.06f : 0f),
                HipBack = -0.02f - 0.13f * crouch,
                Bend = 8f + 42f * crouch,
                Look = 78f * pose.Facing,
                Twist = 24f * pose.Facing + pose.Steer * 14f * mirror,
                FootFront = OnBoard(FootSpread),
                FootRear = OnBoard(-FootSpread),
                FootTurn = boardLean,
                Wind = Mathf.Clamp(pose.Speed / 14f, -1f, 1f),
                Lift = air ? Mathf.Clamp(-pose.VerticalSpeed / 7f, -0.4f, 1f) : 0f
            };
            if (riderClass == RiderClass.BMX)
            {
                p.HipHeight = 0.78f + (air ? 0.12f : 0f);
                p.HipBack = -0.02f;
                p.Bend = 20f;
                p.Twist = 0f;
                p.FootFront = new Vector3(-0.12f, 0.34f, -0.04f);
                p.FootRear = new Vector3(0.12f, 0.34f, -0.04f);
                p.FootTurn = Quaternion.identity;
                p.HandFront = new Vector3(-0.19f, 0.78f, 0.28f);
                p.HandRear = new Vector3(0.19f, 0.78f, 0.28f);
            }
            if (mirror < 0f)
            {
                // The figure is mirrored left to right, so undo that for the board's sideways lean.
                p.FootTurn = new Quaternion(boardLean.x, -boardLean.y, -boardLean.z, boardLean.w);
                p.FootFront.x = -p.FootFront.x;
                p.FootRear.x = -p.FootRear.x;
            }

            // Arms: loose at the sides, wider with speed, flung out whenever balance matters.
            float wide = Mathf.Clamp01(0.25f + speed / 22f + crouch * 0.5f);
            if (air || pose.Grinding || pose.Manual != 0 || pose.Gliding) wide = 1f;
            float shoulderY = p.HipHeight + 0.42f;
            p.HandFront = new Vector3(0.16f - 0.08f * wide, shoulderY - Mathf.Lerp(0.42f, 0.02f, wide), Mathf.Lerp(0.34f, 0.68f, wide));
            p.HandRear = new Vector3(0.1f - 0.12f * wide, shoulderY - Mathf.Lerp(0.42f, -0.1f, wide), -Mathf.Lerp(0.34f, 0.66f, wide));
            float tip = pose.Balance * 0.3f + pose.ManualBalance * 0.2f;
            p.HandFront.y += tip;
            p.HandRear.y -= tip;
            p.HandFront.y -= 0.25f * squash;
            p.HandRear.y += 0.2f * squash;

            if (freeFeet)
            {
                // Knees to the chest, boots out of the way, then down hard on the deck at the end of the flip.
                float tuck = 0.23f * Mathf.Sin(Mathf.Clamp01(pose.FlipProgress * 0.8f + 0.2f) * Mathf.PI);
                float kick = Mathf.Max(0f, 1f - pose.FlipProgress * 3f) * Mathf.Sign(TrickNamer.FlipRotation(pose.Flip).x);
                p.FootFront = new Vector3(-0.16f * kick, board.DeckTop + tuck, FootSpread + 0.07f * Mathf.Abs(kick));
                p.FootRear = new Vector3(0f, board.DeckTop + tuck * 0.85f, -FootSpread);
                p.FootTurn = Quaternion.identity;
                p.HipHeight += tuck * 0.55f;
            }

            if (pose.Manual != 0)
            {
                p.HipShift = pose.Manual * 0.11f;
                p.Tilt = -pose.Manual * 9f;
            }
            else if (pose.Grinding && (pose.Grind == GrindType.Nosegrind || pose.Grind == GrindType.Crooked || pose.Grind == GrindType.Noseslide))
                p.HipShift = 0.1f;
            else if (pose.Grinding && (pose.Grind == GrindType.FiveO || pose.Grind == GrindType.Tailslide)) p.HipShift = -0.1f;
            else if (sincePop < 0.1f) p.HipShift = nolliePop ? 0.08f : -0.05f;

            if (pose.PushCycle >= 0f) Push(ref p, mirror);
            if (pose.Grab != GrabType.None) Grab(ref p);
            return p;
        }

        void Push(ref FigurePose p, float mirror)
        {
            float a = pose.PushCycle * Mathf.PI * 2f;
            if (kind != RideKind.Street)
            {
                // No loose foot on snow or sand: throw the weight forward and hop the board along.
                float hop = Mathf.Max(0f, Mathf.Sin(a));
                p.HipShift += 0.16f * Mathf.Cos(a) * pose.Facing;
                p.HipHeight += 0.1f * hop;
                boardPivot.localPosition += Vector3.up * (0.07f * hop);
                p.FootFront.y += 0.07f * hop;
                p.FootRear.y += 0.07f * hop;
                p.HandFront.z += 0.12f * Mathf.Cos(a);
                p.HandRear.z += 0.12f * Mathf.Cos(a);
                p.HandFront.y -= 0.15f * hop;
                p.HandRear.y -= 0.15f * hop;
                return;
            }
            // Drives back along the ground for half the cycle, swings forward above it for the other half.
            var step = new Vector3(0.24f, 0.015f + 0.14f * Mathf.Max(0f, -Mathf.Sin(a)), (0.05f + 0.36f * Mathf.Cos(a)) * pose.Facing);
            bool frontFoot = mirror > 0f ? pose.PushLeft : !pose.PushLeft;
            if (frontFoot) { p.FootFront = step; p.HipShift = -0.12f; }
            else { p.FootRear = step; p.HipShift = 0.12f; }
            p.HipHeight = Mathf.Min(p.HipHeight, 0.76f);
            p.HipBack = 0.05f;
            p.Bend += 16f;
            p.Twist = 52f * pose.Facing;
            float swing = 0.3f * Mathf.Cos(a);
            p.HandFront = new Vector3(0.28f + swing, p.HipHeight + 0.18f, 0.34f);
            p.HandRear = new Vector3(0.12f - swing, p.HipHeight + 0.18f, -0.36f);
        }

        void Grab(ref FigurePose p)
        {
            float deck = board.DeckTop, end = board.HalfLength * 0.92f;
            p.HipHeight = 0.5f;
            p.Bend = 58f;
            Vector3 free = new Vector3(-0.2f, 1.25f, 0.5f);
            switch (pose.Grab)
            {
                case GrabType.Indy: p.HandRear = new Vector3(0.15f, deck, 0f); p.Tilt = 6f; break;
                case GrabType.Stalefish: p.HandRear = new Vector3(-0.17f, deck, -0.02f); p.Bend = 40f; p.Twist = -20f; break;
                case GrabType.Tail: p.HandRear = new Vector3(0.02f, deck + 0.05f, -end); p.HipShift = -0.1f; p.Tilt = -16f; break;
                case GrabType.Melon: p.HandFront = new Vector3(-0.17f, deck, 0.03f); p.Bend = 42f; p.Twist = 10f; break;
                case GrabType.Mute: p.HandFront = new Vector3(0.16f, deck, 0.08f); p.Twist = 5f; break;
                case GrabType.Nose: p.HandFront = new Vector3(0.02f, deck + 0.05f, end); p.HipShift = 0.1f; p.Tilt = 16f; break;
            }
            bool front = pose.Grab == GrabType.Melon || pose.Grab == GrabType.Mute || pose.Grab == GrabType.Nose;
            // The other arm is thrown up high.
            if (front) p.HandRear = new Vector3(free.x, free.y, -free.z); else p.HandFront = free;
        }
    }
}
