using UnityEngine;

namespace GravityDebt.World
{
    /// <summary>Ride-through landmarks and moving town life for Old Town Heights.</summary>
    public static class OldTownStagecraft
    {
        public static void Build(DistrictPlan plan, Biome biome, Transform parent)
        {
            RouteModule block = null;
            foreach (var module in plan.Modules) if (module.HasOldTownBranches) { block = module; break; }
            if (block == null) return;
            float z = block.Length * 0.52f;

            var arch = At(parent, block, new Vector3(0f, block.HeightAt(z), z), "Old Town Gate");
            float gateSide = block.Main.Half.At(z) + 2.2f;
            Piece(arch, "left pier", new Vector3(-gateSide, 2.1f, 0f), new Vector3(0.8f, 4.2f, 1.1f), Palette.MaterialFor(biome.Theme, Surface.Masonry));
            Piece(arch, "right pier", new Vector3(gateSide, 2.1f, 0f), new Vector3(0.8f, 4.2f, 1.1f), Palette.MaterialFor(biome.Theme, Surface.Masonry));
            Piece(arch, "stone lintel", new Vector3(0f, 4.3f, 0f), new Vector3(gateSide * 2f + 0.8f, 0.9f, 1.25f), Palette.MaterialFor(biome.Theme, Surface.Accent));
            Piece(arch, "market sign", new Vector3(0f, 4.15f, 0.69f), new Vector3(2.7f, 0.42f, 0.12f), Palette.MaterialFor(biome.Theme, Surface.Glow, biome.Glow));

            var cart = At(parent, block, new Vector3(0f, block.HeightAt(z) + 0.65f, z + 18f), "Canal goods cart");
            Piece(cart, "timber bed", Vector3.zero, new Vector3(2.1f, 0.5f, 2.9f), Palette.MaterialFor(biome.Theme, Surface.Timber));
            Piece(cart, "load", new Vector3(0f, 0.65f, -0.1f), new Vector3(1.5f, 0.8f, 1.4f), Palette.MaterialFor(biome.Theme, Surface.Accent));
            for (int side = -1; side <= 1; side += 2)
                Piece(cart, "wheel", new Vector3(side * 0.9f, -0.15f, 0f), new Vector3(0.28f, 0.8f, 0.8f), Palette.MaterialFor(biome.Theme, Surface.Edge)).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            cart.gameObject.AddComponent<OldTownMotion>().Configure(OldTownMotion.Kind.Cart, 2.5f, 0.9f, 1.1f);

            Strip roof = block.Strips[1], canal = block.Strips[2];
            float roofZ = block.Length * 0.58f, tunnelZ = block.Length * 0.47f;
            var bell = At(parent, block, new Vector3(roof.Centre.At(roofZ), roof.ProfileAt(roofZ) + 2.8f, roofZ), "Rooftop toll bell");
            Piece(bell, "bell", Vector3.zero, new Vector3(0.9f, 0.8f, 0.9f), Palette.MaterialFor(biome.Theme, Surface.Glow, biome.Glow));
            Piece(bell, "clapper", new Vector3(0f, -0.6f, 0f), new Vector3(0.18f, 0.55f, 0.18f), Palette.MaterialFor(biome.Theme, Surface.Rail));
            bell.gameObject.AddComponent<OldTownMotion>().Configure(OldTownMotion.Kind.Bell, 0.8f, 0f, 1f);

            var washing = At(parent, block, new Vector3(roof.Centre.At(roofZ) + 3f, roof.ProfileAt(roofZ) + 0.4f, roofZ + 12f), "Rooftop washing line");
            Piece(washing, "line", Vector3.zero, new Vector3(5.2f, 0.08f, 0.08f), Palette.MaterialFor(biome.Theme, Surface.Rail));
            for (int i = 0; i < 4; i++) Piece(washing, "cloth", new Vector3(-1.9f + i * 1.25f, -0.55f, 0f), new Vector3(0.9f, 1.1f, 0.08f), Palette.MaterialFor(biome.Theme, i % 2 == 0 ? Surface.Accent : Surface.Timber));
            washing.gameObject.AddComponent<OldTownMotion>().Configure(OldTownMotion.Kind.Washing, 0.5f, 0f, 1f);

            var drawbridge = At(parent, block, new Vector3(canal.Centre.At(tunnelZ), canal.ProfileAt(tunnelZ) + 0.15f, tunnelZ), "Low canal drawbridge");
            float canalSide = Mathf.Sign(canal.Centre.At(tunnelZ));
            Piece(drawbridge, "hinged span", new Vector3(canalSide * (canal.Half.At(tunnelZ) + 3.2f), 0f, 1.6f), new Vector3(5f, 0.26f, 3.2f), Palette.MaterialFor(biome.Theme, Surface.Timber));
            drawbridge.gameObject.AddComponent<OldTownMotion>().Configure(OldTownMotion.Kind.Drawbridge, 0.42f, 14f, 1f);

            var roofLight = At(parent, block, new Vector3(roof.Centre.At(roofZ), roof.ProfileAt(roofZ) + 3.8f, roofZ), "Rooftop lantern light");
            Light warm = roofLight.gameObject.AddComponent<Light>(); warm.type = LightType.Point; warm.color = new Color(1f, 0.68f, 0.36f); warm.intensity = 1.35f; warm.range = 18f;
            var tunnelLight = At(parent, block, new Vector3(canal.Centre.At(tunnelZ), canal.ProfileAt(tunnelZ) + 1f, tunnelZ), "Canal blue light");
            Light cool = tunnelLight.gameObject.AddComponent<Light>(); cool.type = LightType.Point; cool.color = new Color(0.28f, 0.62f, 0.9f); cool.intensity = 0.5f; cool.range = 15f;
        }

        static Transform At(Transform parent, RouteModule module, Vector3 point, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = module.ToDistrict(point);
            go.transform.localRotation = Quaternion.Euler(0f, module.Yaw + module.HeadingAt(point.z), 0f);
            return go.transform;
        }

        static Transform Piece(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.transform.SetParent(parent, false); go.transform.localPosition = position; go.transform.localScale = scale;
            var collider = go.GetComponent<Collider>();
            if (Application.isPlaying) Object.Destroy(collider); else Object.DestroyImmediate(collider);
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go.transform;
        }
    }

    public sealed class OldTownMotion : MonoBehaviour
    {
        public enum Kind { Cart, Bell, Washing, Drawbridge }
        Kind kind; float speed, amount, phase;
        Vector3 home;
        Quaternion baseRotation;
        void Awake() { home = transform.localPosition; baseRotation = transform.localRotation; }
        public void Configure(Kind motion, float rate, float distance, float offset) { kind = motion; speed = rate; amount = distance; phase = offset; }
        void Update()
        {
            float wave = Mathf.Sin(Time.time * speed + phase);
            if (kind == Kind.Cart) transform.localPosition = home + Vector3.right * wave * amount;
            else if (kind == Kind.Drawbridge) transform.localRotation = baseRotation * Quaternion.Euler(wave * amount, 0f, 0f);
            else transform.localRotation = Quaternion.Euler(0f, 0f, wave * (kind == Kind.Bell ? 24f : 5f));
        }
    }
}
