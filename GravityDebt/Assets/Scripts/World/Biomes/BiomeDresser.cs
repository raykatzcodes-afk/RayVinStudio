using System;
using System.Collections.Generic;
using UnityEngine;

namespace GravityDebt.World
{
    /// <summary>Everything drawn for one district, before it becomes Unity objects.</summary>
    internal sealed class BiomeScenery
    {
        /// <summary>Beside the track; these cast shadows.</summary>
        public readonly List<PropBuilder> Near = new List<PropBuilder>();
        public readonly List<PropBuilder> Skyline = new List<PropBuilder>();
        public readonly List<MovingPart> Movers = new List<MovingPart>();
        public readonly HashSet<string> Used = new HashSet<string>();

        public int DrawCalls => Near.Count + Skyline.Count + Movers.Count;
        public int Triangles
        {
            get
            {
                int sum = 0;
                foreach (var b in Near) sum += b.Triangles;
                foreach (var b in Skyline) sum += b.Triangles;
                return sum;
            }
        }
    }

    /// <summary>
    /// Decides where props go. Pure: no Unity objects. Props stand on floating plots beside the route, and nothing
    /// may come within the keep-out rectangle of any module, at any height.
    /// </summary>
    internal static class BiomeDresser
    {
        /// <summary>Clear space between the outermost thing built along the route and any prop.</summary>
        public const float Margin = 2.6f;
        const float SkylineGap = 85f;

        readonly struct Disc
        {
            public readonly float X, Z, R;
            public Disc(float x, float z, float r) { X = x; Z = z; R = r; }
        }

        /// <summary>Distance from a point to the kept-clear band round the route, 0 inside it.</summary>
        static float Room(DistrictPlan plan, float x, float z) => Mathf.Max(0f, plan.RoomAround(x, z) - Margin);

        static readonly int[] Budget = { 18000, 36000, 52000 };
        static readonly int[] NearChunks = { 10, 16, 22 };
        static readonly int[] MoverLimits = { 3, 9, 16 };

        public static BiomeScenery Dress(Biome biome, DistrictPlan plan, int seed, int quality, Land land = null)
        {
            quality = Mathf.Clamp(quality, 0, 2);
            var scene = new BiomeScenery();
            int count = plan.Modules.Count;
            if (count == 0) return scene;

            var rng = new System.Random(LayoutPlanner.MixSeed(seed, plan.Depth, plan.Tier) ^ 0x5bd1e995);

            // Props stand on the land that Surroundings draws; only sky biomes keep floating plots.
            if (land == null) land = new Land(plan, Kits.Of(biome).Form, Kits.Of(biome).Ponds, seed);
            if (biome.Id == StarterTownMap.BiomeId) DressLandmarks(scene, plan, land, rng);
            DressSkyline(scene, biome, plan, rng, quality, land);

            var props = new List<PropRecipe>();
            if (biome.Props != null)
                foreach (string name in biome.Props) { var p = PropRecipes.Find(name); if (p != null) props.Add(p); }
            var plots = new List<Disc>();
            int chunks = Mathf.Min(NearChunks[quality], count), left = Budget[quality] - scene.Triangles;
            PropBuilder builder = null;
            int current = -1, total = 0;
            for (int i = 0; i < count; i++)
            {
                int chunk = i * chunks / count;
                if (chunk != current)
                {
                    current = chunk;
                    builder = new PropBuilder(rng) { Movers = scene.Movers, MoverLimit = MoverLimits[quality] * (chunk + 1) / chunks };
                    scene.Near.Add(builder);
                }
                // Each module gets an even share of what is left, so the last ones are never bare.
                int allowance = (left - total) / (count - i), start = builder.Triangles;
                DressModule(scene, builder, plan, plan.Modules[i], plots, props, rng, quality, start + allowance, land);
                total += builder.Triangles - start;
            }
            scene.Near.RemoveAll(b => b.IsEmpty);
            return scene;
        }

