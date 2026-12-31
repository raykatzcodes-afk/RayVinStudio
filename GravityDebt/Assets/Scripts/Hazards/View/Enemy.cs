using UnityEngine;

namespace GravityDebt.Hazards
{
    /// <summary>One collector in the scene: its brain, its pass tracker and its looks.</summary>
    public sealed class Enemy
    {
        const float SmoothReach = 2f;

        public readonly Brain Brain;
        public readonly PassTracker Pass = new PassTracker();
        public readonly Transform Root;
        public bool Dead { get; private set; }
        public Vector3 Previous;    // the rider's last position in our space

        readonly Transform[] models;
        readonly bool[] stretched;
        readonly Danger[] before;
        readonly Transform[] frames, fills;
        readonly Transform beacon;
        readonly EnemyModels look;
        readonly Vector3[] scales;
        readonly Vector3[] last;       // where each model was drawn, for landings, leans and stops
        readonly float[] rate;
        float lastTime = -1f, frame, impact, lean, nextDust;
        bool visible = true;

        public Enemy(EnemyPlacement placement, int depth, Transform parent, Material matte)
        {
            var spot = placement.Spot;
            Brain = HazardCatalog.Rule(placement.Kind).NewBrain(spot.HalfWidth, spot.Length, depth, placement.Seed);
            Root = new GameObject(placement.Kind.ToString()).transform;
            Root.SetParent(parent, false);
            Root.SetPositionAndRotation(spot.Position, spot.Rotation);

            look = new EnemyModels(Brain, Root, matte);
            int count = Brain.Dangers.Length;
            models = new Transform[count];
            scales = new Vector3[count];
            stretched = new bool[count];
            last = new Vector3[count];
            rate = new float[count];
            for (int i = 0; i < count; i++)
            {
                models[i] = look.Make(i);
                scales[i] = models[i].localScale;
                stretched[i] = Stretches(placement.Kind, i);
            }
            look.Scenery();
            before = (Danger[])Brain.Dangers.Clone();

            frames = new Transform[Brain.Markers.Length];
            fills = new Transform[frames.Length];
            for (int i = 0; i < frames.Length; i++)
            {
                bool round = Brain.Markers[i].Round;
                frames[i] = round
                    ? Sculpt.Make("Hazard mark ring", Root, matte, s => s.Hoop(Ink.Alarm, Vector3.zero, 1f, 0.05f, 12, true))
                    : Sculpt.Make("Hazard mark box", Root, matte, s => s
                        .Box(Ink.Alarm, new Vector3(-1f, 0f, 0f), new Vector3(0.08f, 0.05f, 2f))
                        .Box(Ink.Alarm, new Vector3(1f, 0f, 0f), new Vector3(0.08f, 0.05f, 2f))
                        .Box(Ink.Alarm, new Vector3(0f, 0f, 1f), new Vector3(2f, 0.05f, 0.08f))
                        .Box(Ink.Alarm, new Vector3(0f, 0f, -1f), new Vector3(2f, 0.05f, 0.08f)));
                fills[i] = round
                    ? Sculpt.Make("Hazard fill ring", Root, matte, s => s.Prism(Ink.Ember, 12, Vector3.zero, 1f, 1f, 0.03f))
                    : Sculpt.Make("Hazard fill box", Root, matte, s => s.Box(Ink.Ember, Vector3.zero, new Vector3(2f, 0.03f, 2f)));
            }
            beacon = Sculpt.Make("Hazard beacon", Root, matte, s => s
                .Lathe(Ink.Alarm, 4, new Vector3(0f, 0.45f, 0f), Vector3.one, default, 45f, new Vector2(0.08f, -0.3f), new Vector2(0.2f, 0.45f))
                .Gem(Ink.Alarm, 4, new Vector3(0f, -0.08f, 0f), new Vector3(0.14f, 0.14f, 0.14f)));
            Draw(1f, 0f);
        }

        static bool Stretches(EnemyKind kind, int index)
        {
            switch (kind)
            {
                case EnemyKind.TallyGate: case EnemyKind.Partition: case EnemyKind.RepoClamp: case EnemyKind.Compounder: return true;
                case EnemyKind.ChainWeight: return index == 1;
                default: return false;
            }
        }

        public void Show(bool on)
        {
            on &= !Dead;
            if (on == visible || Root == null) return;
            visible = on;
            Root.gameObject.SetActive(on);
        }

