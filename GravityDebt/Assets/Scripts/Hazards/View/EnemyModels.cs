using System.Collections.Generic;
using UnityEngine;

namespace GravityDebt.Hazards
{
    /// <summary>
    /// The collectors' looks. A solid model faces +z and is drawn at its danger's real size. Long ones lie along z, one
    /// metre long and one metre in radius, and are stretched to fit.
    /// </summary>
    public sealed class EnemyModels
    {
        public readonly List<MovingPart> Moving = new List<MovingPart>();
        readonly Material matte;
        readonly Transform root;
        readonly Brain brain;

        public EnemyModels(Brain brain, Transform root, Material matte) { this.brain = brain; this.root = root; this.matte = matte; }

        public Transform Make(int index)
        {
            switch (brain.Kind)
            {
                case EnemyKind.LampBailiff: return Bailiff();
                case EnemyKind.LeadWeight: return RollingWeight();
                case EnemyKind.StampPress: return Stamp(brain.Dangers[index].Radius);
                case EnemyKind.TallyGate: return Beam();
                case EnemyKind.InterestMine: return Mine();
                case EnemyKind.LedgerHound: return Hound();
                case EnemyKind.ChainWeight: return index == 0 ? HangingWeight() : Chain();
                case EnemyKind.Partition: return Panel();
                case EnemyKind.PaperKite: return Kite();
                case EnemyKind.NoticeBox: return index == 0 ? PostBox() : Notice();
                case EnemyKind.StompingSafe: return index == 0 ? Safe() : Wave();
                case EnemyKind.RepoClamp: return Jaw();
                case EnemyKind.Compounder: return Spinner();
                default: return index == 0 ? Caster() : Slug();
            }
        }

        Transform Part(string key, Transform parent, System.Action<Sculpt> shape) => Sculpt.Make("Hazard " + key, parent, matte, shape);

        void Move(Transform part, Vector3 at, Vector3 axis, float speed, float sweep = 0f, float phase = 0f)
        {
            part.localPosition = at;
            Moving.Add(new MovingPart { Part = part, Axis = axis, Speed = speed, Sweep = sweep, Phase = phase, Rest = part.localRotation });
        }

        Transform Bailiff()
        {
            var body = Part("bailiff", root, s => s
                .Prism(Ink.Ember, 6, new Vector3(0f, -0.02f, 0f), 0.3f, 0.36f, 0.42f)
                .Prism(Ink.Iron, 6, new Vector3(0f, 0.27f, 0f), 0.52f, 0.2f, 0.2f)
                .Prism(Ink.Iron, 6, new Vector3(0f, -0.3f, 0f), 0.2f, 0.42f, 0.16f)
                .Box(Ink.Brass, new Vector3(0f, -0.08f, 0.34f), new Vector3(0.36f, 0.09f, 0.1f))
                .Box(Ink.Soot, new Vector3(0f, 0.12f, 0.31f), new Vector3(0.54f, 0.2f, 0.1f))
                .Box(Ink.Alarm, new Vector3(-0.13f, 0.1f, 0.38f), new Vector3(0.13f, 0.1f, 0.08f), new Vector3(0f, 0f, -20f))
                .Box(Ink.Alarm, new Vector3(0.13f, 0.1f, 0.38f), new Vector3(0.13f, 0.1f, 0.08f), new Vector3(0f, 0f, 20f))
                .Prism(Ink.Brass, 5, new Vector3(0f, 0.48f, 0f), 0.06f, 0.06f, 0.3f)
                .Gem(Ink.Iron, 5, new Vector3(0f, -0.5f, 0f), new Vector3(0.12f, 0.2f, 0.12f)));
            var rotor = Part("rotor", body, s => s
                .Box(Ink.Brass, new Vector3(0.38f, 0f, 0f), new Vector3(0.7f, 0.05f, 0.2f), new Vector3(18f, 0f, 0f))
                .Box(Ink.Brass, new Vector3(-0.38f, 0f, 0f), new Vector3(0.7f, 0.05f, 0.2f), new Vector3(-18f, 0f, 0f)));
            Move(rotor, new Vector3(0f, 0.62f, 0f), Vector3.up, 900f);
            for (int side = -1; side <= 1; side += 2)
            {
                var hand = Part("bailiff hand", body, s => s
                    .Prism(Ink.Iron, 5, new Vector3(0f, -0.15f, 0f), 0.06f, 0.05f, 0.3f)
                    .Box(Ink.Brass, new Vector3(0f, -0.38f, 0.06f), new Vector3(0.24f, 0.2f, 0.26f), default, 0.75f));
                Move(hand, new Vector3(side * 0.44f, 0.05f, 0.1f), Vector3.right, 4f, 28f, side);
            }
            return body;
        }

