using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.World
{
    public enum Weather { None, Snow, Rain, Sand, Embers, Spores, Petals, Ash, Bubbles, Motes }

    /// <summary>What a biome changes about the course. LayoutPlanner turns these into modules.</summary>
    public enum CourseStyle { City, Slopes, Dunes, Shore, Canyon, Cavern, Canopy, Ruins, Islands, Megacity }

    /// <summary>One place a run can visit. Pure data; BiomeDecorator draws its props.</summary>
    public sealed class Biome
    {
        public string Id, Name;
        public RideKind Ride;
        public CourseStyle Style;
        public Weather Weather;
        /// <summary>Depths this may appear at, 1..8.</summary>
        public int MinDepth = 1, MaxDepth = 8;
        /// <summary>Colours, light and fog, in the same form every surface already uses.</summary>
        public Theme Theme;
        /// <summary>Prop recipe names understood by BiomeDecorator, most common first.</summary>
        public string[] Props;
        /// <summary>Glow on accents and props, 0 for daylight places.</summary>
        public float Glow;
    }
}
