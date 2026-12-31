using System;
using System.Collections.Generic;
using UnityEngine;

namespace GravityDebt.World
{
    /// <summary>How to draw one prop. Radius is the most it reaches sideways from its origin at scale 1.</summary>
    internal sealed class PropRecipe
    {
        public string Name;
        public float Radius;
        /// <summary>Hangs in the air instead of standing on a plot.</summary>
        public bool Floats;
        public Action<PropBuilder> Draw;
        public bool IsLarge => Radius >= 1.6f;
    }

    /// <summary>All prop shapes by name. Colours come from the biome, so one tree serves many places.</summary>
    internal static partial class PropRecipes
    {
        static readonly Dictionary<string, PropRecipe> ByName = new Dictionary<string, PropRecipe>();
        public static IEnumerable<string> Names => ByName.Keys;
        public static int Count => ByName.Count;
        public static PropRecipe Find(string name) => name != null && ByName.TryGetValue(name, out var r) ? r : null;

        static PropRecipes()
        {
            AddPlants();
            AddRocks();
            AddBuildings();
            AddRuins();
            AddIndustry();
            AddCity();
        }

        static void Add(string name, float radius, Action<PropBuilder> draw, bool floats = false)
            => ByName.Add(name, new PropRecipe { Name = name, Radius = radius, Draw = draw, Floats = floats });

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>Runs draw at even steps round a circle, with the angle in radians.</summary>
        static void Around(int n, float start, Action<float> draw)
        {
            for (int i = 0; i < n; i++) draw(start + i * Mathf.PI * 2f / n);
        }
    }
}
