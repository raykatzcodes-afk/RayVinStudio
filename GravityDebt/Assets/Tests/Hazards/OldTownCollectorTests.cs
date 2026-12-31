using GravityDebt.Core;
using NUnit.Framework;

namespace GravityDebt.Hazards.Tests
{
    public sealed class OldTownCollectorTests
    {
        [Test]
        public void AttackWarningLeavesTimeToChooseAnEscape()
        {
            Assert.IsTrue(OldTownCollectorRules.HasJumpWindow(0.45f));
            Assert.IsTrue(OldTownCollectorRules.HasJumpWindow(0.6f));
            Assert.IsTrue(OldTownCollectorRules.CanMoveClear(OldTownCollector.TelegraphSeconds, 5.5f, OldTownCollector.StrikeRange));
            Assert.IsTrue(OldTownCollectorRules.CanMoveClear(OldTownCollector.TelegraphSeconds, 13f, OldTownCollector.StrikeRange));
            Assert.Less(OldTownCollector.ChaseSpeed, 5.5f);
            Assert.Less(OldTownCollector.StrikeSpeed, 17f);
            Assert.AreEqual(5.5f * OldTownCollector.TelegraphSeconds + OldTownCollector.StrikeRange, OldTownCollector.TelegraphRange, 0.001f);
            Assert.GreaterOrEqual(OldTownCollector.StrikeSpeed * OldTownCollector.StrikeSeconds, OldTownCollector.TelegraphRange - 0.001f);
        }

        [Test]
        public void JumpAndGrindAreBothExplicitWaysToReadTheEncounter()
        {
            Assert.IsTrue(OldTownCollectorRules.AvoidedByVerticalRoute(RiderState.Airborne));
            Assert.IsTrue(OldTownCollectorRules.AvoidedByVerticalRoute(RiderState.Gliding));
            Assert.IsFalse(OldTownCollectorRules.AvoidedByVerticalRoute(RiderState.Grounded));
            Assert.IsTrue(OldTownCollectorRules.BeatenByGrind(RiderState.Grinding));
            Assert.IsFalse(OldTownCollectorRules.BeatenByGrind(RiderState.Grounded));
            Assert.IsFalse(OldTownCollectorRules.CanDefeatByGrind(2));
            Assert.IsTrue(OldTownCollectorRules.CanDefeatByGrind(3));
        }
    }
}
