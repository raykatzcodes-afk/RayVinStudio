using GravityDebt.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace GravityDebt.World
{
    /// <summary>Keeps the sky and the weather centred on the camera.</summary>
    [DefaultExecutionOrder(200)]     // after the chase camera has moved
    sealed class SkyRig : MonoBehaviour
    {
        const int SkyQueue = 1000;      // before everything solid
        Camera view;
        Biome biome;
        Transform dome;
        MeshFilter domeMesh;
        ParticleSystem weather;
        Material skyMaterial, flakeMaterial;

        void OnEnable() => GameSettings.Changed += Restart;
        void OnDisable() => GameSettings.Changed -= Restart;

        void OnDestroy()
        {
            if (domeMesh != null) Remove(domeMesh.sharedMesh);
            Remove(skyMaterial);
            Remove(flakeMaterial);
        }

        static void Remove(Object thing)
        {
            if (thing == null) return;
            if (Application.isPlaying) Destroy(thing);
            else DestroyImmediate(thing);
        }

        void Restart() { if (weather != null && biome != null) WeatherLook.Apply(weather, biome, GameSettings.Quality); }

        public void Show(Camera camera, Biome wanted)
        {
            view = camera;
            biome = wanted;
            if (dome == null)
            {
                // The sprite shader is unlit, takes vertex colours, ignores fog and is always in a build.
                skyMaterial = new Material(Shader.Find("Sprites/Default")) { name = "Sky", renderQueue = SkyQueue, hideFlags = HideFlags.DontSave };
                flakeMaterial = new Material(Shader.Find("Sprites/Default")) { name = "Weather", hideFlags = HideFlags.DontSave };
                dome = new GameObject("Dome").transform;
                dome.SetParent(transform, false);
                domeMesh = dome.gameObject.AddComponent<MeshFilter>();
                var renderer = dome.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = skyMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;

                var holder = new GameObject("Weather");
                holder.transform.SetParent(transform, false);
                weather = holder.AddComponent<ParticleSystem>();
                holder.GetComponent<ParticleSystemRenderer>().sharedMaterial = flakeMaterial;
            }
            Remove(domeMesh.sharedMesh);
            domeMesh.sharedMesh = SkyShape.Make(biome).ToMesh();
            Follow();
            WeatherLook.Apply(weather, biome, GameSettings.Quality);
        }

        void LateUpdate() => Follow();

        void Follow()
        {
            if (view == null) return;
            transform.position = view.transform.position;
            dome.localScale = Vector3.one * (view.farClipPlane * 0.9f);
        }
    }

    /// <summary>What falls, drifts or rises in each kind of weather.</summary>
    readonly struct WeatherLook
    {
        public readonly float Rate, Life, MinSize, MaxSize, Fall, Wind, Swirl, Spin;
        public readonly Color Colour;
        /// <summary>Drawn as streaks along the way they move.</summary>
        public readonly bool Streaks;

        WeatherLook(float rate, float life, float minSize, float maxSize, float fall, float wind, float swirl, float spin, Color colour, bool streaks = false)
        {
            Rate = rate; Life = life; MinSize = minSize; MaxSize = maxSize; Fall = fall; Wind = wind; Swirl = swirl; Spin = spin;
            Colour = colour; Streaks = streaks;
        }

        /// <summary>Rates are per second at high quality. Fall below zero rises.</summary>
        public static WeatherLook For(Biome biome)
        {
            var t = biome.Theme;
            Color A(Color c, float a) { c.a = a; return c; }
            switch (biome.Weather)
            {
                case Weather.Snow: return new WeatherLook(230f, 7f, 0.05f, 0.13f, 2.6f, 1.6f, 0.7f, 90f, new Color(1f, 1f, 1f, 0.9f));
                case Weather.Rain: return new WeatherLook(420f, 1.7f, 0.02f, 0.035f, 17f, 1.5f, 0f, 0f, A(Color.Lerp(t.Sky, Color.white, 0.65f), 0.5f), true);
                case Weather.Sand: return new WeatherLook(190f, 4f, 0.03f, 0.09f, 0.4f, 9f, 0.8f, 0f, A(Color.Lerp(t.Ground, Color.white, 0.3f), 0.55f), true);
                case Weather.Embers: return new WeatherLook(70f, 6f, 0.05f, 0.11f, -1.4f, 0.8f, 1.1f, 120f, new Color(1f, 0.52f, 0.18f, 0.95f));
                case Weather.Spores: return new WeatherLook(55f, 9f, 0.06f, 0.14f, -0.25f, 0.4f, 0.7f, 40f, A(Color.Lerp(t.Accent, Color.white, 0.35f), 0.7f));
                case Weather.Petals: return new WeatherLook(60f, 9f, 0.09f, 0.17f, 1.1f, 1.5f, 1f, 160f, A(Color.Lerp(t.Accent, Color.white, 0.45f), 0.95f));
                case Weather.Ash: return new WeatherLook(110f, 9f, 0.05f, 0.12f, 0.9f, 0.9f, 0.6f, 60f, new Color(0.45f, 0.43f, 0.43f, 0.8f));
                case Weather.Bubbles: return new WeatherLook(40f, 8f, 0.08f, 0.22f, -1.1f, 0.2f, 0.5f, 0f, A(Color.Lerp(t.Water, Color.white, 0.6f), 0.5f));
                case Weather.Motes: return new WeatherLook(45f, 9f, 0.04f, 0.09f, -0.08f, 0.25f, 0.4f, 30f, A(Color.Lerp(t.Sun, Color.white, 0.3f), 0.75f));
                default: return default;
            }
        }

        public static void Apply(ParticleSystem system, Biome biome, int quality)
        {
            var look = For(biome);
            system.gameObject.SetActive(look.Rate > 0f);
            if (look.Rate <= 0f) return;
            // After SetActive, which starts it playing: the duration may only change while it is stopped.
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            float rate = look.Rate * (quality <= 0 ? 0.3f : quality == 1 ? 0.65f : 1f);

            var main = system.main;
            main.playOnAwake = false;
            main.loop = true;
            main.prewarm = true;
            main.duration = look.Life;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f;
            main.startLifetime = look.Life;
            main.startSize = new ParticleSystem.MinMaxCurve(look.MinSize, look.MaxSize);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(look.Colour, look.Colour * new Color(0.85f, 0.85f, 0.85f, 1f));
            main.maxParticles = Mathf.CeilToInt(rate * look.Life) + 10;

            var emission = system.emission;
            emission.enabled = true;
            emission.rateOverTime = rate;

            // Born so far up or down that they pass the camera halfway through their life, all round it and well ahead.
            var shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(56f, look.Streaks && look.Wind > look.Fall ? 14f : 16f, 56f);
            shape.position = new Vector3(-look.Wind * look.Life * 0.5f, look.Fall * look.Life * 0.5f + 1f, 0f);

            var velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(look.Wind * 0.7f, look.Wind * 1.3f);
            velocity.y = new ParticleSystem.MinMaxCurve(-look.Fall * 1.2f, -look.Fall * 0.8f);
            velocity.z = new ParticleSystem.MinMaxCurve(-look.Wind * 0.2f, look.Wind * 0.2f);

            var noise = system.noise;
            noise.enabled = look.Swirl > 0f && quality > 0;
            noise.strength = look.Swirl;
            noise.frequency = 0.25f;
            noise.quality = ParticleSystemNoiseQuality.Low;

            var spin = system.rotationOverLifetime;
            spin.enabled = look.Spin > 0f;
            spin.z = new ParticleSystem.MinMaxCurve(-look.Spin * Mathf.Deg2Rad, look.Spin * Mathf.Deg2Rad);

            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.12f, 1f), new Keyframe(0.88f, 1f), new Keyframe(1f, 0f)));

            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = look.Streaks ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            renderer.velocityScale = look.Streaks ? 0.045f : 0f;
            renderer.lengthScale = 1f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            system.Play();
        }
    }
}
