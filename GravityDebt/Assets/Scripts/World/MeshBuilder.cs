using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GravityDebt.World
{
    /// <summary>
    /// Collects triangles for one mesh. Callers say which way a face should look, and the winding follows from that,
    /// so mirrored shapes cannot end up inside out.
    /// </summary>
    public sealed class MeshBuilder
    {
        const float Tiny = 1e-12f;
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<int> triangles = new List<int>();

        public bool IsEmpty => triangles.Count == 0;

        /// <summary>Flat-shaded quad, corners in order round the edge.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing)
        {
            Vector3 n1 = Vector3.Cross(b - a, c - a), n2 = Vector3.Cross(c - a, d - a);
            Vector3 n = n1 + n2;
            if (n.sqrMagnitude < Tiny) return;
            if (Vector3.Dot(n, facing) < 0f)
            {
                (b, d) = (d, b);
                (n1, n2) = (n2, n1);
                n = -n;
            }
            n.Normalize();

            int start = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            for (int i = 0; i < 4; i++) normals.Add(n);
            if (n1.sqrMagnitude > Tiny) Triangle(start, start + 1, start + 2);
            if (n2.sqrMagnitude > Tiny) Triangle(start, start + 2, start + 3);
        }

        /// <summary>Smooth-shaded sheet of rows x columns points.</summary>
        public void Grid(int rows, int columns, Func<int, int, Vector3> point, Vector3 facing)
        {
            int start = vertices.Count;
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < columns; c++)
                    vertices.Add(point(r, c));

            var sums = new Vector3[rows * columns];
            var faces = new List<int>((rows - 1) * (columns - 1) * 6);
            var total = Vector3.zero;

            void Face(int a, int b, int c)
            {
                Vector3 pa = vertices[start + a];
                Vector3 n = Vector3.Cross(vertices[start + b] - pa, vertices[start + c] - pa);
                if (n.sqrMagnitude < Tiny) return;
                sums[a] += n; sums[b] += n; sums[c] += n; total += n;
                faces.Add(a); faces.Add(b); faces.Add(c);
            }

            for (int r = 0; r < rows - 1; r++)
                for (int c = 0; c < columns - 1; c++)
                {
                    int a = r * columns + c, b = a + columns;
                    Face(a, b, b + 1);
                    Face(a, b + 1, a + 1);
                }

            bool flip = Vector3.Dot(total, facing) < 0f;
            foreach (var sum in sums)
            {
                Vector3 n = sum.sqrMagnitude < Tiny ? facing : flip ? -sum : sum;
                normals.Add(n.normalized);
            }
            for (int i = 0; i < faces.Count; i += 3)
            {
                if (flip) Triangle(start + faces[i], start + faces[i + 2], start + faces[i + 1]);
                else Triangle(start + faces[i], start + faces[i + 1], start + faces[i + 2]);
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

        /// <summary>Square bar along a polyline.</summary>
        public void Bar(IReadOnlyList<Vector3> points, float half)
        {
            for (int i = 1; i < points.Count; i++)
            {
                Vector3 a = points[i - 1], b = points[i], along = (b - a).normalized;
                Vector3 across = Vector3.Cross(Mathf.Abs(along.y) > 0.95f ? Vector3.forward : Vector3.up, along).normalized;
                Vector3 over = Vector3.Cross(along, across);
                Vector3 x = across * half, y = over * half;
                Quad(a - x + y, b - x + y, b + x + y, a + x + y, over);
                Quad(a - x - y, b - x - y, b + x - y, a + x - y, -over);
                Quad(a - x - y, b - x - y, b - x + y, a - x + y, -across);
                Quad(a + x - y, b + x - y, b + x + y, a + x + y, across);
                if (i == 1) Quad(a - x - y, a + x - y, a + x + y, a - x + y, -along);
                if (i == points.Count - 1) Quad(b - x - y, b + x - y, b + x + y, b - x + y, along);
            }
        }

        /// <summary>Adds another builder's triangles, moved by a rotation and translation.</summary>
        public void Append(MeshBuilder other, Matrix4x4 placement)
        {
            int start = vertices.Count;
            foreach (var v in other.vertices) vertices.Add(placement.MultiplyPoint3x4(v));
            foreach (var n in other.normals) normals.Add(placement.MultiplyVector(n));
            foreach (int t in other.triangles) triangles.Add(start + t);
        }

        void Triangle(int a, int b, int c) { triangles.Add(a); triangles.Add(b); triangles.Add(c); }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            if (vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
