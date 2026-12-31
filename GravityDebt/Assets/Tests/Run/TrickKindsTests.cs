using GravityDebt.Run;
using NUnit.Framework;

namespace GravityDebt.Run.Tests
{
    public class TrickKindsTests
    {
        [TestCase("Ollie", TrickKind.None)]
        [TestCase("Varial Kickflip", TrickKind.Flip)]
        [TestCase("Frontside Shove-it", TrickKind.Flip)]
        [TestCase("Frontside 360 Shove-it", TrickKind.Flip)]
        [TestCase("360 Flip", TrickKind.Flip)]
        [TestCase("360 360 Flip", TrickKind.Flip | TrickKind.Spin)]
        [TestCase("Crooked Grind", TrickKind.Grind)]
        [TestCase("360 Ollie", TrickKind.Spin)]
        [TestCase("180 Kickflip Indy Grab", TrickKind.Spin | TrickKind.Flip | TrickKind.Grab)]
        [TestCase("50-50", TrickKind.Grind)]
        [TestCase("Boardslide", TrickKind.Grind)]
        [TestCase("Powerslide", TrickKind.None)]
        [TestCase("Nose Manual", TrickKind.Manual)]
        [TestCase("Heelflip + 5-0 + 180 Ollie", TrickKind.Flip | TrickKind.Grind | TrickKind.Spin)]
        [TestCase(null, TrickKind.None)]
        public void NamesAreUnderstood(string name, TrickKind kind) => Assert.That(TrickKinds.Of(name), Is.EqualTo(kind));

        [Test]
        public void PartsAreCounted()
        {
            Assert.That(TrickKinds.PartsOf("Ollie"), Is.EqualTo(1));
            Assert.That(TrickKinds.PartsOf("Heelflip + 5-0 + 180 Ollie"), Is.EqualTo(3));
            Assert.That(TrickKinds.PartsOf(null), Is.EqualTo(1));
        }
    }
}
