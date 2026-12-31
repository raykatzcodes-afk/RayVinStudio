using System;
using System.Collections.Generic;
using UnityEngine;

namespace GravityDebt.World
{
    public enum ModuleKind { Spawn, Plaza, Street, Funbox, StairSet, HalfPipe, Gap, Rooftops, BrokenGround, Water, Islands, Exit }

    /// <summary>What runs along one side of a module, outside the main lane.</summary>
    public enum EdgeKind { Open, Curb, Bank, Quarter, Terrace }

    public enum FeatureKind { Ledge, Rail, ManualPad, Kicker, Funbox }

    /// <summary>Something to skate, standing on the main lane. Z is where it starts.</summary>
    public readonly struct Feature
    {
        public readonly FeatureKind Kind;
        public readonly float X, Z, Length, Width, Height;
        public Feature(FeatureKind kind, float x, float z, float length, float width, float height)
        { Kind = kind; X = x; Z = z; Length = length; Width = width; Height = height; }
    }

    /// <summary>A hole in the main lane. Drop is ground level before it minus landing level, ignoring the kicker lip.</summary>
    public readonly struct GapSpan
    {
        public readonly float Start, Length, Drop, Lip;
        public float End => Start + Length;
        public GapSpan(float start, float length, float drop, float lip)
        { Start = start; Length = length; Drop = drop; Lip = lip; }
    }

    /// <summary>
    /// One piece of the route. Local space: entry at the origin, travel along +Z, main lane x -6..6.
    /// Every seam is a flat, full-width lane end, so neighbours always meet flush.
    /// </summary>
    public sealed class RouteModule
    {
        public int Index, Section;
        public ModuleKind Kind;
        public Vector3 Entry;
        /// <summary>-1, 0 or 1 quarter turns to the right of district forward.</summary>
        public int Heading;
        /// <summary>Plazas only: -1 leaves by the left side, 1 by the right, 0 straight on.</summary>
        public int Turn;
        public float Length;
        /// <summary>Ground profiles as (z, y), one per unbroken stretch, z rising.</summary>
        public List<Vector2[]> Decks = new List<Vector2[]>();
        public List<GapSpan> Gaps = new List<GapSpan>();
        public List<Feature> Features = new List<Feature>();
        public List<Vector3> Coins = new List<Vector3>();
        public EdgeKind Left = EdgeKind.Curb, Right = EdgeKind.Curb;
        /// <summary>The side line ramps up here / ramps back down here.</summary>
        public bool TerraceStarts, TerraceEnds;
        public bool Bowl;
        public int StairCount;
        public float StairStart;
        public float WaterLevel;
        public bool HasCheckpoint;
        public float CheckpointZ;

        public bool IsPlaza => Kind == ModuleKind.Plaza || Kind == ModuleKind.Spawn || Kind == ModuleKind.Exit;
        public float Yaw => Heading * 90f;
        public float EndHeight { get { var d = Decks[Decks.Count - 1]; return d[d.Length - 1].y; } }

        public Vector3 Forward => Heading == 0 ? Vector3.forward : new Vector3(Heading, 0f, 0f);
        public Vector3 RightDirection => Heading == 0 ? Vector3.right : new Vector3(0f, 0f, -Heading);

        public Vector3 ToDistrict(Vector3 local) =>
            Entry + RightDirection * local.x + Vector3.up * local.y + Forward * local.z;

        public Vector3 ExitPoint => Turn == 0
            ? ToDistrict(new Vector3(0f, EndHeight, Length))
            : ToDistrict(new Vector3(Turn * LayoutPlanner.PlazaHalf, EndHeight, LayoutPlanner.PlazaHalf));

        /// <summary>Main lane ground height at z. Over a gap, the height of the nearer rim.</summary>
        public float HeightAt(float z)
        {
            float best = 0f, bestDistance = float.MaxValue;
            foreach (var deck in Decks)
            {
                Vector2 first = deck[0], last = deck[deck.Length - 1];
                if (z < first.x || z > last.x)
                {
                    float distance = z < first.x ? first.x - z : z - last.x;
                    if (distance < bestDistance) { bestDistance = distance; best = z < first.x ? first.y : last.y; }
                    continue;
                }
                for (int i = 1; i < deck.Length; i++)
                    if (z <= deck[i].x)
                        return Mathf.Lerp(deck[i - 1].y, deck[i].y, Mathf.InverseLerp(deck[i - 1].x, deck[i].x, z));
            }
            return best;
        }

        /// <summary>How far the side line stands above the lane at z.</summary>
        public float TerraceRaise(float z)
        {
            float raise = LayoutPlanner.TerraceHeight;
            if (TerraceStarts) raise *= Mathf.SmoothStep(0f, 1f, z / LayoutPlanner.TerraceRamp);
            if (TerraceEnds) raise *= Mathf.SmoothStep(0f, 1f, (Length - z) / LayoutPlanner.TerraceRamp);
            return raise;
        }

        /// <summary>Ground rectangle in district space as (min x, min z, max x, max z).</summary>
        public Vector4 Footprint(float halfWidth)
        {
            Vector3 a = ToDistrict(new Vector3(-halfWidth, 0f, 0f)), b = ToDistrict(new Vector3(halfWidth, 0f, Length));
            return new Vector4(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z));
        }
    }

    /// <summary>Masonry drifting beside the route. Looks only, never in the way.</summary>
    public readonly struct Scenery
    {
        public readonly Vector3 Position, Size;
        public readonly bool Tower;
        public Scenery(Vector3 position, Vector3 size, bool tower) { Position = position; Size = size; Tower = tower; }
    }

    public sealed class DistrictPlan
    {
        public string Name;
        public int Depth;
        public Core.BoardTier Tier;
        public List<RouteModule> Modules = new List<RouteModule>();
        public List<Scenery> Scenery = new List<Scenery>();

        public float RouteLength { get { float sum = 0f; foreach (var m in Modules) sum += m.Length; return sum; } }

        public float LowestPoint
        {
            get
            {
                float low = 0f;
                foreach (var m in Modules)
                    foreach (var deck in m.Decks)
                        foreach (var p in deck)
                            low = Math.Min(low, m.Entry.y + p.y);
                return low;
            }
        }
    }
}
