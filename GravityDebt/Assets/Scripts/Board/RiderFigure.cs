using UnityEngine;

namespace GravityDebt.Board
{
    /// <summary>Where the rider's body wants to be. Positions are in rider space: +z the front foot, +x the way the chest faces.</summary>
    internal struct FigurePose
    {
        public float HipHeight, HipShift, HipBack;  // shift is along the board
        public float Bend;                          // forward fold, degrees
        public float Twist;                         // chest toward the nose, degrees
        public float Look;                          // head toward the way ahead, degrees
        public float Tilt;                          // shoulders dropping toward the nose, degrees
        public Vector3 FootFront, FootRear, HandFront, HandRear;
        public Quaternion FootTurn;
        public float Wind;                          // how hard cloth streams backwards, -1..1
        public float Lift;                          // cloth rising in a fall, -1..1
    }

    /// <summary>
    /// The gravity debtor, our own character: a patched long coat, a scarf, big boots, goggles pushed up into wild hair,
    /// and the brass weight they still owe hanging from the belt. All facets, with real knees and elbows.
    /// </summary>
    internal sealed class RiderFigure
    {
        const float Thigh = 0.36f, Shin = 0.36f, UpperArm = 0.27f, Forearm = 0.27f;

        readonly LookKit kit;
        readonly Transform hips, chest, head, weight;
        readonly Transform[] thighs = new Transform[2], shins = new Transform[2], boots = new Transform[2];
        readonly Transform[] uppers = new Transform[2], fores = new Transform[2], hands = new Transform[2];
        readonly Transform[] coat = new Transform[4];
        readonly Transform[] scarf = new Transform[3];
        float clothBack, clothLift, flutter;

        public Transform Root { get; }

