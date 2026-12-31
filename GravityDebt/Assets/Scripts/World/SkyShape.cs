using System.Collections.Generic;
using UnityEngine;

namespace GravityDebt.World
{
    /// <summary>
    /// The sky as one unlit mesh of radius 1 seen from its centre: a dome shaded from horizon to zenith, a sun,
    /// soft clouds and ranges of hills. Nothing writes depth, so triangles are listed far to near.
    /// </summary>
    sealed class SkyShape
    {
        const int Around = 24, Up = 10;
        public readonly List<Vector3> Points = new List<Vector3>();
        public readonly List<Color> Colours = new List<Color>();

        public static SkyShape Make(Biome biome)
        {
            var shape = new SkyShape();
            var theme = biome.Theme;
            float yaw = theme.SunYaw * Mathf.Deg2Rad, pitch = theme.SunPitch * Mathf.Deg2Rad;
            var toSun = new Vector3(-Mathf.Sin(yaw) * Mathf.Cos(pitch), Mathf.Sin(pitch), -Mathf.Cos(yaw) * Mathf.Cos(pitch));
            shape.Dome(theme, toSun);
            shape.Sun(theme, toSun);
            int clouds = Clouds(biome);
            if (clouds > 0) shape.Clouds(theme, toSun, clouds, new System.Random(LayoutPlanner.MixSeed(biome.Id.Length * 97 + biome.Id[0], 1, 0)));
            shape.Hills(biome, new System.Random(biome.Id.Length * 31 + biome.Id[0]));
            return shape;
        }

        public static int Clouds(Biome biome)
        {
            if (biome.Style == CourseStyle.Cavern || biome.Theme.Sky.grayscale < 0.2f) return 0;
            switch (biome.Weather)
            {
                case Weather.Rain: case Weather.Snow: return 20;
                case Weather.Sand: case Weather.Embers: case Weather.Ash: return 6;
                default: return 13;
            }
        }

        void Triangle(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
        {
            Points.Add(a); Points.Add(b); Points.Add(c);
            Colours.Add(ca); Colours.Add(cb); Colours.Add(cc);
        }

        void Dome(Theme theme, Vector3 toSun)
        {
            // From a little below eye level, where fog takes over, up to the top.
            Color At(Vector3 d)
            {
                float high = Mathf.Clamp01(d.y);
                Color c = Color.Lerp(theme.Horizon, theme.Sky, Mathf.Pow(Mathf.SmoothStep(0f, 1f, high * 1.35f), 0.75f));
                c = Color.Lerp(c, theme.Sky * 0.86f, Mathf.Clamp01(high * 1.6f - 0.8f));
                float glow = Mathf.Clamp01(Vector3.Dot(d, toSun));
                c = Color.Lerp(c, theme.Sun, Mathf.Pow(glow, 14f) * 0.4f);
                c.a = 1f;
                return c;
            }
            Vector3 P(int i, int j)
            {
                float a = i * Mathf.PI * 2f / Around, e = Mathf.Lerp(-0.5f, Mathf.PI * 0.5f, j / (float)Up);
                return new Vector3(Mathf.Sin(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Cos(a) * Mathf.Cos(e));
            }
            for (int j = 0; j < Up; j++)
                for (int i = 0; i < Around; i++)
                {
                    Vector3 a = P(i, j), b = P(i + 1, j), c = P(i + 1, j + 1), d = P(i, j + 1);
                    Triangle(a, d, c, At(a), At(d), At(c));
                    Triangle(a, c, b, At(a), At(c), At(b));
                }
        }

        void Sun(Theme theme, Vector3 toSun)
        {
            Vector3 x = Vector3.Cross(Vector3.up, toSun).normalized, y = Vector3.Cross(toSun, x);
            Color c = Color.Lerp(theme.Sun, Color.white, 0.55f);
            c.a = 1f;
            Color halo = theme.Sun, clear = theme.Sun;
            halo.a = 0.5f; clear.a = 0f;
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8f, b = (i + 1) * Mathf.PI / 8f;
                Triangle(toSun * 0.96f, (toSun + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * 0.24f) * 0.96f, (toSun + (x * Mathf.Cos(b) + y * Mathf.Sin(b)) * 0.24f) * 0.96f, halo, clear, clear);
            }
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8f, b = (i + 1) * Mathf.PI / 8f;
                const float r = 0.045f;
                Triangle(toSun * 0.95f, (toSun + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * r) * 0.95f, (toSun + (x * Mathf.Cos(b) + y * Mathf.Sin(b)) * r) * 0.95f, c, c, c);
            }
        }