        /// <summary>Stands the starter town's named places beside the track, in order, before anything else takes the room.</summary>
        static void DressLandmarks(BiomeScenery scene, DistrictPlan plan, Land land, System.Random rng)
        {
            var builder = new PropBuilder(rng) { Movers = scene.Movers, MoverLimit = 2 };
            foreach (var landmark in StarterTownMap.Landmarks)
            {
                var recipe = PropRecipes.Find(landmark.Recipe);
                if (recipe == null) continue;
                bool afloat = Wades(recipe.Name);
                float reach = recipe.Radius * landmark.Size;
                int middle = Mathf.RoundToInt(landmark.Along * (plan.Modules.Count - 1));
                // The nearest good spot: this stretch first, then its neighbours, then the other side of the track.
                for (int step = 0, found = 0; step < 10 && found == 0; step++)
                {
                    int index = middle + (step / 2 % 3 == 0 ? 0 : step / 2 % 3 == 1 ? 1 : -1), side = step < 6 ? landmark.Side : -landmark.Side;
                    if (index < 0 || index >= plan.Modules.Count) continue;
                    RouteModule m = plan.Modules[index];
                    float z = m.Length * (step % 2 == 0 ? 0.4f : 0.75f);
                    for (float extra = 0.5f; extra < 14f && found == 0; extra += 2.5f)
                    {
                        var at = m.ToDistrict(new Vector3(side * (m.ReachAt(z) + Margin + reach + extra), 0f, z));
                        bool wet = land.IsWet(at.x, at.z);
                        if (Room(plan, at.x, at.z) < reach || wet && !afloat || !land.Claim(at.x, at.z, reach)) continue;
                        float y = wet ? land.WaterAt(at.x, at.z) - 0.25f : land.HeightAt(at.x, at.z) - 0.1f;
                        builder.At(at.x, y, at.z, m.Yaw + m.HeadingAt(z) + (side < 0 ? 90f : -90f), landmark.Size, () => recipe.Draw(builder));
                        scene.Used.Add(landmark.Name);
                        found = 1;
                    }
                }
            }
            if (!builder.IsEmpty) scene.Near.Add(builder);
        }

        static void DressModule(BiomeScenery scene, PropBuilder k, DistrictPlan plan, RouteModule m, List<Disc> plots,
            List<PropRecipe> props, System.Random rng, int quality, int limit, Land land)
        {
            if (!land.Floats) { StandOnLand(scene, k, m, props, rng, limit, land); return; }
            // The last pass is a few big plots further out, so the space behind the front row is not empty.
            for (int row = 0; row < (quality == 0 ? 1 : 2); row++)
                for (float z = k.R(1f, 5f); z < m.Length; z += row == 0 ? 11f : 24f)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        // Room for the plot itself and one full prop on it.
                        if (k.Triangles + 900 > limit) return;
                        float edge = m.ReachAt(z) + Margin, r = row == 0 ? k.R(4.2f, 6.5f) : k.R(7f, 11f);
                        float x = side * (edge + r + (row == 0 ? k.R(9f, 14f) : k.R(14f, 36f)));
                        var at = m.ToDistrict(new Vector3(x, m.HeightAt(z), z));
                        at.y += row == 0 ? k.R(-2.2f, -0.5f) : k.R(-7f, 6f);
                        if (Room(plan, at.x, at.z) < r || Overlaps(plots, at, r)) continue;
                        plots.Add(new Disc(at.x, at.z, r));
                        // Fronts look at the track, give or take.
                        float yaw = m.Yaw + m.HeadingAt(z) + (side < 0 ? 90f : -90f) + k.R(-35f, 35f);
                        k.At(at.x, at.y, at.z, yaw, 1f, () => FillPlot(scene, k, r, props, rng, limit));
                    }
            if (props.Exists(p => p.Floats)) AddFloaters(scene, k, plan, m, props, rng, limit);
        }

