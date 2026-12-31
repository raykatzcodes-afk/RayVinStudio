using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Hazards
{
    /// <summary>One particle system for every hit, burst and boost.</summary>
    public sealed class Sparks
    {
        readonly ParticleSystem system;

        public Sparks(Transform parent)
        {
            var go = new GameObject("Hazard sparks");
            go.transform.SetParent(parent, false);
            system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 400;
            main.gravityModifier = 0.8f;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            var look = go.GetComponent<ParticleSystemRenderer>();
            look.sharedMaterial = HazardArt.Spark;
            look.renderMode = ParticleSystemRenderMode.Billboard;
        }

        public void Burst(Vector3 at, Ink ink, int count, float speed, Vector3 drift = default)
        {
            if (system == null) return;
            count = Mathf.CeilToInt(count * (0.35f + 0.325f * GameSettings.Quality));
            Color colour = HazardArt.ColourOf(ink);
            for (int i = 0; i < count; i++)
            {
                system.Emit(new ParticleSystem.EmitParams
                {
                    position = at + Random.insideUnitSphere * 0.3f,
                    velocity = Random.onUnitSphere * (speed * Random.Range(0.4f, 1f)) + Vector3.up * (speed * 0.4f) + drift,
                    startLifetime = Random.Range(0.35f, 0.8f),
                    startSize = Random.Range(0.1f, 0.28f),
                    rotation = Random.Range(0f, 90f),
                    startColor = Color.Lerp(colour, Color.white, Random.Range(0f, 0.35f))
                }, 1);
            }
        }
    }
}
