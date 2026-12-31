using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Board
{
    /// <summary>The two other rides: a BMX and the Moonboard. Both wear the colours bought in the shop.</summary>
    internal sealed partial class BoardModel
    {
        public const float TyreRadius = 0.25f, CrankHeight = 0.29f, CrankLength = 0.15f, PedalSide = 0.14f;
        static readonly Vector3 Head = new Vector3(0f, 0.6f, 0.27f), Seat = new Vector3(0f, 0.57f, -0.2f), Crank = new Vector3(0f, CrankHeight, -0.02f);
        static readonly Vector3 FrontHub = new Vector3(0f, TyreRadius, 0.46f), RearHub = new Vector3(0f, TyreRadius, -0.46f);
        static readonly Vector3 GripFromHead = new Vector3(0.3f, 0.29f, -0.03f);

        RiderClass rider;
        Transform bars, cranks, frame;
        Quaternion barTurn = Quaternion.identity, whip = Quaternion.identity;

        public bool IsBike => rider == RiderClass.BMX;

        public void SetRider(RiderClass value) { if (rider != value) { rider = value; reversed = false; Rebuild(); } }

        /// <summary>Where a hand holds the bars, in board space. Side is -1 or 1.</summary>
        public Vector3 Grip(float side) => Head + barTurn * new Vector3(side * GripFromHead.x, GripFromHead.y, GripFromHead.z);

        public static Vector3 Pedal(float side, float angle)
        {
            float a = (angle + (side < 0f ? 0f : 180f)) * Mathf.Deg2Rad;
            return Crank + new Vector3(side * PedalSide, -Mathf.Sin(a) * CrankLength + 0.02f, Mathf.Cos(a) * CrankLength);
        }

        /// <summary>Bars turn under the hands; the frame whips round the steering tube while the bars stay put.</summary>
        public void TurnBike(float barAngle, float whipAngle, float crankAngle)
        {
            if (!IsBike) return;
            barTurn = Quaternion.Euler(0f, barAngle, 0f);
            whip = Quaternion.Euler(0f, whipAngle, 0f);
            bars.localRotation = barTurn;
            frame.localRotation = whip;
            frame.localPosition = Head - whip * Head;
            cranks.localRotation = Quaternion.Euler(crankAngle, 0f, 0f);
        }

        void Tube(string name, Transform under, Vector3 a, Vector3 b, float radius, Material material, int seed)
            => AddPart(name, under, new FacetMesh(seed).Loft(6, 0f, new Ring(-0.5f * (b - a).magnitude, radius, radius), new Ring(0.5f * (b - a).magnitude, radius, radius)), material, (a + b) * 0.5f)
                .localRotation = Quaternion.FromToRotation(Vector3.up, b - a);

        void BuildBike()
        {
            DeckTop = CrankHeight + 0.02f;
            frame = kit.Empty("Frame", parts);
            bars = kit.Empty("Bars", parts, Head);
            bikePaint.color = style.Deck;

            Tube("Top Tube", frame, Seat + Vector3.down * 0.05f, Head + Vector3.down * 0.03f, 0.026f, bikePaint, 41);
            Tube("Down Tube", frame, Crank, Head + Vector3.down * 0.1f, 0.032f, bikePaint, 42);
            Tube("Seat Tube", frame, Crank, Seat, 0.026f, bikePaint, 43);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 off = Vector3.right * (side * 0.05f);
                Tube("Chain Stay", frame, Crank + off * 0.6f, RearHub + off, 0.017f, bikePaint, 44);
                Tube("Seat Stay", frame, Seat + Vector3.down * 0.06f + off * 0.4f, RearHub + off, 0.015f, bikePaint, 45);
                Tube("Rear Peg", frame, RearHub + Vector3.right * (side * 0.06f), RearHub + Vector3.right * (side * 0.17f), 0.026f, metal, 46);
                // Fork, pegs and grips belong to the bars, so they turn with them.
                Tube("Fork", bars, Vector3.down * 0.09f + off, FrontHub - Head + off, 0.02f, metal, 47);
                Tube("Front Peg", bars, FrontHub - Head + Vector3.right * (side * 0.06f), FrontHub - Head + Vector3.right * (side * 0.17f), 0.026f, metal, 48);
                Tube("Bar Rise", bars, new Vector3(side * 0.05f, 0.06f, 0.02f), new Vector3(side * 0.18f, 0.27f, 0f), 0.016f, metal, 49);
                Tube("Bar End", bars, new Vector3(side * 0.17f, 0.27f, 0f), new Vector3(side * 0.25f, 0.285f, -0.02f), 0.016f, metal, 50);
                Tube("Grip", bars, new Vector3(side * 0.24f, 0.284f, -0.02f), new Vector3(side * 0.36f, 0.292f, -0.04f), 0.024f, trim, 51);
            }
            Tube("Bar Brace", bars, new Vector3(-0.125f, 0.18f, 0.01f), new Vector3(0.125f, 0.18f, 0.01f), 0.013f, metal, 52);
            Tube("Stem", bars, new Vector3(0f, -0.13f, 0f), new Vector3(0f, 0.06f, 0.02f), 0.03f, dark, 53);
            Add("Clamp", bars, new FacetMesh(54).Block(Vector3.zero, new Vector3(0.13f, 0.045f, 0.06f)), dark, new Vector3(0f, 0.06f, 0.02f));
            AddPart("Saddle", frame, new FacetMesh(55).Block(Vector3.zero, new Vector3(0.12f, 0.05f, 0.25f), 0.75f, 0.92f), dark, Seat + new Vector3(0f, 0.05f, 0f))
                .localRotation = Quaternion.Euler(-9f, 0f, 0f);

            BuildTyre(frame, RearHub);
            BuildTyre(bars, FrontHub - Head);
            cranks = kit.Empty("Cranks", frame, Crank);
            AddPart("Sprocket", cranks, new FacetMesh(56).Loft(9, 0f, new Ring(-0.008f, 0.075f, 0.075f), new Ring(0.008f, 0.075f, 0.075f)), trim, new Vector3(0.05f, 0f, 0f))
                .localRotation = Quaternion.Euler(0f, 0f, 90f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 end = new Vector3(side * 0.08f, 0f, -side * CrankLength);
                Tube("Crank Arm", cranks, new Vector3(side * 0.07f, 0f, 0f), end, 0.016f, metal, 57);
                Add("Pedal", cranks, new FacetMesh(58).Block(Vector3.zero, new Vector3(0.11f, 0.024f, 0.09f)), dark, end + Vector3.right * (side * 0.06f));
            }
            if (tier >= BoardTier.Hoverboard)
                foreach (float z in new[] { FrontHub.z, RearHub.z })
                    Add("Lift Ring", z > 0f ? bars : frame, new FacetMesh(59).Loft(8, 22.5f, new Ring(-0.03f, 0.06f, 0.1f), new Ring(0.01f, 0.1f, 0.17f)), glow, new Vector3(0f, 0.015f, z) - (z > 0f ? Head : Vector3.zero));
            TurnBike(0f, 0f, 0f);
        }

        void BuildTyre(Transform under, Vector3 at)
        {
            Transform hub = kit.Empty("Wheel", under, at);
            const float r = TyreRadius, inner = 0.19f;
            // An open hoop: you can see through it between the spokes.
            var tyre = new FacetMesh(60);
            var rim = new FacetMesh(61);
            const int sides = 14;
            for (int i = 0; i < sides; i++)
            {
                Vector3 P(int k, float radius, float x) { float a = k * Mathf.PI * 2f / sides; return new Vector3(x, Mathf.Sin(a) * radius, Mathf.Cos(a) * radius); }
                Hoop(tyre, k => P(k, r, 0.028f), k => P(k, r, -0.028f), k => P(k, inner + 0.012f, -0.034f), k => P(k, inner + 0.012f, 0.034f), i);
                Hoop(rim, k => P(k, inner + 0.014f, 0.022f), k => P(k, inner + 0.014f, -0.022f), k => P(k, inner - 0.012f, -0.022f), k => P(k, inner - 0.012f, 0.022f), i);
            }
            Add("Tyre", hub, tyre, dark, Vector3.zero);
            Add("Rim", hub, rim, wheel, Vector3.zero);
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f;
                Tube("Spoke", hub, Vector3.zero, new Vector3(0f, Mathf.Sin(a), Mathf.Cos(a)) * inner, 0.009f, metal, 62);
            }
            Tube("Hub", hub, new Vector3(-0.06f, 0f, 0f), new Vector3(0.06f, 0f, 0f), 0.03f, metal, 63);
            wheels.Add(hub);
        }

        /// <summary>One stretch of a ring with four sides, corners given going round its cross-section.</summary>
        static void Hoop(FacetMesh mesh, System.Func<int, Vector3> a, System.Func<int, Vector3> b, System.Func<int, Vector3> c, System.Func<int, Vector3> d, int i)
        {
            mesh.Quad(a(i), a(i + 1), b(i + 1), b(i)).Quad(b(i), b(i + 1), c(i + 1), c(i));
            mesh.Quad(c(i), c(i + 1), d(i + 1), d(i)).Quad(d(i), d(i + 1), a(i + 1), a(i));
        }

        const float MoonLength = 0.5f, MoonWidth = 0.2f;

        static float MoonCurl(float z) { float t = Mathf.Clamp(Mathf.Abs(z) / MoonLength, 0f, 1f); return 0.1f * t * t * t; }

        void BuildMoonboard()
        {
            const float under = 0.11f, thick = 0.035f;
            DeckTop = under + thick;
            bikePaint.color = style.Deck;
            var hull = new FacetMesh(71);
            var spine = new FacetMesh(72);
            var edge = new FacetMesh(73);
            const int cuts = 10;
            for (int i = 0; i < cuts; i++)
            {
                float a = Mathf.Lerp(-MoonLength, MoonLength, i / (float)cuts), b = Mathf.Lerp(-MoonLength, MoonLength, (i + 1f) / cuts);
                Slab(hull, a, b, 0f, 1f, under, thick);
                if (i > 0 && i < cuts - 1) Slab(spine, a, b, -0.09f, 0.09f, under + thick, 0.006f, true);
                for (int side = -1; side <= 1; side += 2) Slab(edge, a, b, side > 0 ? 0.9f : -1.06f, side > 0 ? 1.06f : -0.9f, under + 0.004f, thick, true);
            }
            Add("Hull", reversible, hull, bikePaint, Vector3.zero);
            Add("Spine", reversible, spine, trim, Vector3.zero);
            Add("Crescent Edge", reversible, edge, trim, Vector3.zero);
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                {
                    var at = new Vector3(x * 0.1f, under - 0.012f, z * 0.25f);
                    Add("Emitter", reversible, new FacetMesh(74).Loft(8, 22.5f, new Ring(-0.03f, 0.05f, 0.05f), new Ring(0.02f, 0.075f, 0.075f)), metal, at);
                    Add("Lens", reversible, new FacetMesh(75).Loft(8, 22.5f, new Ring(-0.03f, 0.02f, 0.02f), new Ring(0.01f, 0.046f, 0.046f)), glow, at + Vector3.down * 0.03f);
                }
        }

        /// <summary>A piece of the crescent between two places along it. Sides are shares of its half width.</summary>
        static void Slab(FacetMesh mesh, float a, float b, float left, float right, float height, float thick, bool own = false)
        {
            // Widest behind the middle and drawn in to two horns.
            float Wide(float z) { float t = z / MoonLength; return MoonWidth * Mathf.Sqrt(Mathf.Max(0.05f, 1f - t * t * t * t)) * (1f - 0.12f * t); }
            float l = own ? left : -1f, r = own ? right : 1f;
            Vector3 P(float side, float z, float up) => new Vector3(side * Wide(z), height + MoonCurl(z) + up, z);
            mesh.Quad(P(l, a, thick), P(l, b, thick), P(r, b, thick), P(r, a, thick));
            mesh.Quad(P(l, b, 0f), P(l, a, 0f), P(r, a, 0f), P(r, b, 0f));
            mesh.Quad(P(l, a, 0f), P(l, b, 0f), P(l, b, thick), P(l, a, thick));
            mesh.Quad(P(r, b, 0f), P(r, a, 0f), P(r, a, thick), P(r, b, thick));
            if (a <= -MoonLength + 1e-4f) mesh.Quad(P(l, a, 0f), P(l, a, thick), P(r, a, thick), P(r, a, 0f));
            if (b >= MoonLength - 1e-4f) mesh.Quad(P(r, b, 0f), P(r, b, thick), P(l, b, thick), P(l, b, 0f));
        }
    }
}
