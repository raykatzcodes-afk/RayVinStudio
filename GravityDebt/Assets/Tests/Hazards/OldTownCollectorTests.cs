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
