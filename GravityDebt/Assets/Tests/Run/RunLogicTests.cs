using System.Linq;
using GravityDebt.Core;
using GravityDebt.Run;
using NUnit.Framework;

namespace GravityDebt.Run.Tests
{
    public class RunLogicTests
    {
        static RunLogic Started(int seed = 7)
        {
            var run = new RunLogic();
            Assert.That(run.StartRun(seed, BoardStats.Default()), Is.True);
            return run;
        }

        static void MeetGoal(RunLogic run) =>
            run.LandTrick(new TrickResult("Goal " + run.State.Depth, run.State.ScoreGoal, 1f));

        static void ClearDistrict(RunLogic run)
        {
            MeetGoal(run);
            Assert.That(run.ReachExit(), Is.True);
        }

        [Test]
        public void StartsRidingAtDepthOne()
        {
            var state = Started().State;
            Assert.That(state.Phase, Is.EqualTo(RunPhase.Riding));
            Assert.That(state.Depth, Is.EqualTo(1));
            Assert.That(state.Health, Is.EqualTo(3));
            Assert.That(state.ScoreGoal, Is.EqualTo(DepthRules.ScoreGoal(1)));
            Assert.That(state.TimeLeft, Is.EqualTo(DepthRules.TimeLimit(1)));
        }

        [Test]
        public void ExitNeedsTheScoreGoal()
        {
            var run = Started();
            Assert.That(run.ReachExit(), Is.False);
            Assert.That(run.State.Phase, Is.EqualTo(RunPhase.Riding));
            MeetGoal(run);
            Assert.That(run.ReachExit(), Is.True);
            Assert.That(run.State.Phase, Is.EqualTo(RunPhase.ChoosingUpgrade));
            Assert.That(run.State.Offers.Count, Is.EqualTo(3));
        }

        [Test]
        public void TimeRunningOutEndsTheRunEvenWithTheGoalMet()
        {
            var run = Started();
            MeetGoal(run);
            run.Tick(DepthRules.TimeLimit(1));
            Assert.That(run.State.Phase, Is.EqualTo(RunPhase.GameOver));
            Assert.That(run.State.TimeLeft, Is.EqualTo(0f));
        }

        [Test]
        public void ThreeSeparateBailsEndTheRun()
        {
            var run = Started();
            for (int i = 0; i < 3; i++)
            {
                Assert.That(run.State.Phase, Is.EqualTo(RunPhase.Riding));
                Assert.That(run.Bail(), Is.True);
                run.Tick(RunLogic.BailGrace);
            }
            Assert.That(run.State.Phase, Is.EqualTo(RunPhase.GameOver));
            Assert.That(run.State.Health, Is.EqualTo(0));
        }

        [Test]
        public void OneCrashReportedTwiceCostsOneHealth()
        {
            var run = Started();
            run.Bail();
            Assert.That(run.Bail(), Is.False);
            Assert.That(run.State.Health, Is.EqualTo(2));
        }

        [Test]
        public void TimeStandsStillWhileChoosing()
        {
            var run = Started();
            ClearDistrict(run);
            Assert.That(run.Tick(10000f), Is.False);
            Assert.That(run.State.Phase, Is.EqualTo(RunPhase.ChoosingUpgrade));
        }

        [Test]
        public void BadTimeStepsAreIgnored()
        {
            var run = Started();
            Assert.That(run.Tick(-1f), Is.False);
            Assert.That(run.Tick(float.NaN), Is.False);
            Assert.That(run.State.TimeLeft, Is.EqualTo(DepthRules.TimeLimit(1)));
        }

        [Test]
        public void CallsInTheMenuDoNothing()
        {
            var run = new RunLogic();
            Assert.That(run.Tick(1f), Is.False);
            Assert.That(run.LandTrick(new TrickResult("A", 100, 1f)), Is.False);
            Assert.That(run.Bail(), Is.False);
            Assert.That(run.ReachExit(), Is.False);
            Assert.That(run.CollectCoins(5), Is.False);
            Assert.That(run.ChooseUpgrade(0), Is.False);
            Assert.That(run.ReturnToMenu(), Is.False);
            Assert.That(run.State.Phase, Is.EqualTo(RunPhase.Menu));
            Assert.That(run.State.Score, Is.EqualTo(0));
            Assert.That(run.State.Coins, Is.EqualTo(0));
        }

