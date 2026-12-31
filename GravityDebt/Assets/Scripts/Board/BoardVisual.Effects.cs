using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Board
{
    /// <summary>Trail, exhaust, spray, dust, sparks, shield and shockwave.</summary>
    public sealed partial class BoardVisual
    {
        TrailRenderer trail;
        ParticleSystem exhaust, spray, dust, sparks;
        Transform bubble, ring;
        Material bubbleColor, ringColor, ground;
        ParticleSystem.EmitParams puff;

        void PlaceTail()
        {
            trail.transform.localPosition = new Vector3(0f, board.DeckTop, -board.HalfLength);
            exhaust.transform.localPosition = new Vector3(0f, board.DeckTop - 0.06f, -board.HalfLength * 0.8f - 0.2f);
        }

        void ColourGround()
            => ground.color = kind == RideKind.Sand ? new Color(0.95f, 0.78f, 0.48f) : kind == RideKind.Snow ? new Color(0.97f, 0.99f, 1f) : new Color(0.86f, 0.8f, 0.7f);

        void BuildEffects()
        {
            Material effect = kit.Effect(Color.white);
            trail = kit.Empty("Trail", boardPivot).gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = effect;
            trail.time = 0.45f;
            trail.startWidth = 0.2f;
            trail.endWidth = 0f;
            trail.minVertexDistance = 0.15f;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.emitting = false;

            exhaust = Particles("Exhaust", boardPivot, effect, 0.35f, 4f, 0.15f, 10f);
            exhaust.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            ParticleSystem.MainModule main = exhaust.main;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.35f, 0.95f), new Color(1f, 0.42f, 0.15f, 0.9f));

            // Dust, snow and sand are little solid lumps, like everything else here.
            ground = kit.Lit(Color.white, null);
            Mesh lump = kit.Own(new FacetMesh(92).Loft(5, 0f, new Ring(-0.5f, 0.2f, 0.2f), new Ring(-0.1f, 0.5f, 0.5f), new Ring(0.45f, 0.24f, 0.24f)).Build("Lump"));
            spray = Lumps("Spray", lump, 0.55f, 3.4f, 28f);
            main = spray.main;
            main.gravityModifier = 0.9f;
            dust = Lumps("Dust", lump, 0.5f, 0f, 0f);
            main = dust.main;
            main.gravityModifier = -0.06f;
            ParticleSystem.LimitVelocityOverLifetimeModule slow = dust.limitVelocityOverLifetime;
            slow.enabled = true;
            slow.dampen = 0.12f;
            slow.limit = 0.2f;

            sparks = Particles("Sparks", whole, effect, 0.4f, 5f, 0.028f, 34f);
            main = sparks.main;
            main.gravityModifier = 1.4f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 6f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.6f), new Color(1f, 0.55f, 0.15f));
            var streak = sparks.GetComponent<ParticleSystemRenderer>();
            streak.renderMode = ParticleSystemRenderMode.Stretch;
            streak.lengthScale = 1.5f;
            streak.velocityScale = 0.03f;

            var ball = new FacetMesh(90).Loft(7, 0f, new Ring(-0.95f, 0.35f, 0.35f), new Ring(-0.45f, 0.85f, 0.85f),
                new Ring(0.35f, 0.9f, 0.9f), new Ring(0.95f, 0.35f, 0.35f));
            bubbleColor = kit.Effect(new Color(0.5f, 0.85f, 1f, 0.16f));
            bubble = kit.Part("Shield", transform, ball, bubbleColor, new Vector3(0f, 0.95f, 0f));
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
            ColourGround();
        }

        ParticleSystem Lumps(string id, Mesh lump, float life, float speed, float angle)
        {
            ParticleSystem system = Particles(id, whole, ground, life, speed, 0.12f, angle);
            ParticleSystem.MainModule main = system.main;
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.17f);
            main.startRotation3D = true;
            main.startRotationX = main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var look = system.GetComponent<ParticleSystemRenderer>();
            look.renderMode = ParticleSystemRenderMode.Mesh;
            look.mesh = lump;
            look.enableGPUInstancing = false;       // our shader has no particle instancing
            return system;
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

        /// <summary>A low ring of dust spreading from a place under the board.</summary>
        void Puff(Vector3 at, int count, float push)
        {
            if (dust == null) return;
            count = Mathf.CeilToInt(count * (0.4f + 0.3f * GameSettings.Quality));
            Vector3 place = transform.TransformPoint(at), up = transform.up, drift = transform.forward * (pose.Speed * 0.35f);
            for (int i = 0; i < count; i++)
            {
                Vector3 out_ = Vector3.ProjectOnPlane(Random.onUnitSphere, up).normalized;
                puff.position = place + out_ * 0.12f;
                puff.velocity = (out_ + up * Random.Range(0.15f, 0.7f)) * (push * Random.Range(0.5f, 1.1f)) + drift;
                puff.startSize = Random.Range(0.08f, 0.2f);
                puff.startLifetime = Random.Range(0.3f, 0.65f);
                dust.Emit(puff, 1);
            }
        }

        void MoveEffects(float dt)
        {
            bool boosting = pose.Boosting && !tumbling;
            trail.emitting = !tumbling && (boosting || pose.Gliding || sinceDash < 0.35f);
            ParticleSystem.EmissionModule emission = exhaust.emission;
            emission.rateOverTime = boosting ? 110f : 0f;

            float carve = pose.Sliding ? 1f : Mathf.Abs(steer), speed = Mathf.Abs(pose.Speed), face = pose.Facing;
            float side = steer >= 0f ? 1f : -1f;
            emission = spray.emission;
            float rate = 0f;
            if (pose.Grounded && !tumbling && speed > 2f)
                rate = kind != RideKind.Street ? Mathf.Min(speed * (2f + 9f * carve) + squash * 80f, 160f) : pose.Sliding ? 45f : 0f;
            emission.rateOverTime = rate;
            spray.transform.localPosition = new Vector3(side * 0.12f, 0.04f, -0.3f * face);
            // Thrown up and out from the edge that is not cutting in.
            spray.transform.localRotation = Quaternion.LookRotation(new Vector3(-side * (0.3f + carve), 0.7f, -0.8f * face));

            emission = sparks.emission;
            emission.rateOverTime = pose.Grinding && !tumbling ? 30f + 8f * speed : 0f;
            bool tail = pose.Grind == GrindType.FiveO || pose.Grind == GrindType.Tailslide;
            sparks.transform.localPosition = new Vector3(0f, 0.02f, (tail ? -0.25f : 0.2f) * face);
            sparks.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, 0.55f, -face));

            bubbleFlash = Mathf.MoveTowards(bubbleFlash, 0f, dt * 2.5f);
            bool showBubble = !tumbling && pose.Shielded || bubbleFlash > 0f;
            if (bubble.gameObject.activeSelf != showBubble) bubble.gameObject.SetActive(showBubble);
            if (showBubble)
            {
                bubble.localScale = Vector3.one * (1.12f + 0.6f * bubbleFlash);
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
    }
}
