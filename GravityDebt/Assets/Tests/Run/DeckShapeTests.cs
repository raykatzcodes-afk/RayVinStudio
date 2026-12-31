using System;
using System.Linq;
using GravityDebt.Core;
using GravityDebt.Run;
using NUnit.Framework;

namespace GravityDebt.Run.Tests
{
    public class DeckShapeTests
    {
        static BoardLook[] Shapes => BoardLooks.All.Where(l => l.Category == ShopCategory.Shape).ToArray();

        /// <summary>1.2 is 20% better, whichever direction is good for the stat.</summary>
        static float Better(BoardLook shape, StatId stat)
        {
            var change = shape.Changes.Where(c => c.Stat == stat).Select(c => c.Value).DefaultIfEmpty(1f).Single();
            return stat == StatId.GrindFriction ? 1f / change : change;
        }

        static StatId[] Stats => (StatId[])Enum.GetValues(typeof(StatId));

        [Test]
        public void TheFreeShapeIsNeutralAndTheRestHaveAStrengthAndACost()
        {
            Assert.That(Shapes.Length, Is.EqualTo(5));
            Assert.That(Shapes[0].Cost, Is.EqualTo(0));
            Assert.That(Shapes[0].Changes, Is.Empty);
            foreach (var shape in Shapes.Skip(1))
            {
                Assert.That(shape.Changes.All(c => c.Op == StatOp.Multiply), Is.True, shape.Id);
                Assert.That(Stats.Max(s => Better(shape, s)), Is.GreaterThanOrEqualTo(1.12f), shape.Id);
                Assert.That(Stats.Min(s => Better(shape, s)), Is.LessThanOrEqualTo(0.9f), shape.Id);
            }
        }

        [Test]
        public void NoShapeBeatsAnotherAtEverything()
        {
            foreach (var a in Shapes)
                foreach (var b in Shapes)
                    if (a != b) Assert.That(Stats.Any(s => Better(a, s) > Better(b, s)), Is.True, a.Id + " against " + b.Id);
        }

        [Test]
        public void TheShopSaysWhatEachShapeDoes()
        {
            var shop = new Shop(new MetaProgress());
            foreach (var shape in Shapes)
            {
                string text = shop.Items.Single(i => i.Id == shape.Id).Description;
                Assert.That(text, Does.Not.Contain("{"));
                Assert.That(text.Length, Is.LessThan(110), text);
                foreach (var change in shape.Changes) Assert.That(text, Does.Contain(StatText.Describe(change)));
            }
        }

        [Test]
        public void OnlyShapesChangeTheRide() =>
            Assert.That(BoardLooks.All.Where(l => l.Category != ShopCategory.Shape).All(l => l.Changes.Count == 0), Is.True);

        [Test]
        public void ASwapCountsFromTheNextRun()
        {
            var meta = new MetaProgress();
            meta.Bank(1000);
            var shop = new Shop(meta);
            var run = new RunLogic();
            run.StartRun(1, meta.StartingStats());
            float speed = run.State.Stats[StatId.TopSpeed];
            Assert.That(shop.Buy("shape_cruiser"), Is.True);
            Assert.That(run.State.Stats[StatId.TopSpeed], Is.EqualTo(speed));
            run.ReturnToMenu();
            run.StartRun(1, meta.StartingStats());
            Assert.That(run.State.Stats[StatId.TopSpeed], Is.EqualTo(speed * 1.15f).Within(0.01f));
            shop.Equip("shape_popsicle");
            Assert.That(meta.StartingStats()[StatId.TopSpeed], Is.EqualTo(speed));
        }
    }
}
