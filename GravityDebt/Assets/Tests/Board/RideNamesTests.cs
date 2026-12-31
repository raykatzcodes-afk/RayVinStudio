using System;
using System.Collections.Generic;
using GravityDebt.Board;
using GravityDebt.Core;
using NUnit.Framework;

namespace GravityDebt.Board.Tests
{
    public sealed class RideNamesTests
    {
        [TestCase(RiderClass.BMX)]
        [TestCase(RiderClass.Moonboard)]
        public void EveryTrickHasItsOwnName(RiderClass rider)
        {
            var names = new List<string> { "Ollie", "Nollie" };
            foreach (FlipType f in Enum.GetValues(typeof(FlipType))) if (f != FlipType.None) names.Add(TrickNamer.FlipName(f));
            foreach (GrabType g in Enum.GetValues(typeof(GrabType))) if (g != GrabType.None) names.Add(TrickNamer.GrabName(g));
            foreach (GrindType g in Enum.GetValues(typeof(GrindType))) names.Add(TrickNamer.GrindName(g));
            names.Add("Manual");
            names.Add("Nose Manual");
            var seen = new HashSet<string>();
            foreach (string name in names)
            {
                Assert.AreEqual(name, RideNames.Show(name, RiderClass.Skater));
                Assert.IsTrue(seen.Add(RideNames.Show(name, rider)), name + " shares a name: " + RideNames.Show(name, rider));
            }
        }

        [Test]
        public void LinesAreTranslatedPartByPart()
        {
            Assert.AreEqual("180 Tailwhip + Double Peg Grind + Late Barspin", RideNames.Show("180 Kickflip + 50-50 + Late Shove-it", RiderClass.BMX));
            Assert.AreEqual("Tailwhip Double Barspin No Hander", RideNames.Show("360 Flip Indy Grab", RiderClass.BMX));
            Assert.IsNull(RideNames.Show(null, RiderClass.BMX));
        }
    }
}