        Transform RollingWeight()
        {
            // Rolls about x, so the drum lies on its side.
            return Part("weight", root, s => s
                .Prism(Ink.Lead, 8, Vector3.zero, 0.6f, 0.6f, 0.85f, new Vector3(0f, 0f, 90f))
                .Prism(Ink.Iron, 8, new Vector3(0.45f, 0f, 0f), 0.48f, 0.4f, 0.12f, new Vector3(0f, 0f, -90f))
                .Prism(Ink.Iron, 8, new Vector3(-0.45f, 0f, 0f), 0.48f, 0.4f, 0.12f, new Vector3(0f, 0f, 90f))
                .Box(Ink.Alarm, new Vector3(0f, 0.56f, 0f), new Vector3(0.5f, 0.1f, 0.16f))
                .Box(Ink.Alarm, new Vector3(0f, -0.56f, 0f), new Vector3(0.5f, 0.1f, 0.16f))
                .Box(Ink.Brass, new Vector3(0f, 0f, 0.56f), new Vector3(0.7f, 0.18f, 0.1f))
                .Box(Ink.Brass, new Vector3(0f, 0f, -0.56f), new Vector3(0.7f, 0.18f, 0.1f)));
        }

        Transform Stamp(float r)
        {
            var body = Part("stamp", root, s => s
                .Prism(Ink.Alarm, 8, new Vector3(0f, -0.72f, 0f), 0.86f, 0.9f, 0.14f)
                .Prism(Ink.Brass, 8, new Vector3(0f, -0.5f, 0f), 0.95f, 0.9f, 0.32f)
                .Prism(Ink.Timber, 6, new Vector3(0f, 0.1f, 0f), 0.6f, 0.28f, 0.9f)
                .Prism(Ink.Iron, 8, new Vector3(0f, -0.28f, 0f), 0.72f, 0.66f, 0.16f)
                .Prism(Ink.Brass, 6, new Vector3(0f, 0.52f, 0f), 0.38f, 0.38f, 0.14f)
                .Lump(Ink.Timber, 6, new Vector3(0f, 0.85f, 0f), new Vector3(0.42f, 0.38f, 0.42f))
                .Prism(Ink.Iron, 5, new Vector3(0f, 2.6f, 0f), 0.13f, 0.13f, 3f));
            body.localScale = Vector3.one * r;
            return body;
        }

        Transform Beam() => Part("beam", root, s => s
            .Prism(Ink.Alarm, 5, Vector3.zero, 1f, 1f, 1f, new Vector3(90f, 0f, 0f)));

        Transform Mine() => Part("mine", root, s =>
        {
            s.Lump(Ink.Soot, 7, Vector3.zero, new Vector3(0.36f, 0.3f, 0.36f));
            s.Prism(Ink.Brass, 7, Vector3.zero, 0.4f, 0.4f, 0.1f);
            s.Gem(Ink.Alarm, 5, new Vector3(0f, 0.32f, 0f), new Vector3(0.14f, 0.2f, 0.14f));
            for (int i = 0; i < 5; i++)
            {
                var turn = Quaternion.Euler(0f, i * 72f, 0f);
                s.Prism(Ink.Lead, 4, turn * new Vector3(0f, 0.08f, 0.42f), 0.08f, 0.01f, 0.24f, new Vector3(80f, i * 72f, 0f));
            }
        });

