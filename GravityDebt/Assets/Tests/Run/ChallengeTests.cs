using System.Collections.Generic;
using System.Linq;
using GravityDebt.Core;
using GravityDebt.Run;
using NUnit.Framework;

namespace GravityDebt.Run.Tests
{
    public class ChallengeTests
    {
        static ChallengeRule Rule(string id) => ChallengeCatalog.Rules.Single(r => r.Id == id);

        /// <summary>Feeds events to one rule. Words are events; anything else is a clean trick's name.</summary>
        static int Play(string id, params string[] steps)
        {
            var rule = Rule(id);
            var memory = new ChallengeMemory();
            int progress = 0, combo = 0;
            float time = 0f;
            foreach (string step in steps)
            {
                ChallengeEvent e;
                switch (step)
                {
                    case "near": e = ChallengeEvent.Of(ChallengeEventType.NearMiss, combo); break;
                    case "boost": e = ChallengeEvent.Of(ChallengeEventType.Booster, combo); break;
                    case "coin": e = ChallengeEvent.Of(ChallengeEventType.Coins, combo, 1); break;
                    case "bail": e = ChallengeEvent.Of(ChallengeEventType.Bail); break;
                    case "end": combo = 0; e = ChallengeEvent.Of(ChallengeEventType.ComboEnded); break;
                    case "wait": time += 10f; continue;
                    default:
                        bool clean = !step.StartsWith("~");
                        string name = step.TrimStart('~');
                        combo++;
                        e = ChallengeEvent.Landed(name, TrickKinds.Of(name), clean, combo, combo * 100);
                        break;
                }
                e.Time = time += 0.5f;
                progress = rule.Advance(memory, e);
            }
            return progress;
        }

        [TestCase("flip_family", 3, "Kickflip", "180 Kickflip", "360 Flip", "Nollie Heelflip Indy Grab", "Kickflip")]
        [TestCase("flip_line", 1, "Kickflip", "Heelflip", "end", "Hardflip")]
        [TestCase("nollies", 2, "Nollie", "Ollie", "180 Nollie Kickflip")]
        [TestCase("spins", 1, "180 Ollie", "360 Flip")]
        [TestCase("spin_flip", 1, "180 Kickflip", "180 Ollie + Kickflip")]
        [TestCase("grabs", 2, "Indy Grab", "Kickflip Melon Grab", "Kickflip")]
        [TestCase("grab_family", 2, "Indy Grab", "180 Indy Grab", "Melon Grab")]
        [TestCase("spin_grab", 1, "180 Indy Grab", "Indy Grab")]
        [TestCase("grinds", 2, "50-50", "Ollie + Boardslide", "Ollie")]
        [TestCase("grind_family", 2, "50-50", "Kickflip + 50-50", "Boardslide")]
        [TestCase("grind_out", 1, "50-50 + Kickflip", "Kickflip + 50-50", "50-50 + Boardslide")]
        [TestCase("flip_in", 1, "50-50 + Kickflip", "Kickflip + 50-50")]
        [TestCase("manuals", 2, "Manual", "Nose Manual + Kickflip")]
        [TestCase("manual_link", 1, "Manual", "Nose Manual + Kickflip")]
        [TestCase("joined", 1, "Ollie", "Ollie + 50-50")]
        [TestCase("long_line", 1, "Ollie + 50-50", "Ollie + 50-50 + Kickflip")]
        [TestCase("combo_length", 2, "A", "B", "C", "end", "D", "E")]
        [TestCase("combo_score", 200, "A", "B", "C", "end", "D", "near", "E")]
        [TestCase("mixed_kinds", 3, "180 Ollie", "end", "50-50", "Kickflip", "Indy Grab")]
        [TestCase("no_repeats", 3, "A", "B", "A", "C", "D")]
        [TestCase("clean_streak", 2, "A", "~B", "C", "near", "D")]
        [TestCase("no_bails", 2, "A", "bail", "~B", "C")]
        [TestCase("near_misses", 2, "near", "A", "near")]
        [TestCase("near_combo", 1, "near", "A", "near")]
        [TestCase("near_trick", 1, "near", "A", "B", "near", "wait", "C")]
        [TestCase("boosters", 2, "boost", "boost")]
        [TestCase("booster_trick", 1, "A", "boost", "B", "boost", "wait", "C")]
        [TestCase("coins", 3, "coin", "coin", "A", "coin")]
        public void RulesCountWhatTheySay(string id, int expected, params string[] steps) =>
            Assert.That(Play(id, steps), Is.EqualTo(expected));

