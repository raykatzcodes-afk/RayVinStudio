namespace GravityDebt.World
{
    /// <summary>Named landmarks for the first, guaranteed district of a run.</summary>
    public static class StarterTownMap
    {
        public const string BiomeId = "bellwater-commons";

        public readonly struct Landmark
        {
            public readonly string Name, Recipe;
            public readonly float Along;
            public readonly int Side;

            public Landmark(string name, string recipe, float along, int side)
            { Name = name; Recipe = recipe; Along = along; Side = side; }
        }

        /// <summary>Along is a fraction of the ride from the north gate to the south road.</summary>
        public static readonly Landmark[] Landmarks =
        {
            new Landmark("North Road Gate", "palisade", 0.06f, -1),
            new Landmark("College Green", "lookout", 0.23f, 1),
            new Landmark("Bellwater Market", "stall", 0.41f, -1),
            new Landmark("Old Watermill", "windmill", 0.60f, 1),
            new Landmark("Fenward Common", "well", 0.78f, -1),
            new Landmark("South River Steps", "boat", 0.94f, 1)
        };
    }
}
