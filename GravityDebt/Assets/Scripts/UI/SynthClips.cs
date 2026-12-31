using System;
using UnityEngine;

namespace GravityDebt.UI
{
    /// <summary>Synthesises every sound. Loops are seamless: tones run whole cycles, noise is crossfaded into itself.</summary>
    internal static class SynthClips
    {
        const int Rate = 44100;
        const int LoopSeconds = 2;
        const double Tau = Math.PI * 2.0;

        // ---- Loops ----

        public static AudioClip Roll()
        {
            float[] rumble = LoopNoise(50f, 420f, 11);
            float[] grit = LoopNoise(700f, 2600f, 12);
            var data = new float[rumble.Length];
            for (int i = 0; i < data.Length; i++)
            {
                double t = (double)i / Rate;
                float chatter = 0.75f + 0.25f * Sine(17, t) * Sine(5, t);
                data[i] = (rumble[i] + 0.22f * grit[i]) * chatter;
            }
            return ToClip("Roll", data, 0.8f, Rate);
        }

        /// <summary>A soft, breathy hiss with a slow surge: an edge through powder.</summary>
        public static AudioClip RollSnow()
        {
            float[] hiss = LoopNoise(500f, 2400f, 13), body = LoopNoise(90f, 380f, 14);
            var data = new float[hiss.Length];
            for (int i = 0; i < data.Length; i++)
            {
                double t = (double)i / Rate;
                data[i] = (0.7f * hiss[i] + 0.35f * body[i]) * (0.82f + 0.18f * Sine(1.5, t));
            }
            return ToClip("RollSnow", data, 0.75f, Rate);
        }

        /// <summary>Dry and grainy, broken up by quick uneven gaps.</summary>
        public static AudioClip RollSand()
        {
            float[] grain = LoopNoise(1500f, 5200f, 15), drag = LoopNoise(140f, 800f, 16);
            var data = new float[grain.Length];
            for (int i = 0; i < data.Length; i++)
            {
                double t = (double)i / Rate;
                float scatter = 0.6f + 0.4f * Sine(31, t) * Sine(13, t);
                data[i] = 0.6f * grain[i] * scatter + 0.45f * drag[i];
            }
            return ToClip("RollSand", data, 0.75f, Rate);
        }

        public static AudioClip Wind() => ToClip("Wind", LoopNoise(180f, 1100f, 21), 0.8f, Rate);

        public static AudioClip Thrust() => ToClip("Thrust", LoopNoise(90f, 700f, 31), 0.8f, Rate);

        public static AudioClip Grind()
        {
            float[] data = LoopNoise(1400f, 5200f, 41);
            for (int i = 0; i < data.Length; i++)
            {
                double t = (double)i / Rate;
                float ring = Sine(1187, t) * 0.4f + Sine(1931, t) * 0.3f + Sine(2843, t) * 0.18f;
                data[i] = 0.6f * data[i] + 0.4f * ring * (0.7f + 0.3f * Sine(23, t));
            }
            return ToClip("Grind", data, 0.7f, Rate);
        }

        public static AudioClip Hover()
        {
            // Multiples of 0.5 Hz complete whole cycles in the two-second loop; the close pairs beat slowly.
            var data = new float[LoopSeconds * Rate];
            for (int i = 0; i < data.Length; i++)
            {
                double t = (double)i / Rate;
                data[i] = 0.5f * Sine(92, t) + 0.4f * Sine(92.5, t) + 0.25f * Sine(184.5, t) + 0.12f * Sine(277, t)
                    + 0.06f * Sine(461, t) * (0.5f + 0.5f * Sine(0.5, t));
            }
            return ToClip("Hover", data, 0.7f, Rate);
        }

        // ---- One-shots ----

        public static AudioClip Pop()
        {
            var noise = new System.Random(51);
            return Shot("Pop", 0.22f, 0.9f, t => Noise(noise) * Decay(t, 95) * 0.8f + Sweep(t, 105, 120, 45) * Decay(t, 28));
        }

