using System;
using System.Collections.Generic;
using UnityEngine;

namespace GravityDebt.World
{
    /// <summary>A colour on the prop texture. Each one has a few tints, picked facet by facet.</summary>
    internal enum Swatch { Ground, Soil, Stone, Dark, Wood, Plank, Leaf, Bloom, Roof, Accent, Pale, Glow, Water, Metal, Far, FarCap,
        Rock, Needle, Thatch, Plaster, Trim, Grass, Dirt, Bark, Hedge, Petal, Paving }

    internal enum MotionKind { Sway, Bob, Spin, Traffic }

    /// <summary>A part that moves on its own, in district space. Its mesh is built around the pivot.</summary>
    internal sealed class MovingPart
    {
        public MotionKind Kind;
        public Vector3 Pivot, Axis;
        public float Speed, Amount;
        public PropBuilder Mesh;
    }

    /// <summary>
    /// Hard-faceted shapes on top of MeshBuilder. Every facet has its own corners and tint, so nothing shades smooth.
    /// Recipes draw in metres around a local origin, y up, front towards +Z.
    /// </summary>
    internal sealed class PropBuilder
    {
        public const int Swatches = 27, Tints = 6;
        /// <summary>Patterns in a mesh count from here, see Facet.shader.</summary>
        public const float FirstPattern = 100f;
        const float Tiny = 1e-9f;

        readonly MeshBuilder mesh = new MeshBuilder();
        /// <summary>Swatch and tint of each triangle, in the order MeshBuilder keeps them.</summary>
        readonly List<byte> facets = new List<byte>();
        Vector3 origin;
        float cos = 1f, sin, size = 1f;

        public System.Random Rng;
        /// <summary>Where moving parts go. When null or full they are drawn fixed in place instead.</summary>
        public List<MovingPart> Movers;
        public int MoverLimit;
        public int Triangles { get; private set; }
        public bool IsEmpty => facets.Count == 0;
        public MeshBuilder Source => mesh;

        public PropBuilder(System.Random rng) { Rng = rng; }

        public float R(float a, float b) => a + (b - a) * (float)Rng.NextDouble();
        public bool Chance(float p) => Rng.NextDouble() < p;

        // ---- placement ----

        /// <summary>Draws a part moved, turned (degrees) and scaled within the current one.</summary>
        public void At(float x, float y, float z, float yaw, float scale, Action draw)
        {
            var (o, c, s, k) = (origin, cos, sin, size);
            origin = World(new Vector3(x, y, z));
            float a = yaw * Mathf.Deg2Rad, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            (cos, sin) = (c * ca - s * sa, s * ca + c * sa);
            size = k * scale;
            draw();
            (origin, cos, sin, size) = (o, c, s, k);
        }

        public void Moving(MotionKind kind, Vector3 pivot, float speed, float amount, Action<PropBuilder> draw)
        {
            if (Movers == null || Movers.Count >= MoverLimit)
            {
                At(pivot.x, pivot.y, pivot.z, 0f, 1f, () => draw(this));
                return;
            }
            var part = new PropBuilder(Rng) { cos = cos, sin = sin, size = size };
            draw(part);
            Triangles += part.Triangles;
            Movers.Add(new MovingPart
            {
                Kind = kind, Pivot = World(pivot), Axis = Turn(Vector3.forward), Speed = speed, Amount = amount * size, Mesh = part
            });
        }

        Vector3 Turn(Vector3 v) => new Vector3(v.x * cos + v.z * sin, v.y, v.z * cos - v.x * sin);
        Vector3 World(Vector3 p) => origin + Turn(p) * size;

        // ---- facets ----

        /// <summary>One flat facet that looks away from a point behind it.</summary>
        public void Face(Swatch s, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 behind)
        {
            a = World(a); b = World(b); c = World(c); d = World(d);
            Vector3 n1 = Vector3.Cross(b - a, c - a), n2 = Vector3.Cross(c - a, d - a);
            if ((n1 + n2).sqrMagnitude < Tiny) return;
            mesh.Quad(a, b, c, d, (a + b + c + d) * 0.25f - World(behind));
            // A facet can be one triangle or two; both halves share its colour.
            byte colour = (byte)((int)s * Tints + Rng.Next(Tints));
            for (int added = mesh.Triangles.Count / 3 - facets.Count; added > 0; added--) { facets.Add(colour); Triangles++; }
        }