        public RiderFigure(LookKit kit, Transform parent)
        {
            this.kit = kit;
            Root = kit.Empty("Rider", parent);
            Material coatCloth = kit.Faceted(new Color(0.31f, 0.42f, 0.4f)), lining = kit.Faceted(new Color(0.55f, 0.3f, 0.25f));
            Material patchA = kit.Faceted(new Color(0.78f, 0.6f, 0.3f)), patchB = kit.Faceted(new Color(0.5f, 0.36f, 0.5f));
            Material trousers = kit.Faceted(new Color(0.36f, 0.3f, 0.29f)), leather = kit.Faceted(new Color(0.42f, 0.26f, 0.16f));
            Material skin = kit.Faceted(new Color(0.76f, 0.54f, 0.4f)), hair = kit.Faceted(new Color(0.27f, 0.17f, 0.16f));
            Material wool = kit.Faceted(new Color(0.88f, 0.4f, 0.22f)), brass = kit.Faceted(new Color(0.86f, 0.66f, 0.28f));
            Material lens = kit.Glowing(new Color(0.45f, 0.85f, 0.9f), 0.5f), ink = kit.Faceted(new Color(0.12f, 0.1f, 0.14f));

            hips = kit.Empty("Hips", Root);
            Add("Seat", hips, new FacetMesh(1).Loft(7, 10f, new Ring(-0.1f, 0.13f, 0.17f), new Ring(0.02f, 0.17f, 0.2f), new Ring(0.12f, 0.15f, 0.18f)), coatCloth);
            Add("Belt", hips, new FacetMesh(2).Loft(7, 10f, new Ring(0.07f, 0.172f, 0.2f), new Ring(0.125f, 0.165f, 0.195f)), leather);
            Add("Buckle", hips, new FacetMesh(3).Block(Vector3.zero, new Vector3(0.03f, 0.07f, 0.08f)), brass, new Vector3(0.17f, 0.097f, 0f));

            // Four hinged coat panels, so knees push through and wind lifts them.
            for (int i = 0; i < 4; i++)
            {
                bool frontHalf = i < 2;
                float side = i % 2 == 0 ? 1f : -1f;
                coat[i] = kit.Empty("Coat Tail", hips, new Vector3(frontHalf ? 0.1f : -0.12f, 0.06f, side * 0.1f));
                float drop = frontHalf ? 0.4f : 0.5f;
                Add("Panel", coat[i], new FacetMesh(40 + i).Block(new Vector3(0f, -drop * 0.5f, side * 0.02f),
                    new Vector3(0.035f, drop, 0.27f), 0.9f, 0.72f), coatCloth);
                Add("Hem", coat[i], new FacetMesh(44 + i).Block(new Vector3(0f, -drop, side * 0.02f), new Vector3(0.042f, 0.045f, 0.28f)), lining);
                if (i == 1 || i == 2)
                    Add("Patch", coat[i], new FacetMesh(50 + i).Block(new Vector3(0f, -drop * 0.6f, side * 0.03f), new Vector3(0.05f, 0.11f, 0.1f)),
                        i == 1 ? patchA : patchB).localRotation = Quaternion.Euler(9f, 0f, 0f);
            }

            weight = kit.Empty("Debt", hips, new Vector3(0.05f, 0.05f, -0.21f));
            Add("Chain", weight, new FacetMesh(4).Block(new Vector3(0f, -0.06f, 0f), new Vector3(0.018f, 0.12f, 0.018f)), brass);
            Add("Weight", weight, new FacetMesh(6).Loft(6, 0f, new Ring(-0.22f, 0.055f, 0.055f), new Ring(-0.14f, 0.04f, 0.04f), new Ring(-0.115f, 0.018f, 0.018f)), brass);

            chest = kit.Empty("Chest", Root);
            Add("Coat", chest, new FacetMesh(8).Loft(7, 10f, new Ring(0f, 0.15f, 0.18f), new Ring(0.16f, 0.165f, 0.21f),
                new Ring(0.33f, 0.16f, 0.25f), new Ring(0.42f, 0.09f, 0.12f)), coatCloth);
            Add("Lapel", chest, new FacetMesh(10).Block(new Vector3(0.155f, 0.2f, 0f), new Vector3(0.03f, 0.3f, 0.09f), 1f, 1.7f), lining);
            Add("Patch", chest, new FacetMesh(52).Block(Vector3.zero, new Vector3(0.03f, 0.1f, 0.12f)), patchA, new Vector3(-0.158f, 0.2f, 0.06f))
                .localRotation = Quaternion.Euler(-12f, 0f, 0f);
            for (int i = 0; i < 2; i++)
                Add("Button", chest, new FacetMesh(53).Block(Vector3.zero, Vector3.one * 0.03f), brass, new Vector3(0.175f, 0.12f + 0.1f * i, 0.05f));
            Add("Scarf", chest, new FacetMesh(16).Loft(6, 15f, new Ring(0.37f, 0.12f, 0.13f), new Ring(0.42f, 0.155f, 0.165f),
                new Ring(0.49f, 0.12f, 0.13f)), wool);
            Transform link = chest;
            for (int i = 0; i < 3; i++)
            {
                scarf[i] = kit.Empty("Scarf Tail", link, i == 0 ? new Vector3(-0.1f, 0.43f, -0.08f) : new Vector3(-0.19f, 0f, 0f));
                Add("Wool", scarf[i], new FacetMesh(60 + i).Block(new Vector3(-0.1f, 0f, 0f), new Vector3(0.21f, 0.035f, 0.12f - 0.015f * i)), i == 1 ? patchA : wool);
                link = scarf[i];
            }

            head = kit.Empty("Head", chest, new Vector3(0.015f, 0.46f, 0f));
            Add("Face", head, new FacetMesh(19).Loft(7, 0f, new Ring(0f, 0.09f, 0.085f, 0.01f), new Ring(0.07f, 0.15f, 0.135f, 0.01f),
                new Ring(0.2f, 0.165f, 0.155f), new Ring(0.3f, 0.12f, 0.12f)), skin);
            Add("Nose", head, new FacetMesh(20).Spike(new Vector3(0.14f, 0.13f, 0f), new Vector3(0.22f, 0.105f, 0f), 0.038f), skin);
            for (int side = -1; side <= 1; side += 2)
            {
                Add("Eye", head, new FacetMesh(27).Block(Vector3.zero, new Vector3(0.02f, 0.045f, 0.03f)), ink, new Vector3(0.156f, 0.16f, side * 0.055f));
                Add("Brow", head, new FacetMesh(28).Block(Vector3.zero, new Vector3(0.03f, 0.02f, 0.07f)), hair, new Vector3(0.158f, 0.198f, side * 0.06f))
                    .localRotation = Quaternion.Euler(side * -10f, 0f, 0f);
                Transform goggle = kit.Empty("Goggle", head, new Vector3(0.13f, 0.265f, side * 0.068f));
                goggle.localRotation = Quaternion.Euler(0f, 0f, -62f);
                Add("Rim", goggle, new FacetMesh(29).Loft(6, 0f, new Ring(-0.03f, 0.058f, 0.058f), new Ring(0.045f, 0.064f, 0.064f)), brass);
                Add("Lens", goggle, new FacetMesh(30).Loft(6, 0f, new Ring(0.03f, 0.048f, 0.048f), new Ring(0.056f, 0.04f, 0.04f)), lens);
            }
            Add("Strap", head, new FacetMesh(32).Loft(7, 0f, new Ring(0.225f, 0.174f, 0.165f), new Ring(0.265f, 0.162f, 0.155f)), leather);
            var mop = new FacetMesh(33);
            mop.Loft(6, 20f, new Ring(0.17f, 0.12f, 0.165f, -0.06f), new Ring(0.3f, 0.12f, 0.15f, -0.04f), new Ring(0.37f, 0.06f, 0.07f, -0.02f));
            mop.Spike(new Vector3(-0.02f, 0.32f, 0.05f), new Vector3(-0.12f, 0.48f, 0.1f), 0.07f);
            mop.Spike(new Vector3(0f, 0.33f, -0.05f), new Vector3(-0.07f, 0.5f, -0.07f), 0.07f);
            mop.Spike(new Vector3(-0.1f, 0.27f, 0f), new Vector3(-0.28f, 0.38f, 0.02f), 0.08f);
            mop.Spike(new Vector3(-0.1f, 0.19f, 0.08f), new Vector3(-0.25f, 0.18f, 0.15f), 0.06f);
            mop.Spike(new Vector3(-0.1f, 0.19f, -0.08f), new Vector3(-0.26f, 0.2f, -0.14f), 0.06f);
            Add("Hair", head, mop, hair);

            for (int i = 0; i < 2; i++)
            {
                thighs[i] = Add("Thigh", Root, Limb(70 + i, 0.105f, 0.085f, 0.075f), trousers);
                shins[i] = Add("Shin", Root, Limb(72 + i, 0.08f, 0.085f, 0.06f), trousers);
                uppers[i] = Add("Upper Arm", Root, Limb(74 + i, 0.085f, 0.08f, 0.07f), coatCloth);
                fores[i] = Add("Forearm", Root, Limb(76 + i, 0.068f, 0.075f, 0.09f), coatCloth);

                boots[i] = kit.Empty("Boot", Root);
                Add("Sole", boots[i], new FacetMesh(80).Block(new Vector3(0.045f, 0.02f, 0f), new Vector3(0.34f, 0.04f, 0.17f)), ink);
                Add("Toe", boots[i], new FacetMesh(81).Block(new Vector3(0.11f, 0.085f, 0f), new Vector3(0.2f, 0.1f, 0.165f), 0.6f, 0.75f), leather);
                Add("Ankle", boots[i], new FacetMesh(82).Loft(6, 0f, new Ring(0.03f, 0.105f, 0.085f, -0.03f), new Ring(0.15f, 0.085f, 0.08f, -0.03f),
                    new Ring(0.25f, 0.1f, 0.095f, -0.035f)), leather);
                Add("Cuff", boots[i], new FacetMesh(83).Loft(6, 0f, new Ring(0.215f, 0.115f, 0.11f, -0.035f), new Ring(0.265f, 0.11f, 0.105f, -0.035f)), i == 0 ? patchA : lining);

                hands[i] = kit.Empty("Hand", Root);
                Add("Glove", hands[i], new FacetMesh(84).Block(new Vector3(0f, 0.085f, 0f), new Vector3(0.085f, 0.15f, 0.13f), 0.7f, 0.85f), leather);
                Add("Thumb", hands[i], new FacetMesh(85).Block(new Vector3(0.05f, 0.06f, 0f), new Vector3(0.05f, 0.085f, 0.045f), 0.7f, 0.7f), leather);
                Add("Glove Cuff", hands[i], new FacetMesh(86).Loft(6, 0f, new Ring(-0.03f, 0.082f, 0.088f), new Ring(0.025f, 0.066f, 0.07f)), lining);
            }
        }