        [Test]
        public void ARunInProgressCannotBeRestarted()
        {
            var run = Started(1);
            Assert.That(run.StartRun(2, BoardStats.Default()), Is.False);
            Assert.That(run.State.Seed, Is.EqualTo(1));
        }

        [Test]
        public void BadChoicesAreIgnored()
        {
            var run = Started();
            ClearDistrict(run);
            Assert.That(run.ChooseUpgrade(-1), Is.False);
            Assert.That(run.ChooseUpgrade(3), Is.False);
            Assert.That(run.State.Phase, Is.EqualTo(RunPhase.ChoosingUpgrade));
            Assert.That(run.ChooseUpgrade(0), Is.True);
            Assert.That(run.ChooseUpgrade(0), Is.False);
            Assert.That(run.State.Depth, Is.EqualTo(2));
        }

        [Test]
        public void NextDistrictHealsAndResetsScoreButKeepsTheTotal()
        {
            var run = Started();
            run.Bail();
            run.Bail();
            ClearDistrict(run);
            int total = run.State.TotalScore;
            int health = run.State.Health;
            run.ChooseUpgrade(0);
            Assert.That(run.State.Score, Is.EqualTo(0));
            Assert.That(run.State.TotalScore, Is.EqualTo(total));
            Assert.That(run.State.Health, Is.GreaterThan(health).Or.EqualTo((int)run.State.Stats[StatId.MaxHealth]));
            Assert.That(run.State.Offers, Is.Empty);
        }

        [Test]
        public void TakingEveryTierUpReachesGliderAndVictory()
        {
            var run = Started();
            for (int depth = 1; depth <= DepthRules.DepthCount; depth++)
            {
                Assert.That(run.State.Depth, Is.EqualTo(depth));
                ClearDistrict(run);
                if (depth == DepthRules.DepthCount) break;
                bool tierUpExpected = depth == 2 || depth == 4 || depth == 6;
                Assert.That(run.State.Offers.Count(o => o.IsTierUp), Is.EqualTo(tierUpExpected ? 1 : 0));
                run.ChooseUpgrade(0); // tier-ups come first
            }
            Assert.That(run.State.Phase, Is.EqualTo(RunPhase.Victory));
            Assert.That(run.State.Stats.Tier, Is.EqualTo(BoardTier.Glider));
        }

        [Test]
        public void SkippedTierUpComesBackAndTiersAreNeverSkipped()
        {
            var run = Started();
            for (int depth = 1; depth < DepthRules.DepthCount; depth++)
            {
                ClearDistrict(run);
                var tierUps = run.State.Offers.Where(o => o.IsTierUp).ToList();
                if (depth >= 2)
                {
                    Assert.That(tierUps.Count, Is.EqualTo(1));
                    Assert.That(tierUps[0].Id, Is.EqualTo("tier_rocketboard"));
                }
                run.ChooseUpgrade(1); // always the ordinary one
            }
            Assert.That(run.State.Stats.Tier, Is.EqualTo(BoardTier.Skateboard));
        }

        [Test]
        public void AFinishedRunCanBeStartedAfresh()
        {
            var run = Started();
            run.CollectCoins(12);
            run.Tick(100000f);
            Assert.That(run.State.Coins, Is.EqualTo(12));
            Assert.That(run.StartRun(9, BoardStats.Default()), Is.True);
            Assert.That(run.State.Coins, Is.EqualTo(0));
            Assert.That(run.State.TotalScore, Is.EqualTo(0));
            Assert.That(run.State.Owned, Is.Empty);
        }

        [Test]
        public void ReturningToTheMenuAbandonsTheRun()
        {
            var run = Started();
            Assert.That(run.ReturnToMenu(), Is.True);
            Assert.That(run.State.Phase, Is.EqualTo(RunPhase.Menu));
        }

        [Test]
        public void StartingStatsAreCopied()
        {
            var stats = BoardStats.Default();
            var run = new RunLogic();
            run.StartRun(1, stats);
            stats[StatId.MaxHealth] = 99f;
            Assert.That(run.State.Stats[StatId.MaxHealth], Is.EqualTo(3f));
        }

        [Test]
        public void DepthsGetHarder()
        {
            Assert.That(DepthRules.DepthCount, Is.EqualTo(8));
            for (int depth = 2; depth <= 8; depth++)
                Assert.That(DepthRules.ScoreGoal(depth), Is.GreaterThan(DepthRules.ScoreGoal(depth - 1)));
        }
    }
}
