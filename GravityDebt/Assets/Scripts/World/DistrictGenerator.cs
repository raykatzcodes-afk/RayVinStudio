using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.World
{
    /// <summary>
    /// Builds a planned district under a parent. Destroying the parent's children removes all of it, meshes included.
    /// Grind lines are stored in world space, so move the parent before building, not after.
    /// </summary>
    public sealed class DistrictGenerator : ILevelGenerator
    {
        /// <summary>How far above the ground spawn and checkpoint positions sit.</summary>
        public const float SpawnClearance = 0.3f;
        /// <summary>Where on the first module the rider starts.</summary>
        public const float SpawnZ = 5f;
        const int IgnoreRaycastLayer = 2;
        /// <summary>Unity's built-in Water layer. The board bails wheeled tiers on it and lets hovering ones ride.</summary>
        public const int WaterLayer = 4;
        /// <summary>How far below the lowest ground around it a fall ends.</summary>
        public const float KillMargin = 9f;
        const float KillReach = 45f;

        /// <summary>Where the exit gate stands on the last module.</summary>
        public static float GateZ(RouteModule m) => m.IsHub ? m.HubHalf + 2f : 16f;

        /// <summary>The plan behind the latest Build, for minimaps and debugging.</summary>
        public DistrictPlan LastPlan { get; private set; }
        public Biome LastBiome { get; private set; }
        Transform lastRoot;

        public LevelInfo Build(int seed, int depth, BoardTier tier, Transform parent) =>
            Build(seed, depth, tier, BiomeCatalog.Pick(seed, depth, tier), parent);

        public LevelInfo Build(int seed, int depth, BoardTier tier, Biome biome, Transform parent)
        {
            var plan = LayoutPlanner.Plan(seed, depth, tier, biome.Style);
            LastPlan = plan;
            LastBiome = biome;

            var root = lastRoot = Child("District - " + plan.Name, parent);
            var meshes = root.gameObject.AddComponent<GeneratedMeshes>();
            var info = new LevelInfo { DistrictName = plan.Name, BiomeId = biome.Id, BiomeName = biome.Name, RideKind = biome.Ride };
            Palette.KeepOnly(biome.Theme);
            var coinMesh = meshes.Own(CoinMesh());
            var coinMaterial = Palette.MaterialFor(biome.Theme, Surface.Coin);

            foreach (var module in plan.Modules)
            {
                var node = Child(module.Index.ToString("00") + " " + module.Kind, root);
                node.localPosition = module.Entry;
                node.localRotation = Quaternion.Euler(0f, module.Yaw, 0f);

                var shape = ModuleShaper.Shape(plan, module);
                foreach (var part in shape.Visual) AddVisual(part.Key, part.Value, biome, node, meshes);
                AddCollider("Ground", shape.Solid, 0, node, meshes);
                AddCollider("Water", shape.SolidWater, WaterLayer, node, meshes);
                foreach (var line in shape.GrindLines) AddGrindRail(line, node);
                foreach (var coin in module.Coins) AddCoin(module.Curl(coin), module.HeadingAt(coin.z), coinMesh, coinMaterial, node);
                if (module.HasCheckpoint) info.Checkpoints.Add(AddCheckpoint(module, node));
                if (module.Kind == ModuleKind.Exit) info.ExitPosition = AddExit(module, node);
            }

            var spawn = plan.Modules[0];
            info.SpawnPosition = root.TransformPoint(spawn.ToDistrict(new Vector3(0f, spawn.HeightAt(SpawnZ) + SpawnClearance, SpawnZ)));
            info.SpawnRotation = root.rotation * Quaternion.Euler(0f, spawn.Yaw, 0f);
            info.KillHeight = root.TransformPoint(new Vector3(0f, plan.LowestPoint - KillMargin, 0f)).y;
            foreach (var spot in plan.EnemySpots) info.EnemySpots.Add(ToWorld(spot, root));
            foreach (var spot in plan.BoosterSpots) info.BoosterSpots.Add(ToWorld(spot, root));

            DistrictAtmosphere.Apply(biome);
            var land = new Land(plan, Kits.Of(biome).Form, Kits.Of(biome).Ponds, seed);
            Surroundings.Build(biome, land, seed, GameSettings.Quality, root, meshes);
            Fittings.Build(biome, plan, land, root, meshes, info.Checkpoints);
            BiomeDecorator.Decorate(biome, plan, seed, root, meshes, land);
            if (biome.Id == "old-town-heights") OldTownStagecraft.Build(plan, biome, root);
            // Colliders just placed must be where queries expect them if the rider spawns this frame.
            Physics.SyncTransforms();
            return info;
        }

        /// <summary>
        /// The height at which a fall from here should end. On a long descent LevelInfo.KillHeight lies far below the
        /// start, so ask this every frame instead: it follows the lowest road within reach.
        /// </summary>
        public float KillHeightAt(Vector3 world)
        {
            if (lastRoot == null || LastPlan == null) return float.NegativeInfinity;
            Vector3 at = lastRoot.InverseTransformPoint(world);
            float low = float.MaxValue, nearest = float.MaxValue, nearestLow = 0f;
            foreach (var s in LastPlan.Track)
            {
                float dx = s.Position.x - at.x, dz = s.Position.z - at.z, d = Mathf.Sqrt(dx * dx + dz * dz) - s.Reach;
                if (d < nearest) { nearest = d; nearestLow = s.Position.y; }
                if (d < KillReach) low = Mathf.Min(low, s.Position.y);
            }
            return lastRoot.TransformPoint(new Vector3(0f, Mathf.Min(low, nearestLow) - KillMargin, 0f)).y;
        }

        static Spot ToWorld(PlannedSpot spot, Transform root) => new Spot
        {
            Position = root.TransformPoint(spot.Position),
            Rotation = root.rotation * Quaternion.LookRotation(spot.Forward, spot.Up),
            HalfWidth = spot.HalfWidth, Length = spot.Length
        };

        static Transform Child(string name, Transform parent)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        static void AddVisual(Surface surface, MeshBuilder shape, Biome biome, Transform node, GeneratedMeshes meshes)
        {
            if (shape.IsEmpty) return;
            var piece = Child(surface.ToString(), node);
            piece.gameObject.AddComponent<MeshFilter>().sharedMesh = meshes.Own(shape.ToMesh(node.name + " " + surface));
            piece.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Palette.MaterialFor(biome.Theme, surface, biome.Glow);
        }

        static void AddCollider(string name, MeshBuilder shape, int layer, Transform node, GeneratedMeshes meshes)
        {
            if (shape.IsEmpty) return;
            var piece = Child(name + " Collider", node);
            piece.gameObject.layer = layer;
            piece.gameObject.AddComponent<MeshCollider>().sharedMesh = meshes.Own(shape.ToCollider(node.name + " " + name));
        }

        static void AddGrindRail(Vector3[] line, Transform node)
        {
            var world = new Vector3[line.Length];
            for (int i = 0; i < line.Length; i++) world[i] = node.TransformPoint(line[i]);
            var holder = Child("Grind", node).gameObject;
            // Inactive until filled in, so nothing can find a rail without points.
            holder.SetActive(false);
            holder.AddComponent<GrindRail>().Points = world;
            holder.SetActive(true);
        }

        static void AddCoin(Vector3 position, float heading, Mesh mesh, Material material, Transform node)
        {
            var coin = Child("Coin", node);
            coin.localPosition = position;
            coin.localRotation = Quaternion.Euler(0f, heading, 0f);
            // Wheel rays that forget to skip triggers still pass through this layer.
            coin.gameObject.layer = IgnoreRaycastLayer;
            coin.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            coin.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            var trigger = coin.gameObject.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 0.9f;
            coin.gameObject.AddComponent<Coin>();
        }

        static Transform AddCheckpoint(RouteModule module, Transform node)
        {
            float z = module.CheckpointZ, x = module.IsHub ? 0f : module.Main.Centre.At(z);
            var point = Child("Checkpoint", node);
            point.localPosition = module.Curl(new Vector3(x, module.HeightAt(z) + SpawnClearance, z));
            point.localRotation = Quaternion.Euler(0f, module.HeadingAt(z), 0f);
            // Wider than the lane, so side lines and banks count too.
            AddTriggerBox(point, new Vector3(-x, 4f, 0f), new Vector3(module.ReachAt(z) * 2f + 4f, 9f, 2f));
            point.gameObject.AddComponent<Checkpoint>();
            return point;
        }

        static Vector3 AddExit(RouteModule module, Transform node)
        {
            float z = GateZ(module);
            var gate = Child("Exit Gate", node);
            gate.localPosition = module.Curl(new Vector3(0f, module.HeightAt(z), z));
            float width = module.IsHub ? 7.6f : module.Main.Half.At(z) * 2f + 8f;
            AddTriggerBox(gate, new Vector3(0f, 2.5f, 0f), new Vector3(width, 5f, 2f));
            gate.gameObject.AddComponent<ExitGate>();
            return gate.position;
        }

        static void AddTriggerBox(Transform holder, Vector3 centre, Vector3 size)
        {
            holder.gameObject.layer = IgnoreRaycastLayer;
            var box = holder.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = centre;
            box.size = size;
        }

        /// <summary>A thick, milled ten-sided coin standing on its edge, with a raised rim and a balance weight struck on it.</summary>
        static Mesh CoinMesh()
        {
            const int sides = 10;
            const float radius = 0.27f, half = 0.045f, dish = 0.026f;
            var builder = new MeshBuilder { TintSpread = 1f };
            Vector3 Corner(int i, float r, float z)
            {
                float a = (i + 0.5f) * Mathf.PI * 2f / sides;
                return new Vector3(Mathf.Sin(a) * r, Mathf.Cos(a) * r, z);
            }
            for (int i = 0; i < sides; i++)
            {
                builder.Quad(Corner(i, radius, half), Corner(i + 1, radius, half), Corner(i + 1, radius, -half), Corner(i, radius, -half), Corner(i, 1f, 0f) + Corner(i + 1, 1f, 0f));
                foreach (float face in new[] { -1f, 1f })
                {
                    Vector3 o = Vector3.forward * face, c = o * dish;
                    builder.Quad(Corner(i, radius, face * half), Corner(i + 1, radius, face * half), Corner(i + 1, radius * 0.82f, face * half), Corner(i, radius * 0.82f, face * half), o);
                    builder.Quad(Corner(i, radius * 0.82f, face * half), Corner(i + 1, radius * 0.82f, face * half), Corner(i + 1, radius * 0.74f, face * dish), Corner(i, radius * 0.74f, face * dish), o - Corner(i, 1f, 0f));
                    builder.Quad(c, Corner(i, radius * 0.74f, face * dish), Corner(i + 1, radius * 0.74f, face * dish), c, o);
                }
            }
            // The weight: a flared block with a ring on top.
            foreach (float face in new[] { -1f, 1f })
            {
                float z = face * (dish + 0.022f);
                Vector3 P(float x, float y, float d = 0f) => new Vector3(x, y, z - face * d);
                Vector3 a = P(-0.055f, 0.03f), b = P(0.055f, 0.03f), c = P(0.1f, -0.11f), d = P(-0.1f, -0.11f), o = Vector3.forward * face;
                Vector3 A = P(-0.07f, 0.045f, 0.03f), B = P(0.07f, 0.045f, 0.03f), C = P(0.12f, -0.125f, 0.03f), D = P(-0.12f, -0.125f, 0.03f);
                builder.Quad(a, b, c, d, o);
                builder.Quad(a, b, B, A, Vector3.up + o * 0.3f); builder.Quad(b, c, C, B, Vector3.right + o * 0.3f);
                builder.Quad(c, d, D, C, Vector3.down + o * 0.3f); builder.Quad(d, a, A, D, Vector3.left + o * 0.3f);
                for (int i = 0; i < 6; i++)
                {
                    Vector3 R(int k, float r) => P(Mathf.Sin(k * Mathf.PI / 3f) * r, 0.085f + Mathf.Cos(k * Mathf.PI / 3f) * r);
                    builder.Quad(R(i, 0.05f), R(i + 1, 0.05f), R(i + 1, 0.026f), R(i, 0.026f), o);
                }
            }
            return builder.ToMesh("Coin");
        }
    }
}
