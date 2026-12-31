using System;
using System.Collections.Generic;
using UnityEngine;

namespace GravityDebt.Hazards
{
    /// <summary>
    /// Builds one hard-edged mesh from few-sided parts. Every facet has its own normal and a slightly different shade.
    /// Submesh 0 is matte, 1 glows.
    /// </summary>
    public sealed class Sculpt
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int>[] triangles = { new List<int>(), new List<int>() };
        readonly Matrix4x4 whole;
        HazardRandom shade;

        Sculpt(string key, Matrix4x4 whole) { this.whole = whole; shade = new HazardRandom(HazardRandom.Hash(key)); }

        /// <summary>A new object showing the mesh kept under key, sculpting it the first time.</summary>
        public static Transform Make(string key, Transform parent, Material matte, Action<Sculpt> shape)
        {
            if (!HazardArt.TryMesh(key, out var mesh))
            {
                var sculpt = new Sculpt(key, Matrix4x4.identity);
                shape(sculpt);
                mesh = sculpt.ToMesh(key);
                HazardArt.Keep(key, mesh);
            }
            var go = new GameObject(key);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var look = go.AddComponent<MeshRenderer>();
            look.sharedMaterials = new[] { matte, HazardArt.Glow };
            return go.transform;
        }

        /// <summary>Box of this full size.</summary>
        public Sculpt Box(Ink ink, Vector3 at, Vector3 size, Vector3 euler = default, float topScale = 1f)
        {
            const float r = 0.70711f;
            float wide = Mathf.Max(size.x, size.z), cut = 0.16f * Mathf.Min(wide, Mathf.Min(size.y, Mathf.Min(size.x, size.z) * 1.6f));
            if (HazardArt.Glows(ink) || cut < 0.012f)
                return Lathe(ink, 4, at, size, euler, 45f, new Vector2(r, -0.5f), new Vector2(r * topScale, 0.5f));
            // Chamfered top and bottom edges catch the light.
            float x = 1f - 2f * cut / wide, y = 0.5f - cut / size.y;
            return Lathe(ink, 4, at, size, euler, 45f, new Vector2(r * x, -0.5f), new Vector2(r, -y),
                new Vector2(r * topScale, y), new Vector2(r * topScale * x, 0.5f));
        }

        /// <summary>Upright prism: radius at the base and top, and height, centred on at.</summary>
        public Sculpt Prism(Ink ink, int sides, Vector3 at, float baseRadius, float topRadius, float height, Vector3 euler = default) =>
            HazardArt.Glows(ink) || Mathf.Min(baseRadius, topRadius) < 0.1f || height < 0.08f
                ? Lathe(ink, sides, at, Vector3.one, euler, 0f, new Vector2(baseRadius, -height * 0.5f), new Vector2(topRadius, height * 0.5f))
                : Drum(ink, sides, at, baseRadius, topRadius, height, euler);

        Sculpt Drum(Ink ink, int sides, Vector3 at, float low, float high, float height, Vector3 euler)
        {
            float cut = Mathf.Min(0.16f * Mathf.Min(low, high), 0.22f * height), half = height * 0.5f;
            return Lathe(ink, sides, at, Vector3.one, euler, 0f, new Vector2(low - cut, -half), new Vector2(low, cut - half),
                new Vector2(high, half - cut), new Vector2(high - cut, half));
        }

        /// <summary>Faceted lump, the stand-in for a sphere.</summary>
        public Sculpt Lump(Ink ink, int sides, Vector3 at, Vector3 radii, Vector3 euler = default) =>
            Lathe(ink, sides, at, radii, euler, 0f, new Vector2(0.55f, -0.95f), new Vector2(1f, -0.35f), new Vector2(1f, 0.35f),
                new Vector2(0.55f, 0.95f));

        public Sculpt Gem(Ink ink, int sides, Vector3 at, Vector3 radii, Vector3 euler = default) =>
            Lathe(ink, sides, at, radii, euler, 0f, new Vector2(0f, -1f), new Vector2(1f, 0f), new Vector2(0f, 1f));

        /// <summary>Convex shape turned round the y axis from (radius, height) points, bottom first.</summary>
        public Sculpt Lathe(Ink ink, int sides, Vector3 at, Vector3 scale, Vector3 euler, float startAngle, params Vector2[] profile)
        {
            var place = whole * Matrix4x4.TRS(at, Quaternion.Euler(euler), scale);
            Vector3 middle = new Vector3(0f, (profile[0].y + profile[profile.Length - 1].y) * 0.5f, 0f);
            Vector3 centre = place.MultiplyPoint3x4(middle);
            Vector3 Point(Vector2 p, int i)
            {
                float a = (startAngle + 360f * i / sides) * Mathf.Deg2Rad;
                return place.MultiplyPoint3x4(new Vector3(Mathf.Sin(a) * p.x, p.y, Mathf.Cos(a) * p.x));
            }
            for (int r = 1; r < profile.Length; r++)
                for (int i = 0; i < sides; i++)
                    Quad(ink, Point(profile[r - 1], i), Point(profile[r - 1], i + 1), Point(profile[r], i + 1), Point(profile[r], i), centre);
            Cap(profile[0]);
            Cap(profile[profile.Length - 1]);
            return this;

            void Cap(Vector2 p)
            {
                if (p.x < 1e-4f) return;
                int s = NextShade();
                Vector3 hub = place.MultiplyPoint3x4(new Vector3(0f, p.y, 0f));
                for (int i = 0; i < sides; i++)
                    Triangle(ink, hub, Point(p, i), Point(p, i + 1), centre, s, new Vector2(0.5f, 0.6f), Vector2.zero, Vector2.right);
            }
        }

