using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Board
{
    /// <summary>Procedural low-poly BMX and trick pose. It shares the skater figure, controls and physics.</summary>
    public sealed class BmxVisual : MonoBehaviour
    {
        const float WheelRadius = 0.32f;
        readonly List<Material> materials = new List<Material>();
        Transform pivot;
        Transform tierParts;
        Transform frontWheel, rearWheel;
        Material tire, frame, metal, accent;
        BoardPose pose;
        float wheelAngle;
        float tumbleTime;
        bool tumbling;
        bool built;
        BoardTier shownTier = (BoardTier)(-1);

        void Awake() => Build();
        void OnDestroy() { foreach (Material material in materials) if (material != null) Destroy(material); }

        public void SetActive(bool active)
        {
            Build();
            gameObject.SetActive(active);
        }

        public void ApplyTier(BoardTier tier)
        {
            Build();
            if (tier == shownTier) return;
            shownTier = tier;
            if (tierParts != null) Destroy(tierParts.gameObject);
            tierParts = new GameObject("BMX Upgrade Kit").transform;
            tierParts.SetParent(pivot, false);
            accent.color = tier >= BoardTier.Rocketboard ? new Color(1f, 0.48f, 0.22f) : new Color(0.96f, 0.74f, 0.3f);
            if (tier >= BoardTier.Rocketboard)
            {
                TierPart("Rocket can left", PrimitiveType.Cylinder, new Vector3(-0.12f, 0.4f, -0.6f),
                    new Vector3(0.09f, 0.13f, 0.09f), accent, Quaternion.Euler(90f, 0f, 0f));
                TierPart("Rocket can right", PrimitiveType.Cylinder, new Vector3(0.12f, 0.4f, -0.6f),
                    new Vector3(0.09f, 0.13f, 0.09f), accent, Quaternion.Euler(90f, 0f, 0f));
            }
            if (tier >= BoardTier.Hoverboard)
            {
                TierPart("Hover peg left", PrimitiveType.Cylinder, new Vector3(-0.3f, 0.2f, -0.08f),
                    new Vector3(0.12f, 0.04f, 0.12f), metal, Quaternion.identity);
                TierPart("Hover peg right", PrimitiveType.Cylinder, new Vector3(0.3f, 0.2f, -0.08f),
                    new Vector3(0.12f, 0.04f, 0.12f), metal, Quaternion.identity);
            }
            if (tier >= BoardTier.Glider)
            {
                TierPart("Glider fin left", PrimitiveType.Cube, new Vector3(-0.43f, 0.76f, 0.02f),
                    new Vector3(0.78f, 0.035f, 0.32f), frame, Quaternion.Euler(0f, -12f, -5f));
                TierPart("Glider fin right", PrimitiveType.Cube, new Vector3(0.43f, 0.76f, 0.02f),
                    new Vector3(0.78f, 0.035f, 0.32f), frame, Quaternion.Euler(0f, 12f, 5f));
            }
        }

        public void SetPose(BoardPose next) => pose = next;
        public void BeginTumble() { tumbling = true; tumbleTime = 0f; }
        public void ResetPose()
        {
            tumbling = false;
            pose = default;
            if (pivot != null) pivot.localPosition = pivot.localEulerAngles = Vector3.zero;
        }

        void Build()
        {
            if (built) return;
            built = true;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            tire = Make(shader, new Color(0.12f, 0.13f, 0.17f));
            frame = Make(shader, new Color(0.24f, 0.68f, 0.66f));
            metal = Make(shader, new Color(0.72f, 0.75f, 0.79f));
            accent = Make(shader, new Color(0.96f, 0.74f, 0.3f));
            pivot = new GameObject("BMX Frame").transform;
            pivot.SetParent(transform, false);

            Vector3 rear = new Vector3(0f, WheelRadius, -0.56f);
            Vector3 front = new Vector3(0f, WheelRadius, 0.56f);
            Vector3 crank = new Vector3(0f, 0.34f, -0.02f);
            Vector3 seat = new Vector3(0f, 0.67f, -0.2f);
            Vector3 head = new Vector3(0f, 0.66f, 0.28f);

            rearWheel = Wheel("Rear wheel", rear);
            frontWheel = Wheel("Front wheel", front);
            Tube("Rear stay", rear, seat, 0.045f, frame);
            Tube("Chain stay", rear, crank, 0.038f, metal);
            Tube("Seat tube", crank, seat, 0.05f, frame);
            Tube("Top tube", seat, head, 0.045f, frame);
            Tube("Down tube", crank, head, 0.05f, frame);
            Tube("Fork", head, front, 0.045f, metal);
            Tube("Fork brace", new Vector3(-0.05f, 0.56f, 0.42f), new Vector3(0.05f, 0.56f, 0.42f), 0.035f, accent);
            Tube("Seat post", seat, seat + Vector3.down * 0.12f, 0.035f, metal);
            Tube("Seat", seat + new Vector3(0f, 0.045f, -0.03f), seat + new Vector3(0f, 0.045f, 0.16f), 0.055f, tire);
            Tube("Handlebar stem", head, head + Vector3.up * 0.12f, 0.035f, metal);
            Tube("Handlebar", head + Vector3.up * 0.12f + Vector3.left * 0.19f,
                head + Vector3.up * 0.12f + Vector3.right * 0.19f, 0.035f, accent);
            Tube("Crank", crank + Vector3.left * 0.1f, crank + Vector3.right * 0.1f, 0.04f, metal);
            Tube("Left pedal", crank + Vector3.left * 0.1f + Vector3.back * 0.09f,
                crank + Vector3.left * 0.1f + Vector3.forward * 0.09f, 0.025f, tire);
            Tube("Right pedal", crank + Vector3.right * 0.1f + Vector3.back * 0.09f,
                crank + Vector3.right * 0.1f + Vector3.forward * 0.09f, 0.025f, tire);
        }

        Transform Wheel(string name, Vector3 centre)
        {
            var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wheel.name = name;
            wheel.transform.SetParent(pivot, false);
            wheel.transform.localPosition = centre;
            wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            wheel.transform.localScale = new Vector3(0.075f, WheelRadius, WheelRadius);
            wheel.GetComponent<Renderer>().sharedMaterial = tire;
            Collider collider = wheel.GetComponent<Collider>();
            if (collider != null) Destroy(collider);

            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.042f;
                Tube(name + " rim", centre + Vector3.right * x + Vector3.up * WheelRadius,
                    centre + Vector3.right * x + Vector3.down * WheelRadius, 0.012f, metal);
                Tube(name + " rim", centre + Vector3.right * x + Vector3.forward * WheelRadius,
                    centre + Vector3.right * x + Vector3.back * WheelRadius, 0.012f, metal);
            }
            return wheel.transform;
        }

        void Tube(string name, Vector3 a, Vector3 b, float radius, Material material)
        {
            Vector3 delta = b - a;
            var tube = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tube.name = name;
            tube.transform.SetParent(pivot, false);
            tube.transform.localPosition = (a + b) * 0.5f;
            tube.transform.localRotation = Quaternion.FromToRotation(Vector3.up, delta.normalized);
            tube.transform.localScale = new Vector3(radius * 2f, delta.magnitude * 0.5f, radius * 2f);
            tube.GetComponent<Renderer>().sharedMaterial = material;
            Collider collider = tube.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
        }

        void TierPart(string name, PrimitiveType kind, Vector3 position, Vector3 scale, Material material, Quaternion rotation)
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

        void LateUpdate()
        {
            if (!gameObject.activeInHierarchy || pivot == null) return;
            wheelAngle = Mathf.Repeat(wheelAngle + pose.Speed * Time.deltaTime / WheelRadius * Mathf.Rad2Deg, 360f);
            Quaternion roll = Quaternion.Euler(wheelAngle, 0f, 90f);
            rearWheel.localRotation = frontWheel.localRotation = roll;
            if (tumbling)
            {
                tumbleTime += Time.deltaTime;
                float tumble = 1f - Mathf.Exp(-3f * tumbleTime);
                pivot.localRotation = Quaternion.Euler(230f * tumble, 110f * tumble, 540f * tumble);
                pivot.localPosition = new Vector3(0.55f * tumble, 0.35f * Mathf.Sin(Mathf.Clamp01(tumbleTime * 2f) * Mathf.PI), 0.15f * tumble);
            }
            else
            {
                pivot.localPosition = Vector3.zero;
                Vector3 flip = TrickNamer.FlipRotation(pose.Flip) * pose.FlipProgress;
                pivot.localRotation = pose.Flipping
                    ? Quaternion.Euler(0f, flip.y, 0f) * Quaternion.Euler(flip.z, 0f, 0f) * Quaternion.Euler(0f, 0f, flip.x)
                    : Quaternion.identity;
            }
        }

        Material Make(Shader shader, Color color)
        {
            var material = new Material(shader) { color = color };
            materials.Add(material);
            return material;
        }
    }
}
