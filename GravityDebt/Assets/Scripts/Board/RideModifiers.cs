using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Board
{
    /// <summary>Modifiers are applied in this order, and by name within a layer.</summary>
    public enum ModifierLayer { World, Surface, Hover, Upgrades, RiderClass, Moment }

    /// <summary>One named change to the base ride, such as low gravity, snow or the BMX. Every factor starts at "no change".</summary>
    public sealed class RideModifier
    {
        public readonly string Name;
        public readonly ModifierLayer Layer;
        public float Gravity = 1f, Rolling = 1f, CarveLoss = 1f, Brake = 1f, SlideFriction = 1f;
        /// <summary>The board floats at least this high, metres.</summary>
        public float LeastHover;
        readonly Dictionary<StatId, float> times = new Dictionary<StatId, float>(), plus = new Dictionary<StatId, float>();

        public RideModifier(string name, ModifierLayer layer) { Name = name; Layer = layer; }

        public RideModifier Times(StatId stat, float factor) { times[stat] = factor; return this; }
        public RideModifier Plus(StatId stat, float amount) { plus[stat] = amount; return this; }

        /// <summary>Multiplies first, then adds.</summary>
        public float Apply(StatId stat, float value)
            => value * (times.TryGetValue(stat, out float t) ? t : 1f) + (plus.TryGetValue(stat, out float p) ? p : 0f);
    }

    /// <summary>What the rider actually rides with: the base after every modifier.</summary>
    public sealed class RideNumbers
    {
        public readonly BoardStats Stats;
        public float Gravity = 1f, Rolling = 1f, CarveLoss = 1f, Brake = 1f, SlideFriction = 1f;
        public RideNumbers(BoardStats stats) { Stats = stats; }
        public float this[StatId id] => Stats[id];
    }

    public sealed class RideModifiers
    {
        readonly List<RideModifier> active = new List<RideModifier>();

        public IReadOnlyList<RideModifier> Active => active;

        /// <summary>Adds a modifier, in place of an earlier one with the same name.</summary>
        public void Set(RideModifier modifier)
        {
            Remove(modifier.Name);
            int at = 0;
            while (at < active.Count && Before(active[at], modifier)) at++;
            active.Insert(at, modifier);
        }

        public bool Remove(string name) => active.RemoveAll(m => m.Name == name) > 0;

        static bool Before(RideModifier a, RideModifier b)
            => a.Layer != b.Layer ? a.Layer < b.Layer : string.CompareOrdinal(a.Name, b.Name) < 0;

        public RideNumbers Resolve(BasePhysics from)
        {
            var n = new RideNumbers(from.Stats.Copy());
            float hover = 0f;
            foreach (RideModifier m in active)
            {
                n.Gravity *= m.Gravity;
                n.Rolling *= m.Rolling;
                n.CarveLoss *= m.CarveLoss;
                n.Brake *= m.Brake;
                n.SlideFriction *= m.SlideFriction;
                hover = Mathf.Max(hover, m.LeastHover);
                foreach (StatId stat in Stats) n.Stats[stat] = m.Apply(stat, n.Stats[stat]);
            }
            if (active.Count == 0) return n;
            n.Stats[StatId.HoverHeight] = Mathf.Max(hover, n.Stats[StatId.HoverHeight]);
            Cap(n.Stats, StatId.TopSpeed, 45f);
            Cap(n.Stats, StatId.PopSpeed, 14f);
            Cap(n.Stats, StatId.TurnRate, 320f);
            Cap(n.Stats, StatId.AirControl, 15f);
            Cap(n.Stats, StatId.SpinSpeed, 900f);
            Cap(n.Stats, StatId.BailTolerance, 80f);
            return n;
        }

        static readonly StatId[] Stats = (StatId[])System.Enum.GetValues(typeof(StatId));

        static void Cap(BoardStats stats, StatId id, float most) => stats[id] = Mathf.Min(most, stats[id]);

        // ---- The ones the game uses ----------------------------------------------------------------------------------

        /// <summary>For low or high gravity worlds and zones.</summary>
        public static RideModifier GravityOf(float times) => new RideModifier("gravity", ModifierLayer.World) { Gravity = times };

        /// <summary>
        /// The run works out upgraded stats against BoardStats.Default(). Only how far they moved counts here, so the same
        /// upgrades sit on any base. Air control is an amount and not a factor, because a real board has next to none.
        /// </summary>
        public static RideModifier Upgrades(BoardStats run)
        {
            var m = new RideModifier("upgrades", ModifierLayer.Upgrades);
            BoardStats plain = BoardStats.Default();
            foreach (StatId stat in Stats)
            {
                if (run[stat] == plain[stat]) continue;
                if (stat == StatId.AirControl || plain[stat] == 0f) m.Plus(stat, run[stat] - plain[stat]);
                else m.Times(stat, run[stat] / plain[stat]);
            }
            return m;
        }

        /// <summary>Null for the plain skater.</summary>
        public static RideModifier Class(RiderClass rider)
        {
            var m = new RideModifier("rider class", ModifierLayer.RiderClass);
            if (rider == RiderClass.BMX)
                return m.Times(StatId.TopSpeed, 1.04f).Times(StatId.PopSpeed, 1.12f).Times(StatId.AirControl, 1.12f)
                    .Times(StatId.SpinSpeed, 1.08f).Plus(StatId.BailTolerance, 4f);
            if (rider != RiderClass.Moonboard) return null;
            m.LeastHover = 0.72f;
            return m.Times(StatId.TopSpeed, 1.08f).Times(StatId.TurnRate, 1.1f).Times(StatId.AirControl, 1.16f).Times(StatId.SpinSpeed, 1.12f);
        }

        /// <summary>Null on the street. A hovering board only feels the surface when it is thrown sideways.</summary>
        public static RideModifier Surface(RideKind kind, bool hovering)
        {
            if (kind == RideKind.Street) return null;
            bool snow = kind == RideKind.Snow;
            var m = new RideModifier("surface", ModifierLayer.Surface) { SlideFriction = snow ? 0.727f : 0.909f };
            if (hovering) return m;
            m.Rolling = snow ? 0.267f : 2f;
            m.CarveLoss = snow ? 0.5f : 1.4f;
            m.Brake = snow ? 0.8f : 0.9f;
            return snow ? m.Times(StatId.Grip, 0.8f).Times(StatId.PushAcceleration, 0.95f) : m.Times(StatId.Grip, 0.5f);
        }

        public static RideModifier Hover() => new RideModifier("hover", ModifierLayer.Hover) { Rolling = 0f }.Times(StatId.Grip, 0.5f);
    }
}
