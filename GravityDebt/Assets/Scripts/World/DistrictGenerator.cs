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
        const int IgnoreRaycastLayer = 2;
        /// <summary>Unity's built-in Water layer. The board bails wheeled tiers on it and lets hovering ones ride.</summary>
        public const int WaterLayer = 4;
        const float KillMargin = 15f;

        /// <summary>The plan behind the latest Build, for minimaps and debugging.</summary>
        public DistrictPlan LastPlan { get; private set; }

        public LevelInfo Build(int seed, int depth, BoardTier tier, Transform parent)
        {
            var plan = LayoutPlanner.Plan(seed, depth, tier);
            LastPlan = plan;

            var root = Child("District - " + plan.Name, parent);
            var meshes = root.gameObject.AddComponent<GeneratedMeshes>();
            var info = new LevelInfo { DistrictName = plan.Name };
            var coinMesh = meshes.Own(CoinMesh());

            foreach (var module in plan.Modules)
            {
                var node = Child(module.Index.ToString("00") + " " + module.Kind, root);
                node.localPosition = module.Entry;
                node.localRotation = Quaternion.Euler(0f, module.Yaw, 0f);

                var shape = ModuleShaper.Shape(plan, module);
                AddMeshes(shape.Solid, true, plan.Depth, node, meshes);
                AddMeshes(shape.Visual, false, plan.Depth, node, meshes);
                foreach (var line in shape.GrindLines) AddGrindRail(line, node);
                foreach (var coin in module.Coins) AddCoin(coin, coinMesh, plan.Depth, node);
                if (module.HasCheckpoint) info.Checkpoints.Add(AddCheckpoint(module, node));
                if (module.Kind == ModuleKind.Exit) info.ExitPosition = AddExit(node);
            }
            AddScenery(plan, root, meshes);

            var spawn = plan.Modules[0];
            info.SpawnPosition = root.TransformPoint(spawn.ToDistrict(new Vector3(0f, SpawnClearance, 5f)));
            info.SpawnRotation = root.rotation * Quaternion.Euler(0f, spawn.Yaw, 0f);
            info.KillHeight = root.TransformPoint(new Vector3(0f, plan.LowestPoint - KillMargin, 0f)).y;

            DistrictAtmosphere.Apply(plan.Depth);
            // Colliders just placed must be where queries expect them if the rider spawns this frame.
            Physics.SyncTransforms();
            return info;
        }

        static Transform Child(string name, Transform parent)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        static void AddMeshes(Dictionary<Surface, MeshBuilder> parts, bool solid, int depth, Transform node, GeneratedMeshes meshes)
        {
            foreach (var part in parts)
            {
                if (part.Value.IsEmpty) continue;
                var piece = Child(part.Key + (solid ? "" : " (visual)"), node);
                var mesh = meshes.Own(part.Value.ToMesh(node.name + " " + part.Key));
                piece.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                piece.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Palette.MaterialFor(depth, part.Key);
                if (part.Key == Surface.Water) piece.gameObject.layer = WaterLayer;
                if (solid) piece.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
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

        static void AddCoin(Vector3 position, Mesh mesh, int depth, Transform node)
        {
            var coin = Child("Coin", node);
            coin.localPosition = position;
            // Wheel rays that forget to skip triggers still pass through this layer.
            coin.gameObject.layer = IgnoreRaycastLayer;
            coin.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            coin.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Palette.MaterialFor(depth, Surface.Coin);
            var trigger = coin.gameObject.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 0.9f;
            coin.gameObject.AddComponent<Coin>();
        }

        static Transform AddCheckpoint(RouteModule module, Transform node)
        {
            var point = Child("Checkpoint", node);
            point.localPosition = new Vector3(0f, module.HeightAt(module.CheckpointZ) + SpawnClearance, module.CheckpointZ);
            // Wider than the lane, so the side line counts too.
            AddTriggerBox(point, new Vector3(0f, 4f, 0f), new Vector3(LayoutPlanner.PlazaHalf * 2f, 9f, 2f));
            point.gameObject.AddComponent<Checkpoint>();
            return point;
        }

        static Vector3 AddExit(Transform node)
        {
            var gate = Child("Exit Gate", node);
            gate.localPosition = new Vector3(0f, 0f, LayoutPlanner.PlazaHalf + 2f);
            AddTriggerBox(gate, new Vector3(0f, 2.5f, 0f), new Vector3(7.3f, 5f, 2f));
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

        static void AddScenery(DistrictPlan plan, Transform root, GeneratedMeshes meshes)
        {
            var shape = new ModuleShape();
            foreach (var item in plan.Scenery)
            {
                Vector3 half = item.Size * 0.5f, at = item.Position;
                var masonry = shape.VisualOf(Surface.Masonry);
                var trim = shape.VisualOf(Surface.Edge);
                // A pale cap on a darker block; towers trail off downward, loose masonry breaks to a stub.
                masonry.Taper(at, half.x, half.z, item.Size.y, item.Tower ? 0.8f : 0.4f);
                trim.Box(at + new Vector3(-half.x - 0.3f, 0.01f, -half.z - 0.3f), at + new Vector3(half.x + 0.3f, 0.5f, half.z + 0.3f));
                if (!item.Tower) continue;
                var windows = shape.VisualOf(Surface.Gate);
                for (float drop = 4f; drop < item.Size.y - 4f; drop += 6f)
                    windows.Box(at + new Vector3(-half.x * 0.6f, -drop - 0.8f, -half.z - 0.05f), at + new Vector3(half.x * 0.6f, -drop, half.z + 0.05f));
            }
            AddMeshes(shape.Visual, false, plan.Depth, Child("Scenery", root), meshes);
        }

        /// <summary>Six-sided token standing on its edge.</summary>
        static Mesh CoinMesh()
        {
            const int sides = 6;
            const float radius = 0.35f, half = 0.05f;
            var builder = new MeshBuilder();
            Vector3 Corner(int i, float z)
            {
                float a = i * Mathf.PI * 2f / sides;
                return new Vector3(Mathf.Sin(a) * radius, Mathf.Cos(a) * radius, z);
            }
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = Corner(i, half), b = Corner(i + 1, half), back = Vector3.back * half * 2f;
                builder.Quad(a, b, b + back, a + back, a + b - Vector3.forward * half * 2f);
            }
            for (int i = 0; i < sides; i += 3)
            {
                builder.Quad(Corner(i, half), Corner(i + 1, half), Corner(i + 2, half), Corner(i + 3, half), Vector3.forward);
                builder.Quad(Corner(i, -half), Corner(i + 1, -half), Corner(i + 2, -half), Corner(i + 3, -half), Vector3.back);
            }
            return builder.ToMesh("Coin");
        }
    }
}