        public void Tri(Swatch s, Vector3 a, Vector3 b, Vector3 c, Vector3 behind) => Face(s, a, b, c, c, behind);

        /// <summary>A thin leaf or cloth seen from both sides.</summary>
        public void Sheet(Swatch s, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Vector3 n = Vector3.Cross(c - a, d - b), middle = (a + b + c + d) * 0.25f;
            if (n.sqrMagnitude < Tiny) return;
            n.Normalize();
            Face(s, a, b, c, d, middle - n);
            Face(s, a, b, c, d, middle + n);
        }

        // ---- solids ----

        /// <summary>Upright trunk, cone or drum. r1 of 0 makes a point; the top may lean away.</summary>
        public void Post(Swatch s, float x, float y, float z, float r0, float r1, float h, int sides = 6,
            float leanX = 0f, float leanZ = 0f, Swatch? cap = null)
        {
            Vector3 low = new Vector3(x, y, z), high = new Vector3(x + leanX, y + h, z + leanZ), inside = (low + high) * 0.5f;
            float spin = R(0f, 6.28f);
            for (int i = 0; i < sides; i++)
            {
                Vector3 p = Round(i, sides, spin), q = Round(i + 1, sides, spin);
                Face(s, low + p * r0, low + q * r0, high + q * r1, high + p * r1, inside);
                if (r1 > 0.02f) Tri(cap ?? s, high, high + p * r1, high + q * r1, inside);
            }
        }

        static Vector3 Round(int i, int sides, float spin)
        {
            float a = spin + i % sides * Mathf.PI * 2f / sides;
            return new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
        }