        public static AudioClip Land()
        {
            var noise = new System.Random(52);
            float low = 0f;
            return Shot("Land", 0.35f, 0.9f, t =>
            {
                low += (Noise(noise) - low) * 0.12f;
                return low * 1.6f * Decay(t, 30) + Sweep(t, 58, 70, 40) * Decay(t, 17);
            });
        }

        public static AudioClip Bail()
        {
            var noise = new System.Random(53);
            float low = 0f;
            return Shot("Bail", 0.9f, 0.85f, t =>
            {
                low += (Noise(noise) - low) * 0.2f;
                float tumble = Math.Abs(Sine(4.5, t));
                return low * tumble * Decay(t, 4) + 0.6f * Sweep(t, 48, 190, 5) * Decay(t, 4.5f);
            });
        }

        public static AudioClip Coin() => Shot("Coin", 0.4f, 0.6f, t =>
            Sine(1370, t) * Decay(t, 14) + 0.5f * Sine(2246, t) * Decay(t, 20) + 0.25f * Sine(3891, t) * Decay(t, 32));

        public static AudioClip Upgrade() => Shot("Upgrade", 1.5f, 0.7f, t =>
            Bell(t, 0f, 261.6) + Bell(t, 0.11f, 349.2) + Bell(t, 0.19f, 466.2) + Bell(t, 0.34f, 523.3) + Bell(t, 0.36f, 784.0));

        public static AudioClip GoalMet() => Shot("GoalMet", 1.3f, 0.65f, t =>
            Bell(t, 0f, 392.0) + Bell(t, 0.16f, 587.3) + 0.6f * Bell(t, 0.16f, 880.0));

        public static AudioClip Gate()
        {
            var noise = new System.Random(54);
            float low = 0f;
            return Shot("Gate", 1.6f, 0.7f, t =>
            {
                low += (Noise(noise) - low) * 0.08f;
                float swell = (float)Math.Pow(Math.Sin(Math.PI * Math.Min(1.0, t / 1.6)), 2);
                // Rises from 130 to about 250 Hz with a fifth above it.
                double phase = Tau * (130.0 * t + 38.0 * t * t);
                return swell * (2f * low + 0.6f * (float)Math.Sin(phase) + 0.4f * (float)Math.Sin(phase * 1.5));
            });
        }

        public static AudioClip Locked() => Shot("Locked", 0.3f, 0.6f, t =>
            (Sine(104, t) + 0.8f * Sine(111, t) + 0.2f * Sine(317, t)) * Decay(t, 13));

        /// <summary>Air rushing past one ear.</summary>
        public static AudioClip NearMiss()
        {
            var noise = new System.Random(55);
            float low = 0f, slow = 0f;
            return Shot("NearMiss", 0.45f, 0.7f, t =>
            {
                float bump = (float)Math.Exp(-Math.Pow((t - 0.13) / 0.075, 2));
                low += (Noise(noise) - low) * (0.08f + 0.35f * bump);
                slow += (low - slow) * 0.03f;
                return (low - slow) * bump * 2f + 0.25f * Sweep(t, 340, 520, 9) * bump;
            });
        }

        public static AudioClip Booster()
        {
            var noise = new System.Random(56);
            float low = 0f;
            return Shot("Booster", 0.8f, 0.75f, t =>
            {
                low += (Noise(noise) - low) * 0.15f;
                // Climbs from 160 Hz.
                double phase = Tau * (160.0 * t + 330.0 * t * t);
                float body = (float)Math.Sin(phase) + 0.4f * (float)Math.Sin(phase * 2.0) + 0.2f * (float)Math.Sin(phase * 3.0);
                return Math.Min(1f, t / 0.03f) * (0.6f * body * Decay(t, 4.5f) + 1.4f * low * Decay(t, 6f));
            });
        }