        /// <summary>Standing hoop in the xy plane, or lying in xz when flat. From and to in turns.</summary>
        public Sculpt Hoop(Ink ink, Vector3 at, float radius, float thick, int segments, bool flat = false, float from = 0f, float to = 1f)
        {
            const int sides = 4;
            Vector3 Round(float turn, float r, float off)
            {
                float a = turn * Mathf.PI * 2f, x = Mathf.Sin(a) * r, y = Mathf.Cos(a) * r;
                return whole.MultiplyPoint3x4(at + (flat ? new Vector3(x, off, y) : new Vector3(x, y, off)));
            }
            Vector3 Skin(float turn, int side)
            {
                float a = side * Mathf.PI * 2f / sides;
                return Round(turn, radius + Mathf.Cos(a) * thick, Mathf.Sin(a) * thick);
            }
            for (int i = 0; i < segments; i++)
            {
                float t0 = Mathf.Lerp(from, to, i / (float)segments), t1 = Mathf.Lerp(from, to, (i + 1f) / segments);
                Vector3 core = Round((t0 + t1) * 0.5f, radius, 0f);
                for (int s = 0; s < sides; s++) Quad(ink, Skin(t0, s), Skin(t1, s), Skin(t1, s + 1), Skin(t0, s + 1), core);
            }
            return this;
        }

        /// <summary>Flat arrow head on the ground pointing along +z.</summary>
        public Sculpt Chevron(Ink ink, Vector3 at, float halfWidth, float depth, float thick = 0.1f)
        {
            float length = Mathf.Sqrt(halfWidth * halfWidth + depth * depth), yaw = Mathf.Atan2(depth, halfWidth) * Mathf.Rad2Deg;
            for (int side = -1; side <= 1; side += 2)
                Box(ink, at + new Vector3(side * halfWidth * 0.5f, 0f, 0f), new Vector3(length, thick, depth * 0.55f), new Vector3(0f, side * yaw, 0f));
            return this;
        }

        int NextShade() => shade.Index(HazardArt.Shades);

        void Quad(Ink ink, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside)
        {
            int s = NextShade();
            float across = ((b - a).magnitude + (c - d).magnitude) * 0.5f, up = ((d - a).magnitude + (c - b).magnitude) * 0.5f;
            Vector2 ua = Vector2.zero, ub = Vector2.right, uc = Vector2.one, ud = Vector2.up;
            if (ink == Ink.Timber && up > across) (ub, ud) = (ud, ub);                          // grain runs the long way
            else if (up < 0.3f * across && up < 0.1f) ua.y = ub.y = 0.94f;                      // a chamfer is all bright rim
            Triangle(ink, a, b, c, inside, s, ua, ub, uc);
            Triangle(ink, a, c, d, inside, s, ua, uc, ud);
        }

        void Triangle(Ink ink, Vector3 a, Vector3 b, Vector3 c, Vector3 inside, int tone, Vector2 ua, Vector2 ub, Vector2 uc)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f) return;
            if (Vector3.Dot(n, (a + b + c) / 3f - inside) < 0f) { (b, c) = (c, b); (ub, uc) = (uc, ub); n = -n; }
            n = n.normalized;
            var list = triangles[HazardArt.Glows(ink) ? 1 : 0];
            Add(a, ua);
            Add(b, ub);
            Add(c, uc);

            void Add(Vector3 v, Vector2 uv)
            {
                list.Add(vertices.Count);
                vertices.Add(v);
                normals.Add(n);
                uvs.Add(HazardArt.Uv(ink, tone, uv.x, uv.y));
            }
        }

        Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave, subMeshCount = 2 };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles[0], 0);
            mesh.SetTriangles(triangles[1], 1);
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    /// <summary>A part that moves by itself: turns steadily, or swings when Sweep is set.</summary>
    public struct MovingPart
    {
        public Transform Part;
        public Vector3 Axis;
        public float Speed, Sweep, Phase;
        public Quaternion Rest;

        public void Pose(float time)
        {
            float angle = Sweep > 0f ? Mathf.Sin(time * Speed + Phase) * Sweep : time * Speed + Phase;
            Part.localRotation = Rest * Quaternion.AngleAxis(angle, Axis);
        }
    }
}
