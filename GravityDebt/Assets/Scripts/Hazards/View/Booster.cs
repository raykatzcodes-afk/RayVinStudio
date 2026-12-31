using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Hazards
{
    /// <summary>Something good to ride through. Everything is tested in the spot's space.</summary>
    public sealed class Booster
    {
        const float RingRadius = 1.75f, ColumnRadius = 1.6f, ColumnHeight = 7f;

        sealed class Gate
        {
            public Vector3 Centre;
            public float Wait, Flash;
            public Transform Model;
        }

        public readonly BoosterKind Kind;
        public readonly Transform Root;
        public Vector3 Previous;

        readonly List<Gate> gates = new List<Gate>();
        readonly List<MovingPart> moving = new List<MovingPart>();
        readonly List<Transform> rising = new List<Transform>();
        readonly GateChain chain = new GateChain();
        readonly Material matte;
        readonly float width, room, driftReach, driftPhase;
        float clock;
        bool visible = true;

        public Booster(BoosterPlacement placement, Transform parent, Material matte)
        {
            Kind = placement.Kind;
            this.matte = matte;
            var spot = placement.Spot;
            width = Mathf.Clamp(spot.HalfWidth, 1.4f, 3f);
            // The clear road past the entry, counted for spots measured from the middle.
            room = Mathf.Max(3f, spot.Length * 0.5f);
            driftReach = Mathf.Clamp(spot.HalfWidth - RingRadius, 0f, 3f);
            driftPhase = new HazardRandom(placement.Seed).Range(0f, 6f);

            Root = new GameObject(Kind.ToString()).transform;
            Root.SetParent(parent, false);
            Root.SetPositionAndRotation(spot.Position, spot.Rotation);
            Build(spot);
        }

        // ---- Riding through ------------------------------------------------------------------------------------------

        /// <summary>Boosts the rider if their path from Previous to now goes through. True if it did.</summary>
        public bool Step(float dt, Vector3 now, IRider rider, bool mayUse, out Vector3 at)
        {
            at = Root.position;
            clock += dt;
            chain.Step(dt);
            if (Kind == BoosterKind.DriftRing) gates[0].Centre.x = Mathf.Sin(clock * 0.9f + driftPhase) * driftReach;
            bool used = false;
            for (int i = 0; i < gates.Count; i++)
            {
                var gate = gates[i];
                gate.Wait -= dt;
                gate.Flash = Mathf.Max(0f, gate.Flash - dt * 2.5f);
                bool missed = false;
                if (!mayUse || !Entered(gate, now, out missed))
                {
                    if (missed) chain.Miss();
                    continue;
                }
                if (gate.Wait > 0f) continue;
                gate.Wait = BoosterLogic.ReuseDelay;
                gate.Flash = 1f;
                at = Root.TransformPoint(gate.Centre);
                Boost(rider, now, i);
                used = true;
            }
            Previous = now;
            return used;
        }

        bool Entered(Gate gate, Vector3 now, out bool missed)
        {
            missed = false;
            if (Kind == BoosterKind.Updraft) return BoosterLogic.InColumn(Previous, now, gate.Centre, ColumnRadius, ColumnHeight);
            if (!BoosterLogic.Crossed(Previous, now, gate.Centre.z, out float x, out float y)) return false;
            bool strip = Kind == BoosterKind.KickStrip;
            bool through = BoosterLogic.Fits(x, y, gate.Centre.x, strip ? width : Kind == BoosterKind.Slingshot ? width + 0.3f : RingRadius,
                strip ? 1.2f : 3f);
            missed = !through;
            return through;
        }

        void Boost(IRider rider, Vector3 now, int gate)
        {
            Vector3 aim = Root.TransformDirection(BoosterLogic.Aim(now.x, room));
            float speed = Vector3.Dot(rider.Velocity, aim);
            switch (Kind)
            {
                case BoosterKind.SpeedRing: Push(BoosterLogic.Speed(speed, 5f, 18f)); break;
                case BoosterKind.DriftRing: Push(BoosterLogic.Speed(speed, 8f, 22f)); break;
                case BoosterKind.Slingshot: Push(BoosterLogic.Speed(speed, 9f, 25f)); break;
                case BoosterKind.ComboGates: Push(BoosterLogic.Speed(speed, 3f, BoosterLogic.ChainFloor(chain.Hit(gate)))); break;
                case BoosterKind.KickStrip:
                    float fast = BoosterLogic.Speed(speed, 2f, 15f);
                    Push(fast);
                    rider.Launch(Root.up, BoosterLogic.Lift(fast, room, 6.5f, rider.FallAcceleration));
                    break;
                case BoosterKind.Updraft:
                    rider.Launch(Vector3.up, BoosterLogic.Lift(rider.Velocity.magnitude, room, 9f, rider.FallAcceleration));
                    break;
            }
            void Push(float to) => rider.Launch(aim, to);
        }

        // ---- Looks ---------------------------------------------------------------------------------------------------

        public void Show(bool on)
        {
            if (on == visible || Root == null) return;
            visible = on;
            Root.gameObject.SetActive(on);
        }

        public void Draw(float time)
        {
            if (!visible) return;
            foreach (var part in moving) part.Pose(time);
            foreach (var gate in gates)
            {
                float ready = gate.Wait > 0f ? 0.86f : 1f + 0.03f * Mathf.Sin(time * 4f + gate.Centre.z);
                gate.Model.localPosition = gate.Centre;
                gate.Model.localScale = Vector3.one * (ready + 0.35f * gate.Flash);
            }
            for (int i = 0; i < rising.Count; i++)
            {
                float p = Mathf.Repeat(time * 0.55f + i / (float)rising.Count, 1f);
                float size = Mathf.Sin(p * Mathf.PI);
                rising[i].localPosition = new Vector3(0f, 0.1f + p * ColumnHeight, 0f);
                rising[i].localScale = new Vector3(0.6f + 0.4f * size, 0.3f + size, 0.6f + 0.4f * size);
            }
        }

        Transform Part(string key, Transform parent, System.Action<Sculpt> shape) => Sculpt.Make("Boost " + key, parent, matte, shape);

        Gate AddGate(Vector3 centre)
        {
            var gate = new Gate { Centre = centre, Model = new GameObject("Gate").transform };
            gate.Model.SetParent(Root, false);
            gate.Model.localPosition = centre;
            gates.Add(gate);
            return gate;
        }

        void Turning(Transform part, Vector3 at, Vector3 axis, float speed)
        {
            part.localPosition = at;
            moving.Add(new MovingPart { Part = part, Axis = axis, Speed = speed, Rest = part.localRotation });
        }

        void Ring(Gate gate, Ink ink, string key)
        {
            var hoop = Part(key + " hoop", gate.Model, s =>
            {
                s.Hoop(ink, Vector3.zero, RingRadius + 0.2f, 0.26f, 8);
                for (int i = 0; i < 4; i++)
                {
                    float a = i * Mathf.PI * 0.5f;
                    s.Gem(Ink.Gold, 5, new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f) * (RingRadius + 0.2f), new Vector3(0.32f, 0.32f, 0.5f));
                }
            });
            Turning(hoop, new Vector3(0f, 1.3f, 0f), Vector3.forward, 70f);
            Part(key + " arrow", gate.Model, s => s.Chevron(ink, new Vector3(0f, 0.06f, 1.4f), 0.9f, 0.7f));
        }

        /// <summary>A floating arrow high enough to be seen over whatever stands in between.</summary>
        void Signpost(Ink ink, string key, bool up)
        {
            var sign = Part(key + " sign", Root, s =>
            {
                if (up) s.Prism(ink, 4, new Vector3(0f, 0.45f, 0f), 0.6f, 0f, 0.8f).Prism(ink, 4, new Vector3(0f, -0.25f, 0f), 0.22f, 0.22f, 0.6f);
                else s.Prism(ink, 4, new Vector3(0f, -0.3f, 0f), 0f, 0.6f, 0.9f).Prism(ink, 4, new Vector3(0f, 0.45f, 0f), 0.22f, 0.22f, 0.6f);
            });
            Turning(sign, new Vector3(0f, 4.6f, 0f), Vector3.up, 120f);
        }

        void Build(Spot spot)
        {
            switch (Kind)
            {
                case BoosterKind.SpeedRing:
                    Ring(AddGate(Vector3.zero), Ink.Mint, "mint");
                    Signpost(Ink.Mint, "mint", false);
                    break;
                case BoosterKind.DriftRing:
                    Ring(AddGate(Vector3.zero), Ink.Violet, "violet");
                    break;
                case BoosterKind.KickStrip:
                {
                    var gate = AddGate(Vector3.zero);
                    var strip = Part("strip", gate.Model, s =>
                    {
                        s.Box(Ink.Iron, new Vector3(0f, 0.02f, 1f), new Vector3(2f, 0.04f, 3f));
                        for (int i = 0; i < 3; i++) s.Chevron(i == 2 ? Ink.Gold : Ink.Mint, new Vector3(0f, 0.06f, i), 0.85f, 0.45f);
                        for (int side = -1; side <= 1; side += 2)
                            s.Box(Ink.Mint, new Vector3(side, 0.28f, 1f), new Vector3(0.12f, 0.55f, 3f), new Vector3(-9f, 0f, 0f));
                    });
                    strip.localScale = new Vector3(width, 1f, 1f);
                    Signpost(Ink.Gold, "gold up", true);
                    break;
                }
                case BoosterKind.Slingshot:
                {
                    var gate = AddGate(Vector3.zero);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var post = Part("sling post", gate.Model, s => s
                            .Prism(Ink.Timber, 5, new Vector3(0f, 1.2f, 0f), 0.26f, 0.18f, 2.6f, new Vector3(-12f, 0f, 0f))
                            .Prism(Ink.Brass, 6, new Vector3(0f, 0.15f, 0.2f), 0.42f, 0.34f, 0.3f)
                            .Gem(Ink.Gold, 5, new Vector3(0f, 2.75f, -0.3f), new Vector3(0.36f, 0.5f, 0.36f)));
                        post.localPosition = new Vector3(side * (width + 0.45f), 0f, 0f);
                    }
                    var band = Part("sling band", gate.Model, s =>
                    {
                        // Sagging band overhead, clear of a jumping rider's way in.
                        s.Box(Ink.Gold, new Vector3(-0.5f, 2.5f, 0.35f), new Vector3(1.1f, 0.16f, 0.16f), new Vector3(0f, -35f, 0f));
                        s.Box(Ink.Gold, new Vector3(0.5f, 2.5f, 0.35f), new Vector3(1.1f, 0.16f, 0.16f), new Vector3(0f, 35f, 0f));
                        for (int i = 0; i < 4; i++) s.Chevron(Ink.Gold, new Vector3(0f, 0.06f, 0.6f + i * 1.3f), 0.8f - i * 0.12f, 0.7f);
                    });
                    band.localScale = new Vector3(width + 0.45f, 1f, 1f);
                    break;
                }
                case BoosterKind.Updraft:
                {
                    var gate = AddGate(Vector3.zero);
                    Part("vent", gate.Model, s => s
                        .Hoop(Ink.Sky, new Vector3(0f, 0.06f, 0f), ColumnRadius, 0.12f, 8, true)
                        .Prism(Ink.Iron, 8, new Vector3(0f, 0.02f, 0f), ColumnRadius, ColumnRadius, 0.04f)
                        .Prism(Ink.Sky, 4, new Vector3(0f, 0.06f, 0f), 0.7f, 0.7f, 0.06f));
                    int hoops = 4 + 2 * GameSettings.Quality;
                    for (int i = 0; i < hoops; i++)
                        rising.Add(Part("gust", Root, s => s.Hoop(Ink.Sky, Vector3.zero, ColumnRadius, 0.09f, 8, true)));
                    Signpost(Ink.Sky, "sky up", true);
                    break;
                }
                case BoosterKind.ComboGates:
                {
                    float gap = Mathf.Min(9f, spot.Length * 0.25f), side = Mathf.Clamp(spot.HalfWidth - RingRadius, 0f, 0.9f);
                    var inks = new[] { Ink.Sky, Ink.Mint, Ink.Gold };
                    for (int i = 0; i < 3; i++)
                        Ring(AddGate(new Vector3(i == 1 ? side : -side, 0f, i * gap)), inks[i], "combo " + inks[i]);
                    break;
                }
            }
        }
    }
}
