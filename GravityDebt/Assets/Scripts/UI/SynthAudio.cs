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
        const double Lookahead = 0.15;

        // Overall volume lives in AudioListener.volume; these two are applied as each sound plays.
        static float EffectsLevel => GameSettings.EffectsVolume;
        static float MusicLevel => GameSettings.MusicVolume;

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

        IRider rider;
        RunPhase phase;
        readonly List<AudioClip> clips = new List<AudioClip>();
        readonly PadVoice[] pad = new PadVoice[5];
        Loop roll, hover, wind, grind, thrust;
        AudioSource effects, coins, menu;
        AudioClip pop, land, bail, coin, upgrade, gate, goalMet, locked;
        AudioClip nearMiss, booster, enemyDestroyed, slam, purchase, menuMove, confirm;
        readonly AudioClip[] rolls = new AudioClip[3], padNotes = new AudioClip[4], plucks = new AudioClip[4];
        readonly AudioSource[] pluckVoices = new AudioSource[8];
        BiomeMood mood;
        double nextStepAt;
        int step, pluckVoice;
        float phraseLevel, lastMenuMove = -1f, lastNearMiss = -1f;

        RiderState lastState;
        Vector3 lastVelocity;
        bool hasLast;
        float airTime, lastBoost, boostHold, lastCoinAt = -10f, exitCheckAt = -1f, exitQuietUntil;
        int coinStreak;
        float nextPadNote;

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

        /// <summary>Riding outside a run, in the test park.</summary>
        public bool FreeRide { get; set; }

        bool Riding => phase == RunPhase.Riding || FreeRide;

        public void SetRider(IRider newRider)
        {
            rider = newRider;
            hasLast = false;
        }

        /// <summary>Hook to GameUi.GoalMet.</summary>
        public void PlayGoalMet() => Play(goalMet, 0.5f);

        void Build()
        {
            rolls[(int)RideKind.Street] = Keep(SynthClips.Roll());
            rolls[(int)RideKind.Snow] = Keep(SynthClips.RollSnow());
            rolls[(int)RideKind.Sand] = Keep(SynthClips.RollSand());
            roll = new Loop { Source = MakeSource(rolls[0], true) };
            hover = MakeLoop(SynthClips.Hover());
            wind = MakeLoop(SynthClips.Wind());
            grind = MakeLoop(SynthClips.Grind());
            thrust = MakeLoop(SynthClips.Thrust());
            effects = MakeSource(null, false);
            coins = MakeSource(null, false);
            menu = MakeSource(null, false);
            pop = Keep(SynthClips.Pop());
            land = Keep(SynthClips.Land());
            bail = Keep(SynthClips.Bail());
            coin = Keep(SynthClips.Coin());
            upgrade = Keep(SynthClips.Upgrade());
            gate = Keep(SynthClips.Gate());
            goalMet = Keep(SynthClips.GoalMet());
            locked = Keep(SynthClips.Locked());
            nearMiss = Keep(SynthClips.NearMiss());
            booster = Keep(SynthClips.Booster());
            enemyDestroyed = Keep(SynthClips.EnemyDestroyed());
            slam = Keep(SynthClips.Slam());
            purchase = Keep(SynthClips.Purchase());
            menuMove = Keep(SynthClips.MenuMove());
            confirm = Keep(SynthClips.Confirm());
            for (int i = 0; i < pad.Length; i++) pad[i] = new PadVoice { Source = MakeSource(null, false) };
            for (int i = 0; i < pluckVoices.Length; i++) pluckVoices[i] = MakeSource(null, false);
            SetBiome(null, RideKind.Street);
        }

        /// <summary>Gives a place its own notes, tone and pace, and the board the sound of its surface. Call per district.</summary>
        public void SetBiome(string biomeId, RideKind ride)
        {
            mood = BiomeMood.For(biomeId, ride);
            // Made the first time a tone is needed; a new district is already a moment of loading.
            if (padNotes[mood.Timbre] == null)
            {
                padNotes[mood.Timbre] = Keep(SynthClips.PadNote(mood.Timbre));
                plucks[mood.Timbre] = Keep(SynthClips.Pluck(mood.Timbre));
            }
            step = 0;

            AudioClip surface = rolls[(int)ride];
            if (roll.Source.clip == surface) return;
            roll.Source.clip = surface;
            roll.Level = 0f;
            roll.Source.volume = 0f;
            if (isActiveAndEnabled) roll.Source.Play();
        }

        static void ApplySettings() =>
            AudioListener.volume = GameSettings.Muted || Application.isBatchMode ? 0f : GameSettings.MasterVolume;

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
            GameEvents.Popped += OnPopped;
            GameEvents.Bailed += OnBailed;
            GameEvents.CoinCollected += OnCoin;
            GameEvents.ExitReached += OnExitReached;
            GameEvents.NearMiss += OnNearMiss;
            GameEvents.BoosterUsed += OnBooster;
            GameEvents.EnemyDestroyed += OnEnemyDestroyed;
            GameEvents.SlamLanded += OnSlam;
            UiSignals.Raised += OnMenu;
            GameSettings.Changed += ApplySettings;
            roll.Source.Play();
            hover.Source.Play();
            wind.Source.Play();
            grind.Source.Play();
            thrust.Source.Play();
            hasLast = false;
            nextPadNote = Time.unscaledTime + 0.5f;
            ApplySettings();
        }

        void OnDisable()
        {
            GameEvents.PhaseChanged -= OnPhaseChanged;
            GameEvents.Popped -= OnPopped;
            GameEvents.Bailed -= OnBailed;
            GameEvents.CoinCollected -= OnCoin;
            GameEvents.ExitReached -= OnExitReached;
            GameEvents.NearMiss -= OnNearMiss;
            GameEvents.BoosterUsed -= OnBooster;
            GameEvents.EnemyDestroyed -= OnEnemyDestroyed;
            GameEvents.SlamLanded -= OnSlam;
            UiSignals.Raised -= OnMenu;
            GameSettings.Changed -= ApplySettings;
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

        void OnPopped()
        {
            if (Riding) Play(pop, rider?.Stats != null && rider.Stats.Tier >= BoardTier.Hoverboard ? 0.35f : 0.6f);
        }

        void OnBailed() => Play(bail, 0.7f);

        void OnCoin(int amount)
        {
            // Coins picked up in a row climb in pitch.
            coinStreak = Time.unscaledTime - lastCoinAt < 1f ? Mathf.Min(coinStreak + 1, 8) : 0;
            lastCoinAt = Time.unscaledTime;
            coins.pitch = 1f + coinStreak * 0.06f;
            coins.PlayOneShot(coin, 0.3f * EffectsLevel);
        }

        void OnNearMiss(Vector3 at, float closeness)
        {
            if (Time.unscaledTime - lastNearMiss < 0.12f) return;
            lastNearMiss = Time.unscaledTime;
            Play(nearMiss, Mathf.Lerp(0.6f, 0.35f, closeness));
        }

        void OnBooster(Vector3 at) => Play(booster, 0.55f);

        void OnEnemyDestroyed(Vector3 at) => Play(enemyDestroyed, 0.6f);

        void OnSlam(Vector3 at, float radius) => Play(slam, 0.7f);

        void OnMenu(UiSound sound)
        {
            float now = Time.unscaledTime;
            menu.pitch = 1f;
            switch (sound)
            {
                case UiSound.Move:
                    if (now - lastMenuMove < 0.04f) return;
                    lastMenuMove = now;
                    menu.PlayOneShot(menuMove, 0.25f * EffectsLevel);
                    break;
                case UiSound.Reveal: menu.PlayOneShot(confirm, 0.2f * EffectsLevel); break;
                case UiSound.Confirm:
                case UiSound.Pick: menu.PlayOneShot(confirm, 0.45f * EffectsLevel); break;
                case UiSound.Back:
                    menu.pitch = 0.75f;
                    menu.PlayOneShot(confirm, 0.35f * EffectsLevel);
                    break;
                case UiSound.Purchase: menu.PlayOneShot(purchase, 0.55f * EffectsLevel); break;
                case UiSound.Achieved:
                    menu.pitch = 1.19f;
                    menu.PlayOneShot(purchase, 0.5f * EffectsLevel);
                    break;
                case UiSound.Denied: menu.PlayOneShot(locked, 0.45f * EffectsLevel); break;
            }
        }

        void OnExitReached()
        {
            // The gate sound comes from the phase change. If none follows, the gate was still locked.
            if (Time.unscaledTime < exitQuietUntil) return;
            exitQuietUntil = Time.unscaledTime + 1.5f;
            exitCheckAt = Time.unscaledTime + 0.1f;
        }

        void Play(AudioClip clip, float volume) => effects.PlayOneShot(clip, volume * EffectsLevel);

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
            UpdatePhrase(dt);
        }

        void UpdateRider(float dt)
        {
            float rollLevel = 0f, hoverLevel = 0f, windLevel = 0f, grindLevel = 0f, thrustLevel = 0f;
            bool live = Riding && Time.timeScale > 0f && UiFactory.Alive(rider);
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

                float pace = Mathf.Clamp01(speed / (1.23f * RidePace.Cruise));
                if (state == RiderState.Grounded && !hovering)
                {
                    rollLevel = Mathf.Sqrt(pace) * 0.4f * Mathf.Clamp01(speed);
                    roll.Source.pitch = Mathf.Lerp(0.6f, 1.6f, speed / (1.7f * RidePace.Cruise));
                }
                if (hovering && state != RiderState.Bailed)
                {
                    hoverLevel = 0.12f + 0.12f * pace;
                    hover.Source.pitch = Mathf.Lerp(0.85f, 1.5f, speed / (2f * RidePace.Cruise));
                }
                if (state == RiderState.Grinding)
                {
                    grindLevel = 0.16f + 0.14f * pace;
                    grind.Source.pitch = Mathf.Lerp(0.8f, 1.25f, pace);
                }
                float gust = Mathf.Clamp01((speed - 0.4f * RidePace.Cruise) / (1.7f * RidePace.Cruise));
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
            bool wasInAir = lastState == RiderState.Airborne || lastState == RiderState.Gliding;
            if (wasInAir && !inAir && state != RiderState.Bailed && airTime > MinAirSeconds)
            {
                float impact = Mathf.Clamp01(-lastVelocity.y / (0.7f * RidePace.Cruise));
                Play(land, Mathf.Lerp(0.25f, 0.75f, impact) * (hovering ? 0.45f : 1f));
            }
        }

        void Fade(Loop loop, float target, float blend)
        {
            loop.Level = Mathf.Lerp(loop.Level, target, blend);
            loop.Source.volume = loop.Level * EffectsLevel;
        }

        void UpdatePad()
        {
            float now = Time.unscaledTime;
            if (now >= nextPadNote)
            {
                nextPadNote = now + Random.Range(2.2f, 4.6f);
                foreach (PadVoice voice in pad)
                {
                    if (voice.Source.isPlaying) continue;
                    int octave = Random.value < 0.35f ? -12 : Random.value < 0.2f ? 12 : 0;
                    int semitones = mood.Root + mood.Scale[Random.Range(0, mood.Scale.Length)] + octave;
                    voice.Source.clip = padNotes[mood.Timbre];
                    voice.Source.pitch = Pitch(semitones);
                    voice.Source.panStereo = Random.Range(-0.5f, 0.5f);
                    voice.Level = Random.Range(0.1f, 0.18f);
                    voice.Source.volume = voice.Level * MusicLevel;
                    voice.Source.Play();
                    break;
                }
            }
            foreach (PadVoice voice in pad) voice.Source.volume = voice.Level * MusicLevel;
        }

        /// <summary>Plays the place's phrase over the pad, on the audio clock so frame rate cannot make it stumble.</summary>
        void UpdatePhrase(float dt)
        {
            bool riding = Riding && Time.timeScale > 0f;
            phraseLevel = Mathf.MoveTowards(phraseLevel, riding ? 1f : phase == RunPhase.Menu ? 0.5f : 0.25f, dt);
            double now = AudioSettings.dspTime;
            // After a pause, a hitch or a lost focus, carry on from here and do not rush to catch up.
            if (nextStepAt < now) nextStepAt = now + 0.05;
            while (nextStepAt < now + Lookahead)
            {
                int note = mood.Phrase[step];
                // A few notes are dropped at random so the phrase does not wear thin.
                if (note != BiomeMood.Rest && Random.value > 0.18f)
                {
                    AudioSource voice = pluckVoices[pluckVoice = (pluckVoice + 1) % pluckVoices.Length];
                    voice.Stop();
                    voice.clip = plucks[mood.Timbre];
                    voice.pitch = Pitch(mood.Root + note);
                    voice.panStereo = step % 2 == 0 ? -0.2f : 0.25f;
                    voice.volume = (step == 0 ? 0.15f : 0.11f) * phraseLevel * MusicLevel;
                    voice.PlayScheduled(nextStepAt);
                }
                step = (step + 1) % BiomeMood.Steps;
                nextStepAt += mood.BeatSeconds;
            }
        }

        static float Pitch(int semitones) => Mathf.Pow(2f, semitones / 12f);
    }
}
