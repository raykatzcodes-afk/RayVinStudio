using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GravityDebt.World
{
    /// <summary>One finished prop: three corners per triangle, ready to be copied into a Patchwork many times.</summary>
    internal sealed class Stamp
    {
        public Vector3[] Points, Normals;
        /// <summary>Colour on the prop texture, and (pattern, size) for the Facet shader.</summary>
        public Vector2[] Colours, Patterns;
        public int Triangles => Points.Length / 3;

        /// <summary>The same thing for further off: no undersides and nothing smaller than this many square metres.</summary>
        public Stamp Coarse(float least)
        {
            var keep = new List<int>();
            for (int i = 0; i < Points.Length; i += 3)
                if (Normals[i].y > -0.6f && Vector3.Cross(Points[i + 1] - Points[i], Points[i + 2] - Points[i]).magnitude * 0.5f >= least) { keep.Add(i); keep.Add(i + 1); keep.Add(i + 2); }
            T[] Some<T>(T[] all) { var some = new T[keep.Count]; for (int i = 0; i < some.Length; i++) some[i] = all[keep[i]]; return some; }
            return new Stamp { Points = Some(Points), Normals = Some(Normals), Colours = Some(Colours), Patterns = Some(Patterns) };
        }
    }

    /// <summary>Many stamps in one mesh, so a stretch of country costs one draw call.</summary>
    internal sealed class Patchwork
    {
        Vector3[] points = new Vector3[1536], normals = new Vector3[1536];
        Vector2[] colours = new Vector2[1536], patterns = new Vector2[1536];
        int count;

        public int Triangles => count / 3;
        public bool IsEmpty => count == 0;
        public int Count => count;
        public Vector3 PointAt(int i) => points[i];

        void Grow(int extra)
        {
            if (count + extra <= points.Length) return;
            int size = Mathf.Max(points.Length * 2, count + extra);
            System.Array.Resize(ref points, size); System.Array.Resize(ref normals, size);
            System.Array.Resize(ref colours, size); System.Array.Resize(ref patterns, size);
        }

        /// <summary>Shift moves every facet some tints lighter or darker, so copies differ.</summary>
        public void Add(Stamp stamp, Vector3 at, Quaternion turn, Vector3 scale, int shift = 0)
        {
            int n = stamp.Points.Length;
            Grow(n);
            // Plain floats: this runs over a million times for one district.
            Vector3 x = turn * new Vector3(scale.x, 0f, 0f), y = turn * new Vector3(0f, scale.y, 0f), z = turn * new Vector3(0f, 0f, scale.z);
            Vector3 nx = turn * Vector3.right / scale.x, ny = turn * Vector3.up / scale.y, nz = turn * Vector3.forward / scale.z;
            bool even = scale.x == scale.y && scale.y == scale.z;
            float lift = shift / (float)PropBuilder.Tints, low = 0.5f / PropBuilder.Tints, high = 1f - low;
            var sp = stamp.Points; var sn = stamp.Normals; var sc = stamp.Colours;
            System.Array.Copy(stamp.Patterns, 0, patterns, count, n);
            for (int i = 0, o = count; i < n; i++, o++)
            {
                Vector3 p = sp[i], q = sn[i];
                points[o].x = at.x + x.x * p.x + y.x * p.y + z.x * p.z;
                points[o].y = at.y + x.y * p.x + y.y * p.y + z.y * p.z;
                points[o].z = at.z + x.z * p.x + y.z * p.y + z.z * p.z;
                Vector3 r;
                r.x = nx.x * q.x + ny.x * q.y + nz.x * q.z;
                r.y = nx.y * q.x + ny.y * q.y + nz.y * q.z;
                r.z = nx.z * q.x + ny.z * q.y + nz.z * q.z;
                normals[o] = even ? r * scale.x : r.normalized;
                float tint = sc[i].y + lift;
                colours[o].x = sc[i].x;
                colours[o].y = tint < low ? low : tint > high ? high : tint;
            }
            count += n;
        }

        public Mesh ToMesh(string name)
        {
            var index = new int[count];
            for (int i = 0; i < count; i++) index[i] = i;
            var mesh = new Mesh { name = name };
            if (count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(points, 0, count);
            mesh.SetNormals(normals, 0, count);
            mesh.SetUVs(0, colours, 0, count);
            mesh.SetUVs(1, patterns, 0, count);
            mesh.SetTriangles(index, 0, false);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(false);
            return mesh;
        }
    }

    /// <summary>Hides stretches of scenery that are too far off to matter.</summary>
    public sealed class SceneryCuller : MonoBehaviour
    {
        struct Entry { public Renderer Renderer; public Bounds Bounds; public float Range; }
        readonly List<Entry> entries = new List<Entry>();
        Camera view;
        float next;

        public void Watch(Renderer renderer, float range) => entries.Add(new Entry { Renderer = renderer, Bounds = renderer.bounds, Range = range });

        void LateUpdate()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.2f;
            if (view == null) view = Camera.main;
            if (view == null) return;
            Vector3 eye = view.transform.position;
            foreach (var e in entries)
            {
                if (e.Renderer == null) continue;
                bool near = e.Bounds.SqrDistance(eye) < e.Range * e.Range;
                if (e.Renderer.enabled != near) e.Renderer.enabled = near;
            }
        }
    }
}
