using System;
using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.World
{
    public enum ModuleKind
    {
        Spawn, Plaza, Exit,
        // Streets and old towns
        Street, Funbox, StairSet, HalfPipe, Gap, Rooftops, RailGarden, MarketSquare, Battlement, CartRamp, BridgeSpan,
        TempleSteps, BrokenCauseway,
        // Open country
        Basin, OpenSlope, Moguls, Slalom, BigKicker, Gully, Rollers, Drop, DuneField, Crest,
        // Water's edge
        Boardwalk, Pier, TidePools, SeaWall,
        // Rock, wood and sky
        CanyonRun, FullPipe, Branch, CanopyDecks, IsleHop, Spiral, Fork,
        // Megacity
        Highway, GlassPipe, BillboardRun, RampLoop,
        // Boards that fly
        BrokenGround, Water, Islands
    }

    /// <summary>What the course is made of, which decides its walls, underside and trimmings.</summary>
    public enum Look { Paved, Stone, Timber, Earth, Neon }

    /// <summary>What runs along one side of a strip, outside its riding width.</summary>
    public enum EdgeKind { Open, Curb, Bank, Quarter, Terrace, Wall, Parapet, Fence, Lip }

    public enum FeatureKind
    {
        Ledge, Rail, ManualPad, Kicker, Funbox, Pyramid, Spine, Hip, Mogul, Log, Billboard,
        /// <summary>Looks only: nothing to hit.</summary>
        SlalomGate, Pool
    }

    /// <summary>Something to skate, standing on the main strip. Z is where it starts, X its middle.</summary>
    public readonly struct Feature
    {
        public readonly FeatureKind Kind;
        public readonly float X, Z, Length, Width, Height;
        public float End => Z + Length;
        public Feature(FeatureKind kind, float x, float z, float length, float width, float height)
        { Kind = kind; X = x; Z = z; Length = length; Width = width; Height = height; }
    }

    /// <summary>A hole in a strip. Drop is ground level before it minus landing level, ignoring the kicker lip.</summary>
    public readonly struct GapSpan
    {
        public readonly float Start, Length, Drop, Lip;
        public float End => Start + Length;
        public GapSpan(float start, float length, float drop, float lip)
        { Start = start; Length = length; Drop = drop; Lip = lip; }
    }

    /// <summary>A flight of steps down the middle of the lane, with smooth ground either side.</summary>
    public readonly struct Flight
    {
        public readonly float Start;
        public readonly int Count;
        public float End => Start + Count * LayoutPlanner.StepRun;
        public Flight(float start, int count) { Start = start; Count = count; }
    }

    /// <summary>A number that changes along the way, eased between keys.</summary>
    public sealed class Guide
    {
        readonly List<Vector2> keys = new List<Vector2>();
        public Guide Key(float z, float value) { keys.Add(new Vector2(z, value)); return this; }
        public float Max { get { float m = float.MinValue; foreach (var k in keys) m = Mathf.Max(m, k.y); return m; } }
        public bool Constant { get { foreach (var k in keys) if (Mathf.Abs(k.y - keys[0].y) > 1e-4f) return false; return true; } }

        public float At(float z)
        {
            if (keys.Count == 0) return 0f;
            if (z <= keys[0].x) return keys[0].y;
            for (int i = 1; i < keys.Count; i++)
                if (z <= keys[i].x)
                    return Mathf.SmoothStep(keys[i - 1].y, keys[i].y, Mathf.InverseLerp(keys[i - 1].x, keys[i].x, z));
            return keys[keys.Count - 1].y;
        }
    }

    public enum ReliefKind { Gully, Crown, Bank, Moguls, Dunes, Rollers, Bowls, Ridge }

    /// <summary>
    /// Rideable ground shape added to a strip between Start and End, fading out at both so seams stay flat.
    /// Amount is metres of height, Size the metres between repeats.
    /// </summary>
    public readonly struct Relief
    {
        public readonly ReliefKind Kind;
        public readonly float Start, End, Amount, Size, Phase, Ease;
        public Relief(ReliefKind kind, float start, float end, float amount, float size = 10f, float phase = 0f, float ease = 8f)
        { Kind = kind; Start = start; End = end; Amount = amount; Size = size; Phase = phase; Ease = Mathf.Min(ease, (end - start) * 0.5f); }

        public float At(float x, float z, float half)
        {
            if (z <= Start || z >= End) return 0f;
            float fade = Mathf.SmoothStep(0f, 1f, (z - Start) / Ease) * Mathf.SmoothStep(0f, 1f, (End - z) / Ease);
            return fade * Amount * Shape(x, z, half);
        }

        float Shape(float x, float z, float half)
        {
            const float turn = Mathf.PI * 2f;
            float u = x / half;
            switch (Kind)
            {
                case ReliefKind.Gully: return u * u * Mathf.Min(1f, half / 8f);     // gentler where the lane is narrow
                case ReliefKind.Crown: return 1f - u * u;
                case ReliefKind.Bank:           // Phase +1 raises the right side, -1 the left
                {
                    float s = Mathf.Clamp01((1f + u * Phase) * 0.5f);
                    return s * s;
                }
                case ReliefKind.Moguls:
                    return (0.5f - 0.5f * Mathf.Cos(turn * z / Size)) * (0.5f - 0.5f * Mathf.Cos(turn * (x / Size + Mathf.Floor(z / Size) * 0.5f)));
                case ReliefKind.Dunes:
                    return (0.5f + 0.5f * Mathf.Sin(turn * (z + x * 0.55f) / Size + Phase))
                        * (0.62f + 0.38f * Mathf.Sin(turn * x / (Size * 1.7f) + Phase * 1.7f + z * 0.05f));
                case ReliefKind.Rollers: return 0.5f - 0.5f * Mathf.Cos(turn * (z - Start) / Size);
                case ReliefKind.Bowls:
                {
                    float n = Mathf.Floor((z - Start) / Size), centre = Start + (n + 0.5f) * Size;
                    float side = Phase * half * ((int)n % 2 == 0 ? 1f : -1f);
                    float radius = Size * 0.47f, d = new Vector2(x - side, z - centre).magnitude / radius;
                    return d >= 1f ? 0f : -Mathf.SmoothStep(0f, 1f, (1f - d) * 1.25f);
                }
                case ReliefKind.Ridge:
                {
                    float off = (x - half * 0.32f * Mathf.Sin(turn * z / Size + Phase)) / (half * 0.36f);
                    return Mathf.Exp(-off * off);
                }
                default: return 0f;
            }
        }
    }

    public enum SectionKind { Flat, Pipe, Tube }

    /// <summary>
    /// A ribbon of ground in a module's unrolled space: X across, Y up, Z along the way. Most modules have one;
    /// forks and stacked roads have more.
    /// </summary>
    public sealed class Strip
    {
        /// <summary>Ground profiles as (z, y), one per unbroken stretch, z rising.</summary>
        public List<Vector2[]> Decks = new List<Vector2[]>();
        public List<GapSpan> Gaps = new List<GapSpan>();
        public Guide Centre = new Guide().Key(0f, 0f), Half = new Guide().Key(0f, LayoutPlanner.LaneHalf);
        public List<Relief> Reliefs = new List<Relief>();
        public SectionKind Section;
        /// <summary>Over how many metres a pipe or tube grows out of flat ground, at each end.</summary>
        public float SectionEase = 9f;
        public EdgeKind Left = EdgeKind.Open, Right = EdgeKind.Open;

        public float Start => Decks[0][0].x;
        public float End { get { var d = Decks[Decks.Count - 1]; return d[d.Length - 1].x; } }

        /// <summary>Middle-line height. Over a gap, the height of the nearer rim.</summary>
        public float ProfileAt(float z)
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
                int low = 0, high = deck.Length - 1;
                while (high - low > 1)
                {
                    int mid = (low + high) / 2;
                    if (deck[mid].x <= z) low = mid; else high = mid;
                }
                return Mathf.Lerp(deck[low].y, deck[high].y, Mathf.InverseLerp(deck[low].x, deck[high].x, z));
            }
            return best;
        }

        public float Rise(float z) => Mathf.SmoothStep(0f, 1f, (z - Start) / SectionEase) * Mathf.SmoothStep(0f, 1f, (End - z) / SectionEase);

        public const float PipeDegrees = 78f, TubeSweep = 0.87f;
        public static float PipeFlat(float half) => half * 0.4f;
        public static float PipeRadius(float half) => (half - PipeFlat(half)) / Mathf.Sin(PipeDegrees * Mathf.Deg2Rad);
        public static float PipeHeight(float half) => PipeRadius(half) * (1f - Mathf.Cos(PipeDegrees * Mathf.Deg2Rad));

        /// <summary>Surface point as (x, y) at u from -1 (left edge) to 1 (right edge).</summary>
        public Vector2 Point(float z, float u)
        {
            float half = Half.At(z), x = u * half, y = ProfileAt(z);
            foreach (var relief in Reliefs) y += relief.At(x, z, half);
            if (Section == SectionKind.Pipe)
            {
                float over = Mathf.Abs(x) - PipeFlat(half), radius = PipeRadius(half);
                if (over > 0f) y += Rise(z) * (radius - Mathf.Sqrt(Mathf.Max(0f, radius * radius - over * over)));
            }
            else if (Section == SectionKind.Tube)
            {
                float e = Rise(z), radius = half * 0.85f, a = u * Mathf.PI * TubeSweep;
                x = Mathf.Lerp(x, radius * Mathf.Sin(a), e);
                y += e * radius * (1f - Mathf.Cos(a));
            }
            return new Vector2(Centre.At(z) + x, y);
        }

        public bool Covers(float x, float z)
        {
            if (z < Start || z > End || Mathf.Abs(x - Centre.At(z)) > Half.At(z) + 1e-3f) return false;
            foreach (var gap in Gaps) if (z > gap.Start && z < gap.End) return false;
            return true;
        }

        public float SurfaceAt(float x, float z)
        {
            float u = Mathf.Clamp((x - Centre.At(z)) / Half.At(z), -1f, 1f);
            if (Section != SectionKind.Tube) return Point(z, u).y;
            // The tube wall bulges past u = x / half, so search the lower half for x.
            float low = -0.5f / TubeSweep, high = -low;
            for (int i = 0; i < 18; i++)
            {
                float mid = (low + high) * 0.5f;
                if (Point(z, mid).x < x) low = mid; else high = mid;
            }
            return Point(z, low).y;
        }
    }

    /// <summary>A turn of the route between two distances, in degrees to the right.</summary>
    public readonly struct Bend
    {
        public const float Ease = 0.22f;
        public readonly float Start, End, Degrees;
        public Bend(float start, float end, float degrees) { Start = start; End = end; Degrees = degrees; }
        /// <summary>Radius of the tightest part.</summary>
        public float Radius => (End - Start) * (1f - Ease) / (Mathf.Abs(Degrees) * Mathf.Deg2Rad);
        public float HeadingAt(float z) => Degrees * LayoutPlanner.Ramp(Mathf.InverseLerp(Start, End, z), Ease);
    }

    /// <summary>
    /// One piece of the route. Content is planned in unrolled space, as if the way were straight along +Z, and Bend
    /// curls it into place. Every seam is flat across and as wide as its neighbour's, so pieces always meet flush.
    /// </summary>
    public sealed class RouteModule
    {
        const float BendStep = 0.5f;

        public int Index, Section;
        public ModuleKind Kind;
        public Look Look;
        public Vector3 Entry;
        /// <summary>Degrees to the right of district forward, at the entry.</summary>
        public float Yaw;
        /// <summary>Square hubs only: -1 leaves by the left side, 1 by the right, 0 straight on.</summary>
        public int Turn;
        public float Length;
        /// <summary>Half the lane width where this piece meets the one before / after.</summary>
        public float EntryHalf = LayoutPlanner.LaneHalf, ExitHalf = LayoutPlanner.LaneHalf;
        /// <summary>Fall per metre carried into the next piece.</summary>
        public float ExitGrade;
        /// <summary>The first is the main way, which never asks for more than the board can do.</summary>
        public List<Strip> Strips = new List<Strip> { new Strip() };
        public bool HasOldTownBranches;
        public bool HasOldTownJumpBonus;
        public List<Bend> Bends = new List<Bend>();
        public List<Feature> Features = new List<Feature>();
        /// <summary>Unrolled space.</summary>
        public List<Vector3> Coins = new List<Vector3>();
        public List<Flight> Flights = new List<Flight>();
        /// <summary>Half width of the steps in StairSet and TempleSteps.</summary>
        public float FlightHalf = 3f;
        /// <summary>A square park with ramps on its sides. Otherwise the module is strips.</summary>
        public bool IsHub;
        public float HubHalf = LayoutPlanner.PlazaHalf;
        /// <summary>The side line ramps up here / ramps back down here.</summary>
        public bool TerraceStarts, TerraceEnds;
        /// <summary>The neighbour carries the same edge on, so ours need not fade out at that end.</summary>
        public bool LeftJoinsBefore, LeftJoinsAfter, RightJoinsBefore, RightJoinsAfter;
        public bool Bowl;
        public float WaterLevel;
        public bool HasCheckpoint;
        public float CheckpointZ;
        /// <summary>Clear height under this module before the next piece of route below it.</summary>
        public float RoomBelow = 1000f;

        Vector3[] track;        // x, z of the middle line and heading in radians, every BendStep

        public Strip Main => Strips[0];
        public List<Vector2[]> Decks => Main.Decks;
        public List<GapSpan> Gaps => Main.Gaps;
        public EdgeKind Left => Kind == ModuleKind.Fork && Main.Centre.At(Length * 0.5f) > 0f ? Strips[1].Left : Main.Left;
        public EdgeKind Right => Kind == ModuleKind.Fork && Main.Centre.At(Length * 0.5f) < 0f ? Strips[1].Right : Main.Right;
        public bool IsPlaza => Kind == ModuleKind.Plaza || Kind == ModuleKind.Spawn || Kind == ModuleKind.Exit;
        public float EndHeight { get { var d = Decks[Decks.Count - 1]; return d[d.Length - 1].y; } }
        public Vector3 Forward => DirectionAt(0f);
        public Vector3 RightDirection => new Vector3(Forward.z, 0f, -Forward.x);
        public Vector3 ExitPoint => Turn == 0
            ? ToDistrict(new Vector3(0f, EndHeight, Length))
            : ToDistrict(new Vector3(Turn * HubHalf, EndHeight, HubHalf));
        public float ExitYaw => Yaw + Turn * 90f + HeadingAt(Length);

        /// <summary>Degrees turned since the entry.</summary>
        public float HeadingAt(float z)
        {
            float sum = 0f;
            foreach (var bend in Bends) sum += bend.HeadingAt(z);
            return sum;
        }

        Vector3 TrackAt(float z)
        {
            if (Bends.Count == 0) return new Vector3(0f, z, 0f);
            if (track == null)
            {
                int n = Mathf.CeilToInt(Length / BendStep) + 1;
                var points = new Vector3[n + 1];
                double x = 0, y = 0;
                for (int i = 0; i <= n; i++)
                {
                    points[i] = new Vector3((float)x, (float)y, HeadingAt(i * BendStep) * Mathf.Deg2Rad);
                    double a = HeadingAt((i + 0.5f) * BendStep) * Mathf.Deg2Rad;
                    x += Math.Sin(a) * BendStep; y += Math.Cos(a) * BendStep;
                }
                track = points;
            }
            float at = Mathf.Clamp(z, 0f, Length);
            int k = Mathf.Min((int)(at / BendStep), track.Length - 2);
            Vector3 p = Vector3.Lerp(track[k], track[k + 1], at / BendStep - k);
            if (at != z)
            {
                p.x += (z - at) * Mathf.Sin(p.z);
                p.y += (z - at) * Mathf.Cos(p.z);
            }
            return p;
        }

        /// <summary>Unrolled space to module space, which has its origin at the entry and +Z along the entry heading.</summary>
        public Vector3 Curl(Vector3 p)
        {
            if (Bends.Count == 0) return p;
            Vector3 t = TrackAt(p.z);
            return new Vector3(t.x + p.x * Mathf.Cos(t.z), p.y, t.y - p.x * Mathf.Sin(t.z));
        }

        /// <summary>Unrolled space to district space.</summary>
        public Vector3 ToDistrict(Vector3 local)
        {
            Vector3 p = Curl(local);
            float a = Yaw * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a);
            return Entry + new Vector3(p.x * c + p.z * s, p.y, p.z * c - p.x * s);
        }

        /// <summary>Level direction of travel in district space.</summary>
        public Vector3 DirectionAt(float z)
        {
            float a = (Yaw + HeadingAt(z)) * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
        }

        /// <summary>Main way height along its middle line, before relief.</summary>
        public float HeightAt(float z) => Main.ProfileAt(z);

        /// <summary>Riding surface height at any point of any strip, the main one first; NaN where there is no ground.</summary>
        public float SurfaceAt(float x, float z)
        {
            foreach (var strip in Strips) if (strip.Covers(x, z)) return strip.SurfaceAt(x, z);
            return float.NaN;
        }

        /// <summary>Like SurfaceAt, but gaps count as the height of their nearer rim, so a rail can cross one.</summary>
        public float GroundNear(float x, float z)
        {
            Strip nearest = Main;
            float best = float.MaxValue;
            foreach (var strip in Strips)
            {
                if (z < strip.Start - 0.01f || z > strip.End + 0.01f) continue;
                float miss = Mathf.Max(0f, Mathf.Abs(x - strip.Centre.At(z)) - strip.Half.At(z));
                if (miss < best) { best = miss; nearest = strip; }
            }
            return nearest.SurfaceAt(x, z);
        }

        /// <summary>How far the side line stands above the lane at z.</summary>
        public float TerraceRaise(float z)
        {
            float raise = LayoutPlanner.TerraceHeight;
            if (TerraceStarts) raise *= Mathf.SmoothStep(0f, 1f, z / LayoutPlanner.TerraceRamp);
            if (TerraceEnds) raise *= Mathf.SmoothStep(0f, 1f, (Length - z) / LayoutPlanner.TerraceRamp);
            return raise;
        }

        public static float EdgeReach(EdgeKind kind)
        {
            switch (kind)
            {
                case EdgeKind.Bank: case EdgeKind.Quarter: case EdgeKind.Terrace: return 4.1f;
                case EdgeKind.Wall: return 6f;
                case EdgeKind.Lip: return 1.6f;
                default: return 0.8f;
            }
        }

        /// <summary>Everything built at z, edges included, lies within this distance of the middle line.</summary>
        public float ReachAt(float z)
        {
            if (IsHub) return HubHalf + 4.1f;
            float reach = 0f;
            foreach (var s in Strips)
                if (z >= s.Start - 1f && z <= s.End + 1f)
                    reach = Mathf.Max(reach, Mathf.Abs(s.Centre.At(z)) + s.Half.At(z) + Mathf.Max(EdgeReach(s.Left), EdgeReach(s.Right)) + (s.Section == SectionKind.Tube ? 0.8f : 0f));
            return reach;
        }

        /// <summary>District rectangle round a band of this half width along the middle line, as (min x, min z, max x, max z).</summary>
        public Vector4 Footprint(float halfWidth)
        {
            var box = new Vector4(float.MaxValue, float.MaxValue, float.MinValue, float.MinValue);
            int steps = Bends.Count == 0 ? 1 : Mathf.CeilToInt(Length / 3f);
            for (int i = 0; i <= steps; i++)
                foreach (float x in new[] { -halfWidth, halfWidth })
                {
                    Vector3 p = ToDistrict(new Vector3(x, 0f, Length * i / steps));
                    box = new Vector4(Mathf.Min(box.x, p.x), Mathf.Min(box.y, p.z), Mathf.Max(box.z, p.x), Mathf.Max(box.w, p.z));
                }
            return box;
        }
    }

    /// <summary>A clear place for an enemy or booster, in district space.</summary>
    public struct PlannedSpot
    {
        public int Module;
        public float Along;         // metres of main route from the spawn
        public Vector3 Position, Forward, Up;
        public float HalfWidth, Length;
    }

    /// <summary>One cross-section of the route, for keeping things apart.</summary>
    public readonly struct TrackSample
    {
        public readonly Vector3 Position;
        public readonly float Reach, Along;
        public readonly int Module;
        public TrackSample(Vector3 position, float reach, float along, int module)
        { Position = position; Reach = reach; Along = along; Module = module; }
    }

    public sealed class DistrictPlan
    {
        public string Name;
        public int Depth;
        public BoardTier Tier;
        public CourseStyle Style;
        public List<RouteModule> Modules = new List<RouteModule>();
        public List<PlannedSpot> EnemySpots = new List<PlannedSpot>(), BoosterSpots = new List<PlannedSpot>();
        /// <summary>Every 3 m or so, spawn to exit.</summary>
        public List<TrackSample> Track = new List<TrackSample>();

        public float RouteLength { get { float sum = 0f; foreach (var m in Modules) sum += m.Length; return sum; } }

        public float LowestPoint
        {
            get
            {
                float low = 0f;
                foreach (var m in Modules)
                    foreach (var strip in m.Strips)
                        foreach (var deck in strip.Decks)
                            foreach (var p in deck)
                                low = Math.Min(low, m.Entry.y + p.y);
                return low;
            }
        }

        /// <summary>
        /// Level distance from a district point to the nearest thing built along the route, at any height; below zero
        /// over it. Good to about half a metre, on the safe side.
        /// </summary>
        public float RoomAround(float x, float z)
        {
            float best = float.MaxValue;
            foreach (var s in Track)
            {
                float dx = x - s.Position.x, dz = z - s.Position.z;
                var m = Modules[s.Module];
                float room;
                if (m.IsHub)
                {
                    Vector3 f = m.Forward;
                    float side = m.HubHalf + RouteModule.EdgeReach(EdgeKind.Quarter);
                    float a = Mathf.Abs(dx * f.x + dz * f.z) - side, b = Mathf.Abs(dx * f.z - dz * f.x) - side;
                    room = a > 0f && b > 0f ? Mathf.Sqrt(a * a + b * b) : Mathf.Max(a, b);
                }
                else room = Mathf.Sqrt(dx * dx + dz * dz) - s.Reach - 0.6f;
                best = Mathf.Min(best, room);
            }
            return best;
        }
    }
}
