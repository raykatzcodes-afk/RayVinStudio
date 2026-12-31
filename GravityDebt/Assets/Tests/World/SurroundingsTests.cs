using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using GravityDebt.Core;

namespace GravityDebt.World.Tests
{
    public class SurroundingsTests
    {
        static IEnumerable<(Biome biome, DistrictPlan plan, Land land, int seed)> Districts()
        {
            int seed = 40;
            foreach (var biome in BiomeCatalog.All)
            {
                seed++;
                var plan = LayoutPlanner.Plan(seed, 1 + seed % 8, (BoardTier)(seed % 4), biome.Style);
                yield return (biome, plan, new Land(plan, Kits.Of(biome).Form, Kits.Of(biome).Ponds, seed), seed);
            }
        }

        [Test]
        public void EveryBiomeHasAKitMadeOfKnownParts()
        {
            CollectionAssert.AreEquivalent(BiomeCatalog.All.Select(b => b.Id), Kits.Ids);
            var overs = new HashSet<string>(SceneParts.Overs);
            foreach (var biome in BiomeCatalog.All)
            {
                var kit = Kits.Of(biome);
                foreach (string name in kit.Edges.Concat(kit.Rows).Concat(kit.Trees).Concat(kit.Under).Concat(kit.Litter))
                    Assert.IsNotNull(SceneParts.Find(name), biome.Id + ": " + name);
                foreach (string name in kit.Overs) Assert.IsTrue(overs.Contains(name), biome.Id + ": " + name);
                Assert.IsNotEmpty(kit.Edges, biome.Id); Assert.IsNotEmpty(kit.Litter, biome.Id); Assert.IsNotEmpty(kit.Trees, biome.Id);
            }
        }

        [Test]
        public void SurroundingsKeepTheTrackClearAndStayInBudget()
        {
            var faults = new List<string>();
            foreach (var (biome, plan, land, seed) in Districts())
            {
                var high = Surroundings.Plan(biome, land, seed, 2);
                long total = high.Built.Concat(high.Grown).Concat(high.Strewn).Sum(p => (long)p.Triangles) + high.Overhead.Sum(o => (long)o.Shape.Triangles);
                if (total < 60000 || total > 560000) faults.Add(biome.Id + ": " + total + " triangles");

                // Anything over the ground people ride must be low litter or high above it.
                var decks = new Dictionary<(int, int), List<Vector3>>();
                foreach (var m in plan.Modules)
                {
                    if (m.IsHub) { for (float x = -m.HubHalf + 0.5f; x < m.HubHalf; x += 0.7f) for (float z = 0.5f; z < m.HubHalf * 2f; z += 0.7f) if (!m.Bowl) Note(m.ToDistrict(new Vector3(x, 0f, z))); continue; }
                    foreach (var strip in m.Strips)
                    {
                        if (strip.Section != SectionKind.Flat) continue;
                        for (float z = strip.Start + 0.3f; z < strip.End; z += 0.6f)
                            for (float x = -strip.Half.At(z) + 0.5f; x < strip.Half.At(z) - 0.4f; x += 0.6f)
                                if (strip.Covers(strip.Centre.At(z) + x, z)) Note(m.ToDistrict(new Vector3(strip.Centre.At(z) + x, m.SurfaceAt(strip.Centre.At(z) + x, z), z)));
                    }
                }
                void Note(Vector3 p)
                {
                    if (float.IsNaN(p.y)) return;
                    var key = (Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.z));
                    if (!decks.TryGetValue(key, out var list)) decks[key] = list = new List<Vector3>();
                    list.Add(p);
                }
                float Above(Vector3 p)
                {
                    if (!decks.TryGetValue((Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.z)), out var list)) return float.NaN;
                    float best = float.NaN, near = 0.2f;
                    foreach (var d in list)
                    {
                        float dx = d.x - p.x, dz = d.z - p.z, away = dx * dx + dz * dz, up = p.y - d.y;
                        if (away < near && up > 0f) { near = away; best = up; }
                    }
                    return best;
                }
                int inside = 0;
                var why = new Dictionary<string, int>();
                void Look(Vector3 p, string part) { float up = Above(p); if (up > 0.8f && up < 3.5f) { inside++; why.TryGetValue(part, out int n); why[part] = n + 1; } }
                for (int m = 0; m < plan.Modules.Count; m++)
                    foreach (var (patch, part) in new[] { (high.Built[m], "built"), (high.Grown[m], "grown"), (high.Strewn[m], "strewn") })
                        for (int i = 0; i < patch.Count; i++) Look(patch.PointAt(i), part + " " + plan.Modules[m].Kind);
                foreach (var (shape, at) in high.Overhead) foreach (var p in shape.Source.Points) Look(p, "over " + plan.Modules[at].Kind);
                if (inside > 0) faults.Add(biome.Id + ": " + inside + " points in the riders' way: " + string.Join(", ", why.Select(w => w.Key + " " + w.Value)));
            }
            Assert.IsEmpty(faults, string.Join("\n", faults));
        }

        [Test]
        public void SurroundingsRepeatAndThinOutAtLowQuality()
        {
            foreach (var (biome, plan, land, seed) in Districts().Take(6))
            {
                long Count(int quality)
                {
                    var s = Surroundings.Plan(biome, new Land(plan, Kits.Of(biome).Form, Kits.Of(biome).Ponds, seed), seed, quality);
                    return s.Built.Concat(s.Grown).Concat(s.Strewn).Sum(p => (long)p.Triangles);
                }
                long high = Count(2);
                Assert.AreEqual(high, Count(2), biome.Id);
                Assert.Less(Count(0), high * 0.75f, biome.Id);
            }
        }

        [Test]
        public void LandAndWaterStayUnderTheTrack()
        {
            var faults = new List<string>();
            foreach (var (biome, plan, land, _) in Districts())
            {
                int over = 0, all = 0; float worst = 0f;
                foreach (var m in plan.Modules)
                {
                    if (m.IsHub) continue;
                    for (float z = 1f; z < m.Length - 1f; z += 0.8f)
                        for (float u = -0.9f; u <= 0.9f; u += 0.3f)
                        {
                            var strip = m.Main;
                            float x = strip.Centre.At(z) + u * strip.Half.At(z);
                            if (strip.Section == SectionKind.Tube || !strip.Covers(x, z)) continue;
                            Vector3 p = m.ToDistrict(new Vector3(x, strip.Point(z, u).y, z));
                            float high = land.HeightAt(p.x, p.z) - p.y;
                            if (land.IsWet(p.x, p.z)) high = Mathf.Max(high, land.WaterAt(p.x, p.z) - p.y);
                            all++;
                            if (high > -0.01f) { over++; worst = Mathf.Max(worst, high); }
                        }
                }
                if (over > 0) faults.Add(biome.Id + ": " + over + " of " + all + " worst " + worst);
            }
            Assert.IsEmpty(faults, string.Join("\n", faults));
        }
    }
}