        /// <summary>Banks of soft puffs: a cool underside first, warm lit tops over it, all fading out at the rim.</summary>
        void Clouds(Theme theme, Vector3 toSun, int count, System.Random rng)
        {
            float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();
            Color lit = Color.Lerp(theme.Sun, Color.white, 0.72f), shade = Color.Lerp(Color.Lerp(theme.Horizon, theme.Sky, 0.45f), Color.white, 0.22f);
            for (int n = 0; n < count; n++)
            {
                float around = (n + R(-0.35f, 0.35f)) / count * Mathf.PI * 2f, low = R(0f, 1f), up = Mathf.Lerp(0.1f, 0.62f, low * low), size = R(0.05f, 0.105f) * Mathf.Lerp(0.8f, 1.35f, low);
                var centre = new Vector3(Mathf.Sin(around) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Cos(around) * Mathf.Cos(up));
                Vector3 right = Vector3.Cross(Vector3.up, centre).normalized, rise = Vector3.Cross(centre, right).normalized;
                int puffs = 5 + rng.Next(5);
                var parts = new List<(float x, float y, float r)>();
                for (int p = 0; p < puffs; p++)
                {
                    float k = (p + 0.5f) / puffs * 2f - 1f, r = size * (1.05f - 0.62f * k * k) * R(0.75f, 1.1f);
                    parts.Add((k * size * (1.1f + puffs * 0.2f), r * R(0.3f, 0.55f), r));
                }
                float lean = Mathf.Sign(Vector3.Dot(toSun, right)) * 0.16f;
                foreach (var (x, y, r) in parts) Puff(centre, right, rise, x, y - r * 0.2f, r * 1.12f, 0.62f, shade, 0.8f, rng);
                foreach (var (x, y, r) in parts) Puff(centre, right, rise, x + r * lean, y + r * 0.14f, r * 0.92f, 0.72f, Color.Lerp(shade, lit, 0.62f), 0.85f, rng);
                foreach (var (x, y, r) in parts) Puff(centre, right, rise, x + r * lean * 1.8f, y + r * 0.32f, r * 0.62f, 0.7f, lit, 0.9f, rng);
            }
        }

        /// <summary>A disc on the sky: solid in the middle, clear at a slightly uneven rim, flattened underneath.</summary>
        void Puff(Vector3 centre, Vector3 right, Vector3 rise, float x, float y, float radius, float squash, Color colour, float alpha, System.Random rng)
        {
            const int sides = 11;
            Vector3 P(float a, float r)
            {
                float v = Mathf.Cos(a) * r; if (v < 0f) v *= 0.45f;
                return centre + right * (x + Mathf.Sin(a) * r) + rise * (y + v * squash);
            }
            Color full = colour, none = colour;
            full.a = alpha; none.a = 0f;
            var edge = new float[sides + 1];
            for (int i = 0; i < sides; i++) edge[i] = radius * (0.92f + 0.16f * (float)rng.NextDouble());
            edge[sides] = edge[0];
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides, b = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 m = P(0f, 0f), p = P(a, edge[i] * 0.72f), q = P(b, edge[i + 1] * 0.72f), u = P(a, edge[i]), w = P(b, edge[i + 1]);
                Triangle(m, p, q, full, full, full);
                Triangle(p, u, w, full, none, none);
                Triangle(p, w, q, full, none, full);
            }
        }

        /// <summary>Ranges of hills behind everything, paler the further off they are.</summary>
        void Hills(Biome biome, System.Random rng)
        {
            var theme = biome.Theme;
            var form = Kits.Of(biome).Form;
            if (form == LandForm.Sky || form == LandForm.Cave || biome.Style == CourseStyle.Megacity) return;
            float tall = form == LandForm.Steep || form == LandForm.Cliffs ? 1.7f : form == LandForm.Sea || form == LandForm.Flat || form == LandForm.Fen ? 0.6f : 1f;
            Color far = Color.Lerp(theme.Horizon, theme.Sky, 0.55f), near = Color.Lerp(Kits.Of(biome).Verge, theme.Sky, 0.35f);
            for (int range = 0; range < 3; range++)
            {
                Color top = Color.Lerp(far, near, range * 0.36f), foot = Color.Lerp(top, theme.Horizon, 0.6f);
                top.a = foot.a = 1f;
                const int n = 72;
                float shift = (float)rng.NextDouble() * 100f, high = (0.13f - range * 0.032f) * tall;
                float Up(int i)
                {
                    float a = (i % n) * Mathf.PI * 2f / n;
                    float w = Mathf.PerlinNoise(Mathf.Sin(a) * 2.1f + shift, Mathf.Cos(a) * 2.1f + 7f) * 0.7f + Mathf.PerlinNoise(Mathf.Sin(a) * 7f + shift, Mathf.Cos(a) * 7f) * 0.3f;
                    return high * Mathf.Lerp(0.25f, 1.25f, w) - 0.004f;
                }
                Vector3 P(int i, float up) { float a = i * Mathf.PI * 2f / n; return new Vector3(Mathf.Sin(a), up, Mathf.Cos(a)) * 0.95f; }
                for (int i = 0; i < n; i++)
                {
                    float light = 0.985f + 0.03f * (float)rng.NextDouble();
                    Color t = top * light, f = foot; t.a = 1f;
                    Triangle(P(i, -0.12f), P(i, Up(i)), P(i + 1, Up(i + 1)), f, t, t);
                    Triangle(P(i, -0.12f), P(i + 1, Up(i + 1)), P(i + 1, -0.12f), f, t, f);
                }
            }
        }

        public Mesh ToMesh()
        {
            var index = new int[Points.Count];
            for (int i = 0; i < index.Length; i++) index[i] = i;
            // Vertex colours reach the shader as they are, so a linear project needs them converted here.
            var colours = Colours;
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) colours = Colours.ConvertAll(c => c.linear);
            var mesh = new Mesh { name = "Sky" };
            mesh.SetVertices(Points);
            mesh.SetColors(colours);
            mesh.SetTriangles(index, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
