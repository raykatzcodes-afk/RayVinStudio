using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GravityDebt.World
{
    /// <summary>Draws a Land: flat-shaded tiles near the track, a coarse sheet to the horizon, and water.</summary>
    internal sealed class LandMesh
    {
        const int Tile = 36;                    // cells along a tile's side
        const float FineReach = 27f, SkyReach = 15f, FarCell = 15f, FarReach = 430f;
        readonly Land land;
        readonly Kit kit;
        readonly bool linear;
        readonly Color rock, water;

        readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Color> colours = new List<Color>();
        readonly List<Vector2> kinds = new List<Vector2>();

        public LandMesh(Biome biome, Land land, Kit kit)
        {
            this.land = land;
            this.kit = kit;
            linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            rock = Real(BiomeCatalog.ColourOf(biome, Swatch.Rock));
            water = Real(biome.Theme.Water);
        }

        Color Real(Color c) => linear ? c.linear : c;

        public void Draw(System.Action<string, Mesh, bool, bool> emit)
        {
            for (int tj = 0; tj < land.Nz - 1; tj += Tile)
                for (int ti = 0; ti < land.Nx - 1; ti += Tile)
                {
                    Clear();
                    for (int j = tj; j < Mathf.Min(tj + Tile, land.Nz - 2); j += 2)
                        for (int i = ti; i < Mathf.Min(ti + Tile, land.Nx - 2); i += 2) Block(i, j);
                    if (points.Count > 0) emit("Land", Finish("Land"), false, true);
                    Clear();
                    for (int j = tj; j < Mathf.Min(tj + Tile, land.Nz - 2); j += 2)
                        for (int i = ti; i < Mathf.Min(ti + Tile, land.Nx - 2); i += 2) Pool(i, j);
                    if (points.Count > 0) emit("Pools", Finish("Pools"), true, false);
                }
            if (land.Floats) return;
            Clear(); Far(false);
            if (points.Count > 0) emit("Far land", Finish("Far land"), false, false);
            Clear(); Far(true);
            if (points.Count > 0) emit("Far water", Finish("Far water"), true, false);
        }

        void Clear() { points.Clear(); normals.Clear(); colours.Clear(); kinds.Clear(); }

        Mesh Finish(string name)
        {
            var index = new int[points.Count];
            for (int i = 0; i < index.Length; i++) index[i] = i;
            var mesh = new Mesh { name = name };
            if (index.Length > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetColors(colours); mesh.SetUVs(1, kinds);
            // The colour texture is left white, so any one spot of it will do.
            mesh.SetUVs(0, new Vector2[points.Count]);
            mesh.SetTriangles(index, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Two by two cells: eight triangles near the track, two further out.</summary>
        void Block(int i, int j)
        {
            int k = j * land.Nx + i;
            float near = Mathf.Min(Mathf.Min(land.Away[k], land.Away[k + 2]), Mathf.Min(land.Away[k + land.Nx * 2], land.Away[k + land.Nx * 2 + 2]));
            if (near > (land.Floats ? SkyReach : Land.Reach + 6f)) return;
            if (near < FineReach)
            {
                for (int b = 0; b < 2; b++)
                    for (int a = 0; a < 2; a++) Quad(i + a, j + b, 1, 0f);
            }
            else Quad(i, j, 2, near > FineReach + 5f ? 0f : 0.05f);
        }

        Vector3 At(int i, int j, float drop) => new Vector3(land.X0 + i * Land.Cell, land.Height[j * land.Nx + i] - drop, land.Z0 + j * Land.Cell);

        void Quad(int i, int j, int step, float drop)
        {
            Vector3 a = At(i, j, drop), b = At(i, j + step, drop), c = At(i + step, j + step, drop), d = At(i + step, j, drop);
            if (step == 2 || ((i + j) & 1) == 0) { Triangle(a, b, c); Triangle(a, c, d); }
            else { Triangle(a, b, d); Triangle(d, b, c); }
        }

        void Triangle(Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            float steep = kit.Form == LandForm.Dunes ? 0.55f : kit.VergePattern == 12 ? 0.62f : 0.74f;
            bool bare = n.y < steep;
            foreach (var p in new Corners(a, b, c))
            {
                points.Add(p); normals.Add(n);
                kinds.Add(bare ? new Vector2(PropBuilder.FirstPattern + 13f, 0.8f) : Vector2.zero);
                colours.Add(bare ? Color.Lerp(rock, Real(kit.Second), 0.4f) * (0.95f + 0.12f * land.Noise(p.x, p.z, 9f)) : Tint(p));
            }
        }

        /// <summary>The land's own colour here; alpha below 1 lets worn or muddy ground through.</summary>
        Color Tint(Vector3 p)
        {
            float broad = land.Noise(p.x + 90f, p.z, 17f), fine = land.Noise(p.x, p.z + 60f, 5f), away = land.Room(p.x, p.z);
            var c = Color.Lerp(Real(kit.Verge), Real(kit.Verge2), Mathf.Clamp01(0.5f + broad * 0.9f + fine * 0.25f)) * (1f + 0.06f * fine);
            float worn = 0.62f * Mathf.InverseLerp(2.4f, 0.2f, away) + Mathf.Max(0f, land.Noise(p.x, p.z + 400f, 12f) - 0.25f) * 1.1f;
            if (land.Holds(p.x, p.z))
            {
                float wet = land.WaterAt(p.x, p.z);
                if (wet > Land.NoWater) worn = Mathf.Max(worn, Mathf.InverseLerp(1.1f, 0.1f, p.y - wet));
            }
            c.a = 1f - Mathf.Clamp01(worn);
            return c;
        }

        void Pool(int i, int j)
        {
            int n = land.Nx, k = j * n + i;
            if (Mathf.Min(land.Away[k], land.Away[k + 2 * n + 2]) > Land.Reach + 6f) return;
            bool any = false; float level = float.MaxValue;
            foreach (int q in new Cells(k, n))
            {
                if (land.Water[q] <= Land.NoWater) return;
                level = Mathf.Min(level, land.Water[q]);
                if (land.Water[q] > land.Height[q]) any = true;
            }
            for (int b = 0; !any && b <= 2; b++) for (int a = 0; a <= 2; a++) if (land.Water[k + b * n + a] > land.Height[k + b * n + a]) any = true;
            if (!any) return;
            Vector3 W(int a, int b) => new Vector3(land.X0 + (i + a) * Land.Cell, land.Water[k + b * n + a], land.Z0 + (j + b) * Land.Cell);
            Vector3 p = W(0, 0), r = W(0, 2), s = W(2, 2), t = W(2, 0);
            Wave(p, r, s); Wave(p, s, t);
        }

        void Wave(Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            foreach (var p in new Corners(a, b, c))
            {
                float depth = Mathf.Clamp01((p.y - land.HeightAt(p.x, p.z)) / 1.8f);
                var shade = Color.Lerp(new Color(1.45f, 1.5f, 1.35f), Color.white, depth);
                points.Add(p); normals.Add(n); kinds.Add(Vector2.zero);
                colours.Add(kit.PoolGlow > 1f ? Color.white : shade);
            }
        }

        void Far(bool wet)
        {
            float x0 = land.X0 - FarReach, z0 = land.Z0 - FarReach;
            int nx = Mathf.CeilToInt((land.Nx * Land.Cell + FarReach * 2f) / FarCell), nz = Mathf.CeilToInt((land.Nz * Land.Cell + FarReach * 2f) / FarCell);
            if (wet && land.Form != LandForm.Sea) return;
            var h = new Vector3[(nx + 1) * (nz + 1)]; var near = new bool[h.Length];
            for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float x = x0 + i * FarCell, z = z0 + j * FarCell;
                    int k = j * (nx + 1) + i;
                    near[k] = land.Holds(x, z) && land.Room(x, z) < Land.Reach - 14f;
                    float y = wet ? land.FarWater(x, z) : land.FarHeight(x, z);
                    h[k] = new Vector3(x, y - (land.Holds(x, z) && land.Room(x, z) < Land.Reach + 8f ? wet ? 0.12f : 1.4f : 0f), z);
                }
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    int k = j * (nx + 1) + i;
                    if (near[k] && near[k + 1] && near[k + nx + 1] && near[k + nx + 2]) continue;
                    if (wet) { Wave(h[k], h[k + nx + 1], h[k + nx + 2]); Wave(h[k], h[k + nx + 2], h[k + 1]); }
                    else { Triangle(h[k], h[k + nx + 1], h[k + nx + 2]); Triangle(h[k], h[k + nx + 2], h[k + 1]); }
                }
        }

        // Small loops without garbage.
        struct Corners
        {
            readonly Vector3 a, b, c; int at;
            public Corners(Vector3 a, Vector3 b, Vector3 c) { this.a = a; this.b = b; this.c = c; at = -1; }
            public Corners GetEnumerator() => this;
            public bool MoveNext() => ++at < 3;
            public Vector3 Current => at == 0 ? a : at == 1 ? b : c;
        }

        struct Cells
        {
            readonly int k, n; int at;
            public Cells(int k, int n) { this.k = k; this.n = n; at = -1; }
            public Cells GetEnumerator() => this;
            public bool MoveNext() => ++at < 4;
            public int Current => k + (at & 1) * 2 + (at >> 1) * 2 * n;
        }
    }
}
