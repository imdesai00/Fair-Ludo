using System;
using NUnit.Framework;

namespace Ludo.Logic.Tests
{
    [TestFixture]
    public class DiceFairnessTests
    {
        const int N = 1_000_000;

        DiceStats stats;
        byte[] sample;

        [OneTimeSetUp]
        public void RollOneMillionTimes()
        {
            stats = new DiceStats();
            var dice = new DiceService(stats);
            sample = new byte[N];
            // Rotate seats like a real 4-player game; the real DiceService is the code under test.
            for (int i = 0; i < N; i++) sample[i] = (byte)dice.Roll(i & 3).Value;
        }

        [Test]
        public void OneMillionRolls_EveryFaceWithinHalfPercentagePointOfOneSixth()
        {
            var counts = ChiSquare.Faces(sample);
            for (int face = 1; face <= 6; face++)
            {
                double pct = 100.0 * counts[face - 1] / N;
                Assert.That(Math.Abs(pct - 100.0 / 6.0), Is.LessThanOrEqualTo(0.5), $"face {face} = {pct:F3}%");
            }
        }

        [Test]
        public void OneMillionRolls_ChiSquareAcceptsUniform()
        {
            double chi = ChiSquare.Uniform(ChiSquare.Faces(sample));
            Assert.That(chi, Is.LessThan(ChiSquare.Critical5Df), $"chi-square = {chi:F2}");
        }

        [Test]
        public void OneMillionRolls_SerialIndependence_NoStreakCorrectionNoPity()
        {
            double chi = ChiSquare.Independence(ChiSquare.Transitions(sample));
            Assert.That(chi, Is.LessThan(ChiSquare.Critical25Df), $"chi-square = {chi:F2}");
        }

        [Test]
        public void ARollOfSixDoesNotChangeTheOddsOfTheNextSix()
        {
            int afterSix = 0, sixAfterSix = 0;
            for (int i = 1; i < N; i++)
            {
                if (sample[i - 1] != 6) continue;
                afterSix++;
                if (sample[i] == 6) sixAfterSix++;
            }
            double pct = 100.0 * sixAfterSix / afterSix;
            Assert.That(Math.Abs(pct - 100.0 / 6.0), Is.LessThanOrEqualTo(0.5), $"P(6 | previous 6) = {pct:F3}%");
        }

        [Test]
        public void EverySeatSeesTheSameDistribution_HumanOrBot()
        {
            for (int seat = 0; seat < Board.SeatCount; seat++)
            {
                var counts = new int[6];
                for (int face = 1; face <= 6; face++) counts[face - 1] = stats.Session.SeatFaceCount(seat, face);
                Assert.That(ChiSquare.Uniform(counts), Is.LessThan(ChiSquare.Critical5Df), $"seat {seat}");
            }
        }

        [Test]
        public void StatsMatchWhatWasActuallyRolled()
        {
            var counts = ChiSquare.Faces(sample);
            Assert.AreEqual(N, stats.Session.TotalRolls);
            Assert.AreEqual(N, stats.Lifetime.TotalRolls);
            for (int face = 1; face <= 6; face++)
            {
                Assert.AreEqual(counts[face - 1], stats.Session.FaceCount(face));
                Assert.AreEqual(counts[face - 1], stats.Lifetime.FaceCount(face));
            }
        }

        // ---- Tests of the tests: prove the statistics have teeth. -------------------------------------

        [Test]
        public void SelfTest_ChiSquareCatchesASixThatIsOnlyThreeTenthsOfAPointTooLikely()
        {
            // P(6) = 17.0% instead of 16.67%. Deterministic seed, so this never flakes.
            var rng = new Random(12345);
            var biased = new byte[N];
            for (int i = 0; i < N; i++)
            {
                double u = rng.NextDouble();
                biased[i] = u < 0.17 ? (byte)6 : (byte)(1 + (int)((u - 0.17) / 0.83 * 5));
            }
            var counts = ChiSquare.Faces(biased);

            Assert.That(ChiSquare.Uniform(counts), Is.GreaterThan(ChiSquare.Critical5Df), "chi-square must reject it");

            // ...while the literal "+-0.5 percentage points" check waves it through. That check alone is too loose.
            double pct6 = 100.0 * counts[5] / N;
            Assert.That(Math.Abs(pct6 - 100.0 / 6.0), Is.LessThanOrEqualTo(0.5));
        }

        [Test]
        public void SelfTest_IndependenceTestCatchesAnAntiStreakDie()
        {
            // Marginals are perfectly uniform, but a repeat is re-rolled away once: the "keeps the game exciting" hack.
            var rng = new Random(777);
            var rigged = new byte[N];
            rigged[0] = 3;
            for (int i = 1; i < N; i++)
            {
                int v = rng.Next(1, 7);
                if (v == rigged[i - 1]) v = rng.Next(1, 7);
                rigged[i] = (byte)v;
            }

            Assert.That(ChiSquare.Uniform(ChiSquare.Faces(rigged)), Is.LessThan(ChiSquare.Critical5Df), "marginals look fair");
            Assert.That(ChiSquare.Independence(ChiSquare.Transitions(rigged)), Is.GreaterThan(ChiSquare.Critical25Df), "dependence exposed");
        }

        [Test]
        public void RollRejectsInvalidSeats()
        {
            var dice = new DiceService(new DiceStats());
            Assert.Throws<ArgumentOutOfRangeException>(() => dice.Roll(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => dice.Roll(4));
        }
    }
}
