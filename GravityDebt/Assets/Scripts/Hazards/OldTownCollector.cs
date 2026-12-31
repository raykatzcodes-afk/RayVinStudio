using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Hazards
{
    /// <summary>The Old Town debt collector: a floating bailiff that locks its lunge target after a clear warning.</summary>
    public sealed class OldTownCollector
    {
        const float BasePushSpeed = 5.5f;
        public const float TelegraphSeconds = 1.2f, StrikeRange = 1.35f, GrindRange = 3.8f;
        public const float TelegraphRange = BasePushSpeed * TelegraphSeconds + StrikeRange;
        public const float ChaseSpeed = 4f, StrikeSpeed = 7f;
        public const float StrikeSeconds = TelegraphRange / StrikeSpeed;
        public const int GrindPassesToDefeat = 3;
        enum Phase { Chase, Warning, Strike, Cooldown, Defeated }
        readonly Transform root, rider;
        readonly IRider board;
        readonly Transform warningLamp;
        Phase phase;
        float timer, cooldown;
        Vector3 target, strikeDirection;
        int grindHits;
        bool hitThisStrike, grindCounted;
        public bool Defeated => phase == Phase.Defeated;
        public bool Warning => phase == Phase.Warning;

        public OldTownCollector(Transform parent, IRider board, Vector3 spawn)
        {
            this.board = board;
            rider = board.Transform;
            root = new GameObject("Old Town Debt Collector").transform;
            root.SetParent(parent, true); root.position = spawn + Vector3.forward * 32f + Vector3.up * 2f;
            BuildBody();
            warningLamp = root.Find("warning lamp");
        }

        void BuildBody()
        {
            Part("long coat", new Vector3(0f, 1.15f, 0f), new Vector3(1.25f, 2.3f, 0.8f), new Color(0.18f, 0.22f, 0.32f));
            Part("shoulder cape", new Vector3(0f, 2.05f, -0.12f), new Vector3(1.8f, 0.62f, 0.94f), new Color(0.28f, 0.24f, 0.2f));
            Part("ledger", new Vector3(0.75f, 1.3f, 0.1f), new Vector3(0.55f, 1.15f, 0.34f), new Color(0.63f, 0.38f, 0.16f));
            Part("mask", new Vector3(0f, 2.8f, 0.1f), new Vector3(0.92f, 0.9f, 0.78f), new Color(0.78f, 0.79f, 0.72f));
            Part("hood", new Vector3(0f, 3.12f, -0.18f), new Vector3(1.15f, 0.65f, 0.8f), new Color(0.12f, 0.15f, 0.23f));
            Transform lamp = Part("warning lamp", new Vector3(0f, 3.56f, 0.25f), new Vector3(0.42f, 0.42f, 0.42f), new Color(1f, 0.58f, 0.12f));
            Renderer lampRenderer = lamp.GetComponent<Renderer>();
            if (lampRenderer != null && lampRenderer.sharedMaterial != null)
            {
                lampRenderer.sharedMaterial.EnableKeyword("_EMISSION");
                lampRenderer.sharedMaterial.SetColor("_EmissionColor", new Color(1f, 0.34f, 0.04f) * 3f);
            }
            Light beacon = lamp.gameObject.AddComponent<Light>(); beacon.type = LightType.Point; beacon.color = new Color(1f, 0.34f, 0.04f); beacon.intensity = 5f; beacon.range = 13f;
            Part("left arm", new Vector3(-0.82f, 1.6f, 0.03f), new Vector3(0.42f, 1.05f, 0.48f), new Color(0.18f, 0.22f, 0.32f));
            Part("right arm", new Vector3(0.82f, 1.6f, 0.03f), new Vector3(0.42f, 1.05f, 0.48f), new Color(0.18f, 0.22f, 0.32f));
            Part("left cuff", new Vector3(-0.9f, 1.4f, 0.18f), new Vector3(0.42f, 0.5f, 0.5f), new Color(0.72f, 0.58f, 0.33f));
            Part("right cuff", new Vector3(0.9f, 1.4f, 0.18f), new Vector3(0.42f, 0.5f, 0.5f), new Color(0.72f, 0.58f, 0.33f));
            Part("left boot", new Vector3(-0.42f, 0.12f, 0.12f), new Vector3(0.5f, 0.3f, 0.72f), new Color(0.1f, 0.11f, 0.14f));
            Part("right boot", new Vector3(0.42f, 0.12f, 0.12f), new Vector3(0.5f, 0.3f, 0.72f), new Color(0.1f, 0.11f, 0.14f));
        }

        Transform Part(string name, Vector3 position, Vector3 scale, Color colour)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name; part.transform.SetParent(root, false); part.transform.localPosition = position; part.transform.localScale = scale;
            Collider collider = part.GetComponent<Collider>();
            if (Application.isPlaying) Object.Destroy(collider); else Object.DestroyImmediate(collider);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var material = new Material(shader) { color = colour };
            part.GetComponent<Renderer>().sharedMaterial = material;
            return part.transform;
        }

        public void Step(float dt)
        {
            if (Defeated || rider == null) return;
            Vector3 feet = rider.position;
            Vector3 flatTarget = new Vector3(feet.x, feet.y + 1.4f, feet.z);
            Vector3 delta = flatTarget - root.position;
            float distance = delta.magnitude;
            // One grind is one pass, however long it lasts.
            if (board.State != RiderState.Grinding) grindCounted = false;
            else if (!grindCounted && distance <= GrindRange)
            {
                grindCounted = true;
                grindHits++;
                if (OldTownCollectorRules.CanDefeatByGrind(grindHits)) Defeat(); else { phase = Phase.Cooldown; cooldown = 0.45f; }
                return;
            }

            switch (phase)
            {
                case Phase.Chase:
                    root.position = Vector3.MoveTowards(root.position, flatTarget, ChaseSpeed * dt);
                    if (distance <= TelegraphRange) { phase = Phase.Warning; timer = TelegraphSeconds; target = flatTarget; }
                    break;
                case Phase.Warning:
                    timer -= dt;
                    if (timer <= 0f)
                    {
                        phase = Phase.Strike;
                        strikeDirection = (target - root.position).sqrMagnitude > 0.1f ? (target - root.position).normalized : root.forward;
                        timer = StrikeSeconds;
                        hitThisStrike = false;
                    }
                    break;
                case Phase.Strike:
                    float step = StrikeSpeed * dt;
                    root.position += strikeDirection * step;
                    if (!hitThisStrike && board.State != RiderState.Airborne && board.State != RiderState.Gliding
                        && Vector3.Distance(root.position, feet + Vector3.up) <= StrikeRange)
                    { hitThisStrike = true; board.TakeHit(strikeDirection * 3f + Vector3.up * 1.8f); }
                    timer -= dt;
                    if (timer <= 0f) { phase = Phase.Cooldown; cooldown = 1.1f; }
                    break;
                case Phase.Cooldown:
                    cooldown -= dt;
                    if (cooldown <= 0f) phase = Phase.Chase;
                    break;
            }

            if (warningLamp != null)
            {
                bool lit = phase == Phase.Warning && Mathf.Sin(Time.time * 24f) > -0.15f;
                warningLamp.gameObject.SetActive(phase == Phase.Warning || phase == Phase.Strike);
                var renderer = warningLamp.GetComponent<Renderer>();
                if (renderer != null) renderer.sharedMaterial.color = phase == Phase.Strike ? new Color(1f, 0.12f, 0.08f) : lit ? Color.white : new Color(1f, 0.55f, 0.1f);
            }
            root.rotation = Quaternion.LookRotation(new Vector3(delta.x, 0f, delta.z).sqrMagnitude > 0.1f ? new Vector3(delta.x, 0f, delta.z) : Vector3.forward, Vector3.up);
        }

        void Defeat()
        {
            phase = Phase.Defeated;
            GameEvents.RaiseEnemyDestroyed(root.position);
            root.gameObject.SetActive(false);
        }
    }

    /// <summary>Small deterministic rules used to keep the warning window readable and the lunge avoidable.</summary>
    public static class OldTownCollectorRules
    {
        public static bool HasJumpWindow(float reactionTime = 0.45f) => OldTownCollector.TelegraphSeconds > reactionTime;
        public static bool CanMoveClear(float warningSeconds, float speed, float hitRadius) => warningSeconds * speed > hitRadius;
        public static bool AvoidedByVerticalRoute(RiderState state) => state == RiderState.Airborne || state == RiderState.Gliding;
        public static bool BeatenByGrind(RiderState state) => state == RiderState.Grinding;
        public static bool CanDefeatByGrind(int passes) => passes >= OldTownCollector.GrindPassesToDefeat;
    }
}
