using UnityEngine;
using static GravityDebt.World.Swatch;

namespace GravityDebt.World
{
    internal static partial class SceneParts
    {
        /// <summary>A framed window with cross bars, sill and maybe shutters and a flower box, on a wall facing +Z.</summary>
        static void Casement(PropBuilder k, float x, float y, float z, float w = 0.62f, float h = 0.8f, bool shutters = true, bool box = false, Swatch frame = Wood)
        {
            k.Box(frame, x, y - 0.08f, z + 0.02f, w + 0.2f, h + 0.16f, 0.1f);
            Panel(k, k.Chance(0.65f) ? Glow : Dark, x, y, z + 0.08f, w, h);
            Panel(k, frame, x, y, z + 0.1f, 0.06f, h); Panel(k, frame, x, y + h * 0.5f, z + 0.1f, w, 0.06f);
            if (shutters) foreach (float s in new[] { -1f, 1f }) k.Box(Trim, x + s * (w * 0.5f + 0.24f), y - 0.05f, z + 0.03f, 0.27f, h + 0.1f, 0.07f, 1f, 0, k.R(0f, 0.04f));
            if (!box) return;
            k.Box(Plank, x, y - 0.32f, z + 0.14f, w + 0.25f, 0.2f, 0.24f);
            for (int i = 0; i < 3; i++) k.Blob(i == 1 ? Petal : i == 0 ? Bloom : Leaf, x - 0.24f + i * 0.24f, y - 0.06f, z + 0.17f, 0.15f, 0.13f, 0.13f, 5);
        }

        /// <summary>A planked door in a stone or timber frame, with a step, a handle and a little roof.</summary>
        static void Doorway(PropBuilder k, float x, float z, Swatch frame, bool hood)
        {
            k.Box(Paving, x, -0.4f, z + 0.3f, 1.4f, 0.52f, 0.6f);
            k.Box(frame, x, 0.1f, z + 0.02f, 1.24f, 2.05f, 0.14f); k.Box(Trim, x, 0.12f, z + 0.06f, 0.9f, 1.82f, 0.12f);
            Panel(k, Metal, x + 0.28f, 1f, z + 0.13f, 0.09f, 0.16f); Panel(k, Dark, x, 1.35f, z + 0.13f, 0.3f, 0.3f);
            if (!hood) return;
            foreach (float s in new[] { -0.62f, 0.62f }) k.Bar(Wood, x + s, 1.75f, z, x + s, 2.25f, z + 0.65f, 0.06f);
            k.Face(Roof, V(x - 0.85f, 2.65f, z), V(x + 0.85f, 2.65f, z), V(x + 0.9f, 2.25f, z + 0.85f), V(x - 0.9f, 2.25f, z + 0.85f), V(x, 1.5f, z));
            k.Face(Wood, V(x - 0.85f, 2.55f, z), V(x + 0.85f, 2.55f, z), V(x + 0.9f, 2.15f, z + 0.85f), V(x - 0.9f, 2.15f, z + 0.85f), V(x, 3.5f, z));
            k.Box(Wood, x, 2.12f, z + 0.84f, 1.8f, 0.15f, 0.07f);
        }

        /// <summary>Posts, beams and braces over a front from y to y + h, the wall itself at z.</summary>
        static void Frame(PropBuilder k, float y, float w, float h, float z, float lean, int bays)
        {
            void Beam(float x0, float y0, float x1, float y1, float r) => k.Bar(Wood, x0, y0, z, x1, y1, z, r);
            Beam(-w / 2, y + 0.07f, w / 2, y + 0.07f, 0.12f); Beam(-w / 2 + lean, y + h - 0.07f, w / 2 + lean, y + h - 0.07f, 0.12f);
            for (int i = 0; i <= bays; i++) { float x = -w / 2 + w * i / bays; Beam(x, y, x + lean, y + h, i == 0 || i == bays ? 0.13f : 0.09f); }
            float bay = w / bays;
            Beam(-w / 2, y + h * 0.42f, -w / 2 + bay * 0.8f, y + h, 0.075f); Beam(w / 2, y + h * 0.42f, w / 2 - bay * 0.8f, y + h, 0.075f);
            Beam(-w / 2 + lean * 0.4f, y + h * 0.3f, w / 2 + lean * 0.4f, y + h * 0.3f, 0.07f);
        }

        /// <summary>Pitched roof, ridge along X or Z, thick at the eaves, with boards along the gables and a capped ridge.</summary>
        static void Pitched(PropBuilder k, Swatch roof, Swatch gable, float x, float y, float z, float w, float d, float h, bool alongX, float over = 0.4f)
        {
            k.At(x, y, z, alongX ? 90f : 0f, 1f, () =>
            {
                float a = (alongX ? d : w) * 0.5f, b = (alongX ? w : d) * 0.5f, drop = over * h / a, sag = h * k.R(0.04f, 0.12f), thick = roof == Thatch ? 0.34f : 0.14f;
                Vector3 inside = V(0, 0, 0);
                foreach (float s in new[] { -1f, 1f })
                {
                    Vector3 Top(float t, float along) => V(s * (a + over) * t, h - (h + drop) * t + thick - (Mathf.Abs(along) < 0.1f ? sag * (1f - t * 0.4f) : 0f), along);
                    float e = b + over;
                    // Two courses up the slope, kinked where the rafters sag.
                    foreach (float half in new[] { -1f, 1f })
                    {
                        k.Face(roof, Top(0f, 0f), Top(0.55f, 0f), Top(0.55f, half * e), Top(0f, half * e), inside);
                        k.Face(roof, Top(0.55f, 0f), Top(1f, 0f), Top(1f, half * e), Top(0.55f, half * e), inside);
                        k.Face(roof, Top(1f, 0f), Top(1f, half * e), Top(1f, half * e) + Vector3.down * thick, Top(1f, 0f) + Vector3.down * thick, inside);
                        k.Face(Dark, Top(0.02f, half * e) + Vector3.down * thick, Top(1f, half * e) + Vector3.down * thick, Top(1f, 0f) + Vector3.down * thick, Top(0.02f, 0f) + Vector3.down * thick, V(0, h * 4f, 0));
                        k.Bar(roof == Thatch ? Thatch : Wood, Top(0f, half * e) + Vector3.down * thick * 0.5f, Top(1f, half * e) + Vector3.down * thick * 0.5f, thick * 0.62f);
                        if (s > 0f) k.Tri(gable, V(-a, 0, half * b), V(a, 0, half * b), V(0, h, half * b), inside);
                    }
                }
                k.Bar(roof == Thatch ? Wood : roof, V(0, h + thick - 0.02f, -b - over), V(0, h + thick - sag, 0), 0.12f); k.Bar(roof == Thatch ? Wood : roof, V(0, h + thick - sag, 0), V(0, h + thick - 0.02f, b + over), 0.12f);
            });
        }

        static void Chimney(PropBuilder k, float x, float y, float z, float h)
        {
            k.Box(Stone, x, y, z, 0.7f, h, 0.7f, 0.86f, k.R(-0.08f, 0.08f)); k.Box(Paving, x, y + h, z, 0.78f, 0.14f, 0.78f);
            foreach (float s in new[] { -0.16f, 0.16f }) k.Post(Roof, x + s, y + h + 0.14f, z, 0.13f, 0.1f, 0.36f, 6, 0, 0, Dark);
        }

