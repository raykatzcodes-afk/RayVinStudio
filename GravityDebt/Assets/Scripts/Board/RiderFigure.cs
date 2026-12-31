using UnityEngine;
using static GravityDebt.Board.BodyMesh;

namespace GravityDebt.Board
{
    /// <summary>Where the rider's body wants to be. Positions are in rider space: +z the front foot, +x the way the chest faces.</summary>
    internal struct FigurePose
    {
        public float HipHeight, HipShift, HipBack;  // shift is along the board
        public float HipTwist;                      // hips toward the nose, degrees
        public float Bend;                          // forward fold, degrees
        public float Twist;                         // chest toward the nose, degrees
        public float Look, Nod;                     // head toward the way ahead, and down, degrees
        public float Tilt;                          // shoulders dropping toward the nose, degrees
        public float Splay;                         // knees apart, 0..1
        public Vector3 FootFront, FootRear, HandFront, HandRear;
        public Quaternion TurnFront, TurnRear;      // boots; toes point along +x at rest
        public bool Loose;                          // falling: feet need not reach their places

        /// <summary>The same pose measured from the hips.</summary>
        public FigurePose FromHips()
        {
            FigurePose p = this;
            var hip = new Vector3(HipBack, HipHeight, HipShift);
            p.FootFront -= hip; p.FootRear -= hip; p.HandFront -= hip; p.HandRear -= hip;
            p.HipBack = p.HipHeight = p.HipShift = 0f;
            p.Loose = true;
            return p;
        }

        public static FigurePose Lerp(in FigurePose a, in FigurePose b, float t) => new FigurePose
        {
            HipHeight = Mathf.Lerp(a.HipHeight, b.HipHeight, t), HipShift = Mathf.Lerp(a.HipShift, b.HipShift, t), HipBack = Mathf.Lerp(a.HipBack, b.HipBack, t),
            HipTwist = Mathf.Lerp(a.HipTwist, b.HipTwist, t), Bend = Mathf.Lerp(a.Bend, b.Bend, t), Twist = Mathf.Lerp(a.Twist, b.Twist, t),
            Look = Mathf.Lerp(a.Look, b.Look, t), Nod = Mathf.Lerp(a.Nod, b.Nod, t), Tilt = Mathf.Lerp(a.Tilt, b.Tilt, t), Splay = Mathf.Lerp(a.Splay, b.Splay, t),
            FootFront = Vector3.Lerp(a.FootFront, b.FootFront, t), FootRear = Vector3.Lerp(a.FootRear, b.FootRear, t),
            HandFront = Vector3.Lerp(a.HandFront, b.HandFront, t), HandRear = Vector3.Lerp(a.HandRear, b.HandRear, t),
            TurnFront = Quaternion.Slerp(a.TurnFront, b.TurnFront, t), TurnRear = Quaternion.Slerp(a.TurnRear, b.TurnRear, t), Loose = b.Loose
        };
    }

    /// <summary>
    /// The gravity debtor, our own character: a patched long coat with a shoulder cape, a saffron scarf, big boots, a
    /// windblown chestnut mop with one pale lock, goggles with a lens lost to the bailiffs, and the brass weight they still
    /// owe swinging from the belt. One skinned mesh.
    /// </summary>
    internal sealed class RiderFigure
    {
        const float Thigh = 0.34f, Shin = 0.34f, UpperArm = 0.27f, Forearm = 0.25f, Palm = 0.09f;
        const float LegReach = (Thigh + Shin) * 0.992f;
        const float CoatTop = 0.05f, CoatHem = -0.5f, CoatOpening = 24f;
        const int CoatStrands = 9, ScarfLinks = 5, StubLinks = 3;

        static readonly Vector3 Ankle = new Vector3(-0.045f, 0.15f, 0f);        // from the middle of the sole

        // Palette rows.
        const int Coat = 0, CoatLight = 1, CoatDeep = 2, Lining = 3, Cream = 4, CreamDeep = 5, Boot = 6, BootDeep = 7, Sole = 8,
            Skin = 9, Blush = 10, Hair = 11, HairLight = 12, Wool = 13, Stripe = 14, Brass = 15, White = 16, Dark = 17, Lens = 18,
            Glove = 19, PatchA = 20, PatchB = 21, Shirt = 22, Blond = 23, Mitt = 24, WoolDeep = 25;

        static Color Hex(int rgb) => new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);

        static readonly Color[] Palette =
        {
            Hex(0x1FA79B), Hex(0x33C4B0), Hex(0x15807F), Hex(0xD9573F), Hex(0xF0DDAE), Hex(0xD9BD86), Hex(0x8C4427), Hex(0x64301F), Hex(0xF3E6C4),
            Hex(0xF0AE7C), Hex(0xE58C62), Hex(0xA4583C), Hex(0xC8743F), Hex(0xFFB62E), Hex(0x7A3E78), Hex(0xF2B63A), Hex(0xFFFAEE), Hex(0x2B1D27), Hex(0x6FF0F5),
            Hex(0xA85E2C), Hex(0xF2C14A), Hex(0xE07A5A), Hex(0xFBF0D6), Hex(0xE8A95C), Hex(0x74458C), Hex(0xE8931F)
        };

        readonly Transform[] bones;
        readonly int hips, belly, chest, neck, head, mop, chain, debt;
        readonly int[] thigh = new int[2], knee = new int[2], shin = new int[2], boot = new int[2];
        readonly int[] upper = new int[2], elbow = new int[2], fore = new int[2], hand = new int[2];
        readonly int[,] coat = new int[CoatStrands, 2];
        readonly int[] scarf = new int[ScarfLinks], stub = new int[StubLinks];