        public void Step(float dt, in Sense rider)
        {
            System.Array.Copy(Brain.Dangers, before, before.Length);
            Brain.Step(dt, rider);
        }

        public void Kill()
        {
            Dead = true;
            if (Root != null) Root.gameObject.SetActive(false);
        }

        /// <summary>Blend is how far the frame is between the last two physics steps.</summary>
        public void Draw(float blend, float time)
        {
            if (!visible || Dead) return;
            float warning = Brain.Warning;
            frame = lastTime >= 0f ? Mathf.Clamp(time - lastTime, 0f, 0.1f) : 0f;
            lastTime = time;
            impact = Mathf.MoveTowards(impact, 0f, frame * 4f);
            for (int i = 0; i < models.Length; i++) DrawDanger(i, blend, time, warning);

            for (int i = 0; i < frames.Length; i++)
            {
                var mark = Brain.Markers[i];
                bool on = mark.Level > 0f;
                Set(frames[i], on);
                Set(fills[i], on);
                if (!on) continue;
                float fill = Mathf.Max(0.05f, mark.Level);
                Vector3 at = mark.Centre + Vector3.up * 0.06f;
                frames[i].localPosition = at;
                frames[i].localScale = new Vector3(mark.HalfX, 1f, mark.HalfZ);
                fills[i].localPosition = at - Vector3.up * 0.02f;
                fills[i].localScale = new Vector3(mark.HalfX * fill, 1f, mark.HalfZ * fill);
            }

            Set(beacon, warning > 0f);
            if (warning > 0f)
            {
                var head = models[0].localPosition;
                float pop = 1.1f + 0.5f * Mathf.Abs(Mathf.Sin(time * 14f));
                beacon.localPosition = new Vector3(head.x, Mathf.Max(1.4f, head.y + 1.1f), head.z);
                beacon.localScale = Vector3.one * pop;
            }

            if (Brain.StunLeft > 0f) return;
            foreach (var part in look.Moving) part.Pose(time);
        }

        void DrawDanger(int i, float blend, float time, float warning)
        {
            var now = Brain.Dangers[i];
            var model = models[i];
            Set(model, now.Shown);
            if (!now.Shown) return;

            var then = before[i];
            bool smooth = then.Shown && (now.A - then.A).sqrMagnitude < SmoothReach * SmoothReach
                                     && (now.B - then.B).sqrMagnitude < SmoothReach * SmoothReach;
            Vector3 a = smooth ? Vector3.Lerp(then.A, now.A, blend) : now.A;
            Vector3 b = smooth ? Vector3.Lerp(then.B, now.B, blend) : now.B;

            if (now.RingRadius > 0f)
            {
                float r = then.Shown ? Mathf.Lerp(then.RingRadius, now.RingRadius, blend) : now.RingRadius;
                model.localPosition = a;
                model.localScale = new Vector3(r, 2.2f, r);
                return;
            }
            if (stretched[i])
            {
                Vector3 along = b - a;
                float length = along.magnitude;
                model.localPosition = (a + b) * 0.5f;
                if (length > 1e-3f)
                    model.localRotation = Quaternion.LookRotation(along, Mathf.Abs(along.y) > 0.9f * length ? Vector3.forward : Vector3.up);
                float pulse = Brain.Kind == EnemyKind.TallyGate ? 1f + 0.35f * Mathf.Sin(time * 40f) : 1f;
                // A capsule reaches one radius past each end, and so does the model.
                model.localScale = new Vector3(now.Radius * pulse, now.Radius * pulse, length + 2f * now.Radius);
                Grind(i, a, b, length, time);
                return;
            }

            float bounce = warning > 0f ? Mathf.Sin(time * 45f) * 0.05f * warning : 0f;
            bool crouches = i == 0 && Brain.Kind != EnemyKind.LeadWeight && Brain.Kind != EnemyKind.StampPress;
            float squash = crouches ? 0.42f * Mathf.Sin(Mathf.Min(1f, warning * 1.3f) * Mathf.PI * 0.5f) : 0f;
            float burst = Brain.Kind == EnemyKind.InterestMine ? now.Radius / 0.45f * (1f + 0.5f * warning) : 1f;
            model.localPosition = a + new Vector3(bounce, crouches && a.y < 1.2f ? -now.Radius * 0.6f * squash : 0f, 0f);
            Vector3 size = scales[i] * burst;
            if (i == 0) Land(a, now.Radius, time);
            // Heavy things flatten as they land, then spring back.
            float flat = i == 0 ? 0.3f * impact * Mathf.Cos((1f - impact) * 7f) : 0f, spread = 1f + 0.6f * squash + 0.5f * flat;
            model.localScale = new Vector3(size.x * spread, size.y * (1f - squash - flat), size.z * (spread - 0.2f * squash));

            Vector3 facing = now.Facing.sqrMagnitude > 1e-4f ? now.Facing : Vector3.back;
            bool rolls = Brain.Kind == EnemyKind.LeadWeight || (now.Shot && Brain.Kind == EnemyKind.TollCaster);
            var turn = Quaternion.LookRotation(facing);
            // Facing -z turns the model round, so a positive roll about its own x is forward.
            if (rolls) turn *= Quaternion.Euler(Mathf.Repeat(Mathf.Abs(now.Roll), 360f), 0f, 0f);
            else if (Brain.Kind == EnemyKind.InterestMine) turn *= Quaternion.Euler(0f, now.Roll, 0f);
            else turn *= Quaternion.Euler(0f, 0f, now.Roll);
            if (i == 0 && Brain.Kind == EnemyKind.LampBailiff) turn = Quaternion.Euler(0f, 0f, -lean) * turn;
            if (Brain.StunLeft > 0f) turn *= Quaternion.Euler(0f, 0f, 24f + 8f * Mathf.Sin(time * 9f));
            model.localRotation = turn;
        }

