using System;
using GravityDebt.Core;
using NUnit.Framework;

namespace GravityDebt.Board.Tests
{
    public sealed class RideModifierTests
    {
        static readonly StatId[] All = (StatId[])Enum.GetValues(typeof(StatId));

        static void Same(BoardStats expected, RideNumbers got)
        {
            foreach (StatId s in All) Assert.AreEqual(expected[s], got[s], 0f, s.ToString());
            foreach (float f in new[] { got.Gravity, got.Rolling, got.CarveLoss, got.Brake, got.SlideFriction }) Assert.AreEqual(1f, f, 0f);
        }

        [Test]
        public void NoModifiersIsTheBase() => Same(BasePhysics.Arcade().Stats, new RideModifiers().Resolve(BasePhysics.Arcade()));

        [Test]
        public void APlainSkaterWithNoUpgradesIsTheBase()
        {
            var on = new RideModifiers();
            on.Set(RideModifiers.Upgrades(BoardStats.Default()));
            Assert.IsNull(RideModifiers.Class(RiderClass.Skater));
            Assert.IsNull(RideModifiers.Surface(RideKind.Street, false));
            Same(BasePhysics.Arcade().Stats, on.Resolve(BasePhysics.Arcade()));
        }

        [Test]
        public void ArcadeKeepsTheNumbersOfV5()
        {
            BasePhysics a = BasePhysics.Arcade();
            Assert.AreEqual(50, a.StepRate);
            Assert.AreEqual(4.6f, a.Stats[StatId.PopSpeed]);
            Assert.AreEqual(13f, a.Stats[StatId.TopSpeed]);
            Assert.AreEqual(1f, a.Tuning.GravityScale);
            Assert.AreEqual(1.35f, a.Tuning.FallGravity);
            Assert.AreEqual(0.7f, a.Tuning.PushPeriod);
            Assert.AreEqual(9f, a.Tuning.BrakeDeceleration);
        }

        [Test]
        public void OrderDoesNotDependOnWhenTheyWereAdded()
        {
            RideModifier[] some =
            {
                RideModifiers.GravityOf(0.5f), RideModifiers.Class(RiderClass.BMX), RideModifiers.Surface(RideKind.Sand, false),
                new RideModifier("a", ModifierLayer.Moment).Plus(StatId.PopSpeed, 1f), new RideModifier("b", ModifierLayer.Moment).Times(StatId.PopSpeed, 2f)
            };
            var one = new RideModifiers();
            var two = new RideModifiers();
            foreach (var m in some) one.Set(m);
            Array.Reverse(some);
            foreach (var m in some) two.Set(m);
            RideNumbers x = one.Resolve(BasePhysics.Arcade()), y = two.Resolve(BasePhysics.Arcade());
            foreach (StatId s in All) Assert.AreEqual(x[s], y[s], 0f, s.ToString());
            Assert.AreEqual((4.6f * 1.12f + 1f) * 2f, x[StatId.PopSpeed], 1e-4f);
            Assert.AreEqual(0.5f, x.Gravity);
            Assert.AreEqual(4.5f, x[StatId.Grip], 1e-4f);
        }

        [Test]
        public void SettingAgainReplacesAndRemovingRestores()
        {
            var on = new RideModifiers();
            on.Set(RideModifiers.GravityOf(0.5f));
            on.Set(RideModifiers.GravityOf(0.2f));
            Assert.AreEqual(1, on.Active.Count);
            Assert.AreEqual(0.2f, on.Resolve(BasePhysics.Arcade()).Gravity);
            Assert.IsTrue(on.Remove("gravity"));
            Same(BasePhysics.Arcade().Stats, on.Resolve(BasePhysics.Arcade()));
        }

        [Test]
        public void UpgradesMoveTheBaseByAsMuchAsTheyMovedTheRun()
        {
            BoardStats run = BoardStats.Default();
            run[StatId.PopSpeed] *= 1.2f;
            run[StatId.AirControl] *= 1.4f;
            var on = new RideModifiers();
            on.Set(RideModifiers.Upgrades(run));
            var low = BasePhysics.Arcade();
            low.Stats[StatId.PopSpeed] = 2f;
            low.Stats[StatId.AirControl] = 0.4f;
            RideNumbers got = on.Resolve(low);
            Assert.AreEqual(2.4f, got[StatId.PopSpeed], 1e-4f);
            Assert.AreEqual(1.2f, got[StatId.AirControl], 1e-4f);
        }
    }
}