        static void Quoins(PropBuilder k, float w, float h, float z)
        {
            for (float y = 0f; y < h - 0.3f; y += 0.44f) foreach (float s in new[] { -1f, 1f }) k.Box(Paving, s * (w / 2 - 0.13f), y, z, ((int)(y / 0.44f) & 1) == 0 ? 0.42f : 0.28f, 0.4f, 0.12f);
        }

        static void WallLamp(PropBuilder k, float x, float y, float z)
        {
            k.Bar(Metal, x, y + 0.35f, z, x, y + 0.4f, z + 0.35f, 0.03f, -1, 3); k.Post(Metal, x, y + 0.24f, z + 0.35f, 0.15f, 0f, 0.14f, 5); k.Post(Glow, x, y, z + 0.35f, 0.08f, 0.12f, 0.24f, 5);
        }

        /// <summary>Stone below, timber and plaster leaning out above.</summary>
        static void Jettied(PropBuilder k, float w, float d, int floors, Swatch roof, bool gableFront)
        {
            float ground = k.R(2.35f, 2.7f), z = d / 2, out_ = 0f, lean = 0f, y = ground, tilt = k.R(-0.16f, 0.16f);
            k.Box(Stone, 0, -1f, 0, w, ground + 1f, d, 0.985f); Quoins(k, w, ground, z);
            float door = k.R(-0.25f, 0.25f) * w;
            Doorway(k, door, z, Paving, k.Chance(0.5f)); Casement(k, door > 0 ? -w * 0.28f : w * 0.28f, 0.95f, z, 0.8f, 0.85f, true, k.Chance(0.6f));
            WallLamp(k, door + (door > 0 ? -0.95f : 0.95f), 1.65f, z);
            for (int f = 1; f < floors; f++)
            {
                float h = k.R(2.1f, 2.4f); out_ += 0.32f;
                float fw = w + out_ * 0.7f, fd = d + out_, fz = fd / 2 + 0.0f;
                for (int i = 0; i < 4; i++) k.Bar(Wood, -w / 2 + 0.3f + i * (w - 0.6f) / 3f + lean, y - 0.35f, fz - 0.36f, -w / 2 + 0.3f + i * (w - 0.6f) / 3f + lean, y + 0.05f, fz, 0.09f);
                k.Box(Plaster, lean, y, 0, fw, h, fd, 1f, tilt);
                k.At(lean, 0, 0, 0, 1, () => Frame(k, y, fw, h, fz, tilt, 3));
                k.At(lean, 0, 0, 90, 1, () => Frame(k, y, fd, h, fw / 2, 0, 2)); k.At(lean, 0, 0, -90, 1, () => Frame(k, y, fd, h, fw / 2, 0, 2));
                foreach (float s in new[] { -1f, 1f }) if (floors < 3 || s * f > 0 || k.Chance(0.6f)) Casement(k, lean + tilt * 0.4f + s * fw * 0.24f, y + 0.72f, fz, 0.62f, 0.85f, true, k.Chance(0.35f));
                foreach (float s in new[] { -90f, 90f }) k.At(lean, 0, 0, s, 1, () => Casement(k, 0, y + 0.75f, fw / 2, 0.55f, 0.8f, false));
                lean += tilt; y += h;
            }
            float rw = w + out_ * 0.7f, rd = d + out_, rh = (gableFront ? rw : rd) * k.R(0.5f, 0.68f);
            Pitched(k, roof, Plaster, lean, y, 0, rw, rd, rh, !gableFront);
            if (gableFront) { Casement(k, lean, y + rh * 0.22f, rd / 2, 0.5f, 0.6f, false); foreach (float s in new[] { -1f, 1f }) k.Bar(Wood, lean + s * rw * 0.36f, y + 0.1f, rd / 2 + 0.02f, lean, y + rh * 0.78f, rd / 2 + 0.02f, 0.07f); }
            else
            {
                // A dormer looking out over the street.
                float dx = lean + k.R(-0.2f, 0.2f) * rw; k.Box(Plaster, dx, y + rh * 0.25f, rd * 0.26f, 1.1f, 1f, 1.3f); Casement(k, dx, y + rh * 0.25f + 0.25f, rd * 0.26f + 0.65f, 0.45f, 0.5f, false);
                Pitched(k, roof == Thatch ? Thatch : Roof, Plaster, dx, y + rh * 0.25f + 1f, rd * 0.26f, 1.1f, 1.3f, 0.6f, false, 0.2f);
            }
            Chimney(k, lean + rw * (k.Chance(0.5f) ? 0.3f : -0.3f), y + rh * 0.25f, -rd * 0.2f, rh * 0.95f + 0.4f);
        }

        /// <summary>A low cottage under a deep thatch, garden stuff by the door.</summary>
        static void LowCottage(PropBuilder k, float w, float d, Swatch wall, Swatch roof)
        {
            float h = k.R(2.2f, 2.5f), z = d / 2, door = k.R(-0.2f, 0.2f) * w;
            k.Box(Stone, 0, -1f, 0, w + 0.16f, 1.6f, d + 0.16f, 0.97f); k.Box(wall, 0, 0.5f, 0, w, h - 0.5f, d, 1f, k.R(-0.06f, 0.06f));
            Doorway(k, door, z, Wood, false); Casement(k, -w * 0.33f, 0.95f, z, 0.65f, 0.7f, true, true); Casement(k, w * 0.35f, 0.95f, z, 0.65f, 0.7f);
            foreach (float s in new[] { -90f, 90f }) k.At(0, 0, 0, s, 1, () => Casement(k, 0, 1f, w / 2, 0.6f, 0.7f, false));
            foreach (float s in new[] { -1f, 1f }) k.Bar(Wood, s * w / 2, 0.4f, z, s * w / 2, h, z, 0.13f);
            Pitched(k, roof, wall, 0, h, 0, w, d, d * k.R(0.55f, 0.7f), true, 0.5f); Chimney(k, w * 0.36f, h * 0.6f, 0, d * 0.62f + 1.2f);
            Tuft(k, -w * 0.45f, z + 0.35f, 0.5f); k.Blob(Leaf, w * 0.45f, 0.3f, z + 0.4f, 0.5f, 0.45f, 0.4f, 6); k.Blob(Bloom, w * 0.42f, 0.55f, z + 0.7f, 0.12f, 0.1f, 0.1f, 4);
        }