        /// <summary>Dust and a squash when a fast fall stops, dust behind a rolling weight, and the lean of a hovering collector.</summary>
        void Land(Vector3 at, float radius, float time)
        {
            if (frame <= 0f) { last[0] = at; return; }
            Vector3 speed = (at - last[0]) / frame;
            last[0] = at;
            if (speed.sqrMagnitude > 1600f) { rate[0] = 0f; return; }      // put back to its start
            lean = Mathf.Lerp(lean, Mathf.Clamp(speed.x * 7f, -24f, 24f), 1f - Mathf.Exp(-8f * frame));
            var sparks = Sparks.Current;
            bool heavy = Brain.Kind == EnemyKind.StampPress || Brain.Kind == EnemyKind.StompingSafe || Brain.Kind == EnemyKind.LedgerHound;
            if (heavy && rate[0] < -2.5f && speed.y > -0.5f)
            {
                impact = 1f;
                Vector3 ground = Root.TransformPoint(new Vector3(at.x, 0f, at.z));
                bool light = Brain.Kind == EnemyKind.LedgerHound;
                sparks?.Dust(ground, radius * 0.9f, light ? 10 : 26, light ? 2.5f : 6f);
                if (!light) sparks?.Burst(ground + Vector3.up * 0.2f, Ink.Gold, 12, 5f);
            }
            if (Brain.Kind == EnemyKind.LeadWeight && time > nextDust && new Vector2(speed.x, speed.z).sqrMagnitude > 4f)
            {
                nextDust = time + 0.07f;
                sparks?.Dust(Root.TransformPoint(new Vector3(at.x, 0f, at.z)), 0.3f, 2, 0.9f);
            }
            rate[0] = speed.y;
        }

        /// <summary>Sparks where jaws slam to a stop and where a spinning bar's tips scrape round.</summary>
        void Grind(int i, Vector3 a, Vector3 b, float length, float time)
        {
            if (frame <= 0f) { last[i].x = length; return; }
            float speed = (length - last[i].x) / frame;
            last[i].x = length;
            if (Brain.Kind == EnemyKind.RepoClamp && rate[i] > 3f && speed < 1f)
            {
                Vector3 tip = Root.TransformPoint(Mathf.Abs(a.x) < Mathf.Abs(b.x) ? a : b);
                Sparks.Current?.Burst(tip, Ink.Gold, 14, 5f);
                Sparks.Current?.Dust(Root.TransformPoint(new Vector3(0f, 0f, a.z)), 0.4f, 8, 3f);
            }
            if (Brain.Kind == EnemyKind.Compounder && i == 0 && Brain.StunLeft <= 0f && time > nextDust)
            {
                nextDust = time + 0.06f;
                Sparks.Current?.Burst(Root.TransformPoint(Random.value < 0.5f ? a : b), Ink.Ember, 1, 1.6f);
            }
            rate[i] = speed;
        }

        static void Set(Transform t, bool on) { if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); }
    }
}