        Transform Add(string name, Transform parent, FacetMesh shape, Material material, Vector3 at = default)
            => kit.Part(name, parent, shape, material, at);

        /// <summary>One metre long, from the origin up, with six sides.</summary>
        static FacetMesh Limb(int seed, float start, float middle, float end)
            => new FacetMesh(seed).Loft(6, 0f, new Ring(-0.04f, start * 0.8f, start * 0.8f), new Ring(0.08f, start, start),
                new Ring(0.55f, middle, middle), new Ring(1.02f, end, end));

        public void Apply(in FigurePose p, bool mirrored, float dt)
        {
            Root.localScale = new Vector3(mirrored ? -1f : 1f, 1f, 1f);
            var hip = new Vector3(p.HipBack, p.HipHeight, p.HipShift);
            // The chest folds toward +x, turns toward the nose and tilts with the slope of the shoulders.
            Quaternion spine = Quaternion.Euler(p.Tilt, 0f, 0f) * Quaternion.Euler(0f, 0f, -p.Bend) * Quaternion.Euler(0f, -p.Twist, 0f);
            hips.localPosition = hip;
            hips.localRotation = Quaternion.Euler(p.Tilt * 0.4f, -p.Twist * 0.35f, -p.Bend * 0.3f);
            chest.localPosition = hip + Vector3.up * 0.1f;
            chest.localRotation = spine;
            // Eyes on the way ahead: undo most of the fold, and look further round than the chest.
            head.localRotation = Quaternion.Euler(0f, -Mathf.Clamp(p.Look - p.Twist, -70f, 70f), p.Bend * 0.65f);

            Vector3 shoulders = chest.localPosition;
            for (int i = 0; i < 2; i++)
            {
                float z = i == 0 ? 1f : -1f;
                Vector3 foot = i == 0 ? p.FootFront : p.FootRear;
                Vector3 ankle = foot + p.FootTurn * new Vector3(-0.03f, 0.17f, 0f);
                Vector3 joint = hip + hips.localRotation * new Vector3(0f, -0.03f, z * 0.095f);
                Bone(thighs[i], shins[i], joint, ankle, Thigh, Shin, new Vector3(1f, 0f, z * 0.35f));
                boots[i].localPosition = foot;
                boots[i].localRotation = p.FootTurn * Quaternion.Euler(0f, i == 0 ? -14f : 8f, 0f);

                Vector3 hand = i == 0 ? p.HandFront : p.HandRear;
                Vector3 shoulder = shoulders + spine * new Vector3(0f, 0.32f, z * 0.22f);
                Vector3 wrist = Bone(uppers[i], fores[i], shoulder, hand, UpperArm, Forearm, new Vector3(-0.7f, -0.8f, z * 0.2f));
                hands[i].localPosition = wrist;
                hands[i].localRotation = fores[i].localRotation;
            }
            MoveCloth(p, dt);
        }