        /// <summary>Round stone tower with a pointed roof.</summary>
        static void RoundTower(PropBuilder k, float r, float h)
        {
            k.Post(Stone, 0, -1f, 0, r * 1.12f, r, h * 0.55f + 1f, 9); k.Post(Paving, 0, h * 0.55f - 0.1f, 0, r * 1.08f, r * 1.08f, 0.28f, 9);
            k.Post(Stone, 0, h * 0.55f, 0, r, r * 0.95f, h * 0.45f, 9); k.Post(Wood, 0, h - 0.3f, 0, r * 0.98f, r * 1.25f, 0.4f, 9);
            k.Post(Roof, 0, h, 0, r * 1.42f, r * 0.62f, r * 1.3f, 9); k.Post(Roof, 0, h + r * 1.3f, 0, r * 0.62f, 0f, r * 1.5f, 9);
            k.Post(Metal, 0, h + r * 2.7f, 0, 0.05f, 0.03f, 1f, 4); k.Sheet(Accent, V(0, h + r * 2.7f + 0.95f, 0), V(0.8f, h + r * 2.7f + 0.75f, 0.1f), V(0.8f, h + r * 2.7f + 0.45f, 0.1f), V(0, h + r * 2.7f + 0.4f, 0));
            Doorway(k, 0, r * 0.99f, Paving, false); Casement(k, 0, h * 0.42f, r * 0.96f, 0.4f, 0.8f, false); Casement(k, 0, h * 0.75f, r * 0.9f, 0.45f, 0.7f, true, true);
            foreach (float a in new[] { -75f, 75f }) k.At(0, 0, 0, a, 1, () => Casement(k, 0, h * 0.6f, r * 0.92f, 0.4f, 0.7f, false));
        }

        /// <summary>Flat-roofed mud-brick house with beam ends, a parapet and shade cloth.</summary>
        static void MudHouse(PropBuilder k, float w, float d, int floors)
        {
            float y = -1f, fw = w, fd = d;
            for (int f = 0; f < floors; f++)
            {
                float h = (f == 0 ? 1f : 0f) + k.R(2.5f, 2.9f), z = fd / 2;
                k.Box(Plaster, 0, y, 0, fw, h, fd, 0.93f); float top = y + h;
                for (int i = 0; i < 5; i++) k.Bar(Wood, -fw * 0.4f + i * fw * 0.2f, top - 0.45f, z - 0.4f, -fw * 0.4f + i * fw * 0.2f, top - 0.45f, z + 0.22f, 0.08f, -1, 5);
                k.Box(Plaster, 0, top, 0, fw * 0.97f, 0.35f, fd * 0.97f, 0.97f, 0, 0, Dirt);
                foreach (float s in new[] { -1f, 1f }) { k.Post(Plaster, s * fw * 0.44f, top + 0.3f, z * 0.88f, 0.24f, 0.05f, 0.45f, 5); k.Post(Plaster, s * fw * 0.44f, top + 0.3f, -z * 0.88f, 0.24f, 0.05f, 0.45f, 5); }
                if (f == 0) { Doorway(k, -fw * 0.2f, z * 0.985f, Paving, false); Casement(k, fw * 0.27f, 1f, z * 0.965f, 0.6f, 0.75f, false); }
                else { Casement(k, -fw * 0.2f, top - h + 0.8f, z * 0.96f, 0.5f, 0.75f, true); Casement(k, fw * 0.22f, top - h + 0.8f, z * 0.96f, 0.5f, 0.75f, true); }
                foreach (float s in new[] { -90f, 90f }) { float fy = f == 0 ? 1.1f : top - h + 0.8f, side = fw / 2 * 0.965f; k.At(0, 0, 0, s, 1, () => Casement(k, 0, fy, side, 0.5f, 0.7f, false)); }
                y = top; fw *= 0.72f; fd *= 0.78f;
            }
            float az = d / 2; k.Sheet(Accent, V(-0.1f * w, 2.35f, az), V(w * 0.48f, 2.35f, az), V(w * 0.5f, 1.95f, az + 1.2f), V(-0.12f * w, 1.95f, az + 1.2f));
            foreach (float x in new[] { -0.12f * w, w * 0.5f }) k.Bar(Wood, x, -0.6f, az + 1.2f, x, 1.97f, az + 1.2f, 0.05f);
            k.Post(Roof, w * 0.32f, 0, az + 0.5f, 0.2f, 0.32f, 0.4f, 7); k.Post(Roof, w * 0.32f, 0.4f, az + 0.5f, 0.32f, 0.16f, 0.25f, 7);
        }

        /// <summary>Planked hut on posts, for shores and marshes.</summary>
        static void Stilted(PropBuilder k, float w, float d, Swatch wall, Swatch roof)
        {
            float f = k.R(0.7f, 1.2f), h = 2.3f, z = d / 2;
            foreach (float x in new[] { -1f, 0f, 1f }) foreach (float s in new[] { -1f, 1f }) k.Bar(Wood, x * w * 0.52f, -2.6f, s * z * 1.15f, x * w * 0.47f, f, s * z, 0.17f, 0.15f, 5);
            k.Box(Plank, 0, f - 0.05f, 0.35f, w + 0.5f, 0.2f, d + 1.3f); k.Box(wall, 0, f + 0.15f, 0, w, h, d, 0.98f, k.R(-0.06f, 0.06f));
            foreach (float s in new[] { -1f, 1f }) k.Bar(Wood, s * w / 2, f, z, s * w / 2, f + h, z, 0.11f);
            k.At(0, f + 0.15f, 0, 0, 1, () => { Doorway(k, -w * 0.22f, z, Wood, false); Casement(k, w * 0.24f, 0.9f, z, 0.6f, 0.7f, true, k.Chance(0.5f)); });
            foreach (float s in new[] { -90f, 90f }) k.At(0, f + 0.15f, 0, s, 1, () => Casement(k, 0, 0.95f, w / 2, 0.55f, 0.65f, false));
            Pitched(k, roof, wall, 0, f + h + 0.1f, 0, w, d, k.R(1.3f, 1.9f), k.Chance(0.5f), 0.45f);
            foreach (float x in new[] { -1f, 1f }) k.Post(Wood, x * (w / 2 + 0.15f), f + 0.1f, z + 0.9f, 0.07f, 0.06f, 0.85f, 5); k.Bar(Wood, -w / 2 - 0.15f, f + 0.9f, z + 0.9f, w / 2 + 0.15f, f + 0.9f, z + 0.9f, 0.05f);
            k.Hoop(Accent, w * 0.42f, f + 1.4f, z + 0.1f, 0.24f, 0.07f, 7); k.Post(Glow, -w * 0.5f, f + 1.7f, z + 0.3f, 0.1f, 0.14f, 0.28f, 5);
        }

        /// <summary>Broad brick workshop with tall windows and a stack.</summary>
        static void Workshop(PropBuilder k, float w, float d, float h)
        {
            float z = d / 2;
            k.Box(Stone, 0, -1f, 0, w, h + 1f, d); foreach (float x in new[] { -0.5f, -0.17f, 0.17f, 0.5f }) k.Box(Paving, x * w, -1f, z, 0.45f, h + 1.1f, 0.3f);
            for (int i = -1; i <= 1; i++) { if (i == 0) { k.Box(Wood, 0, 0, z + 0.03f, w * 0.26f, 2.6f, 0.12f); k.Box(Plank, 0, 0, z + 0.08f, w * 0.22f, 2.4f, 0.1f); } else Casement(k, i * w * 0.33f, 1f, z, w * 0.18f, 1.5f, false, false, Metal); Casement(k, i * w * 0.33f, h * 0.6f, z, w * 0.18f, h * 0.24f, false, false, Metal); }
            Pitched(k, Roof, Stone, 0, h, 0, w, d, d * 0.35f, true, 0.3f);
            k.Post(Stone, w * 0.36f, h * 0.5f, -d * 0.25f, 0.65f, 0.42f, h * 0.9f + 1.5f, 8, 0, 0, Dark); k.Post(Accent, w * 0.36f, h * 1.4f + 1.1f, -d * 0.25f, 0.52f, 0.52f, 0.3f, 8);
            k.Bar(Wood, 0, h - 0.3f, z - 0.2f, 0, h, z + 1.5f, 0.1f); k.Bar(Dark, 0, h, z + 1.4f, 0, h - 1.4f, z + 1.4f, 0.03f); k.Box(Plank, 0, h - 2.1f, z + 1.4f, 0.7f, 0.7f, 0.7f);
            k.Bar(Metal, -w * 0.45f, 0, z + 0.25f, -w * 0.45f, h, z + 0.25f, 0.12f, -1, 6);
        }

