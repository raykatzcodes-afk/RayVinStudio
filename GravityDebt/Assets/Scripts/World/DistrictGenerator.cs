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
            BiomeDecorator.Decorate(biome, plan, seed, root, meshes);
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

        /// <summary>Six-sided token standing on its edge.</summary>
        static Mesh CoinMesh()
        {
            const int sides = 6;
            const float radius = 0.35f, half = 0.06f;
            var builder = new MeshBuilder();
            Vector3 Corner(int i, float z, float r = radius)
            {
                float a = i * Mathf.PI * 2f / sides;
                return new Vector3(Mathf.Sin(a) * r, Mathf.Cos(a) * r, z);
            }
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = Corner(i, half), b = Corner(i + 1, half), back = Vector3.back * half * 2f;
                builder.Quad(a, b, b + back, a + back, a + b - Vector3.forward * half * 2f);
                // A raised middle on both faces, so it glints as it turns.
                foreach (float face in new[] { -1f, 1f })
                {
                    Vector3 c = Corner(i, face * half), d = Corner(i + 1, face * half), e = Corner(i + 1, face * half * 1.8f, radius * 0.55f), f = Corner(i, face * half * 1.8f, radius * 0.55f);
                    builder.Quad(c, d, e, f, Vector3.forward * face);
                    builder.Quad(new Vector3(0f, 0f, face * half * 1.8f), f, e, new Vector3(0f, 0f, face * half * 1.8f), Vector3.forward * face);
                }
            }
            return builder.ToMesh("Coin");
        }
    }
}
