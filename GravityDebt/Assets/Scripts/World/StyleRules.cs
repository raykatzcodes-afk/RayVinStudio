using System.Collections.Generic;

namespace GravityDebt.World
{
    /// <summary>What sets one course style apart: which pieces, how wide, how steep, how winding.</summary>
    sealed class StyleRules
    {
        public (ModuleKind kind, float weight)[] Kinds;
        /// <summary>Lane half width, metres.</summary>
        public float HalfMin, HalfMax;
        /// <summary>Fall per metre kept up from piece to piece.</summary>
        public float GradeMin, GradeMax;
        /// <summary>Most degrees one piece turns.</summary>
        public float Bend;
        /// <summary>Rests are square parks with turns at right angles. Otherwise natural basins.</summary>
        public bool Hubs;
        /// <summary>Share of sections with a raised side line.</summary>
        public float Terraces;
        public Look Look;
        public (EdgeKind kind, float weight)[] Edges;

        public static StyleRules For(CourseStyle style) => All[style];

        static (ModuleKind, float) K(ModuleKind kind, float weight) => (kind, weight);
        static (EdgeKind, float) E(EdgeKind kind, float weight) => (kind, weight);

        static readonly Dictionary<CourseStyle, StyleRules> All = new Dictionary<CourseStyle, StyleRules>
        {
            [CourseStyle.City] = new StyleRules
            {
                HalfMin = 5f, HalfMax = 7f, Bend = 24f, Hubs = true, Terraces = 0.55f, Look = Look.Stone,
                Kinds = new[]
                {
                    K(ModuleKind.Street, 2.5f), K(ModuleKind.Funbox, 1.5f), K(ModuleKind.StairSet, 1.8f), K(ModuleKind.HalfPipe, 1.4f),
                    K(ModuleKind.Rooftops, 1.8f), K(ModuleKind.RailGarden, 1.2f), K(ModuleKind.MarketSquare, 1.8f),
                    K(ModuleKind.CartRamp, 1.2f), K(ModuleKind.Battlement, 1f), K(ModuleKind.Fork, 0.9f), K(ModuleKind.BridgeSpan, 0.8f)
                },
                Edges = new[] { E(EdgeKind.Curb, 3f), E(EdgeKind.Bank, 1.5f), E(EdgeKind.Quarter, 1.5f) }
            },
            [CourseStyle.Slopes] = new StyleRules
            {
                HalfMin = 9f, HalfMax = 14f, GradeMin = 0.1f, GradeMax = 0.14f, Bend = 75f, Look = Look.Earth,
                Kinds = new[]
                {
                    K(ModuleKind.OpenSlope, 3f), K(ModuleKind.Moguls, 2f), K(ModuleKind.Slalom, 2.6f), K(ModuleKind.BigKicker, 2.4f),
                    K(ModuleKind.Gully, 1.6f), K(ModuleKind.Fork, 1.2f), K(ModuleKind.Drop, 1f), K(ModuleKind.Rollers, 0.8f)
                },
                Edges = new[] { E(EdgeKind.Open, 2f), E(EdgeKind.Bank, 2f) }
            },
            [CourseStyle.Dunes] = new StyleRules
            {
                HalfMin = 10f, HalfMax = 15f, GradeMin = 0.045f, GradeMax = 0.075f, Bend = 60f, Look = Look.Earth,
                Kinds = new[]
                {
                    K(ModuleKind.DuneField, 3.4f), K(ModuleKind.Crest, 3f), K(ModuleKind.Gully, 1f), K(ModuleKind.BigKicker, 0.9f),
                    K(ModuleKind.Rollers, 1f), K(ModuleKind.Fork, 0.9f), K(ModuleKind.Drop, 0.9f), K(ModuleKind.BrokenCauseway, 0.6f)
                },
                Edges = new[] { E(EdgeKind.Open, 3f), E(EdgeKind.Bank, 1f) }
            },
            [CourseStyle.Shore] = new StyleRules
            {
                HalfMin = 4.5f, HalfMax = 9f, Bend = 55f, Terraces = 0f, Look = Look.Stone,
                Kinds = new[]
                {
                    K(ModuleKind.Boardwalk, 3f), K(ModuleKind.Pier, 2.4f), K(ModuleKind.TidePools, 2f), K(ModuleKind.SeaWall, 2.6f),
                    K(ModuleKind.Rollers, 0.8f), K(ModuleKind.BridgeSpan, 1f), K(ModuleKind.Fork, 0.8f), K(ModuleKind.HalfPipe, 0.7f), K(ModuleKind.CartRamp, 0.6f)
                },
                Edges = new[] { E(EdgeKind.Curb, 1f), E(EdgeKind.Open, 1f), E(EdgeKind.Bank, 1f) }
            },
            [CourseStyle.Canyon] = new StyleRules
            {
                HalfMin = 4.5f, HalfMax = 7f, GradeMin = 0.05f, GradeMax = 0.085f, Bend = 80f, Look = Look.Earth,
                Kinds = new[]
                {
                    K(ModuleKind.CanyonRun, 4f), K(ModuleKind.Gully, 1.8f), K(ModuleKind.FullPipe, 1.2f), K(ModuleKind.Drop, 1f),
                    K(ModuleKind.Fork, 1.5f), K(ModuleKind.Spiral, 0.8f), K(ModuleKind.BridgeSpan, 1.1f), K(ModuleKind.RampLoop, 0.9f)
                },
                Edges = new[] { E(EdgeKind.Wall, 3f), E(EdgeKind.Bank, 1f), E(EdgeKind.Open, 0.6f) }
            },
            [CourseStyle.Cavern] = new StyleRules
            {
                HalfMin = 5f, HalfMax = 7.5f, GradeMin = 0.04f, GradeMax = 0.07f, Bend = 65f, Look = Look.Earth,
                Kinds = new[]
                {
                    K(ModuleKind.FullPipe, 3.4f), K(ModuleKind.CanyonRun, 1.6f), K(ModuleKind.Gully, 1.4f), K(ModuleKind.Spiral, 1.4f),
                    K(ModuleKind.Drop, 1.2f), K(ModuleKind.BrokenCauseway, 1.3f), K(ModuleKind.HalfPipe, 1f), K(ModuleKind.Rollers, 0.6f)
                },
                Edges = new[] { E(EdgeKind.Wall, 1.5f), E(EdgeKind.Quarter, 1.2f), E(EdgeKind.Bank, 1f) }
            },
            [CourseStyle.Canopy] = new StyleRules
            {
                HalfMin = 3.2f, HalfMax = 4.6f, GradeMin = 0.03f, GradeMax = 0.06f, Bend = 70f, Look = Look.Timber,
                Kinds = new[]
                {
                    K(ModuleKind.Branch, 4f), K(ModuleKind.CanopyDecks, 2.6f), K(ModuleKind.Spiral, 1.6f), K(ModuleKind.Fork, 1.8f),
                    K(ModuleKind.BridgeSpan, 1.8f), K(ModuleKind.HalfPipe, 1f), K(ModuleKind.Drop, 0.6f)
                },
                Edges = new[] { E(EdgeKind.Open, 2f), E(EdgeKind.Fence, 1.5f) }
            },
            [CourseStyle.Ruins] = new StyleRules
            {
                HalfMin = 5f, HalfMax = 8f, Bend = 40f, Hubs = true, Terraces = 0.3f, Look = Look.Stone,
                Kinds = new[]
                {
                    K(ModuleKind.TempleSteps, 2.6f), K(ModuleKind.BrokenCauseway, 2.2f), K(ModuleKind.Battlement, 2.6f), K(ModuleKind.MarketSquare, 0.9f),
                    K(ModuleKind.CartRamp, 1.4f), K(ModuleKind.HalfPipe, 0.9f), K(ModuleKind.BridgeSpan, 1.6f), K(ModuleKind.Fork, 1f), K(ModuleKind.StairSet, 0.8f)
                },
                Edges = new[] { E(EdgeKind.Curb, 1.5f), E(EdgeKind.Parapet, 1.5f), E(EdgeKind.Bank, 1f), E(EdgeKind.Open, 0.8f) }
            },
            [CourseStyle.Islands] = new StyleRules
            {
                HalfMin = 4.5f, HalfMax = 8f, Bend = 60f, Look = Look.Earth,
                Kinds = new[]
                {
                    K(ModuleKind.IsleHop, 4f), K(ModuleKind.BridgeSpan, 2.2f), K(ModuleKind.Fork, 1.6f), K(ModuleKind.Drop, 1f),
                    K(ModuleKind.Spiral, 0.9f), K(ModuleKind.Rollers, 1f), K(ModuleKind.BrokenCauseway, 1f), K(ModuleKind.Gully, 0.6f)
                },
                Edges = new[] { E(EdgeKind.Open, 1f) }
            },
            [CourseStyle.Megacity] = new StyleRules
            {
                HalfMin = 6.5f, HalfMax = 11f, Bend = 55f, Hubs = true, Terraces = 0.2f, Look = Look.Neon,
                Kinds = new[]
                {
                    K(ModuleKind.Highway, 3.2f), K(ModuleKind.GlassPipe, 2.4f), K(ModuleKind.BillboardRun, 2f), K(ModuleKind.RampLoop, 2f),
                    K(ModuleKind.Spiral, 1.4f), K(ModuleKind.Rooftops, 1.2f), K(ModuleKind.RailGarden, 1f), K(ModuleKind.Fork, 0.9f)
                },
                Edges = new[] { E(EdgeKind.Curb, 2f), E(EdgeKind.Quarter, 1.5f), E(EdgeKind.Bank, 1f) }
            }
        };
    }
}
