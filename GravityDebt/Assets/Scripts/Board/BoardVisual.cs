using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Board
{
    /// <summary>Everything the look needs to know this frame. Signs are relative to the board's nose.</summary>
    public struct BoardPose
    {
        public float Speed, Steer, Crouch, FlipRoll, FlipYaw, Balance, GrindPitch;
        /// <summary>0..1 through a push stroke, or below 0 when not pushing.</summary>
        public float PushCycle;
        public GrabType Grab;
        public bool Flipping, Airborne, Gliding, Boosting;
        public int Facing;
    }

    /// <summary>Board and rider made of primitives. Purely cosmetic: no colliders, and nothing here feeds back into physics.</summary>
    public sealed class BoardVisual : MonoBehaviour
    {
        const float DeckHeight = 0.12f;
        const float FootSpread = 0.27f;

        readonly List<Material> materials = new List<Material>();
        readonly List<Transform> wheels = new List<Transform>();
        readonly List<Transform> wings = new List<Transform>();

        Transform boardPivot, bodyPivot, boardParts;
        Transform hips, torso, head, visor, legFront, legRear, armFront, armRear;
        TrailRenderer trail;
        ParticleSystem exhaust;
        Material deck, dark, cloth, skin, accent, glow, wing, effect;
        BoardTier tier;
        bool built, tumbling;
        float tumbleTime, wheelAngle, wingSpread;
        BoardPose pose;

        void Awake() => Build();

        void Build()
        {
            if (built) return;
            built = true;
            deck = Make(new Color(0.85f, 0.42f, 0.28f));
            dark = Make(new Color(0.16f, 0.15f, 0.22f));
            cloth = Make(new Color(0.24f, 0.36f, 0.52f));
            skin = Make(new Color(0.78f, 0.58f, 0.46f));
            accent = Make(new Color(0.96f, 0.78f, 0.36f));
            wing = Make(new Color(0.93f, 0.90f, 0.82f));
            glow = Make(new Color(0.35f, 0.95f, 0.88f));
            glow.EnableKeyword("_EMISSION");
            glow.SetColor("_EmissionColor", new Color(0.35f, 0.95f, 0.88f) * 1.8f);
            Shader sprite = Shader.Find("Sprites/Default");
            effect = sprite != null ? new Material(sprite) : new Material(glow);
            materials.Add(effect);

            boardPivot = Empty("Board", transform);
            bodyPivot = Empty("Rider", transform);

            hips = Part("Hips", PrimitiveType.Cube, bodyPivot, Vector3.zero, new Vector3(0.24f, 0.16f, 0.3f), dark);
            torso = Part("Torso", PrimitiveType.Cube, bodyPivot, Vector3.zero, new Vector3(0.24f, 0.48f, 0.38f), cloth);
            head = Part("Head", PrimitiveType.Sphere, bodyPivot, Vector3.zero, Vector3.one * 0.26f, skin);
            visor = Part("Cap", PrimitiveType.Cube, bodyPivot, Vector3.zero, new Vector3(0.3f, 0.07f, 0.24f), accent);
            legFront = Part("Leg Front", PrimitiveType.Cylinder, bodyPivot, Vector3.zero, Vector3.one, dark);
            legRear = Part("Leg Rear", PrimitiveType.Cylinder, bodyPivot, Vector3.zero, Vector3.one, dark);
            armFront = Part("Arm Front", PrimitiveType.Cylinder, bodyPivot, Vector3.zero, Vector3.one, cloth);
            armRear = Part("Arm Rear", PrimitiveType.Cylinder, bodyPivot, Vector3.zero, Vector3.one, cloth);

            BuildEffects();
            ApplyTier(BoardTier.Skateboard);
        }

        void OnDestroy() { foreach (Material m in materials) if (m != null) Destroy(m); }

        // ---- Tiers ---------------------------------------------------------------------------------------------------

        public void ApplyTier(BoardTier newTier)
        {
            Build();
            if (boardParts != null && newTier == tier) return;
            tier = newTier;
            if (boardParts != null)
            {
                boardParts.gameObject.SetActive(false);     // Destroy waits until the end of the frame
                Destroy(boardParts.gameObject);
            }
            wheels.Clear();
            wings.Clear();
            boardParts = Empty("Parts", boardPivot);

            bool hover = tier >= BoardTier.Hoverboard;
            Material top = hover ? dark : deck;
            Part("Deck", PrimitiveType.Cube, boardParts, new Vector3(0f, DeckHeight, 0f), new Vector3(0.21f, 0.025f, 0.62f), top);
            Part("Nose", PrimitiveType.Cube, boardParts, new Vector3(0f, DeckHeight + 0.025f, 0.38f),
                new Vector3(0.2f, 0.025f, 0.17f), top).localRotation = Quaternion.Euler(-18f, 0f, 0f);
            Part("Tail", PrimitiveType.Cube, boardParts, new Vector3(0f, DeckHeight + 0.025f, -0.38f),
                new Vector3(0.2f, 0.025f, 0.17f), top).localRotation = Quaternion.Euler(18f, 0f, 0f);
            Part("Stripe", PrimitiveType.Cube, boardParts, new Vector3(0f, DeckHeight + 0.014f, 0f),
                new Vector3(0.05f, 0.004f, 0.6f), accent);

            if (hover) BuildPads(); else BuildWheels();
            if (tier >= BoardTier.Rocketboard) BuildThrusters();
            if (tier >= BoardTier.Glider) BuildWings();
        }

        void BuildWheels()
        {
            for (int i = 0; i < 4; i++)
            {
                float x = (i & 1) == 0 ? -0.085f : 0.085f, z = i < 2 ? 0.23f : -0.23f;
                Transform w = Part("Wheel", PrimitiveType.Cylinder, boardParts, new Vector3(x, 0.035f, z),
                    new Vector3(0.07f, 0.02f, 0.07f), accent);
                w.localRotation = Quaternion.Euler(0f, 0f, 90f);
                wheels.Add(w);
            }
            for (int i = 0; i < 2; i++)
                Part("Truck", PrimitiveType.Cube, boardParts, new Vector3(0f, 0.07f, i == 0 ? 0.23f : -0.23f),
                    new Vector3(0.13f, 0.05f, 0.05f), dark);
        }

        void BuildPads()
        {
            for (int i = 0; i < 2; i++)
            {
                float z = i == 0 ? 0.24f : -0.24f;
                Part("Pad", PrimitiveType.Cylinder, boardParts, new Vector3(0f, 0.07f, z), new Vector3(0.24f, 0.02f, 0.24f), dark);
                Part("Pad Glow", PrimitiveType.Cylinder, boardParts, new Vector3(0f, 0.045f, z), new Vector3(0.18f, 0.012f, 0.18f), glow);
            }
        }

        void BuildThrusters()
        {
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.09f : 0.09f;
                Quaternion alongBoard = Quaternion.Euler(90f, 0f, 0f);
                Part("Thruster", PrimitiveType.Cylinder, boardParts, new Vector3(x, 0.085f, -0.4f),
                    new Vector3(0.07f, 0.1f, 0.07f), dark).localRotation = alongBoard;
                Part("Nozzle", PrimitiveType.Cylinder, boardParts, new Vector3(x, 0.085f, -0.505f),
                    new Vector3(0.055f, 0.01f, 0.055f), glow).localRotation = alongBoard;
            }
        }

        void BuildWings()
        {
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                Transform hinge = Empty("Wing", boardParts);
                hinge.localPosition = new Vector3(side * 0.1f, DeckHeight - 0.02f, 0f);
                Part("Panel", PrimitiveType.Cube, hinge, new Vector3(side * 0.5f, 0f, -0.04f), new Vector3(1f, 0.015f, 0.34f), wing);
                Part("Tip", PrimitiveType.Cube, hinge, new Vector3(side * 1.02f, 0.04f, -0.1f), new Vector3(0.03f, 0.1f, 0.24f), glow);
                wings.Add(hinge);
            }
        }

        void BuildEffects()
        {
            var tail = Empty("Trail", boardPivot);
            tail.localPosition = new Vector3(0f, 0.09f, -0.45f);
            trail = tail.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = effect;
            trail.time = 0.45f;
            trail.startWidth = 0.16f;
            trail.endWidth = 0f;
            trail.minVertexDistance = 0.1f;
            trail.startColor = new Color(1f, 0.75f, 0.35f, 0.8f);
            trail.endColor = new Color(0.9f, 0.3f, 0.45f, 0f);
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.emitting = false;

            var jet = Empty("Exhaust", boardPivot);
            jet.localPosition = new Vector3(0f, 0.09f, -0.52f);
            jet.localRotation = Quaternion.Euler(0f, 180f, 0f);
            exhaust = jet.gameObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = exhaust.main;
            main.startLifetime = 0.35f;
            main.startSpeed = 4f;
            main.startSize = 0.12f;
            main.startColor = new Color(1f, 0.7f, 0.3f, 0.9f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 200;
            ParticleSystem.ShapeModule shape = exhaust.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 10f;
            shape.radius = 0.06f;
            ParticleSystem.SizeOverLifetimeModule size = exhaust.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            ParticleSystem.EmissionModule emission = exhaust.emission;
            emission.rateOverTime = 0f;
            exhaust.GetComponent<ParticleSystemRenderer>().sharedMaterial = effect;
        }

        // ---- Pose ----------------------------------------------------------------------------------------------------

        public void SetPose(BoardPose newPose) => pose = newPose;

        public void BeginTumble()
        {
            tumbling = true;
            tumbleTime = 0f;
        }

        /// <summary>Back to standing, with no trail drawn across a teleport.</summary>
        public void ResetPose()
        {
            tumbling = false;
            pose = default;
            pose.PushCycle = -1f;
            bodyPivot.localPosition = boardPivot.localPosition = Vector3.zero;
            bodyPivot.localRotation = boardPivot.localRotation = Quaternion.identity;
            trail.Clear();
            exhaust.Clear();
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            bool boosting = pose.Boosting && !tumbling;
            trail.emitting = boosting || (pose.Gliding && !tumbling);
            ParticleSystem.EmissionModule emission = exhaust.emission;
            emission.rateOverTime = boosting ? 90f : 0f;

            wheelAngle = Mathf.Repeat(wheelAngle + pose.Speed * dt / 0.035f * Mathf.Rad2Deg, 360f);
            foreach (Transform w in wheels) w.localRotation = Quaternion.Euler(wheelAngle, 0f, 0f) * Quaternion.Euler(0f, 0f, 90f);

            wingSpread = Mathf.MoveTowards(wingSpread, pose.Gliding ? 1f : 0f, dt * 5f);
            for (int i = 0; i < wings.Count; i++)
            {
                float side = i == 0 ? -1f : 1f;
                wings[i].localScale = new Vector3(Mathf.Lerp(0.18f, 1f, wingSpread), 1f, 1f);
                wings[i].localRotation = Quaternion.Euler(0f, 0f, side * Mathf.Lerp(0f, 7f, wingSpread));
            }

            if (tumbling) Tumble(dt); else Ride(dt);
        }

        void Tumble(float dt)
        {
            tumbleTime += dt;
            // Spins fast, then comes to rest lying down.
            float roll = 1f - Mathf.Exp(-3f * tumbleTime);
            bodyPivot.localRotation = Quaternion.Euler(450f * roll, 60f * roll, 0f);
            bodyPivot.localPosition = new Vector3(0f, 0.55f * Mathf.Sin(Mathf.Clamp01(tumbleTime * 2f) * Mathf.PI) + 0.4f * roll, 0f);
            boardPivot.localRotation = Quaternion.Euler(0f, 200f * roll, 540f * roll);
            boardPivot.localPosition = new Vector3(1.1f * roll, 0.5f * Mathf.Sin(Mathf.Clamp01(tumbleTime * 1.6f) * Mathf.PI) + 0.3f * roll, 0.5f * roll);
            Limbs(0.6f, 0f, new Vector3(0.45f, 1.1f, 0.5f), new Vector3(-0.35f, 1.2f, -0.5f), Vector3.zero);
        }

        void Ride(float dt)
        {
            float blend = 1f - Mathf.Exp(-12f * dt);
            // Leaning tilts the deck and the body; a flip turns the deck alone.
            Quaternion lean = Quaternion.Euler(pose.GrindPitch * 12f, 0f, -pose.Steer * (pose.Airborne ? 4f : 11f));
            var center = new Vector3(0f, DeckHeight, 0f);
            Quaternion turn = Quaternion.Euler(0f, pose.FlipYaw, 0f) * Quaternion.Euler(0f, 0f, pose.FlipRoll);
            Quaternion boardRotation = pose.Flipping ? turn : Quaternion.Slerp(boardPivot.localRotation, lean, blend);
            boardPivot.localRotation = boardRotation;
            // Turn about the deck's middle rather than the ground point under it.
            boardPivot.localPosition = pose.Flipping ? center - boardRotation * center : Vector3.zero;

            float bodyLean = -pose.Steer * 14f - pose.Balance * 28f;
            bodyPivot.localRotation = Quaternion.Slerp(bodyPivot.localRotation, Quaternion.Euler(0f, 0f, bodyLean), blend);
            bodyPivot.localPosition = Vector3.zero;

            float crouch = Mathf.Clamp01(pose.Crouch + (pose.Airborne ? 0.35f : 0f) + (pose.Grab != GrabType.None ? 0.5f : 0f));
            float tuck = pose.Flipping ? 0.17f : 0f;
            var handFront = new Vector3(0.12f, 0.95f, 0.5f);
            var handRear = new Vector3(-0.05f, 0.95f, -0.5f);
            if (pose.Gliding || pose.Balance != 0f)
            {
                handFront.y = handRear.y = 1.3f;
                handFront.z = 0.62f;
                handRear.z = -0.62f;
            }
            switch (pose.Grab)
            {
                case GrabType.Indy: handRear = new Vector3(0.12f, DeckHeight, 0f); break;
                case GrabType.Melon: handFront = new Vector3(-0.12f, DeckHeight, 0f); break;
                case GrabType.Nose: handFront = new Vector3(0f, DeckHeight + 0.04f, 0.45f); break;
                case GrabType.Tail: handRear = new Vector3(0f, DeckHeight + 0.04f, -0.45f); break;
            }
            Vector3 kick = Vector3.zero;
            if (pose.PushCycle >= 0f)
            {
                // The rear foot sweeps the ground beside the board, then swings back above it.
                float a = pose.PushCycle * Mathf.PI * 2f;
                kick = new Vector3(0.2f, -DeckHeight + 0.1f * Mathf.Max(0f, -Mathf.Sin(a)), (0.1f + 0.3f * Mathf.Cos(a)) * pose.Facing);
            }
            Limbs(crouch, tuck, handFront, handRear, kick);
        }

        void Limbs(float crouch, float tuck, Vector3 handFront, Vector3 handRear, Vector3 rearFootOffset)
        {
            float hipHeight = Mathf.Lerp(0.88f, 0.52f, crouch);
            float lean = Mathf.Lerp(0.03f, 0.2f, crouch);
            var hip = new Vector3(0f, hipHeight, 0f);
            var chest = new Vector3(lean * 0.6f, hipHeight + 0.32f, 0f);
            var neck = new Vector3(lean, hipHeight + 0.55f, 0f);
            hips.localPosition = hip;
            torso.localPosition = chest;
            torso.localRotation = Quaternion.FromToRotation(Vector3.up, neck - hip);
            head.localPosition = neck + new Vector3(0.02f, 0.16f, 0f);
            visor.localPosition = neck + new Vector3(0.06f, 0.24f, 0f);

            var footFront = new Vector3(0f, DeckHeight + 0.03f + tuck, FootSpread);
            Vector3 footRear = new Vector3(0f, DeckHeight + 0.03f + tuck, -FootSpread) + rearFootOffset;
            Stretch(legFront, hip + new Vector3(0f, 0f, 0.09f), footFront, 0.12f);
            Stretch(legRear, hip + new Vector3(0f, 0f, -0.09f), footRear, 0.12f);
            Stretch(armFront, chest + new Vector3(0f, 0.16f, 0.2f), handFront, 0.08f);
            Stretch(armRear, chest + new Vector3(0f, 0.16f, -0.2f), handRear, 0.08f);
        }

        // ---- Building blocks -----------------------------------------------------------------------------------------

        static void Stretch(Transform limb, Vector3 from, Vector3 to, float width)
        {
            Vector3 span = to - from;
            limb.localPosition = (from + to) * 0.5f;
            if (span.sqrMagnitude > 1e-6f) limb.localRotation = Quaternion.FromToRotation(Vector3.up, span);
            limb.localScale = new Vector3(width, span.magnitude * 0.5f, width);    // Unity's cylinder is 2 m tall
        }

        Transform Empty(string id, Transform parent)
        {
            var go = new GameObject(id) { layer = gameObject.layer };
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        Transform Part(string id, PrimitiveType shape, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(shape);
            go.name = id;
            go.layer = gameObject.layer;
            if (go.TryGetComponent(out Collider extra))
            {
                extra.enabled = false;      // Destroy only takes effect at the end of the frame
                Destroy(extra);
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go.transform;
        }

        Material Make(Color color)
        {
            Shader shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            var m = new Material(shader) { color = color };
            materials.Add(m);
            return m;
        }
    }
}