        /// <summary>Crooked lump: two uneven rings between a top and a bottom point.</summary>
        public void Blob(Swatch s, float x, float y, float z, float rx, float ry, float rz, int sides = 6, float rough = 0.18f)
        {
            var centre = new Vector3(x, y, z);
            var low = new Vector3[sides]; var high = new Vector3[sides];
            float spin = R(0f, 6.28f);
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = Round(i, sides, spin), b = Round(i, sides, spin + Mathf.PI / sides);
                float g = 1f - rough * R(0f, 1f), f = 1f - rough * R(0f, 1f);
                low[i] = centre + new Vector3(a.x * rx * g, -ry * R(0.3f, 0.45f), a.z * rz * g);
                high[i] = centre + new Vector3(b.x * rx * 0.82f * f, ry * R(0.35f, 0.55f), b.z * rz * 0.82f * f);
            }
            Vector3 top = centre + Vector3.up * ry, bottom = centre + Vector3.down * ry;
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                Tri(s, low[i], low[j], high[i], centre);
                Tri(s, low[j], high[j], high[i], centre);
                Tri(s, high[i], high[j], top, centre);
                Tri(s, low[i], low[j], bottom, centre);
            }
        }

        /// <summary>Block standing on y, its top scaled by taper and pushed sideways by lean.</summary>
        public void Box(Swatch s, float x, float y, float z, float w, float h, float d, float taper = 1f,
            float leanX = 0f, float leanZ = 0f, Swatch? top = null)
        {
            float a = w * 0.5f, b = d * 0.5f;
            Vector3 L(float sx, float sz) => new Vector3(x + sx * a, y, z + sz * b);
            Vector3 H(float sx, float sz) => new Vector3(x + leanX + sx * a * taper, y + h, z + leanZ + sz * b * taper);
            var inside = new Vector3(x + leanX * 0.5f, y + h * 0.5f, z + leanZ * 0.5f);
            Face(s, L(-1, -1), L(1, -1), H(1, -1), H(-1, -1), inside);
            Face(s, L(-1, 1), L(1, 1), H(1, 1), H(-1, 1), inside);
            Face(s, L(-1, -1), L(-1, 1), H(-1, 1), H(-1, -1), inside);
            Face(s, L(1, -1), L(1, 1), H(1, 1), H(1, -1), inside);
            Face(top ?? s, H(-1, -1), H(1, -1), H(1, 1), H(-1, 1), inside);
            if (y > 0.05f) Face(s, L(-1, -1), L(1, -1), L(1, 1), L(-1, 1), inside);
        }

        /// <summary>Pitched roof with its ridge along Z, sagging a little, over plain gable ends.</summary>
        public void Gable(Swatch roof, Swatch wall, float x, float y, float z, float w, float h, float d, float over = 0.35f)
        {
            float a = w * 0.5f, b = d * 0.5f, drop = over * h / a, sag = h * R(0.02f, 0.1f);
            Vector3 P(float px, float py, float pz) => new Vector3(x + px, y + py, z + pz);
            Vector3 f = P(0f, h, b + over), m = P(0f, h - sag, 0f), k = P(0f, h, -b - over), inside = P(0f, 0f, 0f);
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 ef = P(side * (a + over), -drop, b + over), em = P(side * (a + over), -drop, 0f), ek = P(side * (a + over), -drop, -b - over);
                Face(roof, f, m, em, ef, inside);
                Face(roof, m, k, ek, em, inside);
                Vector3 under = P(0f, h * 3f, 0f);
                Face(Swatch.Dark, f + Vector3.down * 0.06f, k + Vector3.down * 0.06f, ek, ef, under);
                Tri(wall, P(-a, 0f, side * b), P(a, 0f, side * b), P(0f, h - 0.08f, side * b), inside);
            }
        }

        /// <summary>Three-sided blade for grass, thorns and shards.</summary>
        public void Spike(Swatch s, float x, float y, float z, float r, float h, float leanX = 0f, float leanZ = 0f)
            => Post(s, x, y, z, r, 0f, h, 3, leanX, leanZ);

        /// <summary>Beam or limb between two points.</summary>
        public void Bar(Swatch s, Vector3 a, Vector3 b, float ra, float rb = -1f, int sides = 4)
        {
            if (rb < 0f) rb = ra;
            Vector3 along = b - a;
            if (along.sqrMagnitude < Tiny) return;
            along.Normalize();
            Vector3 u = Vector3.Cross(Mathf.Abs(along.y) > 0.9f ? Vector3.right : Vector3.up, along).normalized;
            Vector3 v = Vector3.Cross(along, u), inside = (a + b) * 0.5f;
            Vector3 Rim(int i)
            {
                float t = (i % sides + 0.5f) * Mathf.PI * 2f / sides;
                return u * Mathf.Cos(t) + v * Mathf.Sin(t);
            }
            for (int i = 0; i < sides; i++)
            {
                Vector3 p = Rim(i), q = Rim(i + 1);
                Face(s, a + p * ra, a + q * ra, b + q * rb, b + p * rb, inside);
                if (rb > 0.02f) Tri(s, b, b + p * rb, b + q * rb, inside);
                if (ra > 0.02f) Tri(s, a, a + p * ra, a + q * ra, inside);
            }
        }

        public void Bar(Swatch s, float ax, float ay, float az, float bx, float by, float bz, float ra, float rb = -1f, int sides = 4)
            => Bar(s, new Vector3(ax, ay, az), new Vector3(bx, by, bz), ra, rb, sides);

        /// <summary>Upright hoop facing Z, or part of one. Angles in degrees from +X, anticlockwise.</summary>
        public void Hoop(Swatch s, float x, float y, float z, float radius, float thick, int parts, float from = 0f, float to = 360f)
        {
            Vector3 P(int i)
            {
                float a = Mathf.Lerp(from, to, i / (float)parts) * Mathf.Deg2Rad;
                return new Vector3(x + Mathf.Cos(a) * radius, y + Mathf.Sin(a) * radius, z);
            }
            for (int i = 0; i < parts; i++) Bar(s, P(i), P(i + 1), thick);
        }

        /// <summary>Flat many-sided plate, for pools and lily pads.</summary>
        public void Plate(Swatch s, float x, float y, float z, float r, int sides = 7)
        {
            Vector3 c = new Vector3(x, y, z), under = c + Vector3.down;
            float spin = R(0f, 6.28f);
            for (int i = 0; i < sides; i++) Tri(s, c, c + Round(i, sides, spin) * r, c + Round(i + 1, sides, spin) * r, under);
        }

        /// <summary>Floating plot of land: uneven top, crumbling sides, a point below.</summary>
        public void Islet(float r, float depth)
        {
            const int n = 8;
            var rim = new Vector3[n]; var waist = new Vector3[n];
            float spin = R(0f, 6.28f);
            for (int i = 0; i < n; i++)
            {
                Vector3 d = Round(i, n, spin);
                rim[i] = d * r * R(0.86f, 1f);
                waist[i] = d * r * R(0.5f, 0.75f) + Vector3.down * depth * R(0.3f, 0.5f);
            }
            Vector3 tip = new Vector3(r * R(-0.2f, 0.2f), -depth, r * R(-0.2f, 0.2f)), inside = Vector3.down * depth * 0.4f;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Tri(Swatch.Ground, Vector3.zero, rim[i], rim[j], inside);
                Tri(Swatch.Soil, rim[i], rim[j], waist[i], inside);
                Tri(Swatch.Soil, rim[j], waist[j], waist[i], inside);
                Tri(Swatch.Dark, waist[i], waist[j], tip, inside);
            }
        }

        // ---- output ----

        /// <summary>
        /// Colours and patterns of every corner, in mesh order. Moving parts go without a pattern: it is worked out from
        /// world position and would swim over them.
        /// </summary>
        void Paint(Biome biome, List<Vector2> colours, List<Vector2> patterns)
        {
            foreach (byte f in facets)
            {
                var at = new Vector2((f / Tints + 0.5f) / Swatches, (f % Tints + 0.5f) / Tints);
                Vector2 pattern = biome == null ? Vector2.zero : BiomeCatalog.PatternOf(biome, (Swatch)(f / Tints));
                pattern.x += FirstPattern;
                for (int i = 0; i < 3; i++) { colours.Add(at); patterns?.Add(pattern); }
            }
        }

        public Stamp ToStamp(Biome biome)
        {
            var index = mesh.Triangles;
            int n = index.Count;
            var stamp = new Stamp { Points = new Vector3[n], Normals = new Vector3[n] };
            for (int i = 0; i < n; i += 3)
            {
                Vector3 a = mesh.Points[index[i]], b = mesh.Points[index[i + 1]], c = mesh.Points[index[i + 2]], normal = Vector3.Cross(b - a, c - a).normalized;
                stamp.Points[i] = a; stamp.Points[i + 1] = b; stamp.Points[i + 2] = c;
                stamp.Normals[i] = stamp.Normals[i + 1] = stamp.Normals[i + 2] = normal;
            }
            var colours = new List<Vector2>(n); var patterns = new List<Vector2>(n);
            Paint(biome, colours, patterns);
            stamp.Colours = colours.ToArray(); stamp.Patterns = patterns.ToArray();
            return stamp;
        }

        public Mesh ToMesh(string name, Biome patterned = null)
        {
            var result = mesh.ToMesh(name);
            var uv = new List<Vector2>(facets.Count * 3);
            var kinds = patterned != null ? new List<Vector2>(facets.Count * 3) : null;
            Paint(patterned, uv, kinds);
            // MeshBuilder gives each triangle its own three corners; the test fails if that ever changes.
            if (uv.Count == result.vertexCount) { result.SetUVs(0, uv); if (kinds != null) result.SetUVs(1, kinds); }
            else Debug.LogError(name + ": MeshBuilder no longer gives three corners per triangle, so props lose their colours");
            return result;
        }
    }
}
