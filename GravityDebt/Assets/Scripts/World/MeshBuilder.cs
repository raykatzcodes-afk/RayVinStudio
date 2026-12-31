using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GravityDebt.World
{
    /// <summary>
    /// Collects triangles for one mesh. Callers say which way a face should look, and the winding follows from that,
    /// so mirrored shapes cannot end up inside out. ToMesh gives hard facets, each with its own small tint; ToCollider
    /// gives the same triangles for physics.
    /// </summary>
    public sealed class MeshBuilder
    {
        /// <summary>Facet tints live in a strip texture this wide, see Palette.TintStrip.</summary>
        public const int Tints = 16;
        const float Tiny = 1e-12f;

        readonly List<Vector3> points = new List<Vector3>();
        readonly List<int> triangles = new List<int>();
        readonly List<byte> tints = new List<byte>();       // one per triangle
        readonly List<float> wear = new List<float>();      // one per point, or none at all
        uint tintState = 2463534242u;

        /// <summary>Applied to every point as it is added, after the winding is settled.</summary>
        public Func<Vector3, Vector3> Warp;
        /// <summary>
        /// How worn the ground is at a point, 0 to 1, asked before Warp. The Facet shader shows its second ground there.
        /// </summary>
        public Func<Vector3, float> Wear;
        /// <summary>0 = one flat colour, 1 = the whole tint strip.</summary>
        public float TintSpread = 0.6f;

        public bool IsEmpty => triangles.Count == 0;
        public IReadOnlyList<Vector3> Points => points;
        public IReadOnlyList<int> Triangles => triangles;

        byte NextTint()
        {
            tintState ^= tintState << 13; tintState ^= tintState >> 17; tintState ^= tintState << 5;
            float roll = (tintState & 0xffff) / 65536f;
            return (byte)Mathf.Clamp((int)((0.5f + (roll - 0.5f) * TintSpread) * Tints), 0, Tints - 1);
        }

        int Point(Vector3 p)
        {
            if (Wear != null) SetWear(points.Count, Wear(p));
            points.Add(Warp != null ? Warp(p) : p);
            return points.Count - 1;
        }

        void SetWear(int point, float amount)
        {
            while (wear.Count < point) wear.Add(0f);
            wear.Add(Mathf.Clamp01(amount));
        }

        void Triangle(int a, int b, int c, byte tint)
        {
            triangles.Add(a); triangles.Add(b); triangles.Add(c);
            tints.Add(tint);
        }

        /// <summary>One facet of two triangles, corners in order round the edge.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing)
        {
            Vector3 n1 = Vector3.Cross(b - a, c - a), n2 = Vector3.Cross(c - a, d - a);
            Vector3 n = n1 + n2;
            if (n.sqrMagnitude < Tiny) return;
            if (Vector3.Dot(n, facing) < 0f)
            {
                (b, d) = (d, b);
                (n1, n2) = (n2, n1);
            }
            byte tint = NextTint();
            int start = Point(a);
            Point(b); Point(c); Point(d);
            if (n1.sqrMagnitude > Tiny) Triangle(start, start + 1, start + 2, tint);
            if (n2.sqrMagnitude > Tiny) Triangle(start, start + 2, start + 3, tint);
        }

        /// <summary>Sheet of rows x columns points, turned as a whole to face the given way.</summary>
        public void Grid(int rows, int columns, Func<int, int, Vector3> point, Vector3 facing)
        {
            var total = Vector3.zero;
            for (int r = 1; r < rows; r++)
                for (int c = 1; c < columns; c++)
                    total += Vector3.Cross(point(r, c) - point(r - 1, c - 1), point(r - 1, c) - point(r, c - 1));
            Sheet(rows, columns, point, Vector3.Dot(total, facing) < 0f);
        }

        /// <summary>
        /// Sheet that faces up when rows run forward and columns run right, or the other way when flipped. Use this
        /// for shapes that curl over, where no single direction is "out".
        /// </summary>
        public void Sheet(int rows, int columns, Func<int, int, Vector3> point, bool flip = false)
        {
            int start = points.Count;
            var raw = new Vector3[rows * columns];
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < columns; c++)
                {
                    raw[r * columns + c] = point(r, c);
                    Point(raw[r * columns + c]);
                }

            void Face(int a, int b, int c, byte tint)
            {
                if (Vector3.Cross(raw[b] - raw[a], raw[c] - raw[a]).sqrMagnitude < Tiny) return;
                if (flip) Triangle(start + a, start + c, start + b, tint);
                else Triangle(start + a, start + b, start + c, tint);
            }

            for (int r = 0; r < rows - 1; r++)
                for (int c = 0; c < columns - 1; c++)
                {
                    int a = r * columns + c, b = a + columns;
                    byte t1 = NextTint(), t2 = (byte)Mathf.Clamp(t1 + ((r + c) % 3 - 1), 0, Tints - 1);
                    // Alternate diagonals, so facets read as diamonds and not as long sawteeth.
                    if (((r + c) & 1) == 0) { Face(a, b, b + 1, t1); Face(a, b + 1, a + 1, t2); }
                    else { Face(a, b, a + 1, t1); Face(a + 1, b, b + 1, t2); }
                }
        }

        /// <summary>
        /// A wall laid in staggered stone courses. The corners run a-b along the top and d-c along the bottom.
        /// Some stones stand a little proud.
        /// </summary>
        public void Blocks(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing, float course = 0.7f, float stone = 1.5f, float proud = 0.07f)
        {
            float height = Mathf.Max((a - d).magnitude, (b - c).magnitude), length = Mathf.Max((b - a).magnitude, (c - d).magnitude);
            int rows = Mathf.Clamp(Mathf.RoundToInt(height / course), 1, 40), n = Mathf.Clamp(Mathf.RoundToInt(length / stone), 1, 60);
            Vector3 Q(float s, float v) => Vector3.Lerp(Vector3.Lerp(a, b, s), Vector3.Lerp(d, c, s), v);
            Vector3 outward = facing.normalized * proud;
            for (int r = 0; r < rows; r++)
            {
                float v0 = r / (float)rows, v1 = (r + 1f) / rows;
                float shift = (r & 1) == 0 ? 0f : 0.5f;
                for (int i = 0; i <= n; i++)
                {
                    float s0 = Mathf.Clamp01((i - shift) / n), s1 = Mathf.Clamp01((i + 1f - shift) / n);
                    if (s1 - s0 < 1e-4f) continue;
                    Vector3 p = Q(s0, v0), q = Q(s1, v0), x = Q(s1, v1), y = Q(s0, v1);
                    bool raised = proud > 0f && NextTint() % 6 == 0;
                    if (!raised) { Quad(p, q, x, y, facing); continue; }
                    Vector3 mid = (p + q + x + y) * 0.25f;
                    Vector3 In(Vector3 corner) => Vector3.Lerp(corner, mid, 0.14f) + outward;
                    Quad(In(p), In(q), In(x), In(y), facing);
                    Quad(p, q, In(q), In(p), facing + (p - y).normalized * 0.5f);
                    Quad(q, x, In(x), In(q), facing + (q - p).normalized * 0.5f);
                    Quad(x, y, In(y), In(x), facing + (y - p).normalized * 0.5f);
                    Quad(y, p, In(p), In(y), facing + (p - q).normalized * 0.5f);
                }
            }
        }

        public void Box(Vector3 min, Vector3 max)
        {
            Hull(min.x, max.x, min.z, max.z, max.y, min.x, max.x, min.z, max.z, min.y);
        }

        /// <summary>Block hanging from a rectangular top, narrowing or widening towards its base.</summary>
        public void Taper(Vector3 topCentre, float halfX, float halfZ, float depth, float baseScale)
        {
            float bx = halfX * baseScale, bz = halfZ * baseScale;
            Hull(topCentre.x - halfX, topCentre.x + halfX, topCentre.z - halfZ, topCentre.z + halfZ, topCentre.y,
                topCentre.x - bx, topCentre.x + bx, topCentre.z - bz, topCentre.z + bz, topCentre.y - depth);
        }

        void Hull(float tx0, float tx1, float tz0, float tz1, float ty, float bx0, float bx1, float bz0, float bz1, float by)
        {
            Vector3 t0 = new Vector3(tx0, ty, tz0), t1 = new Vector3(tx0, ty, tz1), t2 = new Vector3(tx1, ty, tz1), t3 = new Vector3(tx1, ty, tz0);
            Vector3 b0 = new Vector3(bx0, by, bz0), b1 = new Vector3(bx0, by, bz1), b2 = new Vector3(bx1, by, bz1), b3 = new Vector3(bx1, by, bz0);
            Quad(t0, t1, t2, t3, Vector3.up);
            Quad(b0, b1, b2, b3, Vector3.down);
            Quad(t0, t1, b1, b0, Vector3.left);
            Quad(t2, t3, b3, b2, Vector3.right);
            Quad(t1, t2, b2, b1, Vector3.forward);
            Quad(t3, t0, b0, b3, Vector3.back);
        }

        /// <summary>Upright post with few sides: trunks, columns, barrels, poles. Radii at the base and the top.</summary>
        public void Prism(Vector3 foot, float height, float baseRadius, float topRadius, int sides = 6, int rings = 1)
        {
            Vector3 At(int i, float v)
            {
                float a = i * Mathf.PI * 2f / sides, r = Mathf.Lerp(baseRadius, topRadius, v);
                return foot + new Vector3(Mathf.Sin(a) * r, height * v, Mathf.Cos(a) * r);
            }
            Vector3 top = foot + Vector3.up * height;
            for (int i = 0; i < sides; i++)
            {
                float mid = (i + 0.5f) * Mathf.PI * 2f / sides;
                var outward = new Vector3(Mathf.Sin(mid), 0f, Mathf.Cos(mid));
                for (int r = 0; r < rings; r++)
                    Quad(At(i, (r + 1f) / rings), At(i + 1, (r + 1f) / rings), At(i + 1, r / (float)rings), At(i, r / (float)rings), outward);
                if (topRadius > 0.01f) Quad(top, At(i, 1f), At(i + 1, 1f), top, Vector3.up);
            }
        }

        /// <summary>Square bar along a polyline.</summary>
        public void Bar(IReadOnlyList<Vector3> line, float half)
        {
            for (int i = 1; i < line.Count; i++)
            {
                Vector3 a = line[i - 1], b = line[i], along = (b - a).normalized;
                Vector3 across = Vector3.Cross(Mathf.Abs(along.y) > 0.95f ? Vector3.forward : Vector3.up, along).normalized;
                Vector3 over = Vector3.Cross(along, across);
                Vector3 x = across * half, y = over * half;
                Quad(a - x + y, b - x + y, b + x + y, a + x + y, over);
                Quad(a - x - y, b - x - y, b + x - y, a + x - y, -over);
                Quad(a - x - y, b - x - y, b - x + y, a - x + y, -across);
                Quad(a + x - y, b + x - y, b + x + y, a + x + y, across);
                if (i == 1) Quad(a - x - y, a + x - y, a + x + y, a - x + y, -along);
                if (i == line.Count - 1) Quad(b - x - y, b + x - y, b + x + y, b - x + y, along);
            }
        }

        /// <summary>Adds another builder's triangles, moved by a rotation and translation.</summary>
        public void Append(MeshBuilder other, Matrix4x4 placement) => Append(other, p => placement.MultiplyPoint3x4(p));

        /// <summary>Adds another builder's triangles. The move must not mirror them.</summary>
        public void Append(MeshBuilder other, Func<Vector3, Vector3> move)
        {
            int start = points.Count;
            if (other.wear.Count > 0) while (wear.Count < start) wear.Add(0f);
            foreach (var p in other.points) points.Add(Warp != null ? Warp(move(p)) : move(p));
            for (int i = 0; i < other.wear.Count; i++) wear.Add(other.wear[i]);
            foreach (int t in other.triangles) triangles.Add(start + t);
            tints.AddRange(other.tints);
        }

        /// <summary>For drawing: every triangle has its own corners, so light never blends across an edge.</summary>
        public Mesh ToMesh(string name)
        {
            int n = triangles.Count;
            var corners = new Vector3[n];
            var normals = new Vector3[n];
            var uv = new Vector2[n];
            var index = new int[n];
            for (int i = 0; i < n; i += 3)
            {
                Vector3 a = points[triangles[i]], b = points[triangles[i + 1]], c = points[triangles[i + 2]];
                Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
                var tint = new Vector2((tints[i / 3] + 0.5f) / Tints, 0.5f);
                corners[i] = a; corners[i + 1] = b; corners[i + 2] = c;
                for (int k = i; k < i + 3; k++) { normals[k] = normal; uv[k] = tint; index[k] = k; }
            }
            var mesh = new Mesh { name = name };
            if (n > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(corners);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv);
            if (wear.Count > 0)
            {
                var colours = new Color32[n];
                for (int i = 0; i < n; i++)
                {
                    float w = triangles[i] < wear.Count ? wear[triangles[i]] : 0f;
                    colours[i] = new Color32(255, 255, 255, (byte)(255f * (1f - w)));
                }
                mesh.SetColors(colours);
            }
            mesh.SetTriangles(index, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>For physics only: shared corners, no normals.</summary>
        public Mesh ToCollider(string name)
        {
            var mesh = new Mesh { name = name };
            if (points.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(points);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