        public static AudioClip EnemyDestroyed()
        {
            var noise = new System.Random(57);
            float low = 0f;
            return Shot("EnemyDestroyed", 0.6f, 0.8f, t =>
            {
                low += (Noise(noise) - low) * 0.35f;
                float crunch = low * (Decay(t, 26) + 0.6f * (t > 0.07f ? Decay(t - 0.07f, 30) : 0f) + 0.4f * (t > 0.15f ? Decay(t - 0.15f, 24) : 0f));
                return 1.3f * crunch + 0.7f * Sweep(t, 70, 260, 14) * Decay(t, 11);
            });
        }

        public static AudioClip Slam()
        {
            var noise = new System.Random(58);
            float low = 0f;
            return Shot("Slam", 0.9f, 0.9f, t =>
            {
                low += (Noise(noise) - low) * 0.06f;
                return Sweep(t, 38, 95, 16) * Decay(t, 6) + 1.8f * low * Decay(t, 9);
            });
        }

        /// <summary>A knock on wood, then two rising bells.</summary>
        public static AudioClip Purchase() => Shot("Purchase", 0.9f, 0.65f, t =>
            1.2f * Sweep(t, 150, 90, 40) * Decay(t, 38) + Bell(t, 0.07f, 659.3) + Bell(t, 0.17f, 987.8));

        public static AudioClip MenuMove() => Shot("MenuMove", 0.07f, 0.5f, t => Sweep(t, 620, 240, 60) * Decay(t, 75));

        public static AudioClip Confirm() => Shot("Confirm", 0.25f, 0.5f, t =>
            Sweep(t, 210, 160, 45) * Decay(t, 30) + (t > 0.05f ? 0.8f * Sine(560, t) * Decay(t - 0.05f, 26) : 0f));

        // ---- Music. Four tones; each is played at other pitches. ----

        /// <summary>One slow swell at 220 Hz. Tones: 0 warm, 1 glass, 2 reed, 3 hollow.</summary>
        public static AudioClip PadNote(int tone)
        {
            const int rate = 22050;
            const float seconds = 9f;
            var data = new float[(int)(rate * seconds)];
            for (int i = 0; i < data.Length; i++)
            {
                double t = (double)i / rate;
                double envelope = Math.Sin(Math.PI * i / (data.Length - 1));
                float wave;
                switch (tone)
                {
                    case 1:
                        wave = 0.7f * Sine(220, t) + 0.45f * Sine(440.8, t) + 0.2f * Sine(661.5, t) * (0.6f + 0.4f * Sine(0.7, t))
                            + 0.1f * Sine(1104, t) * (0.5f + 0.5f * Sine(1.1, t));
                        break;
                    case 2:
                        wave = 0.7f * Sine(220, t) + 0.4f * Sine(440.3, t) + 0.3f * Sine(660.2, t) + 0.17f * Sine(880.7, t) + 0.1f * Sine(1100.4, t);
                        wave *= 0.9f + 0.1f * Sine(4.2, t);
                        break;
                    case 3:
                        wave = 0.8f * Sine(220, t) + 0.5f * Sine(110.2, t) + 0.28f * Sine(660.5, t) + 0.12f * Sine(1100.8, t);
                        break;
                    default:
                        wave = Sine(220, t) + 0.7f * Sine(220.6, t) + 0.35f * Sine(110.1, t)
                            + 0.16f * Sine(440.7, t) + 0.07f * Sine(661, t) * (0.6f + 0.4f * Sine(0.31, t));
                        break;
                }
                data[i] = (float)(envelope * envelope) * wave;
            }
            return ToClip("PadNote" + tone, data, 0.8f, rate);
        }

