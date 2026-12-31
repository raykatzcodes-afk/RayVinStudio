using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.App
{
    /// <summary>
    /// A small flat park for tuning the ride, sized like a real street spot: nothing here needs an upgrade. Two quarter pipes
    /// face each other across lanes with a rail, a ledge, a pad, stairs, a bank and kickers.
    /// </summary>
    public static class TestPark
    {
        public static readonly Vector3 Start = new Vector3(0f, 0.05f, -17f);
        public const float KillHeight = -5f;
        public const float RailHeight = 0.32f, LedgeHeight = 0.3f, PipeRadius = 2f, PipeHeight = 1.25f, PipeAt = 25f;

        static Material concrete, light, edge, paint, metal;

        public static Transform Build()
        {
            var park = new GameObject("Test Park").transform;
            concrete = Paint(new Color(0.62f, 0.62f, 0.64f), 3, 1.6f);
            light = Paint(new Color(0.8f, 0.78f, 0.73f), 1, 0.9f);
            edge = Paint(new Color(0.93f, 0.66f, 0.27f), 0, 1f);
            paint = Paint(new Color(0.35f, 0.62f, 0.66f), 10, 1.5f);
            metal = Paint(new Color(0.75f, 0.78f, 0.84f), 0, 1f);

            Box(park, "Floor", new Vector3(0f, -0.5f, 0f), new Vector3(60f, 1f, 70f), concrete);
            Pipe(park, false);
            Pipe(park, true);

            // Lane 1: a flat bar, then a kicker.
            Rail(park, new Vector3(-12f, RailHeight, -8f), new Vector3(-12f, RailHeight, -1f));
            Kicker(park, -12f, 7f, 18f, 0.5f);
            // Lane 2: a ledge with a grindable edge on both sides.
            Box(park, "Ledge", new Vector3(-6f, LedgeHeight * 0.5f, -3f), new Vector3(1.1f, LedgeHeight, 7f), light);
            foreach (float side in new[] { -0.55f, 0.55f }) Grind(park, new Vector3(-6f + side, LedgeHeight, -6.5f), new Vector3(-6f + side, LedgeHeight, 0.5f));
            // Lane 3: a low pad as high as a kerb.
            Box(park, "Kerb", new Vector3(0f, 0.075f, 2f), new Vector3(3f, 0.15f, 6f), light);
            // Lane 4: up a bank, along, and down four stairs with a handrail.
            const float top = 0.6f, stair = 0.15f, tread = 0.38f;
            var steps = new List<Vector2> { new Vector2(-8f, 0f), new Vector2(-5f, top), new Vector2(1f, top) };
            for (int i = 1; i <= 3; i++) { float z = 1f + (i - 1) * tread; steps.Add(new Vector2(z, top - i * stair)); steps.Add(new Vector2(z + tread, top - i * stair)); }
            steps.Add(new Vector2(1f + 3f * tread, 0f));
            Profile(park, "Stairs", steps, 7f, 4f, light);
            Rail(park, new Vector3(9.3f, top + 0.3f, 0.2f), new Vector3(9.3f, 0.32f, 1f + 3f * tread + 0.6f), top);
            // Lane 5: a kicker, then a bank with a deck to turn on or drop off.
            Kicker(park, 14f, -6f, 22f, 0.75f);
            Profile(park, "Bank", new List<Vector2> { new Vector2(8f, 0f), new Vector2(10.6f, 1.2f), new Vector2(14f, 1.2f), new Vector2(14f, 0f) }, 14f, 6f, paint);
            return park;
        }

        static void Pipe(Transform park, bool south)
        {
            var line = new List<Vector2>();
            float most = Mathf.Acos(1f - PipeHeight / PipeRadius);
            for (int i = 0; i <= 24; i++)
            {
                float a = most * i / 24f;
                line.Add(new Vector2(PipeRadius * Mathf.Sin(a), PipeRadius * (1f - Mathf.Cos(a))));
            }
            float lip = line[line.Count - 1].x;
            line.Add(new Vector2(lip + 3f, PipeHeight));
            line.Add(new Vector2(lip + 3f, 0f));
            Transform pipe = Profile(park, south ? "Quarter Pipe South" : "Quarter Pipe North", line, 0f, 40f, paint);
            pipe.SetPositionAndRotation(new Vector3(0f, 0f, south ? -PipeAt : PipeAt), Quaternion.Euler(0f, south ? 180f : 0f, 0f));
            Vector3 a0 = pipe.TransformPoint(new Vector3(-20f, PipeHeight, lip)), b0 = pipe.TransformPoint(new Vector3(20f, PipeHeight, lip));
            Bar(park, a0, b0, 0.035f);
            Grind(park, a0, b0);
        }

        static void Kicker(Transform park, float x, float z, float degrees, float height)
        {
            float length = height / Mathf.Tan(degrees * Mathf.Deg2Rad);
            Profile(park, "Kicker", new List<Vector2> { new Vector2(z, 0f), new Vector2(z + length, height), new Vector2(z + length, 0f) }, x, 3f, edge);
        }

        /// <summary>A line of (z, height) points pulled out sideways, with closed sides.</summary>
        static Transform Profile(Transform park, string name, List<Vector2> line, float x, float width, Material material)
        {
            var points = new List<Vector3>();
            var triangles = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int n = points.Count;
                points.AddRange(new[] { a, b, c, d });
                triangles.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
            }
            float w = width * 0.5f;
            for (int i = 1; i < line.Count; i++)
            {
                Vector2 p = line[i - 1], q = line[i];
                Quad(new Vector3(-w, p.y, p.x), new Vector3(-w, q.y, q.x), new Vector3(w, q.y, q.x), new Vector3(w, p.y, p.x));
                if (q.x - p.x < 1e-4f) continue;
                Quad(new Vector3(-w, 0f, p.x), new Vector3(-w, 0f, q.x), new Vector3(-w, q.y, q.x), new Vector3(-w, p.y, p.x));
                Quad(new Vector3(w, 0f, q.x), new Vector3(w, 0f, p.x), new Vector3(w, p.y, p.x), new Vector3(w, q.y, q.x));
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(points);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(park, false);
            go.transform.localPosition = new Vector3(x, 0f, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go.transform;
        }

        static GameObject Box(Transform park, string name, Vector3 centre, Vector3 size, Material material)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(park, false);
            box.transform.localPosition = centre;
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = material;
            return box;
        }

        static void Rail(Transform park, Vector3 a, Vector3 b, float floorAtStart = 0f)
        {
            Bar(park, a, b, 0.03f);
            foreach (float s in new[] { 0.08f, 0.92f })
            {
                Vector3 top = Vector3.Lerp(a, b, s);
                Bar(park, new Vector3(top.x, s < 0.5f ? floorAtStart : 0f, top.z), top, 0.022f);
            }
            Grind(park, a, b);
        }

        /// <summary>Only for the eye. The rider meets rails through GrindRail, as in the districts.</summary>
        static void Bar(Transform park, Vector3 a, Vector3 b, float radius)
        {
            GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.Destroy(bar.GetComponent<Collider>());
            bar.name = "Bar";
            bar.transform.SetParent(park, false);
            bar.transform.localPosition = (a + b) * 0.5f;
            bar.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
            bar.transform.localScale = new Vector3(radius * 2f, (b - a).magnitude * 0.5f, radius * 2f);
            bar.GetComponent<Renderer>().sharedMaterial = metal;
        }

        static void Grind(Transform park, Vector3 a, Vector3 b)
        {
            var go = new GameObject("Grind Line");
            go.SetActive(false);
            go.transform.SetParent(park, false);
            go.AddComponent<GrindRail>().Points = new[] { a, b };
            go.SetActive(true);
        }

        static Material Paint(Color color, int pattern, float size)
        {
            var kept = Resources.Load<Material>("Facet");
            var m = new Material(kept != null ? kept.shader : Shader.Find("Gravity Debt/Facet")) { color = color };
            m.SetFloat("_Pattern", pattern);
            m.SetFloat("_Scale", size);
            m.SetFloat("_Strength", 0.6f);
            return m;
        }
    }
}