        readonly ClothStrand[] strands = new ClothStrand[CoatStrands + 3];
        readonly Vector3[] anchors = new Vector3[CoatStrands + 3];      // from the rider, turned to the world
        readonly Vector3[] radials = new Vector3[CoatStrands];
        readonly Vector3[,] coatRest = new Vector3[CoatStrands, 3];     // from each strand's top
        readonly Vector3[] thighWay = new Vector3[2];                   // flat, seen from the hips
        readonly float[] tuck = new float[2];                           // 0..1, how far each thigh is raised
        readonly float neighbour;
        readonly Vector3[] legFrom = new Vector3[4], legTo = new Vector3[4];
        ClothStrand Scarf => strands[CoatStrands];
        ClothStrand Stub => strands[CoatStrands + 1];
        ClothStrand Debt => strands[CoatStrands + 2];
        Vector3 lastRoot;
        Vector2 hairLean, hairSpeed;
        float hairHeight;
        bool settled;

        public Transform Root { get; }
        public int Triangles { get; }

        public RiderFigure(LookKit kit, Transform parent)
        {
            Root = kit.Empty("Rider", parent);
            var m = new BodyMesh(Palette);

            hips = m.Bone();
            belly = m.Bone(new Vector3(0f, 0.08f, 0f));
            chest = m.Bone(new Vector3(0f, 0.16f, 0f));
            neck = m.Bone(new Vector3(0f, 0.46f, 0f));
            head = m.Bone();
            mop = m.Bone(new Vector3(-0.03f, 0.22f, 0f));
            Torso(m);
            Head(m);
            for (int i = 0; i < 2; i++) { Leg(m, i); Arm(m, i); }
            Skirt(m);
            ScarfTails(m);
            chain = m.Bone();
            debt = m.Bone();
            DebtWeight(m);

            bones = new Transform[m.BoneCount];
            for (int i = 0; i < bones.Length; i++) bones[i] = kit.Empty("Bone " + i, Root);
            Material cloth = kit.Lit(Color.white, kit.Own(m.Swatches())), glass = kit.Lit(Color.white, (Texture2D)cloth.mainTexture);
            cloth.SetColor("_EmissionColor", new Color(0.035f, 0.03f, 0.028f));    // never a black silhouette against the sun
            glass.EnableKeyword("_EMISSION");
            glass.SetColor("_EmissionColor", Hex(0x2FB9C9) * 0.7f);
            var skin = Root.gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = kit.Own(m.Build("Gravity Debtor"));
            skin.sharedMaterials = new[] { cloth, glass };
            skin.bones = bones;
            skin.rootBone = Root;
            skin.quality = SkinQuality.Bone4;
            skin.updateWhenOffscreen = true;        // one figure, always close to the camera: never show an old pose
            Triangles = m.TriangleCount;

            for (int i = 0; i < CoatStrands; i++) strands[i] = new ClothStrand(2, 0.27f, 1.1f, 9f, 0.22f, i * 1.7f);
            strands[CoatStrands] = new ClothStrand(ScarfLinks, 0.13f, 1.7f, 8f, 0.26f, 0.4f);
            strands[CoatStrands + 1] = new ClothStrand(StubLinks, 0.11f, 1.5f, 9f, 0.28f, 2.9f);
            strands[CoatStrands + 2] = new ClothStrand(2, 0.12f, 0.35f, 4f, 0f, 0f);
            neighbour = Mathf.Abs(CoatAngle(1f) - CoatAngle(0f)) * Mathf.Deg2Rad * 0.27f;
        }

        // ---- Shape ---------------------------------------------------------------------------------------------------

        void Torso(BodyMesh m)
        {
            BoneWeight h = On(hips), b = On(belly), c = On(chest);
            m.Ink(CreamDeep).Tube(8, 22.5f, At(-0.13f, 0.12f, 0.15f, h), At(-0.05f, 0.155f, 0.195f, h), At(0.03f, 0.15f, 0.185f, h));
            m.Ink(Coat).Tube(8, 22.5f, At(0.02f, 0.158f, 0.195f, h), At(0.09f, 0.15f, 0.182f, Mix(hips, belly, 0.6f)), At(0.17f, 0.168f, 0.215f, Mix(belly, chest, 0.6f)),
                At(0.29f, 0.185f, 0.255f, c), At(0.4f, 0.16f, 0.25f, c), At(0.47f, 0.085f, 0.12f, c));
            m.Ink(BootDeep).Tube(8, 22.5f, At(0.03f, 0.176f, 0.214f, h), At(0.095f, 0.172f, 0.206f, Mix(hips, belly, 0.5f)));
            m.Ink(Brass).Block(hips, new Vector3(0.172f, 0.062f, 0f), new Vector3(0.035f, 0.085f, 0.1f));
            m.Ink(BootDeep).Block(hips, new Vector3(0.186f, 0.062f, 0f), new Vector3(0.02f, 0.04f, 0.05f));
            // Pouch on the front hip.
            m.Ink(Glove).Block(hips, new Vector3(0.09f, 0.02f, 0.2f), new Vector3(0.13f, 0.12f, 0.07f), new Vector3(0f, -25f, 0f), 0.9f, 0.9f);
            m.Ink(Boot).Block(hips, new Vector3(0.095f, 0.06f, 0.21f), new Vector3(0.14f, 0.05f, 0.075f), new Vector3(0f, -25f, 0f));

            // Open collar over a pale shirt.
            m.Ink(Shirt).Block(chest, new Vector3(0.158f, 0.27f, 0f), new Vector3(0.05f, 0.28f, 0.13f), new Vector3(0f, 0f, 3f), 1f, 1.25f);
            for (int s = -1; s <= 1; s += 2)
                m.Ink(Lining).Block(chest, new Vector3(0.18f, 0.28f, s * 0.085f), new Vector3(0.03f, 0.3f, 0.07f), new Vector3(s * -11f, 0f, 5f), 1f, 1.5f);
            m.Ink(Brass);
            for (int i = 0; i < 2; i++) m.Block(chest, new Vector3(0.188f, 0.19f + 0.1f * i, 0f), new Vector3(0.018f, 0.03f, 0.03f), new Vector3(45f, 0f, 0f));

            // The cape makes the shoulders broad from every side.
            m.Ink(CoatDeep).Tube(8, 22.5f, At(0.275f, 0.215f, 0.315f, c, -0.012f), At(0.32f, 0.21f, 0.312f, c, -0.01f));
            m.Ink(CoatLight).Tube(8, 22.5f, At(0.315f, 0.212f, 0.314f, c, -0.01f), At(0.415f, 0.18f, 0.265f, c, -0.005f), At(0.485f, 0.095f, 0.12f, c));
            m.Ink(PatchA).Block(chest, new Vector3(-0.185f, 0.37f, 0.1f), new Vector3(0.03f, 0.1f, 0.12f), new Vector3(10f, 0f, -20f));
            m.Ink(PatchB).Block(chest, new Vector3(-0.172f, 0.2f, -0.07f), new Vector3(0.03f, 0.13f, 0.11f), new Vector3(-8f, 0f, 4f));
            m.Ink(Cream);
            for (int i = 0; i < 3; i++)
            {
                m.Block(chest, new Vector3(-0.19f, 0.155f + 0.045f * i, -0.007f - 0.006f * i), new Vector3(0.018f, 0.012f, 0.035f), new Vector3(-8f, 0f, 0f));
                m.Block(chest, new Vector3(-0.2f, 0.335f + 0.03f * i, 0.158f), new Vector3(0.018f, 0.012f, 0.035f), new Vector3(10f, 0f, 0f));
            }

            // Scarf wound twice round the neck.
            m.Ink(Wool).Tube(7, 10f, At(0.4f, 0.14f, 0.155f, On(neck), 0.02f), At(0.445f, 0.185f, 0.19f, On(neck), 0.015f), At(0.5f, 0.15f, 0.155f, On(neck), 0.01f));
            m.Ink(Wool).Tube(7, 35f, At(0.475f, 0.135f, 0.14f, On(neck), 0.01f), At(0.51f, 0.165f, 0.165f, On(neck), 0.005f), At(0.555f, 0.12f, 0.12f, On(neck)));
            m.Ink(Wool).Block(neck, new Vector3(-0.15f, 0.47f, -0.07f), new Vector3(0.09f, 0.1f, 0.1f), new Vector3(0f, 20f, 15f), 0.8f, 0.8f);
        }