        /// <summary>Clean stacked storeys with lit bands and planted ledges.</summary>
        static void Stacked(PropBuilder k, float w, float d, int floors)
        {
            float y = -1f, x = 0f, fw = w, fd = d;
            for (int f = 0; f < floors; f++)
            {
                float h = k.R(2.6f, 3.4f) + (f == 0 ? 1f : 0f), z = fd / 2; var skin = f % 2 == 0 ? Paving : Trim;
                k.Box(skin, x, y, 0, fw, h, fd); k.Box(Metal, x, y + h, 0, fw + 0.35f, 0.18f, fd + 0.35f); k.Box(Glow, x, y + h - 0.16f, 0, fw + 0.1f, 0.1f, fd + 0.1f);
                float px = x, py = y + (f == 0 ? 1.4f : 0.6f), ph = h - (f == 0 ? 2f : 1.1f), bw = fw, bz = z;
                for (int i = 0; i < 3; i++) { Panel(k, k.Chance(0.6f) ? Water : Glow, px - bw * 0.31f + i * bw * 0.31f, py, bz + 0.03f, bw * 0.25f, ph); Panel(k, Dark, px - bw * 0.31f + i * bw * 0.31f, py - 0.1f, bz + 0.015f, bw * 0.28f, ph + 0.2f); }
                foreach (float s in new[] { -90f, 90f }) k.At(px, 0, 0, s, 1, () => { Panel(k, Dark, 0, py - 0.1f, bw / 2 + 0.015f, fd * 0.72f, ph + 0.2f); Panel(k, Water, 0, py, bw / 2 + 0.03f, fd * 0.66f, ph); });
                if (k.Chance(0.5f)) for (int i = 0; i < 4; i++) k.Blob(i % 2 == 0 ? Leaf : Bloom, px - bw * 0.3f + i * bw * 0.2f, y + h + 0.3f, z - 0.05f, 0.35f, 0.3f, 0.3f, 5);
                y += h + 0.18f; x += k.R(-0.25f, 0.25f); fw *= k.R(0.84f, 1f); fd *= k.R(0.84f, 1f);
            }
            k.Post(Metal, x + fw * 0.25f, y, 0, 0.08f, 0.04f, 2.2f, 5); k.Blob(Glow, x + fw * 0.25f, y + 2.2f, 0, 0.14f, 0.14f, 0.14f, 5); k.Box(Metal, x - fw * 0.2f, y, 0, 1.1f, 0.7f, 0.9f);
        }

