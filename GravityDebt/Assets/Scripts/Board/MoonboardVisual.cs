using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Board
{
    /// <summary>An original levitating crescent board with four visible field emitters.</summary>
    public sealed class MoonboardVisual : MonoBehaviour
    {
        readonly List<Material> materials = new List<Material>();
        readonly List<Renderer> emitters = new List<Renderer>();
        Transform pivot, tierParts;
        Material deck, frame, metal, trim, glow;
        BoardPose pose;
        float phase, tumbleTime;
        bool tumbling, built;
        BoardTier shownTier = (BoardTier)(-1);

        void Awake() => Build();
        void OnDestroy() { foreach (Material material in materials) if (material != null) Destroy(material); }

        public void SetActive(bool active)
        {
            Build();
            gameObject.SetActive(active);
        }

        public void SetPose(BoardPose next) => pose = next;
        public void BeginTumble() { tumbling = true; tumbleTime = 0f; }
        public void ResetPose()
        {
            tumbling = false;
            pose = default;
            if (pivot != null)
            {
                pivot.localPosition = Vector3.zero;
                pivot.localRotation = Quaternion.identity;
            }
        }

        public void ApplyTier(BoardTier tier)
        {
            Build();
            if (tier == shownTier) return;
            shownTier = tier;
            if (tierParts != null) Destroy(tierParts.gameObject);
            tierParts = new GameObject("Moonboard Upgrade Kit").transform;
            tierParts.SetParent(pivot, false);
            if (tier >= BoardTier.Rocketboard)
            {
                AddTierPart("Tail thruster left", PrimitiveType.Cylinder, new Vector3(-0.15f, 0.04f, -0.58f),
                    new Vector3(0.1f, 0.14f, 0.1f), trim, Quaternion.Euler(90f, 0f, 0f));
                AddTierPart("Tail thruster right", PrimitiveType.Cylinder, new Vector3(0.15f, 0.04f, -0.58f),
                    new Vector3(0.1f, 0.14f, 0.1f), trim, Quaternion.Euler(90f, 0f, 0f));
            }
            if (tier >= BoardTier.Hoverboard)
            {
                AddTierPart("Field lens left", PrimitiveType.Sphere, new Vector3(-0.33f, 0.015f, 0f),
                    new Vector3(0.22f, 0.12f, 0.4f), glow, Quaternion.identity);
                AddTierPart("Field lens right", PrimitiveType.Sphere, new Vector3(0.33f, 0.015f, 0f),
                    new Vector3(0.22f, 0.12f, 0.4f), glow, Quaternion.identity);
            }
            if (tier >= BoardTier.Glider)
            {
                AddTierPart("Crescent fin left", PrimitiveType.Cube, new Vector3(-0.52f, 0.12f, 0.02f),
                    new Vector3(0.72f, 0.025f, 0.27f), frame, Quaternion.Euler(0f, -9f, -4f));
                AddTierPart("Crescent fin right", PrimitiveType.Cube, new Vector3(0.52f, 0.12f, 0.02f),
                    new Vector3(0.72f, 0.025f, 0.27f), frame, Quaternion.Euler(0f, 9f, 4f));
            }
        }

        void Build()
        {
            if (built) return;
            built = true;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("Sprites/Default");
            deck = Make(shader, new Color(0.11f, 0.13f, 0.2f));
            frame = Make(shader, new Color(0.33f, 0.27f, 0.55f));
            metal = Make(shader, new Color(0.68f, 0.73f, 0.81f));
            trim = Glow(shader, new Color(0.98f, 0.47f, 0.28f));
            glow = Glow(shader, new Color(0.25f, 0.86f, 1f));
            pivot = new GameObject("Moonboard deck").transform;
            pivot.SetParent(transform, false);

            Part("Crescent deck", PrimitiveType.Cube, new Vector3(0f, 0.16f, 0f),
                new Vector3(0.72f, 0.085f, 1.25f), deck, Quaternion.identity);
            Part("Split nose", PrimitiveType.Cube, new Vector3(0f, 0.165f, 0.67f),
                new Vector3(0.62f, 0.075f, 0.18f), frame, Quaternion.Euler(-5f, 0f, 0f));
            Part("Split tail", PrimitiveType.Cube, new Vector3(0f, 0.165f, -0.67f),
                new Vector3(0.56f, 0.075f, 0.18f), frame, Quaternion.Euler(5f, 0f, 0f));
            Part("Spine light", PrimitiveType.Cube, new Vector3(0f, 0.207f, 0f),
                new Vector3(0.035f, 0.012f, 0.86f), trim, Quaternion.identity);
            Part("Center gyroscope", PrimitiveType.Cylinder, new Vector3(0f, 0.105f, 0f),
                new Vector3(0.23f, 0.035f, 0.23f), metal, Quaternion.identity);

            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 previous = new Vector3(side * 0.37f, 0.12f, -0.45f);
                for (int i = 1; i <= 6; i++)
                {
                    float t = i / 6f;
                    Vector3 next = new Vector3(side * (0.37f + 0.13f * Mathf.Sin(t * Mathf.PI)), 0.12f, Mathf.Lerp(-0.45f, 0.45f, t));
                    Tube("Crescent side rail", previous, next, 0.035f, trim);
                    previous = next;
                }
            }

            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                Vector3 at = new Vector3(x * 0.3f, 0.055f, z * 0.38f);
                Part("Levitation emitter housing", PrimitiveType.Cylinder, at, new Vector3(0.16f, 0.035f, 0.16f), metal, Quaternion.identity);
                GameObject lens = Part("Levitation field lens", PrimitiveType.Cylinder, at + Vector3.down * 0.04f,
                    new Vector3(0.105f, 0.025f, 0.105f), glow, Quaternion.identity);
                emitters.Add(lens.GetComponent<Renderer>());
            }
        }

        void LateUpdate()
        {
            if (!gameObject.activeInHierarchy || pivot == null) return;
            phase += Time.deltaTime * (2f + pose.Speed * 0.1f);
            float pulse = 0.62f + 0.38f * Mathf.Sin(phase);
            foreach (Renderer emitter in emitters)
                if (emitter != null) emitter.sharedMaterial.SetColor("_EmissionColor", new Color(0.25f, 0.86f, 1f) * pulse * 1.5f);

            if (tumbling)
            {
                tumbleTime += Time.deltaTime;
                float roll = 1f - Mathf.Exp(-3f * tumbleTime);
                pivot.localRotation = Quaternion.Euler(250f * roll, 120f * roll, 520f * roll);
                pivot.localPosition = new Vector3(0.3f * roll, 0.28f * Mathf.Sin(Mathf.Clamp01(tumbleTime * 2f) * Mathf.PI), 0.15f * roll);
            }
            else
            {
                float hover = pose.Airborne ? 0f : Mathf.Sin(phase * 1.7f) * 0.018f;
                pivot.localPosition = Vector3.up * hover;
                Vector3 flip = TrickNamer.FlipRotation(pose.Flip) * pose.FlipProgress;
                pivot.localRotation = pose.Flipping
                    ? Quaternion.Euler(0f, flip.y, 0f) * Quaternion.Euler(flip.z, 0f, 0f) * Quaternion.Euler(0f, 0f, flip.x)
                    : Quaternion.identity;
            }
        }

        GameObject Part(string name, PrimitiveType kind, Vector3 position, Vector3 scale, Material material, Quaternion rotation)
        {
            var part = GameObject.CreatePrimitive(kind);
            part.name = name;
            part.transform.SetParent(pivot, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.transform.localRotation = rotation;
            part.GetComponent<Renderer>().sharedMaterial = material;
            Collider collider = part.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            return part;
        }

        void Tube(string name, Vector3 a, Vector3 b, float radius, Material material)
        {
            Vector3 delta = b - a;
            Part(name, PrimitiveType.Cylinder, (a + b) * 0.5f, new Vector3(radius * 2f, delta.magnitude * 0.5f, radius * 2f),
                material, Quaternion.FromToRotation(Vector3.up, delta.normalized));
        }

        void AddTierPart(string name, PrimitiveType kind, Vector3 position, Vector3 scale, Material material, Quaternion rotation)
        {
            var part = GameObject.CreatePrimitive(kind);
            part.name = name;
            part.transform.SetParent(tierParts, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.transform.localRotation = rotation;
            part.GetComponent<Renderer>().sharedMaterial = material;
            Collider collider = part.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
        }

        Material Make(Shader shader, Color color)
        {
            var material = new Material(shader) { color = color };
            materials.Add(material);
            return material;
        }

        Material Glow(Shader shader, Color color)
        {
            Material material = Make(shader, color);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 1.5f);
            return material;
        }
    }
}
