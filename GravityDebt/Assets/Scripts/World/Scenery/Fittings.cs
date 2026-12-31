using System.Collections.Generic;
using UnityEngine;
using static GravityDebt.World.Swatch;

namespace GravityDebt.World
{
    /// <summary>Unrolls the banners and lights the lamps of a checkpoint once someone has passed it.</summary>
    internal sealed class CheckpointFlags : MonoBehaviour
    {
        const float Rolled = 0.16f, Seconds = 0.55f;
        public Transform[] Banners;
        public GameObject Lamps;
        float raised = -1f;

        void Start() { foreach (var b in Banners) b.localScale = new Vector3(1f, Rolled, 1f); Lamps.SetActive(false); }

        public void Raise()
        {
            if (raised >= 0f) return;
            raised = Time.time;
            Lamps.SetActive(true);
        }

        void Update()
        {
            float k = raised < 0f ? 0f : Mathf.Clamp01((Time.time - raised) / Seconds);
            // Drops past its length and settles.
            float fall = k >= 1f ? 1f : 1f - Mathf.Pow(1f - k, 2f) * Mathf.Cos(k * 7f);
            for (int i = 0; i < Banners.Length; i++)
            {
                Banners[i].localScale = new Vector3(1f, Mathf.LerpUnclamped(Rolled, 1f, fall), 1f);
                Banners[i].localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.7f + i) * 5f * fall, 0f, 0f);
            }
        }
    }

    /// <summary>The checkpoint lamp posts and the way out: things the rider must know at a glance.</summary>
    internal static class Fittings
    {
        public static void Build(Biome biome, DistrictPlan plan, Land land, Transform root, GeneratedMeshes meshes, List<Transform> checkpoints)
        {
            var holder = new GameObject("Fittings").transform;
            holder.SetParent(root, false);
            var motion = holder.gameObject.AddComponent<BiomeMotion>();
            var material = BiomeDecorator.Take(biome);
            motion.Hold(biome.Id);
            var rng = new System.Random(plan.Modules.Count * 31 + plan.Depth);

            Transform Show(string name, PropBuilder shape, Transform parent, bool still)
            {
                var piece = new GameObject(name).transform;
                piece.SetParent(parent, false);
                piece.gameObject.AddComponent<MeshFilter>().sharedMesh = meshes.Own(shape.ToMesh(name, still ? biome : null));
                piece.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
                return piece;
            }

            int next = 0;
            foreach (var m in plan.Modules)
            {
                if (m.HasCheckpoint && next < checkpoints.Count) Posts(m, checkpoints[next++], rng, Show);
                if (m.Kind == ModuleKind.Exit) WayOut(biome, m, holder, rng, Show, motion);
            }
        }

        delegate Transform Shower(string name, PropBuilder shape, Transform parent, bool still);

        static void Posts(RouteModule m, Transform checkpoint, System.Random rng, Shower show)
        {
            float z = m.CheckpointZ, centre = m.IsHub ? 0f : m.Main.Centre.At(z), half = m.IsHub ? Mathf.Min(4.6f, m.HubHalf - 1f) : m.Main.Half.At(z);
            // Just inside the edge line, where nothing is ridden through them but a grind along the kerb still clears.
            float reach = m.IsHub ? half : m.ReachAt(z) + 0.55f;
            var still = new PropBuilder(rng); var lit = new PropBuilder(rng);
            var banners = new List<Transform>();
            var flags = checkpoint.gameObject.AddComponent<CheckpointFlags>();
            foreach (float side in new[] { -1f, 1f })
            {
                float x = side * reach - (m.IsHub ? 0f : centre), foot = -DistrictGenerator.SpawnClearance;
                still.At(x, foot, 0f, side > 0f ? 0f : 180f, 1f, () =>
                {
                    still.Box(Stone, 0, -1.6f, 0, 0.75f, 2.1f, 0.75f, 0.9f); still.Box(Paving, 0, 0.5f, 0, 0.8f, 0.14f, 0.8f);
                    still.Post(Wood, 0, 0.6f, 0, 0.13f, 0.1f, 4.1f, 6, 0, 0, Plank);
                    still.Post(Accent, 0, 1.5f, 0, 0.16f, 0.16f, 0.14f, 6); still.Post(Accent, 0, 4.1f, 0, 0.15f, 0.15f, 0.14f, 6);
                    still.Bar(Wood, 0.1f, 4.35f, 0, -1.15f, 4.5f, 0, 0.07f); still.Bar(Wood, 0, 3.7f, 0, -0.62f, 4.42f, 0, 0.05f);
                    // Lamp cage on top.
                    still.Box(Metal, 0, 4.7f, 0, 0.34f, 0.07f, 0.34f); still.Post(Roof, 0, 5.12f, 0, 0.36f, 0f, 0.32f, 4);
                    foreach (float a in new[] { -0.13f, 0.13f }) foreach (float b in new[] { -0.13f, 0.13f }) still.Box(Metal, a, 4.75f, b, 0.04f, 0.38f, 0.04f);
                });
                lit.At(x, foot, 0f, 0f, 1f, () => lit.Box(Glow, 0, 4.78f, 0, 0.2f, 0.32f, 0.2f));
                var cloth = new PropBuilder(rng);
                for (int i = 0; i < 4; i++)
                {
                    float y = -i * 0.42f, wave = i % 2 == 0 ? 0.02f : -0.02f;
                    foreach (float back in new[] { -1f, 1f })
                        cloth.Face(i == 1 ? Pale : Accent, new Vector3(-0.38f, y, wave), new Vector3(0.38f, y, wave), new Vector3(0.38f, y - 0.42f, -wave), new Vector3(-0.38f, y - 0.42f, -wave), new Vector3(0f, y - 0.2f, back));
                }
                foreach (float back in new[] { -1f, 1f })
                {
                    cloth.Tri(Accent, new Vector3(-0.38f, -1.68f, 0f), new Vector3(0f, -1.68f, 0f), new Vector3(-0.38f, -2.05f, 0f), new Vector3(-0.2f, -1.8f, back));
                    cloth.Tri(Accent, new Vector3(0.38f, -1.68f, 0f), new Vector3(0f, -1.68f, 0f), new Vector3(0.38f, -2.05f, 0f), new Vector3(0.2f, -1.8f, back));
                }
                var banner = show("Checkpoint Banner", cloth, checkpoint, false);
                banner.localPosition = new Vector3(x - side * 0.68f, foot + 4.36f, 0f);
                banners.Add(banner);
            }
            show("Checkpoint Posts", still, checkpoint, true);
            flags.Banners = banners.ToArray();
            flags.Lamps = show("Checkpoint Lamps", lit, checkpoint, false).gameObject;
            if (checkpoint.TryGetComponent(out Checkpoint trigger)) trigger.Flags = flags;
        }

        /// <summary>
        /// The way out: two stone piers under little roofs, a beam between them, and the debt itself hung from it as a
        /// great counterweight that slowly turns inside a ring of light.
        /// </summary>
        static void WayOut(Biome biome, RouteModule m, Transform holder, System.Random rng, Shower show, BiomeMotion motion)
        {
            float z = DistrictGenerator.GateZ(m), half = m.IsHub ? 4.2f : m.Main.Half.At(z) + 0.4f, y = m.HeightAt(z);
            var place = new GameObject("Way Out").transform;
            place.SetParent(holder, false);
            place.localPosition = m.ToDistrict(new Vector3(0f, y, z));
            place.localRotation = Quaternion.Euler(0f, m.Yaw + m.HeadingAt(z), 0f);

            var k = new PropBuilder(rng);
            foreach (float side in new[] { -1f, 1f })
                k.At(side * half, 0f, 0f, side > 0f ? 0f : 180f, 1f, () =>
                {
                    k.Box(Stone, 0, -2f, 0, 1.5f, 3.1f, 1.7f, 0.92f); k.Box(Paving, 0, 1.1f, 0, 1.6f, 0.18f, 1.8f);
                    k.Box(Stone, 0, 1.28f, 0, 1.15f, 4f, 1.3f, 0.94f); k.Box(Paving, 0, 5.28f, 0, 1.45f, 0.2f, 1.6f);
                    foreach (float a in new[] { -0.45f, 0.45f }) foreach (float b in new[] { -0.52f, 0.52f }) k.Box(Wood, a, 5.48f, b, 0.14f, 0.9f, 0.14f);
                    k.Box(Glow, 0, 5.5f, 0, 0.36f, 0.5f, 0.36f); k.Post(Roof, 0, 6.38f, 0, 1.35f, 0f, 1.25f, 4); k.Post(Accent, 0, 7.55f, 0, 0.1f, 0f, 0.6f, 5);
                    k.Box(Glow, -0.6f, 2.4f, 0, 0.06f, 1.7f, 0.26f);
                    k.Bar(Wood, -0.5f, 4.2f, 0, -1.6f, 5.55f, 0, 0.13f);
                });
            k.Bar(Plank, -half, 5.75f, -0.32f, half, 5.75f, -0.32f, 0.17f); k.Bar(Plank, -half, 5.75f, 0.32f, half, 5.75f, 0.32f, 0.17f);
            for (float x = -half + 1.4f; x < half - 1f; x += 1.3f) k.Box(Wood, x, 5.86f, 0, 0.16f, 0.16f, 1.1f);
            // Pennants along the beam.
            int n = Mathf.Max(4, Mathf.RoundToInt(half * 1.6f));
            for (int i = 0; i < n; i++)
            {
                float x = Mathf.Lerp(-half + 1f, half - 1f, (i + 0.5f) / n);
                foreach (float back in new[] { -1f, 1f }) k.Tri(i % 2 == 0 ? Accent : Pale, new Vector3(x - 0.22f, 5.6f, -0.52f), new Vector3(x + 0.22f, 5.6f, -0.52f), new Vector3(x, 5.1f, -0.52f), new Vector3(x, 5.4f, -0.52f + back));
            }
            show("Way Out Piers", k, place, true);

            void Turning(string name, float height, float speed, Vector3 axis, MotionKind kind, float amount, System.Action<PropBuilder> draw)
            {
                var shape = new PropBuilder(rng);
                draw(shape);
                var piece = show(name, shape, place, false);
                piece.localPosition = new Vector3(0f, height, 0f);
                motion.Add(piece, new MovingPart { Kind = kind, Pivot = piece.localPosition, Axis = axis, Speed = speed, Amount = amount });
            }
            Turning("Way Out Weight", 7.9f, 32f, Vector3.up, MotionKind.Spin, 0f, p =>
            {
                p.Post(Metal, 0, -0.85f, 0, 0.85f, 0.55f, 1.15f, 6); p.Post(Accent, 0, -0.6f, 0, 0.84f, 0.78f, 0.22f, 6); p.Post(Metal, 0, 0.3f, 0, 0.3f, 0.2f, 0.3f, 6);
                p.Hoop(Metal, 0, 0.85f, 0, 0.3f, 0.07f, 8);
            });
            Turning("Way Out Ring", 7.7f, 40f, Vector3.forward, MotionKind.Spin, 0f, p =>
            {
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Mathf.PI / 6f, b = a + 0.38f;
                    p.Bar(i % 3 == 0 ? Accent : Glow, Mathf.Sin(a) * 1.6f, Mathf.Cos(a) * 1.6f, 0, Mathf.Sin(b) * 1.6f, Mathf.Cos(b) * 1.6f, 0, 0.09f);
                }
            });
        }
    }
}