        [Test]
        public void TheCatalogIsCompleteAndReadable()
        {
            Assert.That(ChallengeCatalog.Rules.Count, Is.GreaterThanOrEqualTo(18));
            Assert.That(ChallengeCatalog.Rules.Select(r => r.Id).Distinct().Count(), Is.EqualTo(ChallengeCatalog.Rules.Count));
            foreach (var rule in ChallengeCatalog.Rules)
                for (int depth = rule.FromDepth; depth <= DepthRules.DepthCount; depth++)
                {
                    Assert.That(rule.Goal(depth), Is.GreaterThan(0), rule.Id);
                    Assert.That(rule.Title(depth), Does.Contain(rule.Goal(depth).ToString()), rule.Id);
                    Assert.That(rule.Title(depth).Length, Is.LessThanOrEqualTo(75), rule.Id);
                }
        }

        [Test]
        public void EveryRunGetsVariedChallengesThatNeverRepeat()
        {
            var seen = new HashSet<string>();
            for (int seed = 0; seed < 1000; seed++)
            {
                var used = new HashSet<string>();
                for (int depth = 1; depth <= DepthRules.DepthCount; depth++)
                {
                    var board = new ChallengeBoard(seed, depth);
                    string context = "seed " + seed + ", depth " + depth;
                    if (board.Entries.Count != ChallengeBoard.CountAt(depth)) Assert.Fail("Wrong count: " + context);
                    if (board.Entries.Select(e => e.Rule.Group).Distinct().Count() != board.Entries.Count) Assert.Fail("Same group: " + context);
                    foreach (var entry in board.Entries)
                    {
                        if (entry.Rule.FromDepth > depth) Assert.Fail("Too early: " + context);
                        if (!used.Add(entry.Rule.Id)) Assert.Fail("Repeated " + entry.Rule.Id + ": " + context);
                        if ((entry.Coins > 0) == (entry.Points > 0)) Assert.Fail("Reward: " + context);
                    }
                }
                seen.UnionWith(used);
            }
            Assert.That(seen.Count, Is.EqualTo(ChallengeCatalog.Rules.Count), "every challenge turns up");
        }

        [Test]
        public void SameSeedAndDepthGiveTheSameChallenges()
        {
            string Show(int seed, int depth) => string.Join("|", new ChallengeBoard(seed, depth).Challenges.Select(c => c.Title + c.Reward));
            for (int seed = -20; seed < 20; seed++) Assert.That(Show(seed, 5), Is.EqualTo(Show(seed, 5)));
            Assert.That(Enumerable.Range(0, 40).Select(s => Show(s, 5)).Distinct().Count(), Is.GreaterThan(30));
        }

        /// <summary>A run whose first district has this challenge.</summary>
        static RunLogic RunWith(string id, bool coins, out Challenge challenge)
        {
            for (int seed = 0; seed < 5000; seed++)
            {
                var entry = new ChallengeBoard(seed, 1).Entries.FirstOrDefault(e => e.Rule.Id == id);
                if (entry == null || (entry.Coins > 0) != coins) continue;
                var run = new RunLogic();
                run.StartRun(seed, BoardStats.Default());
                challenge = run.State.Challenges.Single(c => c.Id == id);
                return run;
            }
            Assert.Fail("no seed has " + id);
            challenge = null;
            return null;
        }

        [Test]
        public void ProgressIsLiveAndTheRewardIsPaidOnce()
        {
            var run = RunWith("boosters", true, out var challenge);
            var notices = new List<string>();
            run.Notice += notices.Add;
            run.UseBooster();
            Assert.That(challenge.Progress, Is.EqualTo(1));
            Assert.That(run.State.Coins, Is.EqualTo(0));
            run.UseBooster();
            Assert.That(challenge.Done, Is.True);
            Assert.That(run.State.Coins, Is.EqualTo(10));
            Assert.That(challenge.Reward, Is.EqualTo("+10 coins"));
            for (int i = 0; i < 5; i++) run.UseBooster();
            Assert.That(run.State.Coins, Is.EqualTo(10));
            Assert.That(notices, Is.EqualTo(new[] { "Challenge done: Ride through 2 boosters (+10 coins)" }));
        }