        static void AddHouses()
        {
            Add("jettyhouse", 5.4f, 5.4f, k => Jettied(k, 4.3f, 4.2f, 2, Roof, true));
            Add("longhouse", 7f, 5.2f, k => Jettied(k, 5.9f, 4f, 2, Roof, false));
            Add("tallhouse", 5f, 5.4f, k => Jettied(k, 3.7f, 4f, 3, Roof, true));
            Add("thatchhouse", 6.6f, 5.2f, k => Jettied(k, 5.4f, 4f, 2, Thatch, false));
            Add("thatchcot", 6.4f, 5.4f, k => LowCottage(k, 5f, 3.9f, Plaster, Thatch));
            Add("stonecot", 6.4f, 5.4f, k => LowCottage(k, 5f, 3.9f, Stone, Roof));
            Add("roundtower", 5f, 5f, k => RoundTower(k, 1.65f, k.R(6.5f, 9.5f)));
            Add("mudhouse", 6f, 6.6f, k => MudHouse(k, 5f, 4.6f, k.Chance(0.6f) ? 2 : 1));
            Add("mudtower", 4.6f, 5.6f, k => MudHouse(k, 3.8f, 3.8f, 3));
            Add("stilted", 5.6f, 6.4f, k => Stilted(k, 4f, 3.4f, Plank, Thatch));
            Add("boathouse", 6f, 6.4f, k => Stilted(k, 4.6f, 3.4f, Trim, Roof));
            Add("workshop", 8.4f, 7f, k => Workshop(k, 7.4f, 5f, k.R(5f, 6.5f)));
            Add("stacked", 6.6f, 6.6f, k => Stacked(k, 5.4f, 5f, k.Rng.Next(3, 6)));
            Add("snowhouse", 6.8f, 5.6f, k =>
            {
                // Logs over stone, and a white second roof lying on the first.
                float w = 5.2f, d = 4.2f, z = d / 2, h = 3.4f;
                k.Box(Stone, 0, -1f, 0, w + 0.2f, 1.9f, d + 0.2f); k.Box(Plank, 0, 0.9f, 0, w, h - 0.9f, d);
                foreach (float s in new[] { -1f, 1f }) { for (int i = 0; i < 5; i++) k.Bar(Bark, s * w / 2, 1.1f + i * 0.5f, z - 0.3f, s * w / 2, 1.1f + i * 0.5f, z + 0.3f, 0.17f, -1, 6); }
                Doorway(k, -0.9f, z, Wood, true); Casement(k, 1.1f, 1.2f, z, 0.8f, 0.85f, true, true); WallLamp(k, 0.1f, 1.7f, z);
                foreach (float s in new[] { -90f, 90f }) k.At(0, 0, 0, s, 1, () => Casement(k, 0, 1.4f, w / 2, 0.6f, 0.75f, false));
                Pitched(k, Roof, Plank, 0, h, 0, w, d, 2.5f, false, 0.65f); Pitched(k, Pale, Pale, 0, h + 0.24f, 0, w * 0.98f, d, 2.5f, false, 0.45f);
                Casement(k, 0, h + 0.6f, z, 0.5f, 0.6f, true); Chimney(k, 1.3f, h + 0.6f, -0.8f, 2.8f); k.Blob(Pale, 1.3f, h + 3.9f, -0.8f, 0.42f, 0.2f, 0.42f, 6);
                for (int i = 0; i < 4; i++) k.Bar(Bark, 1.4f + (i % 2) * 0.12f, 0.15f + i * 0.22f, z + 0.35f, 2.5f, 0.15f + i * 0.22f, z + 0.35f, 0.12f, -1, 6);
            });
            Add("shopfront", 6f, 5.8f, k =>
            {
                float w = 5f, d = 4.4f, z = d / 2;
                k.Box(Stone, 0, -1f, 0, w, 3.8f, d); k.Box(Wood, 0, 0.75f, z + 0.02f, w * 0.92f, 1.6f, 0.14f); Panel(k, Glow, -w * 0.12f, 0.95f, z + 0.1f, w * 0.6f, 1.2f);
                for (int i = 0; i < 4; i++) Panel(k, Wood, -w * 0.42f + i * w * 0.2f, 0.95f, z + 0.12f, 0.09f, 1.2f);
                k.Box(Plank, -w * 0.12f, 0.1f, z + 0.55f, w * 0.62f, 0.75f, 0.7f); for (int i = 0; i < 6; i++) k.Blob(i % 3 == 0 ? Bloom : i % 3 == 1 ? Leaf : Petal, -w * 0.38f + i * 0.5f, 0.95f, z + 0.55f, 0.24f, 0.18f, 0.24f, 5);
                Doorway(k, w * 0.36f, z, Wood, false);
                for (int i = 0; i < 7; i++) { float x = -w * 0.5f + i * w / 7f; var s = i % 2 == 0 ? Accent : Pale; k.Sheet(s, V(x, 2.75f, z), V(x + w / 7f, 2.75f, z), V(x + w / 7f, 2.25f, z + 1.35f), V(x, 2.25f, z + 1.35f)); k.Sheet(s, V(x, 2.25f, z + 1.35f), V(x + w / 7f, 2.25f, z + 1.35f), V(x + w / 7f, 1.98f, z + 1.36f), V(x + w / 14f, 1.9f, z + 1.36f)); }
                k.Box(Plaster, 0.05f, 2.8f, 0.1f, w + 0.2f, 2.3f, d + 0.2f); k.At(0.05f, 0, 0.1f, 0, 1, () => { Frame(k, 2.8f, w + 0.2f, 2.3f, z + 0.1f, 0, 4); foreach (float x in new[] { -1.5f, 0f, 1.5f }) Casement(k, x, 3.5f, z + 0.1f, 0.6f, 0.85f, true, x == 0f); });
                foreach (float s in new[] { -90f, 90f }) k.At(0, 0, 0, s, 1, () => Casement(k, 0, 3.5f, w / 2 + 0.1f, 0.55f, 0.8f, false));
                Pitched(k, Roof, Plaster, 0.05f, 5.1f, 0.1f, w + 0.2f, d + 0.2f, 2.3f, true); Chimney(k, -1.6f, 5.4f, -0.8f, 2.6f);
                k.Bar(Metal, -w * 0.47f, 3.3f, z, -w * 0.47f, 3.35f, z + 1.2f, 0.04f); k.Box(Plank, -w * 0.47f, 2.75f, z + 0.85f, 0.08f, 0.5f, 0.6f); k.Post(Accent, -w * 0.47f + 0.06f, 2.86f, z + 0.85f, 0.08f, 0.16f, 0.24f, 4);
            });
            Add("barn", 7.4f, 7f, k =>
            {
                float w = 5.8f, d = 5.6f, h = 3.4f, z = d / 2;
                k.Box(Stone, 0, -1f, 0, w + 0.1f, 1.6f, d + 0.1f); k.Box(Trim, 0, 0.6f, 0, w, h - 0.6f, d); Frame(k, 0.6f, w, h - 0.6f, z, 0, 4);
                k.Box(Wood, 0, 0, z + 0.03f, 2.5f, 2.7f, 0.12f); foreach (float s in new[] { -0.6f, 0.6f }) { k.Box(Plank, s, 0, z + 0.08f, 1.1f, 2.5f, 0.12f); k.Bar(Pale, s - 0.45f, 0.2f, z + 0.17f, s + 0.45f, 2.3f, z + 0.17f, 0.06f); }
                Pitched(k, Roof, Trim, 0, h, 0, w, d, 2.7f, false); Panel(k, Dark, 0, h + 0.5f, z + 0.03f, 0.9f, 0.9f); k.Post(Thatch, 0, h + 0.5f, z + 0.1f, 0.4f, 0.1f, 0.4f, 6);
                k.Post(Thatch, 2.4f, -0.1f, z + 0.7f, 0.7f, 0.5f, 0.7f, 7); k.Post(Thatch, 2.4f, 0.6f, z + 0.7f, 0.5f, 0.05f, 0.4f, 7);
            });
            Add("ruinhouse", 6f, 5f, k =>
            {
                float w = 5f, d = 3.8f;
                for (int i = 0; i < 6; i++) { float x = -w / 2 + 0.42f + i * 0.83f, h = 1.2f + Mathf.Abs(i - 2.6f) * k.R(0.5f, 1f); if (i == 3) h = 0.4f; k.Box(Stone, x, -1f, d / 2, 0.86f, h + 1f, 0.55f, 0.96f); }
                foreach (float s in new[] { -1f, 1f }) for (int i = 0; i < 4; i++) k.Box(Stone, s * (w / 2 - 0.2f), -1f, d / 2 - 0.7f - i * 0.86f, 0.55f, k.R(2f, 4.6f), 0.88f, 0.96f);
                k.Box(Stone, 0, -1f, -d / 2, w, k.R(3.4f, 5f), 0.55f); k.Box(Wood, 0.1f, 2.1f, -d / 2 + 0.32f, w * 0.8f, 0.22f, 0.2f); Panel(k, Dark, -1f, 0.9f, -d / 2 + 0.3f, 0.7f, 1.1f);
                k.Bar(Wood, -1.8f, 0f, 0.4f, 0.6f, 2.8f, -1.2f, 0.12f); k.Blob(Leaf, w * 0.35f, 2.4f, d * 0.2f, 0.8f, 0.6f, 0.7f, 6); k.Blob(Leaf, -w * 0.4f, 0.4f, d / 2 + 0.35f, 0.7f, 0.55f, 0.5f, 6); k.Blob(Rock, 0.6f, 0.05f, d / 2 + 0.6f, 0.45f, 0.35f, 0.4f, 5, 0.3f);
            });
            Add("templefront", 7f, 5f, k =>
            {
                k.Box(Paving, 0, -1f, 0, 6.6f, 1.35f, 4.6f); k.Box(Paving, 0, 0.35f, 0, 6f, 0.3f, 4f); k.Box(Stone, 0, 0.65f, -0.8f, 5f, 3.6f, 2f);
                for (int i = 0; i < 4; i++) { float x = -2.25f + i * 1.5f, h = i == 2 && k.Chance(0.5f) ? 2f : 3.6f; k.Box(Paving, x, 0.65f, 1.4f, 0.85f, 0.25f, 0.85f); k.Post(Paving, x, 0.9f, 1.4f, 0.36f, 0.3f, h - 0.5f, 8); if (h > 3f) k.Box(Paving, x, h + 0.4f, 1.4f, 0.8f, 0.25f, 0.8f); }
                k.Box(Paving, 0, 4.25f, 0.2f, 5.8f, 0.6f, 3.6f); Pitched(k, Roof, Stone, 0, 4.85f, 0.2f, 5.6f, 3.4f, 1.3f, false, 0.25f);
                Panel(k, Dark, 0, 0.65f, 0.22f, 1.3f, 2.5f); k.Post(Accent, 0, 5.05f, 1.93f, 0.4f, 0.3f, 0.5f, 6); k.Post(Glow, -1.1f, 0.65f, 0.6f, 0.2f, 0.32f, 0.7f, 6); k.Post(Glow, 1.1f, 0.65f, 0.6f, 0.2f, 0.32f, 0.7f, 6);
            });
            Add("cavehouse", 6.6f, 5f, k =>
            {
                // A front built into living rock.
                k.Post(Rock, 0, -1f, -0.7f, 2.3f, 1.5f, k.R(5f, 7f), 7, 0.2f, -0.4f); k.Blob(Rock, 2f, 0.4f, -0.2f, 1.1f, 1.3f, 1.1f, 6, 0.3f); k.Blob(Rock, -2f, 0.3f, -0.3f, 1.1f, 1.6f, 1.1f, 6, 0.3f);
                k.Box(Stone, 0, -1f, 1f, 3.1f, 3.7f, 1.4f, 0.94f); Doorway(k, -0.4f, 1.66f, Paving, true); Casement(k, 0.95f, 1.1f, 1.62f, 0.5f, 0.6f, false); WallLamp(k, -1.25f, 1.6f, 1.62f);
                Pitched(k, Roof, Stone, 0, 2.7f, 1f, 3f, 1.4f, 0.9f, true, 0.3f);
            });
            Add("greenhouse", 6.4f, 5.4f, k =>
            {
                float w = 5.2f, d = 4.2f, z = d / 2;
                k.Box(Paving, 0, -1f, 0, w, 1.7f, d); k.Box(Water, 0, 0.7f, 0, w * 0.96f, 1.8f, d * 0.96f); foreach (float s in new[] { 0f, 90f, -90f }) k.At(0, 0, 0, s, 1, () => { for (int i = 0; i < 5; i++) { float ww = s == 0f ? w : d; k.Box(Metal, -ww / 2 + 0.05f + i * (ww - 0.1f) / 4f, 0.7f, (s == 0f ? d : w) / 2 - 0.05f, 0.09f, 1.8f, 0.1f); } });
                Pitched(k, Water, Water, 0, 2.5f, 0, w, d, 1.7f, true, 0.15f); for (int i = 0; i < 5; i++) k.Blob(i % 2 == 0 ? Leaf : Bloom, -1.9f + i * 0.95f, 0.35f, z + 0.35f, 0.42f, 0.4f, 0.35f, 5);
            });
        }

