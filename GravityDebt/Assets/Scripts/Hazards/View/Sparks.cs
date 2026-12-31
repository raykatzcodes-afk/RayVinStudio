using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Hazards
{
    /// <summary>Chunky chips for every hit, burst and boost, and lumps of dust for everything heavy that lands or rolls.</summary>
    public sealed class Sparks
    {
        static Mesh chip;

        /// <summary>The level's own, for hazards that kick up dust by themselves.</summary>
        public static Sparks Current { get; private set; }

        readonly ParticleSystem chips, dust;

        public Sparks(Transform parent)
        {
            chips = NewSystem("Hazard sparks", parent, 400, 0.9f, 0f, AnimationCurve.Linear(0f, 1f, 1f, 0f), HazardArt.Spark);
            dust = NewSystem("Hazard dust", parent, 220, -0.03f, 3.2f,
                new AnimationCurve(new Keyframe(0f, 0.35f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0f)), HazardArt.Dust);
            Current = this;
        }

        static ParticleSystem NewSystem(string name, Transform parent, int most, float gravity, float drag, AnimationCurve grows, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = most;
            main.gravityModifier = gravity;
            main.startRotation3D = true;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, grows);
            if (drag > 0f)
            {
                var slow = system.limitVelocityOverLifetime;
                slow.enabled = true;
                slow.limit = 50f;
                slow.drag = drag;
            }
            var look = go.GetComponent<ParticleSystemRenderer>();
            look.sharedMaterial = material;
            look.renderMode = ParticleSystemRenderMode.Mesh;
            look.enableGPUInstancing = false;
            look.mesh = Chip;
            return system;
        }

        /// <summary>A lump whose facets carry their own light and shade, since the spark material is unlit.</summary>
        static Mesh Chip
        {
            get
            {
                if (chip != null) return chip;
                const int sides = 5;
                var points = new Vector3[sides * 6];
                var colours = new Color32[points.Length];
                var order = new int[points.Length];
                for (int i = 0; i < sides; i++)
                    for (int half = 0; half < 2; half++)
                    {
                        float a = i * Mathf.PI * 2f / sides, b = (i + 1) * Mathf.PI * 2f / sides;
                        Vector3 p = new Vector3(Mathf.Sin(a), 0.1f, Mathf.Cos(a)) * 0.5f, q = new Vector3(Mathf.Sin(b), 0.1f, Mathf.Cos(b)) * 0.5f;
                        int at = (i * 2 + half) * 3;
                        points[at] = Vector3.up * (half == 0 ? 0.45f : -0.45f);
                        points[at + 1] = half == 0 ? p : q;
                        points[at + 2] = half == 0 ? q : p;
                        float light = (half == 0 ? 0.92f : 0.7f) + 0.04f * (i % 3);
                        for (int k = 0; k < 3; k++) { colours[at + k] = new Color(light, light, light, 1f); order[at + k] = at + k; }
                    }
                chip = new Mesh { name = "Hazard chip", hideFlags = HideFlags.DontSave, vertices = points, colors32 = colours, uv = new Vector2[points.Length], triangles = order };
                chip.RecalculateNormals();
                return chip;
            }
        }

        static int Count(int full) => Mathf.CeilToInt(full * (0.35f + 0.325f * GameSettings.Quality));

        public void Burst(Vector3 at, Ink ink, int count, float speed, Vector3 drift = default)
        {
            if (chips == null) return;
            Color colour = HazardArt.ColourOf(ink);
            for (int i = Count(count); i > 0; i--)
                chips.Emit(new ParticleSystem.EmitParams
                {
                    position = at + Random.insideUnitSphere * 0.3f,
                    velocity = Random.onUnitSphere * (speed * Random.Range(0.4f, 1f)) + Vector3.up * (speed * 0.4f) + drift,
                    startLifetime = Random.Range(0.35f, 0.8f),
                    startSize = Random.Range(0.1f, 0.26f),
                    rotation3D = Random.insideUnitSphere * 180f,
                    angularVelocity3D = Random.insideUnitSphere * 500f,
                    startColor = Color.Lerp(colour, Color.white, Random.Range(0f, 0.35f))
                }, 1);
        }

        /// <summary>A ring of dust rolling out along the ground from something this wide.</summary>
        public void Dust(Vector3 at, float radius, int count, float speed)
        {
            if (dust == null) return;
            for (int i = Count(count); i > 0; i--)
            {
                float turn = Random.value * Mathf.PI * 2f;
                var away = new Vector3(Mathf.Sin(turn), 0f, Mathf.Cos(turn));
                dust.Emit(new ParticleSystem.EmitParams
                {
                    position = at + away * radius + Vector3.up * 0.12f,
                    velocity = away * (speed * Random.Range(0.5f, 1f)) + Vector3.up * Random.Range(0.3f, 1.1f),
                    startLifetime = Random.Range(0.45f, 0.9f),
                    startSize = Random.Range(0.2f, 0.46f),
                    rotation3D = Random.insideUnitSphere * 180f
                }, 1);
            }
        }
    }
}