        Transform Hound()
        {
            var body = Part("hound", root, s => s
                // Two stacked account books for a body, a clasp for a jaw.
                .Box(Ink.Leather, new Vector3(0f, 0.14f, -0.1f), new Vector3(0.52f, 0.12f, 0.95f))
                .Box(Ink.Parchment, new Vector3(0f, 0.03f, -0.1f), new Vector3(0.46f, 0.12f, 0.88f))
                .Box(Ink.Leather, new Vector3(0f, -0.08f, -0.1f), new Vector3(0.52f, 0.1f, 0.95f))
                .Box(Ink.Brass, new Vector3(0f, 0.05f, 0.1f), new Vector3(0.56f, 0.34f, 0.1f))
                .Box(Ink.Leather, new Vector3(0f, 0.42f, 0.52f), new Vector3(0.42f, 0.16f, 0.56f), new Vector3(-10f, 0f, 0f), 0.85f)
                .Box(Ink.Parchment, new Vector3(0f, 0.3f, 0.54f), new Vector3(0.34f, 0.1f, 0.5f), new Vector3(4f, 0f, 0f))
                .Box(Ink.Leather, new Vector3(0f, 0.2f, 0.5f), new Vector3(0.4f, 0.1f, 0.52f), new Vector3(16f, 0f, 0f))
                .Box(Ink.Soot, new Vector3(0f, 0.5f, 0.68f), new Vector3(0.44f, 0.16f, 0.18f))
                .Box(Ink.Gold, new Vector3(-0.12f, 0.51f, 0.75f), new Vector3(0.14f, 0.09f, 0.1f), new Vector3(0f, 0f, -18f))
                .Box(Ink.Gold, new Vector3(0.12f, 0.51f, 0.75f), new Vector3(0.14f, 0.09f, 0.1f), new Vector3(0f, 0f, 18f))
                .Prism(Ink.Parchment, 4, new Vector3(-0.13f, 0.27f, 0.79f), 0.045f, 0f, 0.16f)
                .Prism(Ink.Parchment, 4, new Vector3(0.13f, 0.27f, 0.79f), 0.045f, 0f, 0.16f)
                .Prism(Ink.Cloth, 4, new Vector3(-0.16f, 0.62f, 0.32f), 0.1f, 0f, 0.28f, new Vector3(-20f, 0f, 14f))
                .Prism(Ink.Cloth, 4, new Vector3(0.16f, 0.62f, 0.32f), 0.1f, 0f, 0.28f, new Vector3(-20f, 0f, -14f)));
            for (int i = 0; i < 4; i++)
            {
                float side = (i & 1) == 0 ? -1f : 1f;
                bool front = i < 2;
                var leg = Part("hound leg", body, s => s
                    .Prism(Ink.Leather, 5, new Vector3(0f, -0.14f, 0f), 0.06f, 0.11f, 0.3f)
                    .Box(Ink.Brass, new Vector3(0f, -0.29f, 0.05f), new Vector3(0.18f, 0.1f, 0.26f)));
                Move(leg, new Vector3(side * 0.24f, -0.1f, front ? 0.22f : -0.42f), Vector3.right, 11f, 30f, front == side > 0f ? 0f : Mathf.PI);
            }
            var tail = Part("hound tail", body, s => s
                .Box(Ink.Alarm, new Vector3(0f, 0.12f, -0.22f), new Vector3(0.1f, 0.03f, 0.5f), new Vector3(35f, 0f, 0f)));
            Move(tail, new Vector3(0f, 0.15f, -0.55f), Vector3.up, 9f, 35f);
            return body;
        }

