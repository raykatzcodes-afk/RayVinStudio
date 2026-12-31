using GravityDebt.Core;
using GravityDebt.Run;
using NUnit.Framework;

namespace GravityDebt.Run.Tests
{
    public class ComboTrackerTests
    {
        static TrickResult Trick(string name, float clean = 1f) => new TrickResult(name, 100, clean);

        [Test]
        public void ChainedTricksPayMore()
        {
            var combo = new ComboTracker();
            Assert.That(combo.Land(Trick("A"), 1f), Is.EqualTo(100));
            Assert.That(combo.Land(Trick("B"), 1f), Is.EqualTo(125));
            Assert.That(combo.Land(Trick("C"), 1f), Is.EqualTo(150));
            Assert.That(combo.Chain, Is.EqualTo(3));
        }

        [Test]
        public void ComboEndsWhenTheWindowPasses()
        {
            var combo = new ComboTracker();
            combo.Land(Trick("A"), 1f);
            combo.Tick(ComboTracker.Window * 0.9f);
            Assert.That(combo.Chain, Is.EqualTo(1));
            combo.Tick(ComboTracker.Window * 0.2f);
            Assert.That(combo.Chain, Is.EqualTo(0));
            Assert.That(combo.Land(Trick("B"), 1f), Is.EqualTo(100));
        }

        [Test]
        public void RepeatsGoStaleAndDroppingDoesNotFreshenThem()
        {
            var combo = new ComboTracker();
            combo.Land(Trick("A"), 1f);
            combo.Drop();
            Assert.That(combo.Chain, Is.EqualTo(0));
            Assert.That(combo.Land(Trick("A"), 1f), Is.EqualTo(70));
            combo.Reset();
            Assert.That(combo.Land(Trick("A"), 1f), Is.EqualTo(100));
        }

        [Test]
        public void StaleTricksRecoverAfterEnoughVariety()
        {
            var combo = new ComboTracker();
            combo.Land(Trick("A"), 1f);
            foreach (string name in new[] { "B", "C", "D", "E", "F", "G" }) combo.Land(Trick(name), 1f);
            Assert.That(combo.Freshness("A"), Is.EqualTo(1f));
            Assert.That(combo.Freshness("G"), Is.LessThan(1f));
        }

        [Test]
        public void CleanlinessAndScoreMultiplierCount()
        {
            Assert.That(new ComboTracker().Land(Trick("A", 0f), 1f), Is.EqualTo(50));
            Assert.That(new ComboTracker().Land(Trick("A"), 2f), Is.EqualTo(200));
        }

        [Test]
        public void OddInputIsSafe()
        {
            var combo = new ComboTracker();
            Assert.That(combo.Land(new TrickResult(null, -50, float.NaN), 1f), Is.EqualTo(0));
            Assert.That(combo.Land(new TrickResult("Huge", int.MaxValue, 1f), 10f), Is.EqualTo(int.MaxValue));
        }

        [Test]
        public void MultiplierIsCapped()
        {
            var combo = new ComboTracker();
            for (int i = 0; i < 100; i++) combo.Land(Trick("T" + i), 1f);
            Assert.That(combo.Multiplier, Is.EqualTo(ComboTracker.MaxMultiplier));
        }

        [Test]
        public void BonusesWaitForTheFirstTrickAndEndWithTheCombo()
        {
            var combo = new ComboTracker();
            combo.AddBonus(0.5f);
            Assert.That(combo.Land(Trick("A"), 1f), Is.EqualTo(150));
            combo.Drop();
            Assert.That(combo.Multiplier, Is.EqualTo(1f));
            combo.AddBonus(0.5f);
            combo.Tick(ComboTracker.Window + 0.1f);
            Assert.That(combo.Multiplier, Is.EqualTo(1f));
        }

        [Test]
        public void ExtendingIsCappedAndNeedsACombo()
        {
            var combo = new ComboTracker();
            combo.Extend(5f);
            Assert.That(combo.TimeLeft, Is.EqualTo(0f));
            combo.Land(Trick("A"), 1f);
            combo.Extend(1f);
            Assert.That(combo.TimeLeft, Is.EqualTo(ComboTracker.Window + 1f));
            combo.Extend(100f);
            Assert.That(combo.TimeLeft, Is.EqualTo(ComboTracker.Window * 2f));
        }
    }
}
