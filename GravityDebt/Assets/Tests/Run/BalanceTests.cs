using System;
using System.Collections.Generic;
using System.Linq;
using GravityDebt.Core;
using GravityDebt.Run;
using NUnit.Framework;

namespace GravityDebt.Run.Tests
{
    /// <summary>A pretend competent player: one decent trick every 3 to 4 seconds, some variety, the odd bail.</summary>
    public class BalanceTests
    {
        static readonly string[] Names =
            { "Kickflip", "Heelflip", "Shove-it", "180 Ollie", "180 Kickflip", "50-50", "Boardslide", "Indy Grab" };
        static readonly int[] Scores = { 200, 200, 170, 150, 300, 220, 270, 230 };

        /// <summary>Share of each district's clock used before the goal was met; 1 where time ran out.</summary>
        public static List<float> Play(int seed)
        {
            var random = new Random(seed);
            var run = new RunLogic();
            run.StartRun(seed, BoardStats.Default());
            var shares = new List<float>();
            while (true)
            {
                float limit = run.State.TimeLeft, used = 0f;
                while (run.State.Score < run.State.ScoreGoal)
                {
                    float wait = 3f + (float)random.NextDouble();
                    if (random.Next(7) == 0) wait += 3f;    // looking for the next obstacle, which ends a combo
                    run.Tick(wait);
                    used += wait;
                    if (run.State.Phase != RunPhase.Riding || used >= limit) { shares.Add(1f); return shares; }
                    if (random.Next(20) == 0) { run.Combo.Drop(); continue; }    // a bail, without the health cost
                    int i = random.Next(Names.Length);
                    float bigger = 1f + 0.06f * (run.State.Depth - 1);  // faster, higher boards make bigger tricks
                    run.LandTrick(new TrickResult(Names[i], (int)(Scores[i] * bigger), 0.6f + 0.4f * (float)random.NextDouble()));
                    if (random.Next(10) == 0) run.NearMiss(0.5f);
                    if (random.Next(8) == 0) run.UseBooster();
                }
                shares.Add(used / limit);
                run.ReachExit();
                if (run.State.Phase == RunPhase.Victory) return shares;
                int pick = 0;
                if (!run.State.Offers[0].IsTierUp) pick = random.Next(3);
                run.ChooseUpgrade(pick);
            }
        }

        [Test]
        public void ACompetentPlayerNeedsAboutHalfTheClock()
        {
            var runs = Enumerable.Range(0, 400).Select(Play).ToList();
            for (int depth = 1; depth <= DepthRules.DepthCount; depth++)
            {
                var shares = runs.Where(r => r.Count >= depth).Select(r => r[depth - 1]).OrderBy(x => x).ToList();
                float median = shares[shares.Count / 2];
                Assert.That(median, Is.InRange(0.45f, 0.65f), "depth " + depth);
                Assert.That(shares.Count(s => s >= 1f) / (float)shares.Count, Is.LessThan(0.1f), "too many failures at depth " + depth);
            }
        }
    }
}
