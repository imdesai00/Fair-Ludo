using NUnit.Framework;

namespace Ludo.Logic.Tests
{
    [TestFixture]
    public class DiceStatsTests
    {
        [Test]
        public void LongestGapWithoutASix_IsTrackedPerSeat()
        {
            var stats = new DiceStats();
            foreach (int v in new[] { 1, 2, 3, 6, 4, 6, 6, 5, 5, 5, 5, 6 }) stats.Record(0, v);
            stats.Record(1, 2);

            Assert.AreEqual(4, stats.Session.LongestSixGap[0]);
            Assert.AreEqual(0, stats.Session.CurrentSixGap[0], "a six resets the running gap");
            Assert.AreEqual(1, stats.Session.LongestSixGap[1]);
            Assert.AreEqual(0, stats.Session.LongestSixGap[2]);
        }

        [Test]
        public void GapStillOpenCountsAsLongest()
        {
            var stats = new DiceStats();
            for (int i = 0; i < 9; i++) stats.Record(2, 1);
            Assert.AreEqual(9, stats.Session.LongestSixGap[2]);
            Assert.AreEqual(9, stats.Session.CurrentSixGap[2]);
        }

        [Test]
        public void ResetSession_KeepsLifetime()
        {
            var stats = new DiceStats();
            stats.Record(0, 4);
            stats.Record(0, 4);
            stats.ResetSession();
            stats.Record(0, 6);

            Assert.AreEqual(1, stats.Session.TotalRolls);
            Assert.AreEqual(3, stats.Lifetime.TotalRolls);
            Assert.AreEqual(2, stats.Lifetime.FaceCount(4));
            Assert.AreEqual(2, stats.Lifetime.LongestSixGap[0]);
            Assert.AreEqual(0, stats.Session.LongestSixGap[0]);
        }

        [Test]
        public void Lifetime_ContinuesFromSavedData()
        {
            var saved = new DiceStatsData();
            saved.SeatFaceCounts[0] = 10; // seat 0 rolled ten ones
            var stats = new DiceStats(saved);
            stats.Record(0, 1);
            Assert.AreEqual(11, stats.Lifetime.FaceCount(1));
            Assert.AreEqual(1, stats.Session.FaceCount(1));
        }

        [Test]
        public void Percentages_AreOfTotalRolls()
        {
            var stats = new DiceStats();
            Assert.AreEqual(0.0, stats.Session.FacePercent(6), "no rolls yet, no divide by zero");
            stats.Record(0, 6);
            stats.Record(1, 6);
            stats.Record(2, 1);
            stats.Record(3, 2);
            Assert.AreEqual(50.0, stats.Session.FacePercent(6), 1e-9);
            Assert.AreEqual(25.0, stats.Session.FacePercent(1), 1e-9);
        }

        [Test]
        public void CorruptSavedArrays_AreRepaired()
        {
            var bad = new DiceStatsData { SeatFaceCounts = null, LongestSixGap = new int[1], CurrentSixGap = null };
            var stats = new DiceStats(bad);
            stats.Record(3, 6);
            Assert.AreEqual(1, stats.Lifetime.TotalRolls);
        }
    }
}
