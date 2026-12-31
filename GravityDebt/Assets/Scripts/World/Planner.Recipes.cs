using System;
using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.World
{
    /// <summary>One recipe per kind of piece. Each is planned as if straight; bends are added last.</summary>
    sealed partial class Planner
    {
        // ---- shared steps ----

        /// <summary>
        /// Ground for the main strip. Steady styles add their fall on top, so a long descent runs on through the seams;
        /// level pieces ease out of it at their start.
        /// </summary>
        void Lay(RouteModule m, bool level, Action<GroundLine> build)
        {
            var g = new GroundLine(m.Main);
            build(g);
            g.Done();
            m.Length = g.Z;
            m.ExitGrade = level || rules.GradeMax <= 0f ? 0f
                : Range(rules.GradeMin, rules.GradeMax) * Mathf.Clamp01((DeepestRoute + cursor.y) / 20f);
            Tilt(m.Main, m.ExitGrade);
        }

        void Tilt(Strip strip, float to)
        {
            if (grade == 0f && to == 0f) return;
            float Fall(float z) => z < SeamGradeBlend
                ? grade * z + (to - grade) * z * z / (2f * SeamGradeBlend)
                : (grade + to) * 0.5f * SeamGradeBlend + to * (z - SeamGradeBlend);
            for (int d = 0; d < strip.Decks.Count; d++)
            {
                var points = new List<Vector2>();
                var deck = strip.Decks[d];
                points.Add(deck[0]);
                for (int i = 1; i < deck.Length; i++)
                {
                    int n = deck[i - 1].x < SeamGradeBlend ? Mathf.CeilToInt(deck[i].x - deck[i - 1].x) : 1;
                    for (int k = 1; k <= n; k++) points.Add(k == n ? deck[i] : Vector2.Lerp(deck[i - 1], deck[i], k / (float)n));
                }
                for (int i = 0; i < points.Count; i++) points[i] -= new Vector2(0f, Fall(points[i].x));
                strip.Decks[d] = points.ToArray();
            }
            for (int i = 0; i < strip.Gaps.Count; i++)
            {
                var gap = strip.Gaps[i];
                strip.Gaps[i] = new GapSpan(gap.Start, gap.Length, gap.Drop + Fall(gap.End) - Fall(gap.Start), gap.Lip);
            }
        }

        /// <summary>Entry width, then the piece's own, then the next piece's.</summary>
        void Widths(RouteModule m, float body)
        {
            float ease = Mathf.Min(10f, m.Length * 0.28f);
            m.Main.Half = new Guide().Key(0f, m.EntryHalf).Key(ease, body).Key(m.Length - ease, body).Key(m.Length, m.ExitHalf);
        }

        void Edges(RouteModule m, EdgeKind left, EdgeKind right) { m.Main.Left = left; m.Main.Right = right; }
        void Edges(RouteModule m, EdgeKind both) => Edges(m, both, both);
        void StyleEdges(RouteModule m) => Edges(m, Edge(), Edge());

        float BodyHalf() => Range(rules.HalfMin, rules.HalfMax);

        /// <summary>Turns a stretch as far as its width allows, towards whichever side keeps the route heading on.</summary>
        float Turn(RouteModule m, float from, float to, float most, float sign = 0f)
        {
            float wide = 0f;
            for (float z = from; z <= to; z += 3f) wide = Mathf.Max(wide, m.ReachAt(z));
            // Well clear of the inside edge, where a bend squeezes slopes along the way and makes them steeper.
            float tightest = Mathf.Max(16f, wide * 1.7f + 3f);
            float limit = Mathf.Min(most, (to - from) * (1f - Bend.Ease) / tightest * Mathf.Rad2Deg);
            float degrees = Range(0.55f, 1f) * limit * (sign != 0f ? sign : Side());
            float now = heading + m.HeadingAt(m.Length);
            if (sign == 0f && Mathf.Abs(now + degrees) > MaxHeading) degrees = -degrees;
            if (Mathf.Abs(now + degrees) > MaxHeading + 20f) return 0f;
            m.Bends.Add(new Bend(from, to, degrees));
            return degrees;
        }

        /// <summary>One curve, or an S, or now and then nothing.</summary>
        void Wander(RouteModule m, float most = 0f)
        {
            if (most <= 0f) most = rules.Bend;
            float roll = Range(0f, 1f), mid = m.Length * Range(0.45f, 0.55f);
            if (roll < 0.1f) return;
            if (roll < 0.55f || m.Length < 36f) { Turn(m, 1f, m.Length - 1f, most); return; }
            float first = Turn(m, 1f, mid, most);
            Turn(m, mid, m.Length - 1f, most, -Mathf.Sign(first));
        }

        void Coin(RouteModule m, float x, float z, float above = 0.8f)
        {
            float y = m.SurfaceAt(x, z);
            if (!float.IsNaN(y)) m.Coins.Add(new Vector3(x, y + above, z));
        }

        void CoinLine(RouteModule m, float from, float to, int count, Func<float, float> x, float above = 0.8f)
        {
            for (int i = 0; i < count; i++)
            {
                float z = Mathf.Lerp(from, to, count < 2 ? 0.5f : i / (count - 1f));
                Coin(m, x(z), z, above);
            }
        }

        void ArcCoins(RouteModule m, Strip strip, GapSpan gap)
        {
            float from = strip.ProfileAt(gap.Start), to = strip.ProfileAt(gap.End);
            int n = gap.Length > 9f ? 7 : gap.Length > 2.5f ? 5 : 3;
            for (int i = 0; i < n; i++)
            {
                float s = (i + 0.5f) / n, z = gap.Start + gap.Length * s;
                m.Coins.Add(new Vector3(strip.Centre.At(z), Mathf.Lerp(from, to, s) + 0.9f + (1.4f + gap.Length * 0.1f) * 4f * s * (1f - s), z));
            }
        }

        void Put(RouteModule m, FeatureKind kind, float x, float z, float length, float width, float height) =>
            m.Features.Add(new Feature(kind, x, z, length, width, height));

        float NextGap(TierBudget b)
        {
            float maximum = b.MaxGap;
            if (plan.Depth == 2 && plan.Style == CourseStyle.City && tier == BoardTier.Skateboard)
                maximum = Mathf.Min(maximum, OldTownRoutes.MainGapLimit());
            return Range(Mathf.Min(b.MinGap, maximum), maximum);
        }
        float NextDrop(TierBudget b) => Range(b.MinDrop, b.MaxDrop);

        /// <summary>One obstacle at a time, so there is always a clear way round.</summary>
        void StreetFeatures(RouteModule m, float from, float to, float half)
        {
            float z = from;
            while (true)
            {
                float x = Side() * Range(0.4f, Mathf.Max(0.5f, half - 3f));
                Feature f;
                switch (rng.Next(9))
                {
                    case 0: f = new Feature(FeatureKind.Kicker, x, z, 2.8f, 2.6f, Range(0.4f, 0.6f)); break;
                    case 1: f = new Feature(FeatureKind.ManualPad, x, z, Range(4f, 6f), 2.6f, 0.25f); break;
                    case 2: f = new Feature(FeatureKind.Ledge, x, z, Range(5f, 8f), 0.9f, Range(0.4f, 0.5f)); break;
                    case 3: f = new Feature(FeatureKind.Pyramid, 0f, z, Range(7f, 9f), Mathf.Min(half * 1.3f, 8f), Range(0.8f, 1.1f)); break;
                    case 4: f = new Feature(FeatureKind.Spine, x * 0.5f, z, 6f, half, Range(0.8f, 1.1f)); break;
                    case 5: f = new Feature(m.Look == Look.Neon ? FeatureKind.Ledge : FeatureKind.Log, x, z, Range(5f, 7f), 0.6f, 0.45f); break;
                    default: f = new Feature(FeatureKind.Rail, x, z, Range(6f, 10f), 0.1f, Range(0.45f, 0.65f)); break;
                }
                if (f.End > to) break;
                m.Features.Add(f);
                for (int i = 0; i < 3; i++) Coin(m, f.X, f.Z + f.Length * (0.2f + 0.3f * i), f.Height + 0.9f);
                z = f.End + (Chance(0.45f) ? Range(13f, 18f) : Range(6f, 9f));
            }
        }

        // ---- rests ----

        RouteModule Hub(ModuleKind kind)
        {
            int turn = 0;
            if (kind == ModuleKind.Plaza)
                turn = Mathf.Abs(heading) > 30f ? (Chance(0.8f) ? -(int)Mathf.Sign(heading) : 0) : (Chance(0.75f) ? Side() : 0);
            var m = new RouteModule
            {
                Kind = kind, Turn = turn, IsHub = true, Look = rules.Look, EntryHalf = seam, ExitHalf = NextSeam(),
                HubHalf = kind == ModuleKind.Plaza ? Range(12f, 16f) : LayoutPlanner.PlazaHalf
            };
            Edges(m, EdgeKind.Quarter);
            new GroundLine(m.Main).Flat(m.HubHalf * 2f).Done();
            m.Length = m.HubHalf * 2f;
            m.Main.Half = new Guide().Key(0f, m.HubHalf);
            if (kind != ModuleKind.Plaza) return m;

            float mid = m.HubHalf;
            switch (rng.Next(7))
            {
                case 0:
                    m.Bowl = true;
                    for (int i = 0; i < 8; i++)
                        m.Coins.Add(new Vector3(Mathf.Cos(i * Mathf.PI / 4f) * 3.4f, -0.6f, mid + Mathf.Sin(i * Mathf.PI / 4f) * 3.4f));
                    break;
                case 1:
                    Put(m, FeatureKind.Funbox, 0f, mid - 5.5f, 11f, 5f, 0.9f);
                    CoinLine(m, mid - 2f, mid + 2f, 3, z => 0f, 2.2f);
                    break;
                case 2:
                    foreach (float x in new[] { -4.5f, 4.5f }) Put(m, FeatureKind.Ledge, x, mid - 4f, 8f, 1f, 0.45f);
                    Put(m, FeatureKind.ManualPad, 0f, mid - 2.5f, 5f, 3f, 0.25f);
                    CoinLine(m, mid - 3f, mid + 3f, 4, z => 4.5f, 1.3f);
                    break;
                case 3:
                    Put(m, FeatureKind.Pyramid, 0f, mid - 5f, 10f, 10f, 1.3f);
                    CoinLine(m, mid - 1.5f, mid + 1.5f, 3, z => 0f, 2.4f);
                    break;
                case 4:
                    Put(m, FeatureKind.Spine, 0f, mid - 3.5f, 7f, 11f, 1.3f);
                    foreach (float x in new[] { -3f, 0f, 3f }) Coin(m, x, mid, 2.6f);
                    break;
                case 5:
                    foreach (float x in new[] { -5f, 5f }) Put(m, FeatureKind.Hip, x, mid - 4f, 8f, 6f, 1.1f);
                    Put(m, FeatureKind.Rail, 0f, mid - 5f, 10f, 0.1f, 0.55f);
                    CoinLine(m, mid - 3f, mid + 3f, 4, z => 0f, 1.4f);
                    break;
                default:
                    Put(m, FeatureKind.Pyramid, -4.5f, mid - 3.5f, 7f, 7f, 0.9f);
                    Put(m, FeatureKind.Ledge, 5f, mid - 4.5f, 9f, 1.2f, 0.5f);
                    Put(m, FeatureKind.Rail, 1.5f, mid - 4f, 8f, 0.1f, 0.5f);
                    CoinLine(m, mid - 3f, mid + 3f, 4, z => 5f, 1.3f);
                    break;
            }
            return m;
        }

        RouteModule Start()
        {
            var m = New(ModuleKind.Spawn);
            Lay(m, true, g => g.Flat(26f));
            m.Main.Half = new Guide().Key(0f, 5f).Key(9f, 9f).Key(17f, 9f).Key(26f, m.ExitHalf);
            Edges(m, EdgeKind.Bank);
            return m;
        }

        /// <summary>Runs uphill at the end, so a fast arrival stops by itself.</summary>
        RouteModule Finish()
        {
            var m = New(ModuleKind.Exit);
            Lay(m, true, g => g.Flat(24f).Ease(10f, 2.6f).Flat(2f));
            m.Main.Half = new Guide().Key(0f, m.EntryHalf).Key(9f, 7f).Key(20f, 7f).Key(36f, 6f);
            Edges(m, EdgeKind.Bank);
            return m;
        }

        /// <summary>A round natural park.</summary>
        RouteModule Basin()
        {
            var m = New(ModuleKind.Plaza);
            float size = Range(34f, 46f), wide = Mathf.Clamp(rules.HalfMax * 0.8f + 4f, 11f, 15f);
            Lay(m, true, g => g.Flat(size));
            m.Main.Half = new Guide().Key(0f, m.EntryHalf).Key(size * 0.35f, wide).Key(size * 0.65f, wide).Key(size, m.ExitHalf);
            StyleEdges(m);
            float mid = size * 0.5f;
            switch (rng.Next(4))
            {
                case 0:
                    m.Main.Reliefs.Add(new Relief(ReliefKind.Bowls, mid - 9f, mid + 9f, 1.9f, 18f, 0f, 2f));
                    CoinLine(m, mid - 5f, mid + 5f, 6, z => 0f);
                    break;
                case 1:
                    m.Main.Reliefs.Add(new Relief(ReliefKind.Bowls, mid - 13f, mid + 13f, 1.3f, 13f, 0.35f, 2f));
                    CoinLine(m, mid - 9f, mid + 9f, 7, z => 3.5f * -Mathf.Sin((z - mid) * 0.24f));
                    break;
                case 2:
                    m.Main.Reliefs.Add(new Relief(ReliefKind.Gully, 5f, size - 5f, 2.4f));
                    Put(m, FeatureKind.Pyramid, 0f, mid - 4.5f, 9f, 8f, 1f);
                    CoinLine(m, mid - 3f, mid + 3f, 4, z => 0f, 2f);
                    break;
                default:
                    Put(m, FeatureKind.Spine, 0f, mid - 3.5f, 7f, wide * 1.1f, 1.2f);
                    CoinLine(m, mid - 9f, mid + 9f, 7, z => Mathf.Sin((z - mid) * 0.3f) * 4f, 1.4f);
                    break;
            }
            return m;
        }

        // ---- pieces ----

        RouteModule New(ModuleKind kind) => new RouteModule { Kind = kind, Look = rules.Look, EntryHalf = seam, ExitHalf = NextSeam() };

        RouteModule Make(ModuleKind kind)
        {
            var m = New(kind);
            switch (kind)
            {
                case ModuleKind.Funbox: Funbox(m); break;
                case ModuleKind.StairSet: StairSet(m); break;
                case ModuleKind.TempleSteps: TempleSteps(m); break;
                case ModuleKind.HalfPipe:
                case ModuleKind.GlassPipe: HalfPipe(m); break;
                case ModuleKind.FullPipe: FullPipe(m); break;
                case ModuleKind.Gap: Gap(m); break;
                case ModuleKind.Rooftops: Rooftops(m); break;
                case ModuleKind.RailGarden: RailGarden(m); break;
                case ModuleKind.MarketSquare: MarketSquare(m); break;
                case ModuleKind.Battlement: Battlement(m); break;
                case ModuleKind.CartRamp: CartRamp(m); break;
                case ModuleKind.BridgeSpan: BridgeSpan(m); break;
                case ModuleKind.BrokenCauseway: BrokenCauseway(m); break;
                case ModuleKind.OpenSlope: OpenSlope(m); break;
                case ModuleKind.Moguls: Moguls(m); break;
                case ModuleKind.Slalom: Slalom(m); break;
                case ModuleKind.BigKicker: BigKicker(m); break;
                case ModuleKind.Gully: Gully(m); break;
                case ModuleKind.Rollers: Rollers(m); break;
                case ModuleKind.Drop: Drop(m); break;
                case ModuleKind.DuneField: DuneField(m); break;
                case ModuleKind.Crest: Crest(m); break;
                case ModuleKind.Boardwalk: Boardwalk(m); break;
                case ModuleKind.Pier: Pier(m); break;
                case ModuleKind.TidePools: TidePools(m); break;
                case ModuleKind.SeaWall: SeaWall(m); break;
                case ModuleKind.CanyonRun: CanyonRun(m); break;
                case ModuleKind.Branch: Branch(m); break;
                case ModuleKind.CanopyDecks: Isles(m, 5f, 7.5f, 3 + rng.Next(2)); break;
                case ModuleKind.IsleHop: Isles(m, Mathf.Max(4.5f, seam * 0.7f), Range(8f, 11f), 2 + rng.Next(2)); break;
                case ModuleKind.Spiral: Spiral(m); break;
                case ModuleKind.Fork: Fork(m); break;
                case ModuleKind.Highway: Highway(m); break;
                case ModuleKind.BillboardRun: BillboardRun(m); break;
                case ModuleKind.RampLoop: RampLoop(m); break;
                case ModuleKind.BrokenGround: BrokenGround(m); break;
                case ModuleKind.Water: Water(m); break;
                case ModuleKind.Islands: Islands(m); break;
                default: Street(m); break;
            }
            if (terraceSide != 0) Edges(m, terraceSide < 0 ? EdgeKind.Terrace : EdgeKind.Curb, terraceSide > 0 ? EdgeKind.Terrace : EdgeKind.Curb);
            return m;
        }

        /// <summary>Terraced sections keep one width, so the side line runs straight on.</summary>
        float StreetHalf() => terraceSide != 0 ? LayoutPlanner.LaneHalf : BodyHalf();

        void Street(RouteModule m)
        {
            float half = StreetHalf(), run = Range(30f, 44f);
            Lay(m, false, g => g.Flat(2f).Grade(run, -run * Range(0.03f, 0.06f + 0.04f * t)).Flat(2f));
            Widths(m, half); StyleEdges(m);
            StreetFeatures(m, Range(6f, 9f), m.Length - 5f, half);
            if (terraceSide == 0) Wander(m);
        }

        void Funbox(RouteModule m)
        {
            float box = Range(11f, 14f), height = Range(0.8f, 1.1f);
            Lay(m, false, g => g.Flat(box + 13f).Ease(9f, -Range(0.4f, 0.8f + 0.6f * t)).Flat(3f));
            Widths(m, StreetHalf()); StyleEdges(m);
            Put(m, FeatureKind.Funbox, 0f, 8f, box, 5f, height);
            CoinLine(m, 8f + box * 0.3f, 8f + box * 0.7f, 5, z => 0f, height + 1.5f);
        }

        void StairSet(RouteModule m)
        {
            int count = 4 + Mathf.FloorToInt(t * 4f) + rng.Next(2);
            float run = count * LayoutPlanner.StepRun;
            Lay(m, true, g => g.Flat(11f).Ease(run + 2f, -count * LayoutPlanner.StepRise).Flat(13f));
            Widths(m, terraceSide != 0 ? LayoutPlanner.LaneHalf : Range(6f, 8f)); StyleEdges(m);
            if (m.Look == Look.Timber || m.Look == Look.Earth) m.Look = Look.Stone;
            m.Flights.Add(new Flight(12f, count));
            float top = m.HeightAt(11f);
            for (int i = 0; i < 5; i++)
            {
                float s = i * 0.25f;
                m.Coins.Add(new Vector3(1.5f, top + 1.1f + 3.2f * s * (1f - s) - count * LayoutPlanner.StepRise * s, 11.5f + (run + 2f) * s));
            }
        }

        /// <summary>Broad terraces with a flight down the middle of each.</summary>
        void TempleSteps(RouteModule m)
        {
            int flights = 2 + rng.Next(2), count = 4 + rng.Next(3);
            float run = count * LayoutPlanner.StepRun, flat = Range(11f, 14f);
            Lay(m, true, g =>
            {
                for (int i = 0; i < flights; i++) g.Flat(flat).Ease(run + 2f, -count * LayoutPlanner.StepRise);
                g.Flat(12f);
            });
            m.Look = Look.Stone;
            m.FlightHalf = Range(3f, 4f);
            Widths(m, Range(8.5f, 11f)); Edges(m, Chance(0.5f) ? EdgeKind.Parapet : EdgeKind.Curb);
            for (int i = 0; i < flights; i++)
            {
                float start = (i + 1) * flat + i * (run + 2f) + 1f;
                m.Flights.Add(new Flight(start, count));
                float x = (i % 2 * 2 - 1) * (m.FlightHalf + 2.4f);
                CoinLine(m, start - 1f, start + run + 1f, 4, z => x);
                if (i > 0) Put(m, FeatureKind.Ledge, -x, start - flat + 1f, 6f, 1f, 0.45f);
            }
        }

        void HalfPipe(RouteModule m)
        {
            bool glass = m.Kind == ModuleKind.GlassPipe;
            float run = glass ? Range(46f, 60f) : Range(34f, 48f), half = glass ? Range(7.5f, 9.5f) : Range(6f, 7.8f);
            Lay(m, false, g => g.Flat(2f).Grade(run, -run * Range(0.03f, 0.06f + 0.02f * t)).Flat(2f));
            Widths(m, half); Edges(m, EdgeKind.Lip);
            m.Main.Section = SectionKind.Pipe;
            if (!glass && rules.Look == Look.Stone) m.Look = Look.Timber;
            Turn(m, 4f, m.Length - 4f, Mathf.Min(rules.Bend, 50f));
            // A weaving line that climbs each wall in turn.
            CoinLine(m, 10f, m.Length - 10f, 12, z => Mathf.Sin((z - 10f) * 0.28f) * half * 0.82f);
        }

        void FullPipe(RouteModule m)
        {
            float run = Range(44f, 58f), half = Range(5.8f, 7f);
            Lay(m, false, g => g.Flat(run));
            Widths(m, half); Edges(m, EdgeKind.Open);
            m.Main.Section = SectionKind.Tube;
            m.Main.SectionEase = 13f;
            Turn(m, 6f, m.Length - 6f, Mathf.Min(rules.Bend, 45f));
            float radius = half * 0.85f;
            for (int i = 0; i < 12; i++)
            {
                float z = 15f + (run - 30f) * i / 11f, a = Mathf.Sin(i * 0.75f) * 1.7f;
                m.Coins.Add(new Vector3(Mathf.Sin(a) * (radius - 0.8f), m.HeightAt(z) + radius - Mathf.Cos(a) * (radius - 0.8f), z));
            }
        }

        void Gap(RouteModule m)
        {
            Lay(m, true, g => g.Flat(12f).Kick(budget.LipLength, budget.Lip).Break(NextGap(budget), NextDrop(budget))
                .Flat(5f).Ease(11f, -Range(0.6f, 1.2f + t)).Flat(4f));
            Widths(m, StreetHalf());
            Edges(m, rules.Hubs ? EdgeKind.Curb : EdgeKind.Open);
            ArcCoins(m, m.Main, m.Gaps[0]);
        }

        void Rooftops(RouteModule m)
        {
            int roofs = 2 + rng.Next(2);
            Lay(m, true, g =>
            {
                g.Flat(13f);
                for (int i = 0; i < roofs; i++) g.Break(NextGap(budget), NextDrop(budget)).Flat(i == roofs - 1 ? 15f : 18f);
            });
            Widths(m, StreetHalf()); Edges(m, EdgeKind.Curb);
            for (int i = 0; i < m.Gaps.Count; i++)
            {
                ArcCoins(m, m.Main, m.Gaps[i]);
                if (i > 0) Put(m, FeatureKind.Rail, Side() * 3f, m.Gaps[i].Start - 7.5f, 6f, 0.1f, 0.5f);
            }
        }

        void RailGarden(RouteModule m)
        {
            Lay(m, false, g => g.Flat(3f).Grade(44f, -Range(1.2f, 2.4f)).Flat(3f));
            Widths(m, Range(7f, 9f)); Edges(m, EdgeKind.Curb);
            foreach (float x in new[] { -4.4f, 0f, 4.4f })
                for (float z = 9f + Range(0f, 6f); ;)
                {
                    float rail = Range(8f, 15f);
                    if (z + rail > m.Length - 6f) break;
                    Put(m, x == 0f && Chance(0.4f) ? FeatureKind.Ledge : FeatureKind.Rail, x, z, rail, x == 0f ? 0.8f : 0.1f, Range(0.45f, 0.65f));
                    CoinLine(m, z + 1.5f, z + rail - 1.5f, 4, _ => x, 1.4f);
                    z += rail + Range(5f, 8f);
                }
            Wander(m, 30f);
        }

        void MarketSquare(RouteModule m)
        {
            float half = Range(10.5f, 13f);
            Lay(m, true, g => g.Flat(Range(38f, 46f)));
            Widths(m, half); Edges(m, Chance(0.5f) ? EdgeKind.Quarter : EdgeKind.Bank, EdgeKind.Curb);
            m.Look = Look.Stone;
            // Low stalls and crates in two rows, with a funbox or pyramid where a well might stand.
            float mid = m.Length * 0.5f;
            Put(m, Chance(0.5f) ? FeatureKind.Pyramid : FeatureKind.Funbox, 0f, mid - 5f, 10f, 6f, 1f);
            foreach (float side in new[] { -1f, 1f })
                for (float z = 11f; z < m.Length - 15f; z += Range(10f, 12f))
                    Put(m, Chance(0.5f) ? FeatureKind.Ledge : FeatureKind.ManualPad, side * Range(6f, half - 2.5f), z, Range(4.5f, 6f), Range(1.2f, 2.2f), Range(0.3f, 0.5f));
            CoinLine(m, 6f, m.Length - 6f, 10, z => Mathf.Sin((z - mid) * 0.16f) * 4.6f);
        }

        void Battlement(RouteModule m)
        {
            float half = Range(3.6f, 5f), run = Range(44f, 62f);
            Lay(m, false, g => g.Flat(3f).Grade(run, -Range(1.5f, 3f)).Flat(3f));
            m.Look = Look.Stone;
            Widths(m, half); Edges(m, EdgeKind.Parapet);
            for (float z = 12f; z < m.Length - 14f; z += Range(24f, 30f))
                Put(m, Chance(0.6f) ? FeatureKind.Ledge : FeatureKind.Rail, Side() * (half - 1.4f), z, Range(5f, 8f), 0.8f, 0.45f);
            CoinLine(m, 8f, m.Length - 8f, 9, z => 0f);
            Wander(m, 60f);
        }

        /// <summary>A steep timber zigzag.</summary>
        void CartRamp(RouteModule m)
        {
            float run = Range(42f, 54f), half = Range(4.2f, 5.6f);
            Lay(m, false, g => g.Flat(4f).Grade(run, -run * Range(0.1f, 0.14f)).Flat(5f));
            m.Look = Look.Timber;
            Widths(m, half); Edges(m, EdgeKind.Fence);
            float mid = m.Length * 0.5f, first = Mathf.Sign(Turn(m, 3f, mid, 80f));
            Turn(m, mid, m.Length - 3f, 80f, -first);
            m.Main.Reliefs.Add(new Relief(ReliefKind.Bank, 3f, mid, 0.9f, 1f, -first));
            m.Main.Reliefs.Add(new Relief(ReliefKind.Bank, mid, m.Length - 3f, 0.9f, 1f, first));
            CoinLine(m, 8f, m.Length - 8f, 9, z => (z < mid ? -1f : 1f) * first * half * 0.5f);
        }

        void BridgeSpan(RouteModule m)
        {
            float arch = Range(1.4f, 2.4f), ramp = Range(16f, 20f), span = Range(14f, 20f), half = Range(3.4f, 4.8f);
            Lay(m, false, g => g.Flat(4f).Ease(ramp, arch).Flat(span).Ease(ramp + 2f, -arch - Range(0.8f, 1.6f)).Flat(4f));
            if (rules.Look == Look.Earth) m.Look = Chance(0.5f) ? Look.Timber : Look.Stone;
            Widths(m, half); Edges(m, m.Look == Look.Stone ? EdgeKind.Parapet : m.Look == Look.Neon ? EdgeKind.Curb : EdgeKind.Fence);
            Put(m, FeatureKind.Rail, Side() * half * 0.55f, 5f + ramp, span - 2f, 0.1f, 0.5f);
            CoinLine(m, 8f, m.Length - 8f, 9, z => 0f);
            if (Chance(0.6f)) Turn(m, 2f, m.Length - 2f, 30f);
        }

        /// <summary>A narrow way that weaves, with loose slabs beside it for anyone cutting corners.</summary>
        void BrokenCauseway(RouteModule m)
        {
            float half = Range(3.2f, 4f), run = Range(48f, 60f), swing = Range(3f, 4.2f), sign = Side();
            Lay(m, true, g => g.Flat(8f).Grade(run - 14f, -Range(0.8f, 2f)).Flat(6f));
            Widths(m, half); Edges(m, EdgeKind.Open);
            if (plan.Style == CourseStyle.Dunes) m.Look = Look.Stone;
            int legs = Mathf.RoundToInt((run - 16f) / 14f);
            float leg = (run - 16f) / legs;
            var weave = new Guide().Key(0f, 0f).Key(8f, 0f);
            for (int i = 0; i < legs; i++) weave.Key(8f + (i + 0.5f) * leg, (i % 2 == 0 ? sign : -sign) * swing);
            m.Main.Centre = weave.Key(run - 8f, 0f);
            for (int i = 0; i < legs; i++)
            {
                float mid = 8f + (i + 0.5f) * leg, size = Range(4.5f, 6.5f), z0 = mid - size * 0.5f, z1 = mid + size * 0.5f;
                // On the inside of each swing, a hop away from the way itself.
                float x = (i % 2 == 0 ? -sign : sign) * (half + 3.6f - swing + 1f);
                var slab = new Strip { Centre = new Guide().Key(0f, x), Half = new Guide().Key(0f, 1.9f) };
                slab.Decks.Add(new[] { new Vector2(z0, m.HeightAt(z0)), new Vector2(z1, m.HeightAt(z1)) });
                m.Strips.Add(slab);
                for (int k = 0; k < 3; k++) m.Coins.Add(new Vector3(x, m.HeightAt(mid) + 0.9f, mid + (k - 1) * 1.3f));
            }
            CoinLine(m, 9f, run - 9f, 6, z => m.Main.Centre.At(z));
        }

        void OpenSlope(RouteModule m)
        {
            float half = Range(11f, 15f), side = Side();
            Lay(m, false, g => g.Flat(Range(46f, 64f)));
            Widths(m, half); StyleEdges(m);
            int n = 0;
            for (float z = 10f; z < m.Length - 9f; z += 9f, n++)
                Put(m, FeatureKind.SlalomGate, side * (n % 2 * 2 - 1) * half * 0.4f, z, 0.3f, 4f, 1.7f);
            CoinLine(m, 10f, 10f + (n - 1) * 9f, n * 2 - 1, z => -side * half * 0.4f * Mathf.Cos((z - 10f) * Mathf.PI / 9f));
            Put(m, FeatureKind.Kicker, -side * half * 0.62f, m.Length * 0.45f, 4.5f, 4f, 0.9f);
            for (int i = 0; i < 6; i++) Put(m, FeatureKind.Mogul, side * half * Range(0.68f, 0.8f), 12f + i * 5f, 4f, 4f, Range(0.4f, 0.6f));
            Wander(m);
        }

        void Moguls(RouteModule m)
        {
            Lay(m, false, g => g.Flat(Range(36f, 50f)));
            Widths(m, Range(8f, 12f)); StyleEdges(m);
            m.Main.Reliefs.Add(new Relief(ReliefKind.Moguls, 5f, m.Length - 5f, Range(0.4f, 0.55f), 5.5f, 0f, 6f));
            CoinLine(m, 8f, m.Length - 8f, 12, z => Mathf.Sin(z * 0.38f) * 2.75f);
            Wander(m, 40f);
        }

        void Slalom(RouteModule m)
        {
            float half = Range(6f, 8f), most = Mathf.Max(60f, rules.Bend);
            Lay(m, false, g => g.Flat(Range(56f, 74f)));
            Widths(m, half); Edges(m, EdgeKind.Bank);
            float third = m.Length / 3f, sign = Mathf.Sign(Turn(m, 1f, third, most));
            Turn(m, third, third * 2f, most * 1.3f, -sign);
            Turn(m, third * 2f, m.Length - 1f, most, sign);
            for (int i = 0; i < 3; i++)
                m.Main.Reliefs.Add(new Relief(ReliefKind.Bank, i * third, (i + 1) * third, 1.7f, 1f, (i % 2 == 0 ? -1f : 1f) * sign));
            for (int i = 0; i < 6; i++) Put(m, FeatureKind.SlalomGate, (i % 2 * 2 - 1) * 1.6f, third * (0.25f + 0.5f * i), 0.3f, 3.2f, 1.7f);
            CoinLine(m, 7f, m.Length - 7f, 14, z => Mathf.Sin(z / third * Mathf.PI) * -sign * half * 0.4f);
        }

        /// <summary>A full-width table: clear it, or just roll over.</summary>
        void BigKicker(RouteModule m)
        {
            float height = Range(1.5f, 2.1f), table = Range(6f, 9f);
            Lay(m, false, g => g.Flat(12f).Kick(8f, height).Flat(table).Ease(12f, -height).Flat(12f));
            Widths(m, Range(7f, 10f)); StyleEdges(m);
            float lip = 20f, land = 20f + table + 8f, peak = m.HeightAt(lip);
            for (int i = 0; i < 7; i++)
            {
                float s = i / 6f;
                m.Coins.Add(new Vector3(0f, Mathf.Lerp(peak, m.HeightAt(land), s) + 0.9f + 1.7f * 4f * s * (1f - s), Mathf.Lerp(lip, land, s)));
            }
        }

        void Gully(RouteModule m)
        {
            float half = Range(8f, 11f);
            Lay(m, false, g => g.Flat(Range(44f, 62f)));
            Widths(m, half); Edges(m, EdgeKind.Open);
            m.Main.Reliefs.Add(new Relief(ReliefKind.Gully, 2f, m.Length - 2f, Range(2.2f, 2.9f), 1f, 0f, 10f));
            if (Chance(0.6f)) Put(m, FeatureKind.Log, 0f, m.Length * 0.5f - 4f, 8f, 0.6f, 0.45f);
            CoinLine(m, 8f, m.Length - 8f, 13, z => Mathf.Sin((z - 8f) * 0.25f) * half * 0.62f);
            Wander(m);
        }

        void Rollers(RouteModule m)
        {
            float size = Range(8f, 9.5f);
            int count = 4 + rng.Next(2);
            Lay(m, false, g => g.Flat(count * size + 12f));
            Widths(m, Range(4.5f, 6.5f)); StyleEdges(m);
            m.Main.Reliefs.Add(new Relief(ReliefKind.Rollers, 6f, 6f + count * size, Range(0.65f, 0.95f), size, 0f, 2f));
            for (int i = 0; i < count; i++) CoinLine(m, 6f + size * (i + 0.35f), 6f + size * (i + 0.65f), 3, z => 0f, 1.4f);
        }

        /// <summary>Either a long plunge, or a sheer step down onto a slope.</summary>
        void Drop(RouteModule m)
        {
            bool sheer = Chance(0.55f);
            float fall = Range(4.5f, 6f), step = Range(1.6f, 2.6f);
            Lay(m, true, g =>
            {
                if (sheer) g.Flat(13f).Break(0.8f, step).Flat(1f).Ease(16f, -fall * 0.6f).Flat(9f);
                else g.Flat(8f).Ease(fall * 3f, -fall).Flat(10f).Ease(12f, -1f).Flat(3f);
            });
            Widths(m, Range(6f, 9f)); Edges(m, sheer ? EdgeKind.Open : Edge());
            if (sheer)
            {
                float top = m.HeightAt(13f);
                for (int i = 0; i < 6; i++) m.Coins.Add(new Vector3(0f, top + 1.2f - i * i * 0.13f, 13f + i * 1.7f));
            }
            else CoinLine(m, 9f, 8f + fall * 3f, 7, z => 0f);
        }

        void DuneField(RouteModule m)
        {
            Lay(m, false, g => g.Flat(Range(48f, 66f)));
            Widths(m, Range(11.5f, 15f)); Edges(m, EdgeKind.Open, Chance(0.4f) ? EdgeKind.Bank : EdgeKind.Open);
            float phase = Range(0f, 6f);
            m.Main.Reliefs.Add(new Relief(ReliefKind.Dunes, 3f, m.Length - 3f, Range(1.7f, 2.6f), Range(19f, 25f), phase, 9f));
            CoinLine(m, 8f, m.Length - 8f, 13, z => Mathf.Sin(z * 0.13f + phase) * 7f);
            Wander(m);
        }

        void Crest(RouteModule m)
        {
            float phase = Range(0f, 6f), size = Range(38f, 50f);
            Lay(m, false, g => g.Flat(Range(50f, 66f)));
            Widths(m, Range(11f, 14f)); Edges(m, EdgeKind.Open);
            m.Main.Reliefs.Add(new Relief(ReliefKind.Ridge, 3f, m.Length - 3f, Range(1.8f, 2.5f), size, phase, 11f));
            CoinLine(m, 8f, m.Length - 8f, 14, z => m.Main.Half.At(z) * 0.32f * Mathf.Sin(Mathf.PI * 2f * z / size + phase));
            Wander(m);
        }

        void Boardwalk(RouteModule m)
        {
            float half = Range(4.5f, 6.2f);
            Lay(m, false, g => g.Flat(6f).Grade(Range(38f, 52f), -Range(0.6f, 1.6f)).Flat(6f));
            m.Look = Look.Timber;
            Widths(m, half); Edges(m, EdgeKind.Fence, Chance(0.7f) ? EdgeKind.Fence : EdgeKind.Open);
            StreetFeatures(m, 10f, m.Length * 0.55f, half);
            Wander(m);
        }

        void Pier(RouteModule m)
        {
            float half = Range(3.2f, 4.4f), run = Range(50f, 66f), x = Side() * half * 0.6f;
            Lay(m, false, g => g.Flat(run * 0.45f).Ease(8f, -0.6f).Flat(run * 0.55f - 8f));
            m.Look = Look.Timber;
            Widths(m, half); Edges(m, EdgeKind.Open);
            float rail = run * 0.45f - 11f;
            Put(m, FeatureKind.Rail, x, 9f, rail, 0.1f, 0.5f);
            Put(m, FeatureKind.Rail, -x, run * 0.45f + 9f, run * 0.55f - 17f, 0.1f, 0.5f);
            CoinLine(m, 11f, 7f + rail, 5, z => x, 1.4f);
            CoinLine(m, run * 0.45f + 11f, run - 10f, 6, z => -x, 1.4f);
        }

        void TidePools(RouteModule m)
        {
            const float size = 12f, offset = 0.42f;
            int pools = 3 + rng.Next(2);
            float half = Range(9f, 12f);
            Lay(m, true, g => g.Flat(8f + pools * size));
            Widths(m, half); Edges(m, EdgeKind.Bank, EdgeKind.Open);
            m.Main.Reliefs.Add(new Relief(ReliefKind.Bowls, 4f, 4f + pools * size, 0.75f, size, offset, 2f));
            for (int i = 0; i < pools; i++)
            {
                float z = 4f + (i + 0.5f) * size, x = offset * m.Main.Half.At(z) * (i % 2 == 0 ? 1f : -1f);
                Put(m, FeatureKind.Pool, x, z - size * 0.4f, size * 0.8f, size * 0.8f, 0.4f);
            }
            CoinLine(m, 8f, m.Length - 8f, 10, z => -offset * half * Mathf.Sin((z - 4f) * Mathf.PI / size));
            Turn(m, 1f, m.Length - 1f, 35f);
        }

        /// <summary>One long banked curve.</summary>
        void SeaWall(RouteModule m)
        {
            float half = Range(5.5f, 7.5f);
            Lay(m, false, g => g.Flat(4f).Grade(Range(48f, 66f), -Range(1f, 2.5f)).Flat(4f));
            Widths(m, half);
            float sign = Mathf.Sign(Turn(m, 2f, m.Length - 2f, 110f));
            Edges(m, sign > 0f ? EdgeKind.Quarter : EdgeKind.Open, sign > 0f ? EdgeKind.Open : EdgeKind.Quarter);
            m.Main.Reliefs.Add(new Relief(ReliefKind.Bank, 3f, m.Length - 3f, Range(1.8f, 2.6f), 1f, -sign, 10f));
            CoinLine(m, 10f, m.Length - 10f, 13, z => -sign * half * 0.55f);
        }

        void CanyonRun(RouteModule m)
        {
            float half = Range(4.6f, 6.8f);
            Lay(m, false, g => g.Flat(Range(52f, 70f)));
            Widths(m, half); Edges(m, EdgeKind.Wall);
            if (Chance(0.6f)) m.Main.Reliefs.Add(new Relief(ReliefKind.Gully, 3f, m.Length - 3f, 1f, 1f, 0f, 8f));
            float mid = m.Length * Range(0.4f, 0.6f), first = Turn(m, 1f, mid, rules.Bend);
            Turn(m, mid, m.Length - 1f, rules.Bend, Chance(0.8f) ? -Mathf.Sign(first) : 0f);
            if (Chance(0.6f)) Put(m, FeatureKind.Log, Side() * half * 0.3f, mid - 3.5f, 7f, 0.6f, 0.5f);
            CoinLine(m, 8f, m.Length - 8f, 12, z => Mathf.Sin(z * 0.17f) * half * 0.6f);
        }

        void Branch(RouteModule m)
        {
            Lay(m, false, g => g.Flat(6f).Ease(12f, Range(-0.8f, 0.6f)).Flat(Range(6f, 12f)).Ease(14f, -Range(0.8f, 1.6f)).Flat(6f));
            Widths(m, Range(3.2f, 4f)); Edges(m, EdgeKind.Open);
            m.Main.Reliefs.Add(new Relief(ReliefKind.Crown, 2f, m.Length - 2f, 0.3f, 1f, 0f, 6f));
            CoinLine(m, 7f, m.Length - 7f, 9, z => Mathf.Sin(z * 0.2f) * 1.2f);
            Wander(m);
        }

        /// <summary>Platforms with real holes between them, narrow at the rims and broad in the middle.</summary>
        void Isles(RouteModule m, float rim, float broad, int count)
        {
            Lay(m, true, g =>
            {
                g.Flat(11f);
                for (int i = 0; i < count; i++)
                {
                    g.Break(NextGap(budget), NextDrop(budget));
                    if (i == count - 1) g.Flat(13f);
                    else g.Flat(6f).Ease(7f, -Range(0f, 0.6f)).Flat(Range(4f, 7f));
                }
            });
            var width = new Guide().Key(0f, m.EntryHalf);
            for (int i = 0; i < m.Gaps.Count; i++)
            {
                width.Key(m.Gaps[i].Start, rim).Key(m.Gaps[i].End, rim);
                if (i + 1 < m.Gaps.Count) width.Key((m.Gaps[i].End + m.Gaps[i + 1].Start) * 0.5f, broad);
                ArcCoins(m, m.Main, m.Gaps[i]);
            }
            m.Main.Half = width.Key(m.Length, m.ExitHalf);
            Edges(m, EdgeKind.Open);
        }

        void Spiral(RouteModule m)
        {
            float half = Mathf.Clamp(BodyHalf(), 3.6f, 5.6f), sign = Side();
            float run = (half + 9.5f) * 2f * Mathf.PI / (1f - Bend.Ease);
            Lay(m, true, g => g.Flat(2f).Grade(run, -Range(9.5f, 11f)).Flat(2f));
            Widths(m, half);
            EdgeKind outer = rules.Look == Look.Timber ? EdgeKind.Fence : EdgeKind.Bank;
            Edges(m, sign > 0f ? outer : EdgeKind.Open, sign > 0f ? EdgeKind.Open : outer);
            m.Bends.Add(new Bend(2f, 2f + run, sign * 360f));
            m.Main.Reliefs.Add(new Relief(ReliefKind.Bank, 3f, m.Length - 3f, 0.9f, 1f, -sign, 10f));
            CoinLine(m, 10f, m.Length - 10f, 16, z => -sign * half * 0.35f);
        }

        /// <summary>The way splits: a plain line, and a higher one with a rail over a hole and more coins.</summary>
        void Fork(RouteModule m)
        {
            const float apron = 9f, part = 24f;
            float run = Range(58f, 74f), apart = Range(6.5f, 8.5f), side = Side(), drop = Range(1f, 2.4f);
            Lay(m, false, g => g.Flat(part).Grade(run - part * 2f, -drop).Flat(part));
            Strip safe = m.Main, risky = new Strip();
            // While they touch, each strip's inner edge is exactly the middle line.
            Guide Keys(float middle, Func<float, float> share) => new Guide().Key(0f, share(m.EntryHalf)).Key(apron, share(5.6f))
                .Key(part, middle).Key(run - part, middle).Key(run - apron, share(5.6f)).Key(run, share(m.ExitHalf));
            safe.Centre = Keys(-side * apart * 0.8f, h => -side * h * 0.5f); safe.Half = Keys(3.6f, h => h * 0.5f);
            risky.Centre = Keys(side * apart, h => side * h * 0.5f); risky.Half = Keys(2.7f, h => h * 0.5f);

            float gap = Mathf.Min(NextGap(budget), 5f), hop = Range(1f, 1.5f);
            var high = new GroundLine(risky).Flat(apron + 2f).Ease(11f, hop).Flat(run * 0.5f - 25f).Break(gap, 0.3f).Flat(5f);
            float left = run - apron - high.Z;
            high.Ease(left, -drop - high.Y).Flat(apron).Done();
            Tilt(risky, m.ExitGrade);
            m.Strips.Add(risky);

            var hole = risky.Gaps[0];
            Put(m, FeatureKind.Rail, side * (apart - 1.3f), hole.Start - 3f, gap + 6f, 0.1f, 0.5f);
            ArcCoins(m, risky, hole);
            CoinLine(m, part, hole.Start - 1f, 5, z => risky.Centre.At(z));
            CoinLine(m, hole.End + 3f, run - part, 4, z => risky.Centre.At(z));
            CoinLine(m, part, run - part, 5, z => safe.Centre.At(z));
            Wander(m, Mathf.Min(rules.Bend, 40f));
        }

        /// <summary>A broad road with a second one climbing over it.</summary>
        void Highway(RouteModule m)
        {
            float half = Range(9.5f, 12f), run = Range(74f, 92f), side = Side(), x = side * half * 0.5f;
            Lay(m, true, g => g.Flat(run));
            Widths(m, half); Edges(m, EdgeKind.Curb);
            bool jump = Chance(0.5f);
            var upper = new Strip { Centre = new Guide().Key(0f, x), Half = new Guide().Key(0f, 3f) };
            var g2 = new GroundLine(upper, 10f, -0.04f).Ease(22f, 4.6f);
            if (jump) g2.Flat(run - 58f).Done();
            else g2.Flat(run - 64f).Ease(22f, -4.6f).Done();
            m.Strips.Add(upper);
            float off = upper.End - (jump ? 1f : 22f);
            for (int i = 0; i < 9; i++)
            {
                float z = Mathf.Lerp(18f, off, i / 8f);
                m.Coins.Add(new Vector3(x, upper.ProfileAt(z) + 0.8f, z));
            }
            Put(m, FeatureKind.Ledge, -side * half * 0.1f, 14f, Range(9f, 13f), 0.8f, 0.5f);
            Put(m, FeatureKind.Ledge, -side * half * 0.1f, run - 30f, Range(9f, 13f), 0.8f, 0.5f);
            CoinLine(m, 32f, run - 12f, 7, z => -side * half * 0.55f, 1.2f);
            Turn(m, 2f, m.Length - 2f, rules.Bend);
        }

        void BillboardRun(RouteModule m)
        {
            float half = Range(7f, 8.5f), side = Side();
            Lay(m, false, g => g.Flat(3f).Grade(Range(46f, 58f), -Range(1.4f, 2.6f)).Flat(3f));
            Widths(m, half); Edges(m, EdgeKind.Curb);
            for (float z = 10f; z < m.Length - 17f; z += 14f, side = -side)
            {
                float x = side * (half - 1.5f);
                Put(m, FeatureKind.Billboard, x, z, 11f, 3f, 1.7f);
                for (int i = 0; i < 4; i++) Coin(m, x + side * 1.2f, z + 2.5f + i * 2f, 2.6f);
            }
            Wander(m, 35f);
        }

        /// <summary>Banked turns, one after another, thrown from wall to wall.</summary>
        void RampLoop(RouteModule m)
        {
            const int legs = 3;
            float half = Range(5.5f, 7f), leg = Range(24f, 28f), sign = 0f;
            Lay(m, false, g => g.Flat(2f).Grade(leg * legs, -Range(2f, 4f)).Flat(2f));
            Widths(m, half); Edges(m, EdgeKind.Bank);
            for (int i = 0; i < legs; i++)
            {
                float z0 = 2f + i * leg;
                sign = i == 0 ? Mathf.Sign(Turn(m, z0, z0 + leg, 90f)) : -sign;
                if (i > 0) Turn(m, z0, z0 + leg, 100f, sign);
                m.Main.Reliefs.Add(new Relief(ReliefKind.Bank, z0, z0 + leg, 2.3f, 1f, -sign));
                float wall = -sign * half * 0.6f;
                CoinLine(m, z0 + 6f, z0 + leg - 6f, 5, z => wall);
            }
        }

        // ---- boards that fly ----

        void BrokenGround(RouteModule m)
        {
            Lay(m, true, g =>
            {
                g.Flat(12f);
                int slabs = 3 + rng.Next(2) + Mathf.RoundToInt(2f * t);
                for (int i = 0; i < slabs; i++) g.Break(Range(0.7f, 1.1f + 0.7f * t), Range(-0.08f, 0.2f)).Flat(Range(3.5f, 6f));
                g.Flat(6f);
            });
            Widths(m, BodyHalf()); Edges(m, EdgeKind.Open);
            CoinLine(m, 13f, m.Length - 7f, 8, z => Mathf.Sin(z * 0.3f) * 2.5f);
        }

        void Water(RouteModule m)
        {
            float open = Range(20f, 28f + 8f * t);
            Lay(m, true, g => g.Flat(SeamGradeBlend).Ease(4f, -0.6f).Flat(open).Ease(4f, 0.6f).Flat(3f));
            Widths(m, StreetHalf()); Edges(m, EdgeKind.Curb);
            m.WaterLevel = m.HeightAt(m.Length - 8f) + 0.3f;
            for (int i = 0; i < 8; i++)
                m.Coins.Add(new Vector3(Mathf.Sin(i / 7f * Mathf.PI * 2f) * 3.2f, m.WaterLevel + 1.1f, 12f + open * i / 7f));
        }

        void Islands(RouteModule m)
        {
            Lay(m, true, g => g.Flat(12f).Kick(islandBudget.LipLength, islandBudget.Lip).Break(NextGap(islandBudget), NextDrop(islandBudget))
                .Flat(9f).Ease(12f, -1f).Flat(4f).Kick(islandBudget.LipLength, islandBudget.Lip).Break(NextGap(islandBudget), NextDrop(islandBudget))
                .Flat(11f).Ease(10f, -0.8f).Flat(4f));
            Widths(m, Mathf.Max(6f, BodyHalf())); Edges(m, EdgeKind.Open);
            foreach (var gap in m.Gaps) ArcCoins(m, m.Main, gap);
        }
    }
}
