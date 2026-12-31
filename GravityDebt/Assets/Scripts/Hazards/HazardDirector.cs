using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Hazards
{
    /// <summary>
    /// Fills a level's spots with collectors and boosters and runs those near the rider. Contact is worked out from the
    /// rider's path rather than with trigger colliders, so nothing is missed at speed.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HazardDirector : MonoBehaviour
    {
        const float SimulateRange = 60f, EnemyViewRange = 130f, BoosterViewRange = 190f;
        const float LevelReach = 8f, SubStep = 0.25f, StunTime = 3f, RicochetSpeed = 7f;
        const int MaxSubSteps = 6;

        readonly List<Enemy> enemies = new List<Enemy>();
        readonly List<Booster> boosters = new List<Booster>();
        readonly SpawnGuard guard = new SpawnGuard();
        Transform root;
        Sparks sparks;
        IRider rider;
        OldTownCollector collector;
        int generation;     // rises on every Clear, so an event that rebuilds the level ends the running loop

        public int EnemyCount => enemies.Count;
        public int BoosterCount => boosters.Count;
        public bool CollectorDefeated => collector != null && collector.Defeated;
        public bool CollectorWarning => collector != null && collector.Warning;

        public static HazardDirector Create() => new GameObject("Hazards").AddComponent<HazardDirector>();

        void OnEnable() => GameEvents.SlamLanded += OnSlam;
        void OnDisable() => GameEvents.SlamLanded -= OnSlam;
        void OnDestroy() => Clear();

        public void Populate(LevelInfo level, int seed, int depth, BoardTier tier, IRider rider, Transform parent)
        {
            Clear();
            if (level == null) return;
            this.rider = rider;
            root = new GameObject("Hazards").transform;
            root.SetParent(parent, false);
            root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            sparks = new Sparks(root);

            var matte = HazardArt.MatteFor(HazardArt.Tint(level.RideKind, level.BiomeId));
            var plan = HazardPlanner.Make(level, seed, depth, tier);
            foreach (var placement in plan.Enemies) enemies.Add(new Enemy(placement, depth, root, matte));
            foreach (var placement in plan.Boosters) boosters.Add(new Booster(placement, root, matte));
            if (depth == 2 && level.BiomeId == "old-town-heights") collector = new OldTownCollector(root, rider, level.SpawnPosition);
        }

        public void Clear()
        {
            generation++;
            enemies.Clear();
            boosters.Clear();
            guard.Restart();
            rider = null;
            sparks = null;
            collector = null;
            if (root != null)
            {
                root.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(root.gameObject);
                else DestroyImmediate(root.gameObject);
            }
            root = null;
        }

        /// <summary>False once the level, or the rider, has been destroyed under us.</summary>
        bool Ready()
        {
            if (root == null)
            {
                if (enemies.Count + boosters.Count > 0) Clear();
                return false;
            }
            return rider != null && !(rider is Object o && o == null);
        }

        void FixedUpdate()
        {
            if (!Ready()) return;
            float dt = Time.fixedDeltaTime;
            Vector3 feet = rider.Transform.position, velocity = rider.Velocity;
            guard.Step(feet, velocity, rider.State, dt);
            int started = generation;

            for (int i = 0; i < boosters.Count; i++)
            {
                StepBooster(boosters[i], feet, dt);
                if (generation != started) return;
            }
            for (int i = 0; i < enemies.Count; i++)
            {
                StepEnemy(enemies[i], feet, velocity, dt);
                if (generation != started) return;
            }
            collector?.Step(dt);
        }

        void Update()
        {
            if (root == null) return;
            float blend = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
            foreach (var enemy in enemies) enemy.Draw(blend, Time.time);
            foreach (var booster in boosters) booster.Draw(Time.time);
        }

        // ---- Boosters ------------------------------------------------------------------------------------------------

        void StepBooster(Booster booster, Vector3 feet, float dt)
        {
            float away = (booster.Root.position - feet).sqrMagnitude;
            booster.Show(away < BoosterViewRange * BoosterViewRange);
            Vector3 local = booster.Root.InverseTransformPoint(feet);
            if (away > SimulateRange * SimulateRange || guard.Teleported) { booster.Previous = local; return; }
            if (!booster.Step(dt, local, rider, rider.State != RiderState.Bailed, out var at)) return;
            var ink = booster.Kind == BoosterKind.Updraft ? Ink.Sky : booster.Kind == BoosterKind.Slingshot ? Ink.Gold : Ink.Mint;
            sparks.Burst(at + Vector3.up, ink, 36, 6f, rider.Velocity * 0.5f);
            GameEvents.RaiseBoosterUsed(at);
        }

        // ---- Enemies -------------------------------------------------------------------------------------------------

        void StepEnemy(Enemy enemy, Vector3 feet, Vector3 velocity, float dt)
        {
            if (enemy.Dead) return;
            float away = (enemy.Root.position - feet).sqrMagnitude;
            enemy.Show(away < EnemyViewRange * EnemyViewRange);
            if (away > SimulateRange * SimulateRange) { enemy.Pass.Reset(); return; }

            Vector3 now = enemy.Root.InverseTransformPoint(feet), before = guard.Teleported ? now : enemy.Previous;
            enemy.Previous = now;
            bool bailed = rider.State == RiderState.Bailed;
            enemy.Step(dt, new Sense
            {
                Present = !bailed && !guard.Active && Mathf.Abs(now.y) < LevelReach,
                Position = now,
                Velocity = enemy.Root.InverseTransformDirection(velocity)
            });
            if (bailed || guard.Active) { enemy.Pass.Reset(); return; }
            if (TryRicochet(enemy, before, now, velocity)) return;

            float nearest = Nearest(enemy.Brain, before, now, out int index);
            switch (enemy.Pass.Step(nearest, velocity.magnitude, dt))
            {
                case PassResult.Hit: Hit(enemy, index, now, velocity); break;
                case PassResult.NearMiss: GameEvents.RaiseNearMiss(feet, enemy.Pass.Closeness); break;
            }
        }

        static float Nearest(Brain brain, Vector3 from, Vector3 to, out int index)
        {
            float best = float.MaxValue;
            index = -1;
            int steps = Mathf.Clamp(Mathf.CeilToInt((to - from).magnitude / SubStep), 1, MaxSubSteps);
            for (int i = 0; i < brain.Dangers.Length; i++)
            {
                if (!brain.Dangers[i].Live) continue;
                for (int s = 1; s <= steps; s++)
                {
                    float d = HazardMath.Distance(Vector3.Lerp(from, to, s / (float)steps), brain.Dangers[i]);
                    if (d < best) { best = d; index = i; }
                }
            }
            return best;
        }

        void Hit(Enemy enemy, int index, Vector3 local, Vector3 velocity)
        {
            var danger = enemy.Brain.Dangers[index];
            // Mostly back along the track, so a hit cannot push the rider off its side.
            Vector3 flat = Vector3.ProjectOnPlane(velocity, Vector3.up);
            Vector3 back = flat.sqrMagnitude > 0.25f ? -flat.normalized : -enemy.Root.forward;
            Vector3 aside = enemy.Root.right * (local.x > 0f ? -1f : 1f);
            Vector3 at = enemy.Root.TransformPoint(local) + Vector3.up * 0.8f;
            if (danger.Shot) enemy.Brain.Spend(index);
            sparks.Burst(at, Ink.Ember, 24, 5f);
            rider.TakeHit(back * 3.5f + aside + Vector3.up * 2.5f);     // last: it may end the run and clear us
        }

        bool TryRicochet(Enemy enemy, Vector3 before, Vector3 now, Vector3 velocity)
        {
            bool inAir = rider.State == RiderState.Airborne || rider.State == RiderState.Gliding;
            if (!inAir || velocity.y > -1f || rider.Stats == null || !rider.Stats.Has(Ability.Ricochet)) return false;
            var dangers = enemy.Brain.Dangers;
            for (int i = 0; i < dangers.Length; i++)
            {
                if (!dangers[i].Shown || !(dangers[i].Body || dangers[i].Shot)) continue;
                bool above = Mathf.Max(before.y, now.y) >= dangers[i].Middle.y - 0.15f;
                if (!above || Mathf.Min(HazardMath.Distance(before, dangers[i]), HazardMath.Distance(now, dangers[i])) > 0.15f) continue;
                Destroy(enemy, i, true);
                return true;
            }
            return false;
        }

        void Destroy(Enemy enemy, int index, bool bounce)
        {
            var danger = enemy.Brain.Dangers[index];
            Vector3 at = enemy.Root.TransformPoint(danger.Middle);
            if (danger.Shot) { enemy.Brain.Spend(index); enemy.Pass.Reset(); }
            else enemy.Kill();
            sparks.Burst(at, Ink.Gold, 40, 8f);
            if (bounce) rider.Launch(Vector3.up, RicochetSpeed);
            GameEvents.RaiseEnemyDestroyed(at);
        }

        void OnSlam(Vector3 centre, float radius)
        {
            if (!Ready()) return;
            int started = generation;
            foreach (var enemy in enemies.ToArray())
            {
                if (enemy.Dead) continue;
                Vector3 local = enemy.Root.InverseTransformPoint(centre);
                var dangers = enemy.Brain.Dangers;
                bool reached = false;
                for (int i = 0; i < dangers.Length && !enemy.Dead; i++)
                {
                    if (!dangers[i].Shown || HazardMath.Distance(local, dangers[i]) > radius) continue;
                    if (dangers[i].Shot || (enemy.Brain.Small && dangers[i].Body)) Destroy(enemy, i, false);
                    else reached = true;
                    if (generation != started) return;
                }
                if (!reached || enemy.Dead) continue;
                enemy.Brain.Stun(StunTime);
                enemy.Pass.Reset();
            }
        }
    }
}
