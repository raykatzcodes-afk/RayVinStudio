using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Board
{
    /// <summary>The board itself: deck shape and paint from the style, running gear from the surface and the tier.</summary>
    internal sealed class BoardModel
    {
        const float FootSpread = 0.25f;

        readonly LookKit kit;
        readonly Transform parent;
        readonly Material dark, metal, canvas, glow, wheel, trim, deck;
        readonly List<Transform> wheels = new List<Transform>();
        readonly List<Transform> wings = new List<Transform>();
        readonly List<Object> disposable = new List<Object>();
        BoardStyle style = new BoardStyle();
        BoardTier tier;
        RideKind kind;
        Transform parts, reversible;
        Texture2D paint;
        float wheelAngle, wingSpread;
        bool reversed;

        /// <summary>Top of the deck above the ground.</summary>
        public float DeckTop { get; private set; }
        public float HalfLength => DeckShape.HalfLength(kind);
        /// <summary>Feet are bound to the board, so they turn together.</summary>
        public bool Strapped => kind == RideKind.Snow;
        public Color TrailColor => style.Trail;

        public BoardModel(LookKit kit, Transform parent)
        {
            this.kit = kit;
            this.parent = parent;
            dark = kit.Faceted(new Color(0.2f, 0.18f, 0.24f));
            metal = kit.Faceted(new Color(0.62f, 0.6f, 0.62f));
            canvas = kit.Faceted(new Color(0.93f, 0.86f, 0.7f));
            glow = kit.Glowing(new Color(0.35f, 0.95f, 0.88f), 1.6f);
            wheel = kit.Faceted(style.Wheels);
            trim = kit.Faceted(style.Accent);
            deck = kit.Lit(Color.white, null);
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
            wings.Clear();

            paint = kit.Own(DeckShape.Paint(style));
            deck.mainTexture = paint;
            parts = kit.Empty("Parts", parent);
            reversible = kit.Empty("Deck", parts);
            Turned = reversed;

            bool hover = tier >= BoardTier.Hoverboard;
            bool onWheels = kind == RideKind.Street && !hover;
            float under = onWheels || hover ? 0.095f : 0.012f;
            DeckTop = under + 0.03f;
            Mesh deckMesh = kit.Own(DeckShape.Build(kind, style.Shape));
            disposable.Add(deckMesh);
            kit.Part("Deck", reversible, deckMesh, deck, new Vector3(0f, under, 0f));

            if (onWheels) BuildWheels();
            if (hover) BuildPads();
            if (kind == RideKind.Snow) BuildBindings();
            if (kind == RideKind.Sand)
                for (int i = -1; i <= 1; i += 2)
                    Add("Foot Pad", reversible, new FacetMesh(31).Block(Vector3.zero, new Vector3(0.24f, 0.012f, 0.14f), 0.9f, 0.9f), trim,
                        new Vector3(0f, DeckTop + 0.004f, i * FootSpread));
            if (tier >= BoardTier.Rocketboard) BuildThrusters(under);
            if (tier >= BoardTier.Glider) BuildWings(under);
        }

        void BuildWheels()
        {
            for (int i = -1; i <= 1; i += 2)
            {
                Add("Truck", reversible, new FacetMesh(5).Block(Vector3.zero, new Vector3(0.17f, 0.05f, 0.06f), 0.45f, 0.8f), metal,
                    new Vector3(0f, 0.068f, i * 0.25f));
                for (int side = -1; side <= 1; side += 2)
                {
                    Transform hub = kit.Empty("Wheel", reversible, new Vector3(side * 0.1f, 0.042f, i * 0.25f));
                    var tyre = new FacetMesh(7 + i).Loft(8, 0f, new Ring(-0.03f, 0.036f, 0.036f), new Ring(-0.015f, 0.043f, 0.043f),
                        new Ring(0.015f, 0.043f, 0.043f), new Ring(0.03f, 0.036f, 0.036f));
                    AddPart("Tyre", hub, tyre, wheel, Vector3.zero).localRotation = Quaternion.Euler(0f, 0f, 90f);
                    Add("Bolt", hub, new FacetMesh(9).Block(Vector3.zero, new Vector3(0.068f, 0.02f, 0.02f)), dark, Vector3.zero);
                    wheels.Add(hub);
                }
            }
        }

        void BuildPads()
        {
            for (int i = -1; i <= 1; i += 2)
            {
                Add("Pad", reversible, new FacetMesh(11).Loft(8, 22.5f, new Ring(-0.025f, 0.09f, 0.09f), new Ring(0.02f, 0.13f, 0.13f)), dark,
                    new Vector3(0f, 0.075f, i * 0.25f));
                Add("Pad Glow", reversible, new FacetMesh(12).Loft(8, 22.5f, new Ring(-0.015f, 0.05f, 0.05f), new Ring(0.005f, 0.08f, 0.08f)),
                    glow, new Vector3(0f, 0.045f, i * 0.25f));
            }
        }

        void BuildBindings()
        {
            for (int i = -1; i <= 1; i += 2)
            {
                Add("Binding", reversible, new FacetMesh(13).Block(Vector3.zero, new Vector3(0.25f, 0.02f, 0.13f)), dark,
                    new Vector3(0f, DeckTop + 0.008f, i * FootSpread));
                Add("Heel Cup", reversible, new FacetMesh(14).Block(Vector3.zero, new Vector3(0.03f, 0.12f, 0.12f), 0.7f, 0.8f), trim,
                    new Vector3(-0.115f, DeckTop + 0.06f, i * FootSpread));
                Add("Strap", reversible, new FacetMesh(15).Block(Vector3.zero, new Vector3(0.05f, 0.03f, 0.17f), 0.8f, 0.9f), trim,
                    new Vector3(0.05f, DeckTop + 0.1f, i * FootSpread));
            }
        }

        void BuildThrusters(float under)
        {
            // Two riveted kettles strapped under the tail.
            float z = -HalfLength * 0.8f;
            for (int side = -1; side <= 1; side += 2)
            {
                var tank = new FacetMesh(17).Loft(6, 0f, new Ring(-0.11f, 0.03f, 0.03f), new Ring(-0.07f, 0.048f, 0.048f),
                    new Ring(0.06f, 0.048f, 0.048f), new Ring(0.1f, 0.02f, 0.02f));
                AddPart("Thruster", parts, tank, metal, new Vector3(side * 0.09f, under - 0.02f, z)).localRotation = Quaternion.Euler(90f, 0f, 0f);
                var nozzle = new FacetMesh(18).Loft(6, 0f, new Ring(-0.03f, 0.05f, 0.05f), new Ring(0.03f, 0.03f, 0.03f));
                AddPart("Nozzle", parts, nozzle, glow, new Vector3(side * 0.09f, under - 0.02f, z - 0.13f)).localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
        }

        void BuildWings(float under)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Transform hinge = kit.Empty("Wing", parts, new Vector3(side * 0.1f, under - 0.005f, 0f));
                // Three patched sail panels, each set back and higher than the last.
                for (int k = 0; k < 3; k++)
                {
                    float x = side * (0.18f + 0.34f * k), depth = 0.42f - 0.09f * k;
                    Add("Sail", hinge, new FacetMesh(21 + k).Block(Vector3.zero, new Vector3(0.35f, 0.018f, depth), 1f, 0.9f), k == 1 ? trim : canvas,
                        new Vector3(x, 0.02f * k, -0.05f * k));
                }
                Add("Spar", hinge, new FacetMesh(25).Block(Vector3.zero, new Vector3(1.06f, 0.035f, 0.035f)), dark, new Vector3(side * 0.53f, 0.02f, 0.13f));
                Add("Tip", hinge, new FacetMesh(26).Spike(Vector3.zero, new Vector3(side * 0.05f, 0.16f, -0.12f), 0.05f), glow, new Vector3(side * 1.05f, 0.04f, -0.05f));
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

        public void Animate(float speed, bool gliding, float dt)
        {
            wheelAngle = Mathf.Repeat(wheelAngle + speed * dt / 0.043f * Mathf.Rad2Deg * (reversed ? -1f : 1f), 360f);
            Quaternion roll = Quaternion.Euler(wheelAngle, 0f, 0f);
            for (int i = 0; i < wheels.Count; i++) wheels[i].localRotation = roll;
            wingSpread = Mathf.MoveTowards(wingSpread, gliding ? 1f : 0f, dt * 5f);
            for (int i = 0; i < wings.Count; i++)
            {
                float side = i == 0 ? -1f : 1f;
                wings[i].localScale = new Vector3(Mathf.Lerp(0.16f, 1f, wingSpread), 1f, 1f);
                wings[i].localRotation = Quaternion.Euler(0f, 0f, side * Mathf.Lerp(0f, 8f, wingSpread));
            }
        }
    }
}