        /// <summary>Two rigid bones from a joint to a goal, bending toward a hint.</summary>
        /// <returns>Where the end really is, which is short of the goal when that is out of reach.</returns>
        static Vector3 Bone(Transform first, Transform second, Vector3 from, Vector3 to, float a, float b, Vector3 hint)
        {
            Vector3 span = to - from;
            float distance = Mathf.Clamp(span.magnitude, 0.08f, (a + b) * 0.995f);
            Vector3 along = span.sqrMagnitude > 1e-6f ? span.normalized : Vector3.down;
            to = from + along * distance;
            float reach = (a * a - b * b + distance * distance) / (2f * distance);
            float height = Mathf.Sqrt(Mathf.Max(0f, a * a - reach * reach));
            Vector3 side = Vector3.ProjectOnPlane(hint, along);
            side = side.sqrMagnitude > 1e-6f ? side.normalized : Vector3.right;
            Vector3 middle = from + along * reach + side * height;
            Place(first, from, middle, a);
            Place(second, middle, to, b);
            return to;
        }

        static void Place(Transform bone, Vector3 from, Vector3 to, float length)
        {
            bone.localPosition = from;
            bone.localRotation = Quaternion.FromToRotation(Vector3.up, to - from);
            bone.localScale = new Vector3(1f, length, 1f);
        }

        void MoveCloth(in FigurePose p, float dt)
        {
            float blend = 1f - Mathf.Exp(-9f * dt);
            clothBack = Mathf.Lerp(clothBack, p.Wind, blend);
            clothLift = Mathf.Lerp(clothLift, p.Lift, blend);
            flutter += dt * (5f + 14f * Mathf.Abs(clothBack));
            float wave = Mathf.Sin(flutter) * (0.3f + Mathf.Abs(clothBack));
            float fold = Mathf.Clamp01((0.85f - p.HipHeight) * 2.2f);
            for (int i = 0; i < 4; i++)
            {
                bool frontHalf = i < 2;
                float open = (frontHalf ? 12f + 62f * fold : -10f - 24f * fold) + (frontHalf ? 1f : -1f) * 55f * Mathf.Max(0f, clothLift);
                // The nose points along +z, so wind sweeps the panels toward -z.
                coat[i].localRotation = Quaternion.Euler(clothBack * 32f + wave * 5f * (i % 2 == 0 ? 1f : -1f), 0f, open + wave * 4f);
            }
            weight.localRotation = Quaternion.Euler(clothBack * 28f + wave * 6f, 0f, wave * 8f - 90f * Mathf.Max(0f, clothLift) * 0.6f);
            // At rest the scarf hangs down the back; at speed it streams out behind.
            float stream = Mathf.Clamp01(Mathf.Abs(clothBack) + Mathf.Max(0f, clothLift) * 0.5f);
            scarf[0].localRotation = Quaternion.Euler(0f, -80f * clothBack, Mathf.Lerp(72f, 8f, stream) - 45f * clothLift + wave * 8f);
            for (int i = 1; i < 3; i++)
                scarf[i].localRotation = Quaternion.Euler(0f, Mathf.Sin(flutter - i * 1.1f) * 16f * stream, Mathf.Sin(flutter * 0.8f - i * 1.3f) * 20f * (0.2f + stream));
        }
    }
}