        Transform HangingWeight() => Part("hanging weight", root, s => s
            .Prism(Ink.Lead, 6, new Vector3(0f, -0.05f, 0f), 0.56f, 0.34f, 0.75f)
            .Prism(Ink.Alarm, 6, new Vector3(0f, -0.2f, 0f), 0.55f, 0.51f, 0.14f)
            .Hoop(Ink.Iron, new Vector3(0f, 0.42f, 0f), 0.14f, 0.05f, 6));

        Transform Chain() => Part("chain", root, s =>
        {
            for (int i = 0; i < 9; i++)
                s.Box(i % 2 == 0 ? Ink.Iron : Ink.Brass, new Vector3(0f, 0f, (i + 0.5f) / 9f - 0.5f),
                    new Vector3(i % 2 == 0 ? 2.2f : 0.9f, i % 2 == 0 ? 0.9f : 2.2f, 0.1f));
        });

        Transform Panel() => Part("panel", root, s =>
        {
            for (int i = 0; i < 4; i++)
                s.Box(Ink.Timber, new Vector3(0f, 0f, (i + 0.5f) / 4f - 0.5f), new Vector3(1.3f, 4.2f + (i % 2) * 0.5f, 0.235f));
            s.Box(Ink.Iron, new Vector3(0f, 1f, 0f), new Vector3(1.7f, 0.5f, 1f));
            s.Box(Ink.Iron, new Vector3(0f, -1.2f, 0f), new Vector3(1.7f, 0.5f, 1f));
            // Bright ends frame the doorway.
            s.Box(Ink.Alarm, new Vector3(0f, 0f, 0.5f), new Vector3(1.8f, 4.9f, 0.03f));
            s.Box(Ink.Alarm, new Vector3(0f, 0f, -0.5f), new Vector3(1.8f, 4.9f, 0.03f));
        });

        Transform Kite()
        {
            var body = Part("kite", root, s => s
                .Gem(Ink.Parchment, 4, Vector3.zero, new Vector3(1f, 0.1f, 0.75f))
                .Box(Ink.Timber, new Vector3(0f, 0.08f, 0f), new Vector3(0.07f, 0.07f, 1.5f))
                .Box(Ink.Timber, new Vector3(0f, 0.08f, 0f), new Vector3(1.9f, 0.07f, 0.07f))
                .Gem(Ink.Alarm, 5, new Vector3(-0.22f, -0.02f, 0.32f), new Vector3(0.14f, 0.14f, 0.1f))
                .Gem(Ink.Alarm, 5, new Vector3(0.22f, -0.02f, 0.32f), new Vector3(0.14f, 0.14f, 0.1f))
                .Prism(Ink.Brass, 4, new Vector3(0f, 0f, 0.85f), 0.12f, 0f, 0.4f, new Vector3(90f, 0f, 0f)));
            var tail = Part("kite tail", body, s =>
            {
                for (int i = 0; i < 4; i++)
                    s.Gem(i % 2 == 0 ? Ink.Leather : Ink.Cloth, 4, new Vector3(0f, 0f, -0.3f - i * 0.36f), new Vector3(0.2f - i * 0.03f, 0.05f, 0.16f));
            });
            Move(tail, new Vector3(0f, 0f, -0.6f), Vector3.up, 5f, 22f);
            return body;
        }

        Transform PostBox() => Part("post box", root, s => s
            .Prism(Ink.Timber, 5, new Vector3(0f, -0.62f, 0f), 0.16f, 0.12f, 0.7f)
            .Box(Ink.Cloth, new Vector3(0f, 0f, 0f), new Vector3(0.75f, 0.7f, 0.6f), default, 1.1f)
            .Prism(Ink.Iron, 5, new Vector3(0f, 0.44f, 0f), 0.62f, 0.3f, 0.24f)
            .Box(Ink.Ember, new Vector3(0f, 0.12f, 0.33f), new Vector3(0.55f, 0.12f, 0.08f))
            .Box(Ink.Parchment, new Vector3(0f, -0.14f, 0.33f), new Vector3(0.4f, 0.24f, 0.05f), new Vector3(0f, 0f, 6f)));

