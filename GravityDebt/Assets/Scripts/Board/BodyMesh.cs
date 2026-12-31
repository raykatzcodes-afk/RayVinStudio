using System.Collections.Generic;
using UnityEngine;

namespace GravityDebt.Board
{
    /// <summary>
    /// Builds one skinned mesh out of chunky, hard-edged parts. Every facet has its own corners, one colour from a
    /// palette and a slightly different shade. Joints blend between bones, so limbs bend without gaps.
    /// </summary>
    internal sealed class BodyMesh
    {
        const int Shades = 6;

        /// <summary>One cross-section of a tube, blended between two bones.</summary>
        public struct Hoop
        {
            public Vector3 Center;
            public float X, Z;
            public BoneWeight Weight;
        }

        readonly List<Vector3> points = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<BoneWeight> weights = new List<BoneWeight>();
        readonly List<int>[] triangles = { new List<int>(), new List<int>() };
        readonly List<Matrix4x4> binds = new List<Matrix4x4>();
        readonly Color[] palette;
        uint random = 2654435761u;
        int ink, submesh;

        /// <summary>Moves whatever is added next. Reset it to identity afterwards.</summary>
        public Matrix4x4 Place = Matrix4x4.identity;

        public BodyMesh(Color[] palette) { this.palette = palette; }

        public int BoneCount => binds.Count;
        public int TriangleCount => (triangles[0].Count + triangles[1].Count) / 3;

        public int Bone(Matrix4x4 rest) { binds.Add(rest.inverse); return binds.Count - 1; }
        public int Bone(Vector3 rest = default) => Bone(Matrix4x4.Translate(rest));

        public BodyMesh Ink(int color, bool glows = false) { ink = color; submesh = glows ? 1 : 0; return this; }

        public static BoneWeight On(int bone) => new BoneWeight { boneIndex0 = bone, weight0 = 1f };

        public static BoneWeight Mix(int a, int b, float towardB)
            => new BoneWeight { boneIndex0 = a, weight0 = 1f - towardB, boneIndex1 = b, weight1 = towardB };

        public static Hoop At(float y, float x, float z, BoneWeight weight, float offsetX = 0f, float offsetZ = 0f)
            => new Hoop { Center = new Vector3(offsetX, y, offsetZ), X = x, Z = z, Weight = weight };

        Vector2 NextShade()
        {
            random ^= random << 13;
            random ^= random >> 17;
            random ^= random << 5;
            return new Vector2((random % Shades + 0.5f) / Shades, (ink + 0.5f) / palette.Length);
        }

        void Corner(Vector3 at, Vector2 uv, BoneWeight weight)
        {
            triangles[submesh].Add(points.Count);
            points.Add(at);
            uvs.Add(uv);
            weights.Add(weight);
        }

