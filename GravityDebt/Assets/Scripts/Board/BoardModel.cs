using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Board
{
    /// <summary>The board itself: deck shape and paint from the style, running gear from the surface and the tier.</summary>
    internal sealed partial class BoardModel
    {
        const float TruckSpot = 0.27f, WheelRadius = 0.054f, FrontSpot = 0.25f, RearSpot = -0.28f;

        readonly LookKit kit;
        readonly Transform parent;
        readonly Material dark, metal, brass, canvas, glow, fire, wheel, core, trim, deck, bikePaint;
        readonly List<Transform> wheels = new List<Transform>();
        readonly List<Transform> trucks = new List<Transform>();     // rear, front
        readonly List<Transform> wings = new List<Transform>();
        readonly List<Transform> flames = new List<Transform>();
        readonly List<Object> disposable = new List<Object>();
        BoardStyle style = new BoardStyle();
        BoardTier tier;
        RideKind kind;
        Transform parts, reversible;
        Texture2D paint;
        float wheelAngle, wingSpread, burn;
        bool reversed;

        /// <summary>Top of the deck above the ground.</summary>
        public float DeckTop { get; private set; }
        public float HalfLength => IsBike ? 0.46f : rider == RiderClass.Moonboard ? MoonLength : DeckShape.HalfLength(kind);
        public float HalfWidth => rider == RiderClass.Moonboard ? MoonWidth : DeckShape.HalfWidth(kind);
        /// <summary>How much higher the deck is at a place along it than in the middle.</summary>
        public float Rise(float z) => IsBike ? 0f : rider == RiderClass.Moonboard ? MoonCurl(z) : DeckShape.Curl(kind, style.Shape, Mathf.Clamp(z / HalfLength, -1f, 1f));
        /// <summary>Feet are bound to the board, so they turn together.</summary>
        public bool Strapped => kind == RideKind.Snow && rider == RiderClass.Skater;
        public Color TrailColor => style.Trail;

        public BoardModel(LookKit kit, Transform parent)
        {
            this.kit = kit;
            this.parent = parent;
            dark = kit.Faceted(new Color(0.27f, 0.25f, 0.33f));
            metal = kit.Faceted(new Color(0.8f, 0.82f, 0.88f));
            brass = kit.Faceted(new Color(0.96f, 0.72f, 0.28f));
            canvas = kit.Faceted(new Color(0.98f, 0.92f, 0.78f));
            core = kit.Faceted(new Color(1f, 0.97f, 0.9f));
            glow = kit.Glowing(new Color(0.35f, 0.95f, 0.88f), 1.6f);
            fire = kit.Glowing(new Color(1f, 0.62f, 0.2f), 2f);
            wheel = kit.Faceted(style.Wheels);
            trim = kit.Faceted(style.Accent);
            deck = kit.Lit(Color.white, null);
            bikePaint = kit.Faceted(style.Deck);
            Rebuild();
        }

        public void SetTier(BoardTier value) { if (tier != value) { tier = value; Rebuild(); } }
        public void SetKind(RideKind value) { if (kind != value) { kind = value; Rebuild(); } }

        public void SetStyle(BoardStyle value)
        {
            if (value == null) return;
            style = value.Copy();
            style.Pattern = Mathf.Clamp(style.Pattern, 0, DeckShape.PatternCount - 1);
            style.Shape = Mathf.Clamp(style.Shape, 0, DeckShape.ShapeCount - 1);
            wheel.color = style.Wheels;
            trim.color = style.Accent;
            Rebuild();
        }

        void Add(string name, Transform under, FacetMesh shape, Material material, Vector3 at)
            => AddPart(name, under, shape, material, at);

        Transform AddPart(string name, Transform under, FacetMesh shape, Material material, Vector3 at)
        {
            Mesh mesh = kit.Own(shape.Build(name));
            disposable.Add(mesh);
            return kit.Part(name, under, mesh, material, at);
        }

        void Rebuild()
        {
            if (parts != null)
            {
                parts.gameObject.SetActive(false);      // Destroy waits until the end of the frame
                Object.Destroy(parts.gameObject);
            }
            foreach (Object item in disposable) kit.Release(item);
            disposable.Clear();
            kit.Release(paint);
            wheels.Clear();
            trucks.Clear();
            wings.Clear();
            flames.Clear();

            paint = kit.Own(DeckShape.Paint(style));
            deck.mainTexture = paint;
            parts = kit.Empty("Parts", parent);
            reversible = kit.Empty("Deck", parts);
            Turned = reversed;

            if (rider != RiderClass.Skater)
            {
                if (IsBike) BuildBike(); else BuildMoonboard();
                if (tier >= BoardTier.Rocketboard) BuildThrusters(IsBike ? 0.5f : 0.11f);
                if (tier >= BoardTier.Glider) BuildWings(IsBike ? 0.5f : 0.11f);
                return;
            }

            bool hover = tier >= BoardTier.Hoverboard;
            bool onWheels = kind == RideKind.Street && !hover;
            float under = onWheels || hover ? 0.105f : 0.012f;
            DeckTop = under + DeckShape.Thickness;
            Mesh deckMesh = kit.Own(DeckShape.Build(kind, style.Shape));
            disposable.Add(deckMesh);
            kit.Part("Deck", reversible, deckMesh, deck, new Vector3(0f, under, 0f));

            if (onWheels) BuildWheels(under);
            if (hover) BuildPads(under);
            if (kind == RideKind.Snow) BuildBindings();
            if (kind == RideKind.Sand) BuildSandGear();
            if (tier >= BoardTier.Rocketboard) BuildThrusters(under);
            if (tier >= BoardTier.Glider) BuildWings(under);
        }

        void BuildWheels(float under)
        {
            for (int i = -1; i <= 1; i += 2)
            {
                float z = i * TruckSpot;
                // Baseplate, a bushing in the accent colour, a wide hanger and the axle through it.
                Add("Baseplate", reversible, new FacetMesh(5).Block(Vector3.zero, new Vector3(0.1f, 0.016f, 0.15f)), dark, new Vector3(0f, under - 0.004f, z));
                Add("Bushing", reversible, new FacetMesh(4).Loft(6, 0f, new Ring(-0.02f, 0.024f, 0.024f), new Ring(0.02f, 0.028f, 0.028f)), trim, new Vector3(0f, under - 0.025f, z + i * 0.012f));
                Transform truck = kit.Empty("Truck", reversible, new Vector3(0f, 0f, z));
                trucks.Add(truck);
                Add("Hanger", truck, new FacetMesh(6).Block(Vector3.zero, new Vector3(0.165f, 0.044f, 0.05f), 0.4f, 0.8f), metal, new Vector3(0f, WheelRadius + 0.01f, 0f));
                Add("Axle", truck, new FacetMesh(8).Block(Vector3.zero, new Vector3(0.285f, 0.018f, 0.018f)), metal, new Vector3(0f, WheelRadius, 0f));
                for (int side = -1; side <= 1; side += 2)
                {
                    Transform hub = kit.Empty("Wheel", truck, new Vector3(side * 0.112f, WheelRadius, 0f));
                    const float r = WheelRadius;
                    var tyre = new FacetMesh(7 + i).Loft(10, 0f, new Ring(-0.027f, r * 0.8f, r * 0.8f), new Ring(-0.017f, r, r), new Ring(0.017f, r, r), new Ring(0.027f, r * 0.8f, r * 0.8f));
                    AddPart("Tyre", hub, tyre, wheel, Vector3.zero).localRotation = Quaternion.Euler(0f, 0f, 90f);
                    // A five-sided core and an off-centre stripe show that it spins.
                    AddPart("Core", hub, new FacetMesh(9).Loft(5, 0f, new Ring(-0.03f, 0.027f, 0.027f), new Ring(0.03f, 0.027f, 0.027f)), core, Vector3.zero)
                        .localRotation = Quaternion.Euler(0f, 0f, 90f);
                    Add("Mark", hub, new FacetMesh(10).Block(Vector3.zero, new Vector3(0.057f, 0.012f, 0.022f)), trim, new Vector3(0f, 0.034f, 0f));
                    wheels.Add(hub);
                }
            }
        }

        void BuildPads(float under)
        {
            for (int i = -1; i <= 1; i += 2)
            {
                float z = i * TruckSpot;
                Add("Pad", reversible, new FacetMesh(11).Loft(8, 22.5f, new Ring(-0.045f, 0.105f, 0.105f), new Ring(-0.015f, 0.15f, 0.15f), new Ring(0.02f, 0.1f, 0.1f)), dark, new Vector3(0f, under - 0.018f, z));
                Add("Pad Band", reversible, new FacetMesh(16).Loft(8, 22.5f, new Ring(-0.012f, 0.156f, 0.156f), new Ring(0.008f, 0.15f, 0.15f)), brass, new Vector3(0f, under - 0.032f, z));
                Add("Pad Glow", reversible, new FacetMesh(12).Loft(8, 22.5f, new Ring(-0.03f, 0.05f, 0.05f), new Ring(0.005f, 0.094f, 0.094f)), glow, new Vector3(0f, under - 0.062f, z));
            }
            for (int side = -1; side <= 1; side += 2)
                Add("Light Bar", reversible, new FacetMesh(19).Block(Vector3.zero, new Vector3(0.022f, 0.022f, 0.3f)), glow, new Vector3(side * (HalfWidth - 0.03f), under - 0.006f, 0f));
        }

        void BuildBindings()
        {
            for (int i = 0; i < 2; i++)
            {
                Transform seat = kit.Empty("Binding", reversible, new Vector3(0f, DeckTop, i == 0 ? FrontSpot : RearSpot));
                seat.localRotation = Quaternion.Euler(0f, i == 0 ? -24f : 4f, 0f);
                Add("Plate", seat, new FacetMesh(13).Block(Vector3.zero, new Vector3(0.36f, 0.018f, 0.21f), 0.95f, 0.95f), dark, new Vector3(0.02f, 0.003f, 0f));
                AddPart("Highback", seat, new FacetMesh(14).Block(Vector3.zero, new Vector3(0.03f, 0.25f, 0.18f), 0.8f, 0.75f), trim, new Vector3(-0.19f, 0.13f, 0f))
                    .localRotation = Quaternion.Euler(0f, 0f, -7f);
                Add("Toe Strap", seat, new FacetMesh(15).Block(Vector3.zero, new Vector3(0.06f, 0.115f, 0.205f), 0.8f, 0.8f), trim, new Vector3(0.15f, 0.063f, 0f));
                AddPart("Ankle Strap", seat, new FacetMesh(16).Block(Vector3.zero, new Vector3(0.06f, 0.17f, 0.215f), 0.9f, 0.95f), dark, new Vector3(0.025f, 0.095f, 0f))
                    .localRotation = Quaternion.Euler(0f, 0f, -14f);
            }
        }

        void BuildSandGear()
        {
            for (int i = 0; i < 2; i++)
                AddPart("Foot Pad", reversible, new FacetMesh(31).Block(Vector3.zero, new Vector3(0.3f, 0.014f, 0.17f), 0.94f, 0.9f), trim, new Vector3(0f, DeckTop + 0.002f, i == 0 ? FrontSpot : RearSpot))
                    .localRotation = Quaternion.Euler(0f, i == 0 ? -24f : 4f, 0f);
            // A rope loop on the nose for the walk back up.
            var rope = new FacetMesh(32);
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.Lerp(0.1f, 0.9f, i / 4f) * Mathf.PI;
                rope.Block(new Vector3(Mathf.Cos(a) * 0.08f, Mathf.Sin(a) * 0.1f, 0f), new Vector3(0.036f, 0.036f, 0.03f));
            }
            Add("Rope", reversible, rope, canvas, new Vector3(0f, DeckTop + Rise(0.86f * HalfLength), 0.86f * HalfLength));
        }

        void BuildThrusters(float under)
        {
            // Two banded kettles strapped under the tail.
            float z = -HalfLength * 0.72f, y = under + Rise(z) - 0.035f;
            for (int side = -1; side <= 1; side += 2)
            {
                Transform pod = kit.Empty("Thruster", parts, new Vector3(side * (HalfWidth + 0.025f), y + 0.03f, z));
                pod.localRotation = Quaternion.Euler(90f, 0f, 0f);      // its y runs toward the nose
                Add("Tank", pod, new FacetMesh(17).Loft(7, 0f, new Ring(-0.1f, 0.045f, 0.045f), new Ring(-0.07f, 0.062f, 0.062f), new Ring(0.07f, 0.062f, 0.062f), new Ring(0.13f, 0.024f, 0.024f)), brass, Vector3.zero);
                for (int k = -1; k <= 1; k += 2)
                    Add("Band", pod, new FacetMesh(20).Loft(7, 0f, new Ring(-0.012f, 0.068f, 0.068f), new Ring(0.012f, 0.068f, 0.068f)), dark, new Vector3(0f, k * 0.045f, 0f));
                Add("Nozzle", pod, new FacetMesh(18).Loft(7, 0f, new Ring(-0.05f, 0.06f, 0.06f), new Ring(0.015f, 0.034f, 0.034f)), metal, new Vector3(0f, -0.11f, 0f));
                Add("Throat", pod, new FacetMesh(22).Loft(7, 0f, new Ring(-0.054f, 0.046f, 0.046f), new Ring(-0.03f, 0.04f, 0.04f)), fire, new Vector3(0f, -0.11f, 0f));
                Add("Fin", pod, new FacetMesh(23).Block(Vector3.zero, new Vector3(0.06f, 0.09f, 0.014f), 0.4f, 1f), trim, new Vector3(side * 0.08f, -0.03f, 0f));
                Transform flame = AddPart("Flame", pod, new FacetMesh(24).Loft(6, 0f, new Ring(-1f, 0.002f, 0.002f), new Ring(-0.35f, 0.055f, 0.055f), new Ring(0f, 0.04f, 0.04f)), fire, new Vector3(0f, -0.155f, 0f));
                flame.localScale = Vector3.zero;
                flames.Add(flame);
            }
        }

        void BuildWings(float under)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Transform hinge = kit.Empty("Wing", parts, new Vector3(side * 0.1f, under - 0.012f, 0.02f));
                Vector3 Front(float k) => new Vector3(side * k * 1.2f, 0.09f * k * k, 0.2f - 0.2f * k * k);
                Vector3 Back(float k, float cut) => new Vector3(side * k * 1.2f, 0.09f * k * k, -0.3f + 0.16f * k + cut);
                // Four patched sails between the ribs, scalloped along the trailing edge.
                for (int k = 0; k < 4; k++)
                {
                    float a = k / 4f, b = (k + 1) / 4f, m = (a + b) * 0.5f;
                    var sail = new FacetMesh(21 + k);
                    Vector3 lift = Vector3.up * 0.016f;
                    void Sheet(Vector3 p, Vector3 q, Vector3 r)
                    {
                        if (side > 0) sail.Triangle(p + lift, q + lift, r + lift).Triangle(p, r, q);
                        else sail.Triangle(p + lift, r + lift, q + lift).Triangle(p, q, r);
                    }
                    Sheet(Front(a), Front(b), Back(m, 0.075f));
                    Sheet(Front(a), Back(m, 0.075f), Back(a, 0f));
                    Sheet(Front(b), Back(b, 0f), Back(m, 0.075f));
                    Add("Sail", hinge, sail, k % 2 == 1 ? trim : canvas, Vector3.zero);
                    Vector3 rib = Back(b, 0f) - Front(b);
                    AddPart("Rib", hinge, new FacetMesh(27).Block(Vector3.zero, new Vector3(0.024f, 0.03f, rib.magnitude + 0.05f)), dark, (Front(b) + Back(b, 0f)) * 0.5f + Vector3.up * 0.01f)
                        .localRotation = Quaternion.LookRotation(rib);
                    Vector3 spar = Front(b) - Front(a);
                    AddPart("Spar", hinge, new FacetMesh(25).Block(Vector3.zero, new Vector3(0.04f, 0.04f, spar.magnitude + 0.02f)), brass, (Front(a) + Front(b)) * 0.5f + Vector3.up * 0.01f)
                        .localRotation = Quaternion.LookRotation(spar);
                }
                Add("Tip", hinge, new FacetMesh(26).Loft(4, 0f, new Ring(-0.05f, 0.005f, 0.005f), new Ring(0f, 0.05f, 0.05f), new Ring(0.09f, 0.005f, 0.005f)), glow, Front(1f) + Vector3.up * 0.03f);
                wings.Add(hinge);
            }
        }

        /// <summary>A half-turn shove leaves the deck back to front. Thrusters and wings stay where they work.</summary>
        public void Reverse() => Turned = !reversed;

        public void Straighten() => Turned = false;

        bool Turned
        {
            set
            {
                reversed = value;
                reversible.localRotation = Quaternion.Euler(0f, value ? 180f : 0f, 0f);
            }
        }

        /// <summary>The axles turn into the curve, the front one with it and the rear one against it.</summary>
        public void Steer(float degrees)
        {
            if (reversed) degrees = -degrees;
            for (int i = 0; i < trucks.Count; i++) trucks[i].localRotation = Quaternion.Euler(0f, i == 0 ? -degrees : degrees, 0f);
        }

        public void Animate(float speed, bool gliding, bool boosting, float dt)
        {
            wheelAngle = Mathf.Repeat(wheelAngle + speed * dt / (IsBike ? TyreRadius : WheelRadius) * Mathf.Rad2Deg * (reversed ? -1f : 1f), 360f);
            Quaternion roll = Quaternion.Euler(wheelAngle, 0f, 0f);
            for (int i = 0; i < wheels.Count; i++) wheels[i].localRotation = roll;

            burn = Mathf.MoveTowards(burn, boosting ? 1f : 0f, dt * 9f);
            for (int i = 0; i < flames.Count; i++)
            {
                float lick = 0.8f + 0.2f * Mathf.Sin(Time.time * 61f + i * 2f) + 0.12f * Mathf.Sin(Time.time * 97f + i);
                flames[i].localScale = new Vector3(burn, burn * lick * 0.42f, burn);
            }
            wingSpread = Mathf.MoveTowards(wingSpread, gliding ? 1f : 0f, dt * 5f);
            float open = Mathf.SmoothStep(0f, 1f, wingSpread), flap = Mathf.Sin(Time.time * 6f) * 2.5f * open;
            for (int i = 0; i < wings.Count; i++)
            {
                float side = i == 0 ? -1f : 1f;
                wings[i].localScale = new Vector3(Mathf.Lerp(0.13f, 1f, open), 1f, Mathf.Lerp(0.8f, 1f, open));
                wings[i].localRotation = Quaternion.Euler(0f, 0f, side * (Mathf.Lerp(0f, 7f, open) + flap));
            }
        }
    }
}
