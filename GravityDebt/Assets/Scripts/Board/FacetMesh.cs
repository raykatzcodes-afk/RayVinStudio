using System.Collections.Generic;
using UnityEngine;

namespace GravityDebt.Board
{
    /// <summary>One cross-section of a loft: where it is and how far it reaches along x and z.</summary>
    public readonly struct Ring
    {
        public readonly Vector3 Center;
        public readonly float X, Z;
        public Ring(float y, float x, float z, float offsetX = 0f, float offsetZ = 0f)
        { Center = new Vector3(offsetX, y, offsetZ); X = x; Z = z; }
    }

    /// <summary>
    /// Builds chunky meshes with hard edges. No vertex is shared between facets, and each facet picks one of a few
    /// near-white shades through its UV, so any lit shader shows small colour differences.
    /// </summary>
    public sealed class FacetMesh
    {
        const int Shades = 8;

        readonly List<Vector3> points = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> triangles = new List<int>();
        uint random;

        public FacetMesh(int seed) { random = (uint)seed * 2654435761u + 1u; }

        public int TriangleCount => triangles.Count / 3;

        Vector2 NextShade()
        {
            random ^= random << 13;
            random ^= random >> 17;
            random ^= random << 5;
            return new Vector2((random % Shades + 0.5f) / Shades, 0.5f);
        }

        /// <summary>Corners clockwise as seen from outside.</summary>
        public FacetMesh Triangle(Vector3 a, Vector3 b, Vector3 c) => Triangle(a, b, c, NextShade());

        FacetMesh Triangle(Vector3 a, Vector3 b, Vector3 c, Vector2 shade)
        {
            if (Vector3.Cross(b - a, c - a).sqrMagnitude < 1e-14f) return this;
            int first = points.Count;
            points.Add(a); points.Add(b); points.Add(c);
            uvs.Add(shade); uvs.Add(shade); uvs.Add(shade);
            triangles.Add(first); triangles.Add(first + 1); triangles.Add(first + 2);
            return this;
        }

        public FacetMesh Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Vector2 shade = NextShade();
            return Triangle(a, b, c, shade).Triangle(a, c, d, shade);
        }

        /// <summary>A closed tube through the rings, bottom first. Turn is in degrees.</summary>
        public FacetMesh Loft(int sides, float turn, params Ring[] rings)
        {
            Vector3 Corner(Ring r, int i)
            {
                float a = (turn + 360f * i / sides) * Mathf.Deg2Rad;
                return r.Center + new Vector3(Mathf.Cos(a) * r.X, 0f, Mathf.Sin(a) * r.Z);
            }
            for (int i = 0; i < sides; i++)
            {
                for (int k = 1; k < rings.Length; k++)
                    Quad(Corner(rings[k - 1], i), Corner(rings[k], i), Corner(rings[k], i + 1), Corner(rings[k - 1], i + 1));
                Ring low = rings[0], high = rings[rings.Length - 1];
                Triangle(low.Center, Corner(low, i), Corner(low, i + 1));
                Triangle(high.Center, Corner(high, i + 1), Corner(high, i));
            }
            return this;
        }

        /// <summary>A block whose top may be smaller than its base.</summary>
        public FacetMesh Block(Vector3 center, Vector3 size, float topX = 1f, float topZ = 1f)
        {
            Vector3 h = size * 0.5f;
            Vector3 P(int x, int y, int z) => center + new Vector3(x * h.x * (y > 0 ? topX : 1f), y * h.y, z * h.z * (y > 0 ? topZ : 1f));
            Quad(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1));
            Quad(P(-1, -1, 1), P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1));
            Quad(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1));
            Quad(P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1));
            Quad(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1));
            return Quad(P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1));
        }

        /// <summary>A three-sided spike.</summary>
        public FacetMesh Spike(Vector3 root, Vector3 tip, float width)
        {
            Vector3 along = (tip - root).normalized;
            Vector3 side = Vector3.Cross(along, Mathf.Abs(along.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            Vector3 other = Vector3.Cross(along, side);
            Vector3 a = root + side * width, b = root - side * (width * 0.5f) + other * (width * 0.87f),
                c = root - side * (width * 0.5f) - other * (width * 0.87f);
            return Triangle(b, tip, a).Triangle(c, tip, b).Triangle(a, tip, c);
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            mesh.SetVertices(points);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>For tests: total volume, positive when every facet faces outward.</summary>
        public float SignedVolume()
        {
            float sum = 0f;
            for (int i = 0; i < triangles.Count; i += 3)
                sum += Vector3.Dot(points[triangles[i]], Vector3.Cross(points[triangles[i + 1]], points[triangles[i + 2]]));
            return sum / 6f;
        }

        /// <summary>The strip of shades the UVs point into. Multiply it with any colour.</summary>
        public static Texture2D ShadeStrip()
        {
            var strip = new Texture2D(Shades, 1, TextureFormat.RGBA32, false)
            { name = "Facet Shades", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            for (int i = 0; i < Shades; i++)
            {
                float v = Mathf.Lerp(0.82f, 1f, i / (Shades - 1f));
                strip.SetPixel(i, 0, new Color(v, v, Mathf.Lerp(v, 1f, 0.15f), 1f));
            }
            strip.Apply(false, false);
            return strip;
        }
    }
}
