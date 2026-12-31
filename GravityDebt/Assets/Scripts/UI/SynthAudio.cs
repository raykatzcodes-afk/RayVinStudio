using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.UI
{
    /// <summary>All game sound, synthesised at start-up. Needs an AudioListener in the scene, which it does not add.</summary>
    [DisallowMultipleComponent]
    public sealed class SynthAudio : MonoBehaviour
    {
        const float MinAirSeconds = 0.12f;
        // Semitones above the pad's current root.
        static readonly int[] padSteps = { 0, 3, 5, 7, 10, 12, 14 };
        static readonly int[] padRoots = { 0, -4, 3, -2 };

        /// <summary>0..1, scales everything this component plays.</summary>
        public float MasterVolume
        {
            get => masterVolume;
            set => masterVolume = Mathf.Clamp01(value);
        }

        sealed class Loop
        {
            public AudioSource Source;
            public float Level;
        }

        sealed class PadVoice
        {
            public AudioSource Source;
            public float Level;
        }

        float masterVolume = 0.8f;
        IRider rider;
        RunPhase phase;
        readonly List<AudioClip> clips = new List<AudioClip>();
        readonly PadVoice[] pad = new PadVoice[5];
        Loop roll, hover, wind, grind, thrust;
        AudioSource effects, coins;
        AudioClip pop, land, bail, coin, upgrade, gate, goalMet, locked;

        RiderState lastState;
        Vector3 lastVelocity;
        bool hasLast;
        float airTime, lastBoost, boostHold, lastCoinAt = -10f, exitCheckAt = -1f, exitQuietUntil;
        int coinStreak, padRoot;
        float nextPadNote, nextPadRoot;

        /// <summary>rider may be null and set later. Pass the current phase if this is not created at the menu.</summary>
        public static SynthAudio Create(IRider rider, RunPhase currentPhase = RunPhase.Menu)
        {
            var host = new GameObject("SynthAudio");
            host.SetActive(false);
            var audio = host.AddComponent<SynthAudio>();
            audio.rider = rider;
            audio.phase = currentPhase;
            audio.Build();
            host.SetActive(true);
            return audio;
        }

        public void SetRider(IRider newRider)
        {
            rider = newRider;
            hasLast = false;
        }

        /// <summary>Hook to GameUi.GoalMet.</summary>
        public void PlayGoalMet() => Play(goalMet, 0.5f);

        void Build()
        {
            roll = MakeLoop(SynthClips.Roll());
            hover = MakeLoop(SynthClips.Hover());
            wind = MakeLoop(SynthClips.Wind());
            grind = MakeLoop(SynthClips.Grind());
            thrust = MakeLoop(SynthClips.Thrust());
            effects = MakeSource(null, false);
            coins = MakeSource(null, false);
            pop = Keep(SynthClips.Pop());
            land = Keep(SynthClips.Land());
            bail = Keep(SynthClips.Bail());
            coin = Keep(SynthClips.Coin());
            upgrade = Keep(SynthClips.Upgrade());
            gate = Keep(SynthClips.Gate());
            goalMet = Keep(SynthClips.GoalMet());
            locked = Keep(SynthClips.Locked());
            AudioClip padNote = Keep(SynthClips.PadNote());
            for (int i = 0; i < pad.Length; i++) pad[i] = new PadVoice { Source = MakeSource(padNote, false) };
        }

        AudioClip Keep(AudioClip clip)
        {
            clips.Add(clip);
            return clip;
        }

        Loop MakeLoop(AudioClip clip) => new Loop { Source = MakeSource(Keep(clip), true) };

        AudioSource MakeSource(AudioClip clip, bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.clip = clip;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.volume = loop ? 0f : 1f;
            return source;
        }

        void OnEnable()
        {
            if (effects == null) return;
            GameEvents.PhaseChanged += OnPhaseChanged;
            GameEvents.Bailed += OnBailed;
            GameEvents.CoinCollected += OnCoin;
            GameEvents.ExitReached += OnExitReached;
            roll.Source.Play();
            hover.Source.Play();
            wind.Source.Play();
            grind.Source.Play();
            thrust.Source.Play();
            hasLast = false;
            nextPadNote = Time.unscaledTime + 0.5f;
            nextPadRoot = Time.unscaledTime + 40f;
        }

        void OnDisable()
        {
            GameEvents.PhaseChanged -= OnPhaseChanged;
            GameEvents.Bailed -= OnBailed;
            GameEvents.CoinCollected -= OnCoin;
            GameEvents.ExitReached -= OnExitReached;
        }

        void OnDestroy()
        {
            foreach (AudioClip clip in clips) Destroy(clip);
            clips.Clear();
        }

        // ---- Events ----

        void OnPhaseChanged(RunPhase next)
        {
            RunPhase previous = phase;
            phase = next;
            hasLast = false;
            if (previous == RunPhase.Riding && (next == RunPhase.ChoosingUpgrade || next == RunPhase.Victory)) Play(gate, 0.55f);
            else if (previous == RunPhase.ChoosingUpgrade && next == RunPhase.Riding) Play(upgrade, 0.5f);
        }

        void OnBailed() => Play(bail, 0.7f);

        void OnCoin(int amount)
        {
            // Coins picked up in a row climb in pitch.
            coinStreak = Time.unscaledTime - lastCoinAt < 1f ? Mathf.Min(coinStreak + 1, 8) : 0;
            lastCoinAt = Time.unscaledTime;
            coins.pitch = 1f + coinStreak * 0.06f;
            coins.PlayOneShot(coin, 0.3f * masterVolume);
        }

        void OnExitReached()
        {
            // The gate sound comes from the phase change. If none follows, the gate was still locked.
            if (Time.unscaledTime < exitQuietUntil) return;
            exitQuietUntil = Time.unscaledTime + 1.5f;
            exitCheckAt = Time.unscaledTime + 0.1f;
        }

        void Play(AudioClip clip, float volume) => effects.PlayOneShot(clip, volume * masterVolume);

        // ---- Each frame ----

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (exitCheckAt >= 0f && Time.unscaledTime >= exitCheckAt)
            {
                exitCheckAt = -1f;
                if (phase == RunPhase.Riding) Play(locked, 0.5f);
            }
            UpdateRider(dt);
            UpdatePad();
        }

        void UpdateRider(float dt)
        {
            float rollLevel = 0f, hoverLevel = 0f, windLevel = 0f, grindLevel = 0f, thrustLevel = 0f;
            bool live = phase == RunPhase.Riding && Time.timeScale > 0f && UiFactory.Alive(rider);
            if (live)
            {
                RiderState state = rider.State;
                Vector3 velocity = rider.Velocity;
                float speed = velocity.magnitude;
                BoardStats stats = rider.Stats;
                bool hovering = stats != null && stats.Tier >= BoardTier.Hoverboard;
                bool inAir = state == RiderState.Airborne || state == RiderState.Gliding;

                if (hasLast) PlayTransitions(state, velocity, hovering, inAir);
                airTime = inAir ? airTime + dt : 0f;

                float pace = Mathf.Clamp01(speed / 16f);
                if (state == RiderState.Grounded && !hovering)
                {
                    rollLevel = Mathf.Sqrt(pace) * 0.4f * Mathf.Clamp01(speed);
                    roll.Source.pitch = Mathf.Lerp(0.6f, 1.6f, speed / 22f);
                }
                if (hovering && state != RiderState.Bailed)
                {
                    hoverLevel = 0.12f + 0.12f * pace;
                    hover.Source.pitch = Mathf.Lerp(0.85f, 1.5f, speed / 26f);
                }
                if (state == RiderState.Grinding)
                {
                    grindLevel = 0.16f + 0.14f * pace;
                    grind.Source.pitch = Mathf.Lerp(0.8f, 1.25f, pace);
                }
                float gust = Mathf.Clamp01((speed - 5f) / 22f);
                windLevel = gust * (inAir ? 0.4f : 0.18f);
                wind.Source.pitch = Mathf.Lerp(0.7f, 1.6f, gust);

                // Fuel only falls while boosting; held briefly because it changes on physics steps.
                float boost = rider.BoostFraction;
                if (hasLast && boost < lastBoost - 0.0001f) boostHold = 0.1f;
                else boostHold -= dt;
                if (boostHold > 0f) thrustLevel = 0.45f;

                lastBoost = boost;
                lastState = state;
                lastVelocity = velocity;
                hasLast = true;
            }

            float blend = 1f - Mathf.Exp(-14f * dt);
            Fade(roll, rollLevel, blend);
            Fade(hover, hoverLevel, blend);
            Fade(wind, windLevel, blend);
            Fade(grind, grindLevel, blend);
            Fade(thrust, thrustLevel, blend);
        }

        void PlayTransitions(RiderState state, Vector3 velocity, bool hovering, bool inAir)
        {
            if (state == lastState) return;
            bool wasRiding = lastState == RiderState.Grounded || lastState == RiderState.Grinding;
            bool wasInAir = lastState == RiderState.Airborne || lastState == RiderState.Gliding;
            // Rolling off an edge keeps the vertical speed; a pop adds to it at once.
            if (wasRiding && inAir && velocity.y - lastVelocity.y > 1.2f) Play(pop, hovering ? 0.35f : 0.6f);
            else if (wasInAir && !inAir && state != RiderState.Bailed && airTime > MinAirSeconds)
            {
                float impact = Mathf.Clamp01(-lastVelocity.y / 9f);
                Play(land, Mathf.Lerp(0.25f, 0.75f, impact) * (hovering ? 0.45f : 1f));
            }
        }

        void Fade(Loop loop, float target, float blend)
        {
            loop.Level = Mathf.Lerp(loop.Level, target, blend);
            loop.Source.volume = loop.Level * masterVolume;
        }

        void UpdatePad()
        {
            float now = Time.unscaledTime;
            if (now >= nextPadRoot)
            {
                padRoot = padRoots[Random.Range(0, padRoots.Length)];
                nextPadRoot = now + Random.Range(30f, 50f);
            }
            if (now >= nextPadNote)
            {
                nextPadNote = now + Random.Range(2.2f, 4.6f);
                foreach (PadVoice voice in pad)
                {
                    if (voice.Source.isPlaying) continue;
                    int semitones = padRoot + padSteps[Random.Range(0, padSteps.Length)] - (Random.value < 0.35f ? 12 : 0);
                    voice.Source.pitch = Mathf.Pow(2f, semitones / 12f);
                    voice.Source.panStereo = Random.Range(-0.5f, 0.5f);
                    voice.Level = Random.Range(0.06f, 0.11f);
                    voice.Source.volume = voice.Level * masterVolume;
                    voice.Source.Play();
                    break;
                }
            }
            foreach (PadVoice voice in pad) voice.Source.volume = voice.Level * masterVolume;
        }
    }
}