        Transform Notice() => Part("notice", root, s => s
            .Box(Ink.Parchment, Vector3.zero, new Vector3(0.56f, 0.66f, 0.06f), new Vector3(-12f, 0f, 4f))
            .Box(Ink.Alarm, new Vector3(0f, 0.14f, 0.04f), new Vector3(0.4f, 0.12f, 0.06f), new Vector3(-12f, 0f, 4f))
            .Prism(Ink.Alarm, 7, new Vector3(0.12f, -0.16f, 0.06f), 0.12f, 0.12f, 0.08f, new Vector3(78f, 0f, 0f))
            .Prism(Ink.Cloth, 4, new Vector3(-0.38f, 0.05f, -0.05f), 0.16f, 0f, 0.4f, new Vector3(0f, 0f, 70f))
            .Prism(Ink.Cloth, 4, new Vector3(0.38f, 0.05f, -0.05f), 0.16f, 0f, 0.4f, new Vector3(0f, 0f, -70f)));

        Transform Safe() => Part("safe", root, s => s
            .Box(Ink.Iron, new Vector3(0f, 0.08f, 0f), new Vector3(1.15f, 1.05f, 1f), default, 0.92f)
            .Box(Ink.Lead, new Vector3(0f, 0.08f, 0.5f), new Vector3(0.9f, 0.8f, 0.1f))
            .Prism(Ink.Brass, 6, new Vector3(0f, -0.05f, 0.58f), 0.18f, 0.14f, 0.14f, new Vector3(90f, 0f, 0f))
            .Box(Ink.Soot, new Vector3(0f, 0.31f, 0.53f), new Vector3(0.8f, 0.24f, 0.08f))
            .Box(Ink.Brass, new Vector3(0f, 0.6f, 0f), new Vector3(0.5f, 0.1f, 0.3f))
            .Box(Ink.Alarm, new Vector3(-0.24f, 0.32f, 0.56f), new Vector3(0.22f, 0.1f, 0.08f), new Vector3(0f, 0f, -18f))
            .Box(Ink.Alarm, new Vector3(0.24f, 0.32f, 0.56f), new Vector3(0.22f, 0.1f, 0.08f), new Vector3(0f, 0f, 18f))
            .Box(Ink.Leather, new Vector3(-0.32f, -0.57f, 0.1f), new Vector3(0.42f, 0.26f, 0.85f), default, 0.8f)
            .Box(Ink.Leather, new Vector3(0.32f, -0.57f, 0.1f), new Vector3(0.42f, 0.26f, 0.85f), default, 0.8f));

        Transform Wave() => Part("wave", root, s => s.Hoop(Ink.Ember, Vector3.zero, 1f, 0.09f, 14, true));

        Transform Jaw() => Part("jaw", root, s =>
        {
            s.Box(Ink.Iron, Vector3.zero, new Vector3(1.5f, 1.2f, 1f));
            s.Box(Ink.Brass, new Vector3(0f, 0.7f, 0f), new Vector3(1.1f, 0.3f, 1f));
            for (int i = 0; i < 6; i++)
                s.Box(Ink.Alarm, new Vector3(0f, i % 2 == 0 ? 0.2f : -0.2f, (i + 0.5f) / 6f - 0.5f), new Vector3(1.8f, 0.5f, 0.06f));
            s.Box(Ink.Alarm, new Vector3(0f, 0f, 0.48f), new Vector3(1.9f, 1.7f, 0.05f));
        });