        [Test]
        public void PointRewardsCountTowardTheGoal()
        {
            var run = RunWith("near_misses", false, out var challenge);
            run.NearMiss(1f);
            int one = run.State.Score;
            run.NearMiss(1f);
            Assert.That(challenge.Done, Is.True);
            Assert.That(run.State.Score, Is.EqualTo(one * 2 + DepthRules.ScoreGoal(1) / 500 * 50));
        }

        [Test]
        public void ComboChallengesStartOverWhenTheComboEnds()
        {
            var run = RunWith("combo_length", true, out var challenge);
            for (int i = 0; i < 3; i++) run.LandTrick(new TrickResult("T" + i, 1, 0f));
            Assert.That(challenge.Progress, Is.EqualTo(3));
            run.Tick(ComboTracker.Window + 1f);
            Assert.That(challenge.Progress, Is.EqualTo(0));
            for (int i = 0; i < 4; i++) run.LandTrick(new TrickResult("T" + i, 1, 0f));
            run.Bail();
            Assert.That(challenge.Done, Is.True, "stays done after the combo");
        }

        [Test]
        public void EachDistrictBringsNewOnes()
        {
            var run = new RunLogic();
            run.StartRun(8, BoardStats.Default());
            var first = run.State.Challenges.Select(c => c.Id).ToList();
            run.LandTrick(new TrickResult("Goal", 100000, 1f));
            run.ReachExit();
            Assert.That(run.State.Challenges.Select(c => c.Id), Is.EqualTo(first), "still shown while choosing");
            run.ChooseUpgrade(0);
            Assert.That(run.State.Challenges.Select(c => c.Id).Intersect(first), Is.Empty);
        }

        [Test]
        public void ACompetentPlayerCanFinishMostOfThem()
        {
            string[] names =
            {
                "Kickflip", "Heelflip", "180 Ollie", "180 Kickflip", "Nollie Shove-it", "50-50", "Kickflip + Boardslide",
                "50-50 + Kickflip", "Indy Grab", "180 Melon Grab", "Manual", "Manual + Heelflip", "Ollie + 50-50 + 180 Ollie"
            };
            int done = 0, total = 0;
            for (int seed = 0; seed < 300; seed++)
                for (int depth = 1; depth <= DepthRules.DepthCount; depth++)
                {
                    var random = new System.Random(seed * 10 + depth);
                    var board = new ChallengeBoard(seed, depth);
                    int combo = 0, score = 0;
                    void Tell(ChallengeEvent e, float at) { e.Time = at; board.Update(e); }
                    for (float time = 0f; time < DepthRules.TimeLimit(depth) * 0.8f; time += 3.5f)
                    {
                        if (random.Next(7) == 0) { combo = score = 0; Tell(ChallengeEvent.Of(ChallengeEventType.ComboEnded), time); }
                        if (random.Next(25) == 0) Tell(ChallengeEvent.Of(ChallengeEventType.Bail), time);
                        if (random.Next(10) == 0) Tell(ChallengeEvent.Of(ChallengeEventType.NearMiss, combo), time);
                        if (random.Next(8) == 0) Tell(ChallengeEvent.Of(ChallengeEventType.Booster, combo), time);
                        if (random.Next(3) == 0) Tell(ChallengeEvent.Of(ChallengeEventType.Coins, combo, 1), time);
                        string name = names[random.Next(names.Length)];
                        combo++;
                        score += (int)(200 * System.Math.Min(5f, 1f + 0.25f * combo));
                        Tell(ChallengeEvent.Landed(name, TrickKinds.Of(name), random.Next(4) > 0, combo, score), time);
                    }
                    total += board.Challenges.Count;
                    done += board.Challenges.Count(c => c.Done);
                }
            Assert.That(done / (float)total, Is.InRange(0.7f, 0.97f));
        }
    }
}
