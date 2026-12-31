using System.Collections.Generic;
using UnityEngine;

namespace GravityDebt.World
{
    /// <summary>
    /// The sky as one unlit mesh of radius 1 seen from its centre: a dome shaded from horizon to zenith, a sun, and
    /// faceted clouds. Nothing writes depth, so triangles are listed far to near and only those facing the centre.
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
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f, b = (i + 1) * Mathf.PI / 4f;
                const float r = 0.045f;
                Triangle(toSun * 0.95f, (toSun + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * r) * 0.95f, (toSun + (x * Mathf.Cos(b) + y * Mathf.Sin(b)) * r) * 0.95f, c, c, c);
            }
        }

        void Clouds(Theme theme, Vector3 toSun, int count, System.Random rng)
        {
            float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();
            Color lit = Color.Lerp(theme.Sun, Color.white, 0.6f), shade = Color.Lerp(theme.Horizon, theme.Sky, 0.35f);
            for (int n = 0; n < count; n++)
            {
                float around = (n + R(-0.3f, 0.3f)) / count * Mathf.PI * 2f, up = R(0.13f, 0.62f), size = R(0.05f, 0.1f);
                var centre = new Vector3(Mathf.Sin(around) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Cos(around) * Mathf.Cos(up)) * 0.9f;
                Vector3 right = Vector3.Cross(Vector3.up, centre).normalized;
                int puffs = 3 + rng.Next(3);
                var parts = new List<(Vector3 at, float r)>();
                for (int p = 0; p < puffs; p++)
                {
                    float k = p - (puffs - 1) * 0.5f;
                    parts.Add((centre + right * (k * size * 1.05f) + Vector3.up * size * R(-0.05f, 0.25f) + centre.normalized * R(-0.02f, 0.02f), size * R(0.6f, 1f) * (1f - Mathf.Abs(k) * 0.16f)));
                }
                parts.Sort((a, b) => b.at.sqrMagnitude.CompareTo(a.at.sqrMagnitude));
                foreach (var part in parts) Puff(part.at, part.r, toSun, lit, shade, rng);
            }
        }

        /// <summary>A squashed lump with a flat underside: a six-sided belt, a smaller one above, and a cap.</summary>
        void Puff(Vector3 at, float radius, Vector3 toSun, Color lit, Color shade, System.Random rng)
        {
            var rings = new Vector3[3, 6];
            float[] height = { -0.28f, 0.12f, 0.5f }, reach = { 0.8f, 1f, 0.62f };
            for (int r = 0; r < 3; r++)
                for (int i = 0; i < 6; i++)
                {
                    float a = (i + r * 0.5f) * Mathf.PI / 3f, k = reach[r] * (0.88f + 0.24f * (float)rng.NextDouble());
                    rings[r, i] = at + new Vector3(Mathf.Sin(a) * k, height[r], Mathf.Cos(a) * k) * radius;
                }
            void Face(Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 mid = (a + b + c) / 3f, normal = Vector3.Cross(b - a, c - a).normalized;
                if (Vector3.Dot(normal, mid - at) < 0f) normal = -normal;
                if (Vector3.Dot(normal, mid) > 0f) return;      // turned away from the viewer
                float light = Mathf.Clamp01(0.45f + 0.35f * Vector3.Dot(normal, toSun) + 0.3f * normal.y);
                Color colour = Color.Lerp(shade, lit, light);
                colour.a = 1f;
                Triangle(a, b, c, colour, colour, colour);
            }
            Vector3 top = at + Vector3.up * radius * 0.68f, bottom = at + Vector3.up * radius * -0.32f;
            for (int i = 0; i < 6; i++)
            {
                int j = (i + 1) % 6;
                Face(bottom, rings[0, i], rings[0, j]);
                for (int r = 0; r < 2; r++)
                {
                    Face(rings[r, i], rings[r, j], rings[r + 1, i]);
                    Face(rings[r, j], rings[r + 1, i], rings[r + 1, j]);
                }
                Face(top, rings[2, i], rings[2, j]);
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