        /// <summary>The biome's own props along both sides, each on the ground where it stands.</summary>
        static void StandOnLand(BiomeScenery scene, PropBuilder k, RouteModule m, List<PropRecipe> props, System.Random rng, int limit, Land land)
        {
            for (int row = 0; row < 3; row++)
                for (float z = k.R(0f, 4f); z < m.Length; z += row == 0 ? 6f : row == 1 ? 7f : 10f)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        if (k.Triangles + 500 > limit) return;
                        bool front = row == 0;
                        var p = Pick(props, rng, q => !q.Floats && (front ? q.Radius < 2.2f : q.IsLarge || row == 2));
                        if (p == null) continue;
                        float scale = k.R(0.9f, 1.25f), reach = p.Radius * scale;
                        float x = side * (m.ReachAt(z) + Margin + reach + (front ? k.R(0f, 2f) : row == 1 ? k.R(3f, 9f) : k.R(10f, 24f)));
                        var at = m.ToDistrict(new Vector3(x, 0f, z));
                        if (Room(land.Plan, at.x, at.z) < reach || land.IsWet(at.x, at.z) && !Wades(p.Name) || !land.Claim(at.x, at.z, reach * 0.85f)) continue;
                        float low = land.HeightAt(at.x, at.z);
                        foreach (float a in new[] { 0f, 1.57f, 3.14f, 4.71f }) low = Mathf.Min(low, land.HeightAt(at.x + Mathf.Cos(a) * reach * 0.5f, at.z + Mathf.Sin(a) * reach * 0.5f) + 0.15f);
                        if (land.IsWet(at.x, at.z)) low = Mathf.Max(low, land.WaterAt(at.x, at.z) - (p.Name == "boat" ? 0.25f : 0.05f));
                        k.At(at.x, low - 0.06f, at.z, m.Yaw + m.HeadingAt(z) + (side < 0 ? 90f : -90f) + k.R(-30f, 30f), scale, () => p.Draw(k));
                        scene.Used.Add(p.Name);
                    }
            if (props.Exists(p => p.Floats)) AddFloaters(scene, k, land.Plan, m, props, rng, limit);
        }

        static bool Wades(string name) => name == "boat" || name == "pads" || name == "pilings" || name == "reeds" || name == "stiltroot" || name == "coralfan" || name == "coraltubes" || name == "iceblock" || name == "stilthut";

        static bool Overlaps(List<Disc> taken, Vector3 at, float r)
        {
            foreach (var d in taken)
            {
                float dx = d.X - at.x, dz = d.Z - at.z, reach = d.R + r;
                if (dx * dx + dz * dz < reach * reach) return true;
            }
            return false;
        }

        static void FillPlot(BiomeScenery scene, PropBuilder k, float r, List<PropRecipe> props, System.Random rng, int limit)
        {
            k.Islet(r, r * k.R(0.7f, 1.3f));
            // The rim is uneven, so keep inside its shortest reach.
            float usable = r * 0.84f;
            var taken = new List<Disc>();
            var hero = Pick(props, rng, p => !p.Floats && p.IsLarge && p.Radius < usable);
            if (hero != null) Stand(scene, k, hero, usable, taken, 3);
            int extras = 2 + (int)(r * 0.55f);
            for (int i = 0; i < extras && k.Triangles < limit - 260; i++)
            {
                var p = Pick(props, rng, q => !q.Floats && q.Radius < usable * 0.6f);
                if (p != null) Stand(scene, k, p, usable, taken, 5);
            }
        }

        static void Stand(BiomeScenery scene, PropBuilder k, PropRecipe p, float usable, List<Disc> taken, int tries)
        {
            float scale = k.R(0.85f, 1.15f), reach = p.Radius * scale;
            for (int i = 0; i < tries; i++)
            {
                float a = k.R(0f, 6.28f), d = Mathf.Max(0f, usable - reach) * Mathf.Sqrt(k.R(0f, 1f));
                var at = new Vector3(Mathf.Cos(a) * d, -0.04f, Mathf.Sin(a) * d);
                if (reach > usable || Overlaps(taken, at, reach * 0.9f)) continue;
                taken.Add(new Disc(at.x, at.z, reach * 0.9f));
                k.At(at.x, at.y, at.z, k.R(-40f, 40f), scale, () => p.Draw(k));
                scene.Used.Add(p.Name);
                return;
            }
        }

        static void AddFloaters(BiomeScenery scene, PropBuilder k, DistrictPlan plan, RouteModule m, List<PropRecipe> props,
            System.Random rng, int limit)
        {
            for (int i = 0; i < 2 && k.Triangles < limit - 200; i++)
            {
                var p = Pick(props, rng, q => q.Floats);
                float side = rng.Next(2) * 2 - 1, z = k.R(0f, m.Length), edge = m.ReachAt(z) + Margin;
                bool flies = p.Name == "traffic" || p.Name == "skiff";
                var at = m.ToDistrict(new Vector3(side * (edge + p.Radius * 1.2f + k.R(flies ? 6f : 1f, flies ? 30f : 14f)), m.HeightAt(z), z));
                float run = flies ? Runway(plan, at, m.DirectionAt(z), p.Radius * 1.2f) : 0f;
                if (Room(plan, at.x, at.z) < p.Radius * 1.2f || flies && run < 12f) continue;
                at.y += flies ? k.R(6f, 20f) : k.R(0f, 4f);
                int before = scene.Movers.Count;
                k.At(at.x, at.y, at.z, m.Yaw + m.HeadingAt(z) + (flies ? 0f : k.R(0f, 360f)), k.R(0.9f, 1.2f), () => p.Draw(k));
                if (flies && scene.Movers.Count > before) scene.Movers[scene.Movers.Count - 1].Amount = run;
                scene.Used.Add(p.Name);
            }
        }

        /// <summary>How far a flyer may go both ways along a heading before it would near the route.</summary>
        static float Runway(DistrictPlan plan, Vector3 at, Vector3 along, float reach)
        {
            float run = 0f;
            while (run < 60f)
            {
                float next = run + 3f;
                Vector3 a = at + along * next, b = at - along * next;
                // 3 m steps, so ask for that much more room than the flyer needs.
                if (Room(plan, a.x, a.z) < reach + 3f || Room(plan, b.x, b.z) < reach + 3f) break;
                run = next;
            }
            return run;
        }

        static PropRecipe Pick(List<PropRecipe> props, System.Random rng, Predicate<PropRecipe> fits)
        {
            // Earlier names are more common.
            int total = 0;
            for (int i = 0; i < props.Count; i++) if (fits(props[i])) total += props.Count - i + 1;
            if (total == 0) return null;
            int roll = rng.Next(total);
            for (int i = 0; i < props.Count; i++)
            {
                if (!fits(props[i])) continue;
                roll -= props.Count - i + 1;
                if (roll < 0) return props[i];
            }
            return null;
        }

        /// <summary>Big plain shapes well away on every side of the route, a different mix for each biome.</summary>
        static void DressSkyline(BiomeScenery scene, Biome biome, DistrictPlan plan, System.Random rng, int quality, Land land)
        {
            var look = BiomeCatalog.LookOf(biome);
            var shapes = look.Skyline.Split('+');
            int chunks = quality == 0 ? 4 : 8, wanted = quality == 0 ? 26 : 56;
            var taken = new List<Disc>();
            var builders = new PropBuilder[chunks];
            for (int c = 0; c < chunks; c++) builders[c] = new PropBuilder(rng);
            for (int i = 0; i < wanted; i++)
            {
                int index = i * plan.Modules.Count / wanted;
                var m = plan.Modules[index];
                var k = builders[i * chunks / wanted];
                // The ends also close the view ahead of the exit and behind the start.
                float angle = index == 0 ? k.R(90f, 270f) : index >= plan.Modules.Count - 2 ? k.R(-90f, 90f) : (i % 2 == 0 ? 90f : -90f) + k.R(-50f, 50f);
                float tall = look.SkylineHeight * k.R(0.7f, 1.25f), wide = tall * 0.75f, distance = SkylineGap + wide + k.R(15f, 95f);
                float a = (m.Yaw + angle) * Mathf.Deg2Rad;
                var from = m.ToDistrict(new Vector3(0f, 0f, m.Length * 0.5f));
                var at = from + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * distance;
                if (Room(plan, at.x, at.z) < SkylineGap * 0.7f + wide || Overlaps(taken, at, wide * 0.6f)) continue;
                taken.Add(new Disc(at.x, at.z, wide * 0.6f));
                string shape = shapes[rng.Next(3) == 0 ? shapes.Length - 1 : 0];
                float foot = land.Floats ? at.y - tall * 0.35f : land.FarHeight(at.x, at.z) - tall * 0.12f;
                k.At(at.x, foot, at.z, k.R(0f, 360f), tall, () => Skylines.Draw(shape, k));
            }
            foreach (var b in builders) if (!b.IsEmpty) scene.Skyline.Add(b);
        }
    }
}