        void Head(BodyMesh m)
        {
            BoneWeight h = On(head);
            m.Ink(Skin).Tube(8, 22.5f, At(-0.06f, 0.075f, 0.075f, h), At(0.02f, 0.085f, 0.085f, h, 0.015f), At(0.05f, 0.125f, 0.11f, h, 0.025f), At(0.13f, 0.158f, 0.15f, h, 0.005f),
                At(0.24f, 0.155f, 0.152f, h), At(0.32f, 0.11f, 0.11f, h, -0.01f));
            // Chin, nose, ears and cheeks.
            m.Block(head, new Vector3(0.115f, 0.045f, 0f), new Vector3(0.09f, 0.07f, 0.11f), new Vector3(0f, 0f, 10f), 1f, 1.25f);
            m.Ink(Blush).Tuft(head, new Vector3(0.12f, 0.15f, 0f), new Vector3(0.185f, 0.13f, 0f), new Vector3(0.225f, 0.118f, 0f), 0.045f, 4);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Ink(Skin).Block(head, new Vector3(-0.015f, 0.145f, s * 0.158f), new Vector3(0.06f, 0.09f, 0.045f), new Vector3(0f, s * 25f, -8f), 1.1f, 0.8f);
                m.Ink(Blush).Block(head, new Vector3(0.127f, 0.1f, s * 0.088f), new Vector3(0.045f, 0.03f, 0.05f), new Vector3(0f, s * -28f, 0f));
                m.Ink(White).Block(head, new Vector3(0.142f, 0.168f, s * 0.064f), new Vector3(0.03f, 0.056f, 0.066f), new Vector3(0f, s * -18f, 0f), 1f, 0.85f);
                m.Ink(Dark).Block(head, new Vector3(0.155f, 0.165f, s * 0.058f), new Vector3(0.018f, 0.042f, 0.028f), new Vector3(0f, s * -18f, 0f));
                m.Ink(Hair).Block(head, new Vector3(0.156f, 0.209f, s * 0.066f), new Vector3(0.04f, 0.028f, 0.092f), new Vector3(s * 4f, s * -18f, 0f), 1f, 0.85f);
            }
            m.Ink(Dark).Block(head, new Vector3(0.152f, 0.074f, 0.008f), new Vector3(0.02f, 0.02f, 0.085f), new Vector3(9f, 0f, 0f));
            m.Ink(White).Block(head, new Vector3(0.156f, 0.078f, 0.022f), new Vector3(0.018f, 0.014f, 0.04f), new Vector3(9f, 0f, 0f));

            // Goggles pushed up on the forehead.
            m.Ink(BootDeep).Tube(8, 22.5f, At(0.235f, 0.172f, 0.168f, h), At(0.28f, 0.162f, 0.158f, h, -0.003f));
            for (int s = -1; s <= 1; s += 2)
            {
                m.Place = Matrix4x4.TRS(new Vector3(0.135f, 0.275f, s * 0.075f), Quaternion.Euler(0f, s * -16f, -68f), Vector3.one);
                m.Ink(Brass).Tube(8, 22.5f, At(-0.03f, 0.07f, 0.07f, h), At(0.035f, 0.078f, 0.078f, h), At(0.05f, 0.066f, 0.066f, h));
                if (s > 0) m.Ink(Lens, true).Tube(8, 22.5f, At(0.03f, 0.056f, 0.056f, h), At(0.062f, 0.044f, 0.044f, h));
                else
                {
                    // The other lens was repossessed: a riveted shutter covers the hole.
                    m.Ink(Boot).Tube(8, 22.5f, At(0.03f, 0.058f, 0.058f, h), At(0.058f, 0.05f, 0.05f, h));
                    m.Ink(Brass).Block(head, new Vector3(0f, 0.062f, 0f), new Vector3(0.022f, 0.014f, 0.1f), new Vector3(0f, 35f, 0f));
                }
            }
            m.Place = Matrix4x4.identity;
            m.Ink(Brass).Block(head, new Vector3(0.165f, 0.285f, 0f), new Vector3(0.035f, 0.03f, 0.05f));