        /// <summary>A facet that faces away from inside.</summary>
        void Facet(Vector3 a, Vector3 b, Vector3 c, BoneWeight wa, BoneWeight wb, BoneWeight wc, Vector3 inside, Vector2 uv)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-13f) return;
            bool turned = Vector3.Dot(n, (a + b + c) / 3f - inside) < 0f;
            Corner(a, uv, wa);
            Corner(turned ? c : b, uv, turned ? wc : wb);
            Corner(turned ? b : c, uv, turned ? wb : wc);
        }

        /// <summary>One flat piece of four corners, facing away from inside.</summary>
        public void Panel(Vector3 a, Vector3 b, Vector3 c, Vector3 d, BoneWeight wa, BoneWeight wb, BoneWeight wc, BoneWeight wd, Vector3 inside)
        {
            Vector2 uv = NextShade();
            Facet(a, b, c, wa, wb, wc, inside, uv);
            Facet(a, c, d, wa, wc, wd, inside, uv);
        }

        /// <summary>A closed tube through the hoops.</summary>
        public BodyMesh Tube(int sides, float turn, params Hoop[] hoops)
        {
            Vector3 Rim(in Hoop h, int i)
            {
                float a = (turn + 360f * i / sides) * Mathf.Deg2Rad;
                return Place.MultiplyPoint3x4(h.Center + new Vector3(Mathf.Cos(a) * h.X, 0f, Mathf.Sin(a) * h.Z));
            }
            int last = hoops.Length - 1;
            Vector3 low = Place.MultiplyPoint3x4(hoops[0].Center), high = Place.MultiplyPoint3x4(hoops[last].Center);
            for (int i = 0; i < sides; i++)
            {
                for (int k = 1; k <= last; k++)
                {
                    Hoop h = hoops[k - 1], g = hoops[k];
                    Vector3 inside = Place.MultiplyPoint3x4((h.Center + g.Center) * 0.5f);
                    Panel(Rim(h, i), Rim(g, i), Rim(g, i + 1), Rim(h, i + 1), h.Weight, g.Weight, g.Weight, h.Weight, inside);
                }
                Facet(low, Rim(hoops[0], i), Rim(hoops[0], i + 1), hoops[0].Weight, hoops[0].Weight, hoops[0].Weight, (low + high) * 0.5f, NextShade());
                Facet(high, Rim(hoops[last], i), Rim(hoops[last], i + 1), hoops[last].Weight, hoops[last].Weight, hoops[last].Weight, (low + high) * 0.5f, NextShade());
            }
            return this;
        }

        /// <summary>A block, turned about its own middle, whose top may be smaller than its base.</summary>
        public BodyMesh Block(int bone, Vector3 center, Vector3 size, Vector3 euler = default, float topX = 1f, float topZ = 1f)
        {
            Matrix4x4 place = Place * Matrix4x4.TRS(center, Quaternion.Euler(euler), size * 0.5f);
            Vector3 P(int x, int y, int z) => place.MultiplyPoint3x4(new Vector3(x * (y > 0 ? topX : 1f), y, z * (y > 0 ? topZ : 1f)));
            Vector3 inside = place.MultiplyPoint3x4(Vector3.zero);
            BoneWeight w = On(bone);
            for (int s = -1; s <= 1; s += 2)
            {
                Panel(P(s, -1, -1), P(s, 1, -1), P(s, 1, 1), P(s, -1, 1), w, w, w, w, inside);
                Panel(P(-1, s, -1), P(1, s, -1), P(1, s, 1), P(-1, s, 1), w, w, w, w, inside);
                Panel(P(-1, -1, s), P(1, -1, s), P(1, 1, s), P(-1, 1, s), w, w, w, w, inside);
            }
            return this;
        }

        /// <summary>A thick, bent, pointed lock of hair.</summary>
        public BodyMesh Tuft(int bone, Vector3 root, Vector3 bend, Vector3 tip, float width, int sides = 5)
        {
            BoneWeight w = On(bone);
            Vector3 Rim(Vector3 at, Vector3 along, float r, int i)
            {
                Vector3 side = Vector3.Cross(along, Mathf.Abs(along.y) < 0.8f ? Vector3.up : Vector3.right).normalized;
                Vector3 other = Vector3.Cross(along, side).normalized;
                float a = Mathf.PI * 2f * i / sides;
                return at + (side * Mathf.Cos(a) + other * Mathf.Sin(a)) * r;
            }
            Vector3 first = (bend - root).normalized, second = (tip - root).normalized;
            for (int i = 0; i < sides; i++)
            {
                Panel(Rim(root, first, width, i), Rim(bend, second, width * 0.78f, i), Rim(bend, second, width * 0.78f, i + 1), Rim(root, first, width, i + 1),
                    w, w, w, w, (root + bend) * 0.5f);
                Facet(Rim(bend, second, width * 0.78f, i), tip, Rim(bend, second, width * 0.78f, i + 1), w, w, w, bend, NextShade());
            }
            return this;
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave, subMeshCount = 2 };
            mesh.SetVertices(points);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles[0], 0);
            mesh.SetTriangles(triangles[1], 1);
            mesh.boneWeights = weights.ToArray();
            mesh.bindposes = binds.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Every colour in a few shades, one row each.</summary>
        public Texture2D Swatches()
        {
            var strip = new Texture2D(Shades, palette.Length, TextureFormat.RGBA32, false)
            { name = "Body Colours", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            for (int y = 0; y < palette.Length; y++)
                for (int x = 0; x < Shades; x++)
                {
                    // Darker shades drift cool and lighter ones warm, like paint.
                    float t = x / (Shades - 1f), v = Mathf.Lerp(0.88f, 1.06f, t);
                    Color c = palette[y];
                    strip.SetPixel(x, y, new Color(c.r * v * Mathf.Lerp(0.97f, 1.02f, t), c.g * v, c.b * v * Mathf.Lerp(1.05f, 0.97f, t), 1f));
                }
            strip.Apply(false, false);
            return strip;
        }
    }
}