        // ---- things that reach over the track ----

        /// <summary>Names BuildOver understands.</summary>
        public static readonly string[] Overs = { "beamgate", "stonearch", "gatehouse", "footbridge", "bunting", "lanterns", "laundry", "boughs", "vines", "rockspan", "ribspan", "rootspan", "icespan", "gantry", "pipespan", "coralspan", "crystalspan", "webspan" };

        /// <summary>
        /// Spans the track from -reach to reach on X with nothing lower than clear. The feet stand outside, at the given
        /// ground heights. All heights are above the lane.
        /// </summary>
        public static void BuildOver(PropBuilder k, string name, float reach, float clear, float left, float right)
        {
            float w = reach * 2f, foot = Mathf.Min(left, right) - 1.2f;
            float Down(float s) => (s < 0f ? left : right) - 1.2f;
            void Legs(Swatch s, float r, float top) { foreach (float x in new[] { -1f, 1f }) k.Box(s, x * (reach + r), Down(x), 0, r * 2f, top - Down(x), r * 2f, 0.92f); }
            void Line(Swatch rope, int n, float y, float sag, System.Action<float, float, int> hang)
            {
                float At(float t) => y - Mathf.Sin(t * Mathf.PI) * sag;
                for (int i = 0; i < n; i++) { float a = i / (float)n, b = (i + 1f) / n; k.Bar(rope, -reach + a * w, At(a), 0, -reach + b * w, At(b), 0, 0.035f, -1, 3); if (i > 0) hang(-reach + a * w, At(a), i); }
            }
            void Poles(float top) { foreach (float x in new[] { -1f, 1f }) { k.Post(Wood, x * (reach + 0.1f), Down(x), 0, 0.2f, 0.12f, top + 0.4f - Down(x), 6); k.Post(Accent, x * (reach + 0.1f), top + 0.4f, 0, 0.18f, 0f, 0.35f, 5); } }
            void Arc(int n, float rise, System.Func<float, float> thick, System.Func<int, Swatch> skin, float z = 0f)
            {
                Vector3 P(float t) => V(-Mathf.Cos(t * Mathf.PI) * (reach + 0.9f), clear + 0.6f + thick(t) + (Mathf.Sin(t * Mathf.PI) - 1f) * rise * 0f + Mathf.Sin(t * Mathf.PI) * rise, z);
                for (int i = 0; i < n; i++) { float a = i / (float)n, b = (i + 1f) / n; k.Bar(skin(i), P(a), P(b), thick(a), thick(b), 6); }
                foreach (float x in new[] { -1f, 1f }) { Vector3 top = P(x < 0 ? 0f : 1f); k.Bar(skin(0), V(x * (reach + 1.5f), Down(x), z), top, thick(0f) * 1.5f, thick(0f), 6); }
            }
            switch (name)
            {
                case "beamgate":
                    Legs(Stone, 0.55f, 1.6f);
                    foreach (float x in new[] { -1f, 1f }) { k.Box(Wood, x * (reach + 0.55f), 1.6f, 0, 0.55f, clear - 1f, 0.55f); k.Bar(Wood, x * (reach + 0.3f), clear - 0.6f, 0, x * (reach - 1f), clear + 0.55f, 0, 0.15f); }
                    k.Box(Wood, 0, clear + 0.45f, 0, w + 2.4f, 0.5f, 0.55f); k.Box(Plank, 0, clear + 0.95f, 0, w + 1.6f, 0.75f, 0.4f);
                    Pitched(k, Roof, Plank, 0, clear + 1.7f, 0, w + 2f, 1.5f, 0.9f, true, 0.35f);
                    foreach (float x in new[] { -0.3f, 0.3f }) { k.Bar(Dark, x * w, clear + 0.5f, 0, x * w, clear + 0.38f, 0, 0.03f); k.Post(Glow, x * w, clear + 0.08f, 0, 0.14f, 0.2f, 0.32f, 6); }
                    k.Box(Accent, 0, clear + 1f, 0.24f, 1.1f, 0.62f, 0.08f); k.Box(Accent, 0, clear + 1f, -0.24f, 1.1f, 0.62f, 0.08f);
                    break;
                case "stonearch":
                    Arc(9, 1.5f, t => 0.55f, i => i == 4 ? Paving : Stone, -0.45f); Arc(9, 1.5f, t => 0.55f, i => i == 4 ? Paving : Stone, 0.45f);
                    k.Blob(Leaf, reach * 0.8f, clear + 1.6f, 0.6f, 1f, 0.5f, 0.7f, 6); k.Blob(Leaf, -reach * 0.9f, clear + 1.2f, 0.4f, 0.8f, 0.6f, 0.8f, 6);
                    for (int i = 0; i < 5; i++) k.Bar(Leaf, reach * (0.55f + i * 0.1f), clear + 1.3f, 0.95f, reach * (0.55f + i * 0.1f), clear + k.R(0f, 0.6f), 0.95f, 0.06f, 0.02f, 3);
                    break;
                case "gatehouse":
                    foreach (float x in new[] { -1f, 1f }) k.At(x * (reach + 1.9f), 0, 0, 0, 1, () =>
                    {
                        float low = Down(x), top = clear + 3.4f;
                        k.Box(Stone, 0, low, 0, 3.4f, top - low, 3.6f, 0.95f); k.Box(Paving, 0, clear - 0.2f, 0, 3.6f, 0.3f, 3.8f);
                        k.Post(Roof, 0, top, 0, 2.7f, 1.1f, 1.7f, 4); k.Post(Roof, 0, top + 1.7f, 0, 1.1f, 0f, 1.5f, 4);
                        foreach (float t in new[] { 0f, 180f }) k.At(0, 0, 0, t, 1, () => { Casement(k, 0, clear + 1f, 1.72f, 0.6f, 1f, true, true); Casement(k, 0, 2.2f, 1.75f, 0.35f, 0.8f, false); });
                        k.Sheet(Accent, V(-0.5f, clear - 0.4f, 1.85f), V(0.5f, clear - 0.4f, 1.85f), V(0.5f, 2f, 1.95f), V(-0.5f, 2f, 1.95f)); k.Sheet(Accent, V(-0.5f, clear - 0.4f, -1.85f), V(0.5f, clear - 0.4f, -1.85f), V(0.5f, 2f, -1.95f), V(-0.5f, 2f, -1.95f));
                    });
                    k.Box(Wood, 0, clear, 0, w + 1f, 0.4f, 2.6f); k.Box(Plaster, 0, clear + 0.4f, 0, w + 0.6f, 2.1f, 2.4f);
                    foreach (float t in new[] { 0f, 180f }) k.At(0, 0, 0, t, 1, () => { Frame(k, clear + 0.4f, w + 0.4f, 2.1f, 1.22f, 0, 5); for (int i = -1; i <= 1; i++) Casement(k, i * w * 0.2f, clear + 1.05f, 1.2f, 0.6f, 0.8f, true, i == 0); });
                    Pitched(k, Roof, Plaster, 0, clear + 2.5f, 0, w + 0.6f, 2.4f, 1.5f, true, 0.35f);
                    break;
                case "footbridge":
                    foreach (float x in new[] { -1f, 1f }) { foreach (float z in new[] { -0.7f, 0.7f }) k.Bar(Wood, x * (reach + 1f), Down(x), z * 1.4f, x * (reach + 0.7f), clear + 1.4f, z, 0.17f, 0.14f, 5); k.Bar(Wood, x * (reach + 0.9f), 1f, -0.9f, x * (reach + 0.8f), clear, 0.8f, 0.08f); k.Bar(Wood, x * (reach + 0.7f), clear - 1f, 0, x * (reach - 1.2f), clear + 0.2f, 0, 0.14f); }
                    k.Box(Plank, 0, clear + 0.2f, 0, w + 2.6f, 0.22f, 1.7f);
                    foreach (float z in new[] { -0.8f, 0.8f }) { for (int i = 0; i <= 8; i++) k.Box(Wood, -reach + w * i / 8f, clear + 0.4f, z, 0.1f, 0.85f, 0.1f); k.Bar(Wood, -reach - 1f, clear + 1.25f, z, reach + 1f, clear + 1.25f, z, 0.07f); k.Bar(Wood, -reach - 1f, clear + 0.85f, z, reach + 1f, clear + 0.85f, z, 0.05f); }
                    for (int i = 0; i < 3; i++) k.Box(i == 1 ? Accent : Bloom, -w * 0.25f + i * w * 0.25f, clear + 0.45f, 0.87f, 0.9f, 0.6f, 0.04f);
                    break;
                case "bunting":
                    Poles(clear + 1.6f);
                    Line(Thatch, Mathf.Clamp((int)(w / 0.7f), 8, 34), clear + 1.6f, 1.1f, (x, y, i) => { var s = i % 4 == 0 ? Accent : i % 4 == 1 ? Pale : i % 4 == 2 ? Bloom : Petal; k.Sheet(s, V(x - 0.27f, y, 0), V(x + 0.27f, y, 0), V(x, y - 0.5f, 0.05f), V(x, y - 0.5f, 0.05f)); });
                    break;
                case "lanterns":
                    Poles(clear + 1.7f);
                    Line(Dark, Mathf.Clamp((int)(w / 1.5f), 6, 18), clear + 1.7f, 0.9f, (x, y, i) => { k.Bar(Dark, x, y, 0, x, y - 0.15f, 0, 0.02f, -1, 3); k.Post(i % 3 == 0 ? Accent : Glow, x, y - 0.42f, 0, 0.13f, 0.24f, 0.15f, 7); k.Post(i % 3 == 0 ? Accent : Glow, x, y - 0.27f, 0, 0.24f, 0.12f, 0.15f, 7); k.Post(Wood, x, y - 0.13f, 0, 0.13f, 0.1f, 0.05f, 6); });
                    break;
                case "laundry":
                    Poles(clear + 1.9f);
                    Line(Thatch, Mathf.Clamp((int)(w / 1.1f), 6, 22), clear + 1.9f, 0.6f, (x, y, i) => { if (i % 5 == 0) return; float h = i % 3 == 0 ? 1f : 0.7f; k.Sheet(i % 3 == 0 ? Pale : i % 3 == 1 ? Accent : Trim, V(x - 0.36f, y, 0), V(x + 0.36f, y, 0), V(x + 0.33f, y - h, 0.12f), V(x - 0.33f, y - h + 0.1f, 0.12f)); });
                    break;
                case "boughs":
                    foreach (float x in new[] { -1f, 1f })
                    {
                        Vector3 root = V(x * (reach + 1.6f), Down(x), 0), knee = V(x * (reach + 1.2f), clear * 0.6f, 0.2f), bow = V(x * reach * 0.62f, clear + 1.7f, 0f), tip = V(x * reach * 0.1f, clear + 2.1f, -0.2f);
                        k.Bar(Bark, root, knee, 0.75f, 0.5f, 7); k.Bar(Bark, knee, bow, 0.5f, 0.32f, 6); k.Bar(Bark, bow, tip, 0.32f, 0.16f, 5);
                        for (int i = 0; i < 6; i++) { float t = i / 5f, r = k.R(1.1f, 1.6f); k.Blob(Leaf, Mathf.Lerp(x * (reach + 1.6f), x * 0.8f, t), clear + 1.75f + k.R(0f, 0.9f) + r * 0.5f, k.R(-0.9f, 0.9f), r, r * 0.72f, r, 7, 0.25f); }
                    }
                    break;
                case "vines":
                    foreach (float x in new[] { -1f, 1f }) { k.Post(Bark, x * (reach + 0.9f), Down(x), 0, 0.7f, 0.4f, clear + 2.2f - Down(x), 7); k.Blob(Leaf, x * (reach + 0.7f), clear + 2.5f, 0, 1.9f, 1.1f, 1.8f, 7); }
                    Line(Leaf, 10, clear + 2.2f, 0.9f, (x, y, i) => { k.Blob(i % 2 == 0 ? Leaf : Hedge, x, y + 0.1f, 0, 0.75f, 0.42f, 0.6f, 6); k.Bar(Leaf, x, y, 0.1f, x + 0.1f, Mathf.Max(clear - 0.1f, y - k.R(0.4f, 1.2f)), 0.1f, 0.06f, 0.02f, 3); if (i % 3 == 0) k.Blob(Bloom, x + 0.2f, y - 0.1f, 0.5f, 0.2f, 0.17f, 0.15f, 5); });
                    break;
                case "rockspan": Arc(7, 1.4f, t => 1.15f - 0.45f * Mathf.Sin(t * Mathf.PI) + 0.12f * Mathf.Sin(t * 19f), i => Rock); k.Blob(Grass, 0, clear + 3.3f, 0, 1.6f, 0.25f, 0.9f, 7); break;
                case "ribspan": for (int i = -1; i <= 1; i++) Arc(8, 1.8f, t => 0.34f - 0.12f * Mathf.Sin(t * Mathf.PI), j => Pale, i * 1.7f); k.Bar(Pale, 0, clear + 2.9f, -2.4f, 0, clear + 2.9f, 2.4f, 0.3f, 0.2f, 6); break;
                case "rootspan": Arc(8, 1.7f, t => 0.62f - 0.2f * Mathf.Sin(t * Mathf.PI), i => Bark, 0f); Arc(7, 2.1f, t => 0.3f, i => Bark, 0.9f); Arc(7, 1.3f, t => 0.25f, i => Bark, -0.8f); for (int i = 0; i < 6; i++) k.Blob(i % 2 == 0 ? Leaf : Grass, -reach * 0.8f + i * reach * 0.32f, clear + 2.5f, k.R(-0.4f, 0.4f), 0.7f, 0.35f, 0.6f, 6); break;
                case "icespan": Arc(7, 1.5f, t => 0.95f - 0.35f * Mathf.Sin(t * Mathf.PI), i => i % 2 == 0 ? Water : Pale); for (int i = 0; i < 7; i++) { float x = -reach * 0.75f + i * reach * 0.25f, h = k.R(0.4f, 0.9f); k.Post(Pale, x, clear + 0.9f - h + Mathf.Cos(x / reach * 1.5f) * 0.8f, 0.2f, 0f, 0.15f, h, 5); } break;
                case "coralspan": Arc(8, 1.5f, t => 0.7f - 0.2f * Mathf.Sin(t * Mathf.PI), i => i % 2 == 0 ? Bloom : Petal); for (int i = 0; i < 8; i++) { float x = -reach * 0.8f + i * reach * 0.23f; k.Post(i % 2 == 0 ? Accent : Bloom, x, clear + 2.1f, 0, 0.14f, 0.24f, k.R(0.6f, 1.4f), 6, k.R(-0.3f, 0.3f), 0, Dark); } break;
                case "crystalspan": Arc(7, 1.4f, t => 0.8f - 0.25f * Mathf.Sin(t * Mathf.PI), i => Rock); for (int i = 0; i < 9; i++) { float x = -reach * 0.85f + i * reach * 0.21f; k.Post(i % 2 == 0 ? Glow : Petal, x, clear + 2f, 0, 0.26f, 0f, k.R(0.8f, 1.9f), 5, x / reach * 0.6f); } break;
                case "webspan": foreach (float x in new[] { -1f, 1f }) k.Bar(Bark, x * (reach + 1.4f), Down(x), 0, x * (reach + 0.2f), clear + 3.4f, 0, 0.5f, 0.15f, 6); for (int j = 0; j < 3; j++) { float y = clear + 1.2f + j * 0.8f; for (int i = 0; i < 8; i++) { float a = i / 8f, b = (i + 1) / 8f; k.Bar(Pale, -reach + a * w, y - Mathf.Sin(a * Mathf.PI) * 0.5f, 0, -reach + b * w, y - Mathf.Sin(b * Mathf.PI) * 0.5f, 0, 0.04f, -1, 3); } } for (int i = 1; i < 8; i++) { float x = -reach + w * i / 8f, s = Mathf.Sin(i / 8f * Mathf.PI) * 0.5f; k.Bar(Pale, x, clear + 1.2f - s, 0, x, clear + 2.8f - s, 0, 0.03f, -1, 3); if (i % 3 == 0) k.Post(Glow, x, clear + 0.8f - s, 0, 0.1f, 0.2f, 0.4f, 6); } break;
                case "gantry":
                    foreach (float x in new[] { -1f, 1f }) { k.Box(Metal, x * (reach + 0.7f), Down(x), 0, 0.8f, clear + 1.6f - Down(x), 0.8f, 0.85f); k.Box(Glow, x * (reach + 0.7f), 0.6f, 0, 0.5f, clear - 0.6f, 0.86f); }
                    foreach (float z in new[] { -0.4f, 0.4f }) { k.Bar(Metal, -reach - 0.7f, clear + 0.35f, z, reach + 0.7f, clear + 0.35f, z, 0.1f); k.Bar(Metal, -reach - 0.7f, clear + 1.45f, z, reach + 0.7f, clear + 1.45f, z, 0.1f); int n = Mathf.Max(4, (int)(w / 1.6f)); for (int i = 0; i < n; i++) k.Bar(Metal, -reach + w * i / n, clear + (i % 2 == 0 ? 0.35f : 1.45f), z, -reach + w * (i + 1) / n, clear + (i % 2 == 0 ? 1.45f : 0.35f), z, 0.05f); }
                    foreach (float z in new[] { -0.55f, 0.55f }) { k.Box(Dark, 0, clear + 0.3f, z, Mathf.Min(7f, w * 0.6f), 1.5f, 0.16f); for (int i = 0; i < 3; i++) k.Box(i == 1 ? Accent : Glow, 0, clear + 0.55f + i * 0.4f, z + Mathf.Sign(z) * 0.06f, Mathf.Min(6f, w * 0.5f) * (1f - i * 0.22f), 0.18f, 0.1f); }
                    k.Box(Glow, 0, clear + 0.18f, 0, w, 0.08f, 0.2f);
                    break;
                case "pipespan":
                    foreach (float z in new[] { -0.6f, 0.55f }) { float r = z < 0 ? 0.55f : 0.35f; var s = z < 0 ? Metal : Accent; k.Bar(s, -reach - 1f, clear + 0.8f, z, reach + 1f, clear + 0.8f, z, r, -1, 8); foreach (float x in new[] { -1f, 1f }) k.Bar(s, x * (reach + 1f), Down(x), z, x * (reach + 1f), clear + 0.8f, z, r, -1, 8); for (int i = 0; i <= 4; i++) k.Bar(Metal, -reach + i * w / 4f - 0.12f, clear + 0.8f, z, -reach + i * w / 4f + 0.12f, clear + 0.8f, z, r + 0.13f, -1, 8); }
                    k.Post(Metal, reach * 0.3f, clear + 1.3f, -0.6f, 0.07f, 0.07f, 0.6f, 5); k.Hoop(Accent, reach * 0.3f, clear + 2.2f, -0.6f, 0.35f, 0.06f, 8);
                    break;
            }
        }
    }
}