            // A heavy mop of blunt clumps, all blown back and over to one side, with one pale lock in front.
            BoneWeight w = On(mop);
            m.Ink(Hair).Tube(8, 0f, At(0.03f, 0.085f, 0.12f, h, -0.095f), At(0.14f, 0.15f, 0.176f, h, -0.065f), At(0.28f, 0.18f, 0.186f, w, -0.035f), At(0.38f, 0.125f, 0.13f, w, -0.045f));
            void Clump(int ink, float x, float y, float z, Vector3 to, float width, float end)
            {
                m.Place = Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.FromToRotation(Vector3.up, to.normalized), Vector3.one);
                float l = to.magnitude;
                m.Ink(ink).Tube(6, 15f, At(-0.03f, width * 0.8f, width * 0.8f, w), At(l * 0.45f, width, width, w), At(l, width * end, width * end, w, width * 0.2f));
                m.Place = Matrix4x4.identity;
            }
            Clump(HairLight, 0.01f, 0.35f, 0.03f, new Vector3(-0.06f, 0.1f, 0.05f), 0.115f, 0.5f);
            Clump(Hair, -0.07f, 0.33f, -0.07f, new Vector3(-0.12f, 0.08f, 0.0f), 0.105f, 0.5f);
            Clump(HairLight, -0.09f, 0.3f, 0.09f, new Vector3(-0.13f, 0.06f, 0.09f), 0.1f, 0.45f);
            Clump(Hair, -0.12f, 0.22f, 0f, new Vector3(-0.16f, -0.01f, 0.05f), 0.11f, 0.5f);
            Clump(HairLight, -0.11f, 0.13f, -0.08f, new Vector3(-0.12f, -0.07f, 0.0f), 0.09f, 0.4f);
            Clump(Hair, -0.11f, 0.11f, 0.08f, new Vector3(-0.12f, -0.08f, 0.06f), 0.09f, 0.4f);
            Clump(Hair, 0.0f, 0.27f, 0.15f, new Vector3(-0.05f, -0.05f, 0.08f), 0.075f, 0.5f);
            Clump(Hair, -0.02f, 0.25f, -0.15f, new Vector3(-0.09f, -0.04f, -0.03f), 0.07f, 0.5f);
            Clump(Blond, 0.06f, 0.37f, -0.04f, new Vector3(0.08f, 0.03f, 0.13f), 0.06f, 0.35f);
            Clump(Blond, -0.03f, 0.4f, -0.03f, new Vector3(-0.09f, 0.06f, 0.07f), 0.06f, 0.4f);
        }

        void Leg(BodyMesh m, int i)
        {
            float s = i == 0 ? 1f : -1f;
            int t = thigh[i] = m.Bone(), k = knee[i] = m.Bone(new Vector3(0f, -Thigh, 0f)), c = shin[i] = m.Bone(new Vector3(0f, -Thigh, 0f));
            var sole = new Vector3(0f, -Thigh - Shin, 0f) - Ankle;
            int b = boot[i] = m.Bone(sole);
            m.Ink(Cream).Tube(7, 0f, At(-0.62f, 0.09f, 0.09f, On(c)), At(-0.5f, 0.112f, 0.112f, On(c), -0.012f), At(-0.4f, 0.108f, 0.108f, Mix(k, c, 0.7f)), At(-Thigh, 0.112f, 0.106f, On(k)),
                At(-0.27f, 0.112f, 0.108f, Mix(k, t, 0.7f)), At(-0.12f, 0.125f, 0.118f, On(t)), At(0.05f, 0.1f, 0.1f, On(t)));
            m.Ink(i == 0 ? PatchA : PatchB).Block(k, new Vector3(0.094f, -Thigh, 0f), new Vector3(0.036f, 0.12f, 0.105f), new Vector3(s * 6f, 0f, 0f), 1f, 0.9f);
            m.Ink(CreamDeep).Block(t, new Vector3(-0.01f, -0.18f, s * 0.094f), new Vector3(0.09f, 0.1f, 0.03f));       // cargo pocket

            // Boots a size too big: thick pale soles, round toecaps, turned-down cuffs.
            m.Ink(Boot).Tube(7, 0f, At(-0.735f, 0.098f, 0.088f, On(b)), At(-0.66f, 0.1f, 0.095f, Mix(c, b, 0.5f)), At(-0.54f, 0.118f, 0.114f, On(c), -0.005f));
            m.Ink(i == 0 ? Lining : Wool).Tube(7, 0f, At(-0.585f, 0.14f, 0.135f, On(c), -0.005f), At(-0.515f, 0.13f, 0.126f, On(c), -0.005f));
            m.Place = Matrix4x4.Translate(sole);
            m.Ink(Sole).Block(b, new Vector3(0.045f, 0.024f, 0f), new Vector3(0.38f, 0.048f, 0.185f), default, 0.97f, 0.97f);
            m.Ink(BootDeep).Block(b, new Vector3(-0.11f, 0.075f, 0f), new Vector3(0.09f, 0.07f, 0.165f), default, 0.9f, 0.85f);
            m.Ink(Boot).Block(b, new Vector3(0.03f, 0.1f, 0f), new Vector3(0.25f, 0.115f, 0.168f), default, 0.6f, 0.8f);
            m.Ink(Glove).Block(b, new Vector3(0.155f, 0.077f, 0f), new Vector3(0.15f, 0.066f, 0.178f), default, 0.62f, 0.76f);
            m.Ink(Cream);
            for (int n = 0; n < 2; n++) m.Block(b, new Vector3(0.095f - 0.045f * n, 0.135f + 0.024f * n, 0f), new Vector3(0.024f, 0.022f, 0.105f), new Vector3(0f, 0f, -34f));
            m.Place = Matrix4x4.identity;
        }

        void Arm(BodyMesh m, int i)
        {
            float s = i == 0 ? 1f : -1f;
            int u = upper[i] = m.Bone(), e = elbow[i] = m.Bone(new Vector3(0f, -UpperArm, 0f)), f = fore[i] = m.Bone(new Vector3(0f, -UpperArm, 0f));
            int w = hand[i] = m.Bone(new Vector3(0f, -UpperArm - Forearm, 0f));
            m.Ink(Coat).Tube(7, 0f, At(-0.47f, 0.108f, 0.108f, On(f)), At(-0.36f, 0.096f, 0.096f, Mix(e, f, 0.8f)), At(-UpperArm, 0.094f, 0.092f, On(e)), At(-0.19f, 0.094f, 0.094f, Mix(e, u, 0.8f)),
                At(-0.03f, 0.108f, 0.108f, On(u)), At(0.075f, 0.07f, 0.07f, On(u)));
            m.Ink(i == 0 ? Lining : PatchA).Tube(7, 0f, At(-0.5f, 0.124f, 0.124f, On(f)), At(-0.42f, 0.118f, 0.118f, On(f)));
            m.Ink(i == 0 ? PatchB : CoatDeep).Block(e, new Vector3(0.052f, -UpperArm, 0f), new Vector3(0.03f, 0.085f, 0.08f), default, 0.9f, 0.9f);
            if (i == 1) m.Ink(PatchB).Block(u, new Vector3(0f, -0.13f, -0.098f), new Vector3(0.1f, 0.1f, 0.03f), new Vector3(0f, 0f, 14f));

            // Fingerless gloves on big hands. Elbows point along +x, so palms and thumbs are on the -x side.
            m.Place = Matrix4x4.Translate(new Vector3(0f, -UpperArm - Forearm, 0f));
            m.Ink(Mitt).Block(w, new Vector3(0f, -0.045f, 0f), new Vector3(0.085f, 0.13f, 0.135f), new Vector3(180f, 0f, 0f), 0.92f, 1.05f);
            m.Ink(Skin);
            for (int n = -1; n <= 1; n++)
            {
                m.Block(w, new Vector3(-0.008f, -0.128f, n * 0.046f), new Vector3(0.056f, 0.056f, 0.041f), new Vector3(0f, 0f, -12f));
                m.Block(w, new Vector3(-0.034f, -0.17f, n * 0.046f), new Vector3(0.05f, 0.056f, 0.039f), new Vector3(0f, 0f, -48f), 1f, 1f);
            }
            m.Block(w, new Vector3(-0.055f, -0.062f, s * 0.05f), new Vector3(0.05f, 0.095f, 0.048f), new Vector3(s * 14f, 0f, -34f), 0.9f, 0.9f);
            m.Place = Matrix4x4.identity;
        }

        // The coat's skirt is one sheet round the hips, open in front. Around and down run 0..1.

        static float CoatAngle(float strand) => Mathf.Lerp(CoatOpening, 360f - CoatOpening, strand / (CoatStrands - 1f));

        static Vector3 CoatPoint(float around, float down, float outward)
        {
            float a = CoatAngle(around * (CoatStrands - 1)) * Mathf.Deg2Rad;
            float x = Mathf.Lerp(0.17f, 0.27f, down) + outward, z = Mathf.Lerp(0.205f, 0.32f, down) + outward;
            return new Vector3(Mathf.Cos(a) * x, Mathf.Lerp(CoatTop, CoatHem, down), Mathf.Sin(a) * z);
        }

        BoneWeight CoatWeight(float around, float down)
        {
            if (down <= 0f) return On(hips);
            float at = Mathf.Clamp(around * (CoatStrands - 1), 0f, CoatStrands - 1f);
            int first = Mathf.Min((int)at, CoatStrands - 2);
            float next = at - first, low = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.7f, down));
            return new BoneWeight
            {
                boneIndex0 = coat[first, 0], weight0 = (1f - next) * (1f - low), boneIndex1 = coat[first + 1, 0], weight1 = next * (1f - low),
                boneIndex2 = coat[first, 1], weight2 = (1f - next) * low, boneIndex3 = coat[first + 1, 1], weight3 = next * low
            };
        }

        void CoatPiece(BodyMesh m, float a0, float a1, float d0, float d1, float outward, bool facingIn)
        {
            Vector3 p = CoatPoint(a0, d0, outward), q = CoatPoint(a1, d0, outward), r = CoatPoint(a1, d1, outward), s = CoatPoint(a0, d1, outward);
            Vector3 middle = (p + r) * 0.5f, core = new Vector3(0f, middle.y, 0f);
            m.Panel(p, q, r, s, CoatWeight(a0, d0), CoatWeight(a1, d0), CoatWeight(a1, d1), CoatWeight(a0, d1), facingIn ? middle * 2f - core : core);
        }

        void Skirt(BodyMesh m)
        {
            for (int i = 0; i < CoatStrands; i++)
            {
                float around = i / (CoatStrands - 1f), a = CoatAngle(i) * Mathf.Deg2Rad;
                Vector3 top = CoatPoint(around, 0f, 0f), along = (CoatPoint(around, 1f, 0f) - top).normalized;
                radials[i] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Quaternion rest = Aim(along, radials[i]);
                for (int k = 1; k <= 2; k++) coatRest[i, k] = along * (0.27f * k);
                coat[i, 0] = m.Bone(Matrix4x4.TRS(top, rest, Vector3.one));
                coat[i, 1] = m.Bone(Matrix4x4.TRS(top + along * 0.27f, rest, Vector3.one));
            }
            const int columns = 16;
            float[] rows = { 0f, 0.3f, 0.62f, 0.88f, 1f };
            for (int c = 0; c < columns; c++)
                for (int r = 1; r < rows.Length; r++)
                {
                    float a0 = c / (float)columns, a1 = (c + 1f) / columns;
                    m.Ink(r == 4 ? Wool : r == 3 ? CoatDeep : Coat);
                    CoatPiece(m, a0, a1, rows[r - 1], rows[r], 0.012f, false);
                    m.Ink(Lining);
                    CoatPiece(m, a0, a1, rows[r - 1], rows[r], -0.006f, true);
                }
            // Each patch lies on one flat of the sheet, so no crease cuts through it. Patches and their stitches lie on the cloth and bend with it.
            void Patch(int ink, float a, float wide, float d, float tall)
            {
                m.Ink(ink);
                CoatPiece(m, a, a + wide, d, d + tall, 0.024f, false);
                m.Ink(Cream);
                for (int k = 0; k < 3; k++)
                    CoatPiece(m, a - 0.008f, a + 0.012f, d + tall * (0.15f + 0.3f * k), d + tall * (0.25f + 0.3f * k), 0.028f, false);
            }
            Patch(PatchB, 8.05f / columns, 0.9f / columns, 0.35f, 0.23f);
            Patch(PatchA, 5.05f / columns, 0.9f / columns, 0.64f, 0.22f);
            Patch(CoatLight, 12.05f / columns, 0.9f / columns, 0.33f, 0.22f);
        }

        void ScarfTails(BodyMesh m)
        {
            void Tail(int[] links, float length, float wide)
            {
                for (int i = 0; i < links.Length; i++) links[i] = m.Bone(new Vector3(0f, -length * i, 0f));
                for (int i = 0; i < links.Length; i++)
                {
                    int next = Mathf.Min(i + 1, links.Length - 1);
                    // Narrows all the way down to a point.
                    float Wide(int k) => wide * (k == links.Length ? 0.12f : Mathf.Lerp(1f, 0.62f, k / (links.Length - 1f)));
                    float y0 = -length * i, y1 = y0 - length, w0 = Wide(i), w1 = Wide(i + 1);
                    m.Ink(i % 2 == 1 ? WoolDeep : Wool).Tube(4, 45f, At(y1, 0.026f, w1, Mix(links[i], links[next], 0.5f)),
                        At(y0, 0.026f, w0, Mix(links[Mathf.Max(0, i - 1)], links[i], 0.5f)));
                }
            }
            Tail(scarf, 0.13f, 0.098f);
            Tail(stub, 0.11f, 0.082f);
        }

        void DebtWeight(BodyMesh m)
        {
            m.Ink(Dark).Block(chain, new Vector3(0f, -0.04f, 0f), new Vector3(0.018f, 0.07f, 0.04f)).Block(chain, new Vector3(0f, -0.095f, 0f), new Vector3(0.04f, 0.07f, 0.018f));
            BoneWeight w = On(debt);
            m.Ink(Brass).Tube(6, 0f, At(-0.2f, 0.088f, 0.088f, w), At(-0.075f, 0.07f, 0.07f, w), At(-0.045f, 0.04f, 0.04f, w), At(0f, 0.032f, 0.032f, w));
            m.Ink(Stripe).Tube(6, 0f, At(-0.165f, 0.088f, 0.088f, w), At(-0.13f, 0.083f, 0.083f, w));
        }

        // ---- Movement ------------------------------------------------------------------------------------------------

        /// <summary>Turns a part whose length runs down its -y so that it lies along a direction, its +x toward the pole.</summary>
        static Quaternion Aim(Vector3 along, Vector3 pole)
        {
            Vector3 forward = Vector3.Cross(pole, -along);
            return forward.sqrMagnitude > 1e-8f ? Quaternion.LookRotation(forward, -along) : Quaternion.FromToRotation(Vector3.down, along);
        }

        /// <summary>The same pose for a goofy rider, who is this figure turned round: front and rear change places.</summary>
        static FigurePose TurnedRound(in FigurePose p)
        {
            Vector3 V(Vector3 v) => new Vector3(v.x, v.y, -v.z);
            Quaternion Q(Quaternion q) => new Quaternion(-q.x, -q.y, q.z, q.w);
            FigurePose r = p;
            r.HipShift = -p.HipShift; r.HipTwist = -p.HipTwist; r.Twist = -p.Twist; r.Look = -p.Look; r.Tilt = -p.Tilt;
            r.FootFront = V(p.FootRear); r.FootRear = V(p.FootFront); r.HandFront = V(p.HandRear); r.HandRear = V(p.HandFront);
            r.TurnFront = Q(p.TurnRear); r.TurnRear = Q(p.TurnFront);
            return r;
        }

        void Put(int bone, Vector3 at, Quaternion turn) => bones[bone].SetLocalPositionAndRotation(at, turn);

        /// <summary>Lean turns the whole rider about the board. A goofy rider is also turned to face the other way.</summary>
        public void Apply(in FigurePose wanted, bool goofy, Vector3 at, Quaternion lean, float dt)
        {
            Root.SetLocalPositionAndRotation(at, goofy ? lean * Quaternion.Euler(0f, 180f, 0f) : lean);
            FigurePose p = goofy ? TurnedRound(wanted) : wanted;

            Quaternion hipTurn = Quaternion.Euler(p.Tilt * 0.35f, 0f, 0f) * Quaternion.Euler(0f, 0f, -p.Bend * 0.35f) * Quaternion.Euler(0f, -p.HipTwist, 0f);
            Quaternion spine = Quaternion.Euler(p.Tilt, 0f, 0f) * Quaternion.Euler(0f, 0f, -p.Bend) * Quaternion.Euler(0f, -p.Twist, 0f);
            Quaternion middle = Quaternion.Slerp(hipTurn, spine, 0.5f);
            var hip = new Vector3(p.HipBack, p.HipHeight, p.HipShift);

            Vector3 ankle0 = p.FootFront + p.TurnFront * Ankle, ankle1 = p.FootRear + p.TurnRear * Ankle;
            Vector3 socket0 = hipTurn * new Vector3(0f, -0.045f, 0.105f), socket1 = hipTurn * new Vector3(0f, -0.045f, -0.105f);
            if (!p.Loose)
                for (int i = 0; i < 3; i++)     // sink until both feet are within reach
                    hip.y -= Mathf.Max(0f, Mathf.Max((hip + socket0 - ankle0).magnitude, (hip + socket1 - ankle1).magnitude) - LegReach);

            Vector3 bellyAt = hip + hipTurn * new Vector3(0f, 0.08f, 0f), chestAt = bellyAt + middle * new Vector3(0f, 0.08f, 0f);
            Put(hips, hip, hipTurn);
            Put(belly, bellyAt, middle);
            Put(chest, chestAt, spine);
            Quaternion gaze = Quaternion.Euler(p.Tilt * 0.3f, -(p.Twist + Mathf.Clamp(p.Look - p.Twist, -72f, 72f)), 0f) * Quaternion.Euler(0f, 0f, -p.Nod);
            Quaternion throat = Quaternion.Slerp(spine, gaze, 0.45f);
            Vector3 neckAt = chestAt + spine * new Vector3(0f, 0.3f, 0f), headAt = neckAt + throat * new Vector3(0f, 0.075f, 0f);
            Put(neck, neckAt, throat);
            Put(head, headAt, gaze);
            SwayHair(headAt, gaze, dt);

            Limb(0, hip + socket0, ankle0, p.TurnFront, p.Splay);
            Limb(1, hip + socket1, ankle1, p.TurnRear, p.Splay);
            Reach(0, chestAt, spine, p.HandFront);
            Reach(1, chestAt, spine, p.HandRear);
            MoveCloth(hip, hipTurn, chestAt, spine, neckAt, throat, dt);
        }

        void Limb(int i, Vector3 from, Vector3 to, Quaternion foot, float splay)
        {
            float side = i == 0 ? 1f : -1f;
            Vector3 pole = foot * Vector3.right + new Vector3(0f, 0.25f, side * splay);
            Vector3 end = Bend(from, to, Thigh, Shin, pole, thigh[i], knee[i], shin[i], out Vector3 joint);
            Put(boot[i], end - foot * Ankle, foot);
            legFrom[i] = from; legTo[i] = joint;
            legFrom[i + 2] = joint; legTo[i + 2] = end;
        }

        void Reach(int i, Vector3 chestAt, Quaternion spine, Vector3 to)
        {
            float side = i == 0 ? 1f : -1f;
            Vector3 from = chestAt + spine * new Vector3(0f, 0.235f, side * 0.262f);
            Vector3 pole = spine * new Vector3(-0.75f, -0.55f, side * 0.35f);
            Vector3 wrist = to - (to - from).normalized * Palm;
            Vector3 end = Bend(from, wrist, UpperArm, Forearm, pole, upper[i], elbow[i], fore[i], out Vector3 _);
            // The palm goes on to the goal, so a grab closes on the board's edge.
            Vector3 along = to - end;
            Quaternion straight = bones[fore[i]].localRotation;
            Put(hand[i], end, along.sqrMagnitude > 1e-6f ? Quaternion.RotateTowards(straight, Aim(along.normalized, straight * Vector3.right), 55f) : straight);
        }

        /// <summary>Two bones and the joint between them, bending toward the pole.</summary>
        /// <returns>Where the end really is, which is short of the goal when that is out of reach.</returns>
        Vector3 Bend(Vector3 from, Vector3 to, float a, float b, Vector3 pole, int first, int joint, int second, out Vector3 middle)
        {
            Vector3 span = to - from, along = span.sqrMagnitude > 1e-6f ? span.normalized : Vector3.down;
            float distance = Mathf.Clamp(span.magnitude, 0.13f, (a + b) * 0.995f);
            float reach = (a * a - b * b + distance * distance) / (2f * distance), height = Mathf.Sqrt(Mathf.Max(0f, a * a - reach * reach));
            Vector3 side = Vector3.ProjectOnPlane(pole, along);
            side = side.sqrMagnitude > 1e-6f ? side.normalized : Vector3.right;
            middle = from + along * reach + side * height;
            Vector3 end = from + along * distance;
            Quaternion top = Aim((middle - from).normalized, side), low = Aim((end - middle).normalized, side);
            Put(first, from, top);
            Put(joint, middle, Quaternion.Slerp(top, low, 0.5f));
            Put(second, middle, low);
            return end;
        }

        void SwayHair(Vector3 headAt, Quaternion gaze, float dt)
        {
            float climb = settled ? Mathf.Clamp((headAt.y + Root.position.y - hairHeight) / Mathf.Max(dt, 1e-3f), -9f, 9f) : 0f;
            hairHeight = headAt.y + Root.position.y;
            var goal = new Vector2(Mathf.Clamp(-climb * 3.5f, -20f, 20f), 0f);
            for (float left = Mathf.Min(dt, 0.1f); left > 0f; left -= 0.0125f)
            {
                float step = Mathf.Min(left, 0.0125f);
                hairSpeed += ((goal - hairLean) * 220f - hairSpeed * 13f) * step;
                hairLean += hairSpeed * step;
            }
            Put(mop, headAt + gaze * new Vector3(-0.03f, 0.22f, 0f), gaze * Quaternion.Euler(0f, 0f, -hairLean.x));
        }

        public void ResetCloth() => settled = false;

        /// <summary>The figure's origin is about to jump to another place in the body; the cloth stays where it is.</summary>
        public void MoveOrigin(Vector3 to)
        {
            Vector3 jump = Root.parent.TransformPoint(to) - Root.position;
            lastRoot += jump;
            hairHeight += jump.y;
            for (int i = 0; i < strands.Length; i++) strands[i].Shift(-jump);
        }

        void MoveCloth(Vector3 hip, Quaternion hipTurn, Vector3 chestAt, Quaternion spine, Vector3 neckAt, Quaternion throat, float dt)
        {
            // Everything here is measured from Root, in world directions.
            Quaternion world = Root.rotation;
            Quaternion hipsNow = world * hipTurn;
            for (int i = 0; i < CoatStrands; i++) anchors[i] = world * (hip + hipTurn * CoatPoint(i / (CoatStrands - 1f), 0f, 0f));
            anchors[CoatStrands] = world * (neckAt + throat * new Vector3(-0.17f, 0.0f, -0.07f));
            anchors[CoatStrands + 1] = world * (neckAt + throat * new Vector3(-0.17f, 0.01f, 0.02f));
            anchors[CoatStrands + 2] = world * (hip + hipTurn * new Vector3(-0.11f, 0.05f, -0.215f));

            Vector3 here = Root.position;
            if (!settled || (here - lastRoot).sqrMagnitude > 25f)
            {
                settled = true;
                lastRoot = here;
                hairLean = hairSpeed = Vector2.zero;
                for (int i = 0; i < strands.Length; i++) strands[i].Rest(anchors[i], i < CoatStrands ? hipsNow * coatRest[i, 2].normalized : Vector3.down);
            }
            Vector3 travel = Vector3.ClampMagnitude((here - lastRoot) / dt, 45f);
            lastRoot = here;

            int steps = Mathf.Clamp(Mathf.CeilToInt(dt / 0.0125f), 1, 8);
            float step = dt / steps, time = Time.time;
            Vector3 low = world * (hip + hipTurn * new Vector3(0f, -0.1f, 0f)), high = world * (chestAt + spine * new Vector3(0f, 0.2f, 0f));
            Vector3 up = Root.parent.up, floor = Root.parent.position - here + up * 0.2f, behind = world * spine * Vector3.left, spineDown = world * spine * Vector3.down, aside = hipsNow * new Vector3(-0.5f, 0f, -0.866f);
            for (int i = 0; i < 2; i++)
            {
                tuck[i] = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.6f, 0f, (legTo[i].y - legFrom[i].y) / Thigh));
                Vector3 way = Quaternion.Inverse(hipTurn) * (legTo[i] - legFrom[i]);
                way.y = 0f;
                thighWay[i] = way.normalized;
                // A level thigh would stand higher than the coat's waist, so it slims a little under the cloth.
                float slim = 1f - 0.3f * tuck[i];
                bones[thigh[i]].localScale = new Vector3(slim, 1f, slim);
            }
            for (int n = 1; n <= steps; n++)
            {
                float share = n / (float)steps;
                for (int i = 0; i < CoatStrands; i++)
                {
                    // A raised knee throws its side of the coat open: outward and back, clear of the thigh.
                    float around = i / (CoatStrands - 1f), ahead = Mathf.Abs(around - 0.5f) * 2f;
                    int leg = around < 0.5f ? 0 : 1;
                    float over = Mathf.Max(0f, Vector3.Dot(radials[i], thighWay[leg])), lift = tuck[leg] * Mathf.Max(ahead * ahead, over * over);
                    for (int k = 1; k <= 2; k++)
                    {
                        Vector3 home = coatRest[i, k];
                        if (lift > 0.01f)
                            home = Vector3.Slerp(home, new Vector3(-0.55f, -0.45f, around < 0.5f ? 0.7f : -0.7f).normalized * (0.27f * k), 0.85f * lift);
                        strands[i].Pull(k, anchors[i] + hipsNow * home, Mathf.Lerp(24f, 260f, lift), step);
                    }
                }
                for (int i = 0; i < strands.Length; i++) strands[i].Predict(anchors[i], share, step, time - dt * (1f - share), travel);
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int i = 0; i < CoatStrands; i++)
                    {
                        for (int k = 0; k < 4; k++) strands[i].PushOut(world * legFrom[k], world * legTo[k], k < 2 ? 0.205f : 0.18f, hipsNow * radials[i]);
                        strands[i].StayAhead(anchors[i] - hipsNow * radials[i] * 0.03f, hipsNow * radials[i]);
                        strands[i].StayAhead(floor, up);
                    }
                    KeepTogether();
                    for (int i = 0; i < CoatStrands; i++) strands[i].Hold();
                }
                Scarf.PushOut(low, high, 0.24f, behind);
                Stub.PushOut(low, high, 0.24f, behind);
                KeepLow(Scarf, up, spineDown, behind);
                KeepLow(Stub, up, spineDown, behind);
                // Rides on the outside of the coat.
                Debt.PushOut(world * legFrom[0], world * legTo[0], 0.29f, aside);
                Debt.PushOut(world * legFrom[1], world * legTo[1], 0.29f, aside);
                Debt.Hold();
                for (int i = 0; i < strands.Length; i++) strands[i].Settle(step, travel);
            }
            for (int i = 0; i < strands.Length; i++) strands[i].EndFrame(anchors[i]);

            for (int i = 0; i < CoatStrands; i++)
            {
                Vector3 pole = hipsNow * radials[i];
                Hang(coat[i, 0], strands[i], 0, pole, here);
                Hang(coat[i, 1], strands[i], 1, pole, here);
            }
            Vector3 back = world * spine * Vector3.left;
            for (int i = 0; i < ScarfLinks; i++) Hang(scarf[i], Scarf, i, back, here);
            for (int i = 0; i < StubLinks; i++) Hang(stub[i], Stub, i, back, here);
            Hang(chain, Debt, 0, hipsNow * Vector3.right, here);
            Hang(debt, Debt, 1, hipsNow * Vector3.right, here);
        }

        /// <summary>A scarf end hangs or streams behind the shoulders. It never rises past them or comes round in front of the face.</summary>
        static void KeepLow(ClothStrand s, Vector3 up, Vector3 spineDown, Vector3 behind)
        {
            Vector3 top = s.Points[0];
            bool upright = Vector3.Dot(spineDown, up) < -0.2f;
            for (int pass = 0; pass < 3; pass++)
            {
                s.Hold();
                s.StayAhead(top + behind * 0.03f, behind);
                s.StayAhead(top + spineDown * 0.03f, spineDown);
                if (upright) s.StayAhead(top - up * 0.03f, -up);
            }
        }

        /// <summary>Neighbouring coat panels are sewn together: they neither cross nor drift apart.</summary>
        void KeepTogether()
        {
            for (int k = 1; k <= 2; k++)
                for (int i = 1; i < CoatStrands; i++)
                {
                    Vector3[] a = strands[i - 1].Points, b = strands[i].Points;
                    Vector3 span = b[k] - a[k];
                    float far = span.magnitude, held = Mathf.Clamp(far, neighbour * 0.65f, neighbour * 1.25f);
                    if (far < 1e-4f || Mathf.Approximately(far, held)) continue;
                    Vector3 fix = span * ((far - held) / far * 0.5f);
                    a[k] += fix;
                    b[k] -= fix;
                }
        }

        void Hang(int bone, ClothStrand strand, int link, Vector3 pole, Vector3 origin)
        {
            Vector3 along = strand.Points[link + 1] - strand.Points[link];
            bones[bone].SetPositionAndRotation(origin + strand.Points[link], Aim(along.normalized, pole));
        }
    }
}