        /// <summary>A short plucked note at 220 Hz, in the same four tones.</summary>
        public static AudioClip Pluck(int tone) => Shot("Pluck" + tone, 1.3f, 0.7f, t =>
        {
            switch (tone)
            {
                case 1: return Sine(220, t) * Decay(t, 3.5f) + 0.5f * Sine(607, t) * Decay(t, 8) + 0.2f * Sine(1188, t) * Decay(t, 14);
                case 2: return (Sine(220, t) + 0.5f * Sine(440, t) + 0.35f * Sine(660, t) + 0.2f * Sine(880, t) * Decay(t, 6)) * Decay(t, 6);
                case 3: return (Sine(220, t) + 0.35f * Sine(660, t) * Decay(t, 8) + 0.2f * Sine(1100, t) * Decay(t, 14)) * Decay(t, 5);
                default: return Sine(220, t) * Decay(t, 4.5f) + 0.4f * Sine(440.5, t) * Decay(t, 7) + 0.12f * Sine(880, t) * Decay(t, 16);
            }
        });

        // ---- Building blocks ----

        static float Sine(double hertz, double t) => (float)Math.Sin(Tau * hertz * t);

        static float Decay(float t, float rate) => (float)Math.Exp(-t * rate);

        /// <summary>A sine falling from (end + extra) Hz to end Hz.</summary>
        static float Sweep(float t, double end, double extra, double fall) =>
            (float)Math.Sin(Tau * (end * t + extra / fall * (1.0 - Math.Exp(-fall * t))));

        static float Bell(float t, float start, double hertz)
        {
            float local = t - start;
            if (local <= 0f) return 0f;
            float attack = Math.Min(1f, local / 0.006f);
            return attack * (Sine(hertz, local) * Decay(local, 4f) + 0.3f * Sine(hertz * 2.76, local) * Decay(local, 11f));
        }

        static float Noise(System.Random random) => (float)(random.NextDouble() * 2.0 - 1.0);

        /// <summary>Band-limited noise whose end runs smoothly into its start.</summary>
        static float[] LoopNoise(float lowHertz, float highHertz, int seed)
        {
            int length = LoopSeconds * Rate, fade = Rate / 4;
            var random = new System.Random(seed);
            float smooth = 1f - (float)Math.Exp(-Tau * highHertz / Rate);
            float drift = 1f - (float)Math.Exp(-Tau * lowHertz / Rate);
            float first = 0f, second = 0f, slow = 0f;
            var raw = new float[length + fade];
            for (int i = 0; i < raw.Length; i++)
            {
                first += (Noise(random) - first) * smooth;
                second += (first - second) * smooth;
                slow += (second - slow) * drift;
                raw[i] = second - slow;
            }

            var data = new float[length];
            Array.Copy(raw, data, length);
            for (int i = 0; i < fade; i++)
            {
                float mix = (float)i / fade;
                data[i] = raw[i] * (float)Math.Sqrt(mix) + raw[length + i] * (float)Math.Sqrt(1f - mix);
            }
            // Even level, so mixing with tones does not depend on the band.
            Normalise(data, 1f);
            return data;
        }

        static AudioClip Shot(string name, float seconds, float peak, Func<float, float> wave)
        {
            var data = new float[(int)(seconds * Rate)];
            int fadeIn = Rate / 1000, fadeOut = Rate / 40;
            for (int i = 0; i < data.Length; i++)
            {
                float edge = Math.Min(1f, Math.Min((float)i / fadeIn, (float)(data.Length - 1 - i) / fadeOut));
                data[i] = wave((float)i / Rate) * edge;
            }
            return ToClip(name, data, peak, Rate);
        }

        static void Normalise(float[] data, float peak)
        {
            float highest = 0f;
            foreach (float sample in data) highest = Math.Max(highest, Math.Abs(sample));
            if (highest < 1e-6f) return;
            float gain = peak / highest;
            for (int i = 0; i < data.Length; i++) data[i] *= gain;
        }

        static AudioClip ToClip(string name, float[] data, float peak, int rate)
        {
            Normalise(data, peak);
            AudioClip clip = AudioClip.Create(name, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