        Transform Spinner() => Part("spinner", root, s => s
            .Prism(Ink.Iron, 6, Vector3.zero, 1.1f, 1.1f, 1f, new Vector3(90f, 0f, 0f))
            .Box(Ink.Alarm, new Vector3(0f, 0f, 0.42f), new Vector3(2.6f, 2.6f, 0.16f))
            .Box(Ink.Alarm, new Vector3(0f, 0f, -0.42f), new Vector3(2.6f, 2.6f, 0.16f))
            .Box(Ink.Brass, Vector3.zero, new Vector3(2.8f, 3.6f, 0.14f)));

        Transform Caster() => Part("caster", root, s => s
            .Box(Ink.Timber, new Vector3(0f, -0.5f, 0f), new Vector3(1f, 0.4f, 1f), default, 0.8f)
            .Prism(Ink.Brass, 7, new Vector3(0f, 0.02f, 0.1f), 0.5f, 0.38f, 1.1f, new Vector3(80f, 0f, 0f))
            .Prism(Ink.Soot, 7, new Vector3(0f, 0.12f, 0.66f), 0.28f, 0.28f, 0.06f, new Vector3(80f, 0f, 0f))
            .Prism(Ink.Alarm, 7, new Vector3(0f, 0.08f, 0.45f), 0.46f, 0.46f, 0.12f, new Vector3(80f, 0f, 0f))
            .Prism(Ink.Iron, 6, new Vector3(-0.52f, -0.35f, 0f), 0.34f, 0.34f, 0.16f, new Vector3(0f, 0f, 90f))
            .Prism(Ink.Iron, 6, new Vector3(0.52f, -0.35f, 0f), 0.34f, 0.34f, 0.16f, new Vector3(0f, 0f, 90f)));

        Transform Slug() => Part("slug", root, s => s
            .Lump(Ink.Lead, 7, Vector3.zero, new Vector3(0.35f, 0.35f, 0.35f))
            .Prism(Ink.Alarm, 7, Vector3.zero, 0.37f, 0.37f, 0.1f, new Vector3(0f, 0f, 90f)));

        /// <summary>Posts, rails and gantries that stay put. They stand at the edges and never touch the rider.</summary>
        public void Scenery()
        {
            float w = brain.HalfWidth;
            Vector3 at = brain.Dangers[0].Middle;
            switch (brain.Kind)
            {
                case EnemyKind.TallyGate:
                case EnemyKind.RepoClamp:
                    Post(-w - 0.3f, 1.7f, at.z);
                    Post(w + 0.3f, 1.7f, at.z);
                    break;
                case EnemyKind.StampPress:
                case EnemyKind.ChainWeight:
                    float high = brain.Kind == EnemyKind.StampPress ? 5.2f : 5.1f;
                    Post(-w - 0.3f, high, at.z);
                    Post(w + 0.3f, high, at.z);
                    Rail(w, high, at.z, 0.42f);
                    break;
                case EnemyKind.Compounder:
                case EnemyKind.Partition:
                    Rail(w, 0.02f, at.z, 0.12f);
                    break;
            }
        }

        void Post(float x, float height, float z)
        {
            var post = Part("post", root, s => s
                .Prism(Ink.Timber, 5, new Vector3(0f, 0.5f, 0f), 0.32f, 0.25f, 1f));
            post.localPosition = new Vector3(x, 0f, z);
            post.localScale = new Vector3(1f, height, 1f);
            var cap = Part("post cap", root, s => s
                .Prism(Ink.Iron, 5, Vector3.zero, 0.42f, 0.32f, 0.28f)
                .Gem(Ink.Ember, 5, new Vector3(0f, 0.28f, 0f), new Vector3(0.2f, 0.32f, 0.2f)));
            cap.localPosition = new Vector3(x, height, z);
        }

        void Rail(float w, float y, float z, float thick)
        {
            var rail = Part("rail", root, s => s.Box(Ink.Timber, Vector3.zero, Vector3.one));
            rail.localPosition = new Vector3(0f, y, z);
            rail.localScale = new Vector3(2f * w + 0.9f, thick, thick);
        }
    }
}
