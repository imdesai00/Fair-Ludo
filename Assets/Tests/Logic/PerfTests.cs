using System;
using Ludo.Logic.Perf;
using NUnit.Framework;

namespace Ludo.Logic.Tests
{
    [TestFixture]
    public class PerfTests
    {
        static FrameStats Filled(int n, Func<int, double> ms, int capacity = 100000)
        {
            var s = new FrameStats(capacity);
            for (int i = 0; i < n; i++) s.Add(ms(i));
            return s;
        }

        [Test]
        public void SteadySixtyFps_SummarisesExactly()
        {
            var sum = Filled(600, _ => 1000.0 / 60.0).Summarize();
            Assert.AreEqual(600, sum.Frames);
            Assert.AreEqual(10.0, sum.Seconds, 1e-3);
            Assert.AreEqual(60.0, sum.AverageFps, 1e-3);
            Assert.AreEqual(1000.0 / 60.0, sum.P50Ms, 1e-3);
            Assert.AreEqual(1000.0 / 60.0, sum.P99Ms, 1e-3);
            Assert.AreEqual(60.0, sum.OnePercentLowFps, 0.01);
            Assert.AreEqual(0, sum.JankFrames); Assert.AreEqual(0, sum.Hitches);
        }

        [Test]
        public void Percentiles_UseNearestRank()
        {
            var sum = Filled(100, i => i + 1).Summarize();   // 1..100 ms
            Assert.AreEqual(50, sum.P50Ms); Assert.AreEqual(95, sum.P95Ms); Assert.AreEqual(99, sum.P99Ms); Assert.AreEqual(100, sum.MaxMs);
        }

        [Test]
        public void JankAndHitchesAreCountedByThreshold()
        {
            var sum = Filled(100, i => i < 3 ? 60 : i < 8 ? 30 : 16).Summarize();
            Assert.AreEqual(8, sum.JankFrames);     // > 25 ms
            Assert.AreEqual(3, sum.Hitches);        // > 50 ms
            Assert.AreEqual(8.0, sum.JankPercent, 1e-9);
        }

        [Test]
        public void RollingWindow_ForgetsOldFrames()
        {
            var s = new FrameStats(100);
            for (int i = 0; i < 100; i++) s.Add(100);     // awful old frames
            for (int i = 0; i < 100; i++) s.Add(10);      // good recent frames replace them
            var sum = s.Summarize();
            Assert.AreEqual(100, sum.Frames);
            Assert.AreEqual(10, sum.MaxMs);
            Assert.AreEqual(100.0, sum.AverageFps, 1e-6);
        }

        [Test]
        public void GarbageSamplesAreIgnored_AndEmptyIsSafe()
        {
            var s = new FrameStats(10);
            Assert.AreEqual(0, s.Summarize().Frames);
            s.Add(double.NaN); s.Add(double.PositiveInfinity); s.Add(-5);
            Assert.AreEqual(0, s.Count);
            s.Add(16);
            Assert.AreEqual(1, s.Count);
            s.Clear();
            Assert.AreEqual(0, s.Count);
            Assert.Throws<ArgumentOutOfRangeException>(() => new FrameStats(0));
        }

        [Test]
        public void Budget_PassesASmoothRun_AndRefusesToJudgeTooFewFrames()
        {
            var good = PerfBudget.Evaluate(Filled(1800, _ => 16.6).Summarize());
            Assert.IsTrue(good.Enough); Assert.IsTrue(good.Pass); StringAssert.StartsWith("PASS", good.Headline);

            var few = PerfBudget.Evaluate(Filled(100, _ => 16.6).Summarize());
            Assert.IsFalse(few.Enough); Assert.IsFalse(few.Pass);
        }

        [Test]
        public void Budget_FailsEachCriterionIndependentlyAndSaysWhy()
        {
            var slow = PerfBudget.Evaluate(Filled(1800, _ => 22.0).Summarize());           // 45 fps
            Assert.IsFalse(slow.Pass); StringAssert.Contains("average", slow.Headline);

            var stutter = PerfBudget.Evaluate(Filled(1800, i => i % 20 == 0 ? 40 : 15).Summarize());  // 5% janky frames
            Assert.IsFalse(stutter.Pass); StringAssert.Contains("janked", stutter.Headline);

            var hitchy = PerfBudget.Evaluate(Filled(1800, i => i % 300 == 0 ? 120 : 16).Summarize()); // 6 hitches in 30 s
            Assert.IsFalse(hitchy.Pass); StringAssert.Contains("hitches", hitchy.Headline);
        }

        [Test]
        public void Budget_TolerantOfAnOccasionalHitch()
        {
            // one 80 ms hitch in a minute of otherwise perfect frames is fine
            var v = PerfBudget.Evaluate(Filled(3600, i => i == 1000 ? 80 : 16.6).Summarize());
            Assert.IsTrue(v.Pass, v.Headline);
        }

        // ------------------------------------------------------------------ graphics policy

        [TestCase(8000, 8, GraphicsQuality.High)]
        [TestCase(3800, 8, GraphicsQuality.High)]   // a typical "4 GB" phone must stay on High
        [TestCase(2900, 8, GraphicsQuality.Low)]
        [TestCase(6000, 4, GraphicsQuality.Low)]
        [TestCase(0, 0, GraphicsQuality.High)]      // unknown hardware: do not punish
        public void Auto_PicksByHardware(int ramMb, int cores, GraphicsQuality expected) =>
            Assert.AreEqual(expected, GraphicsPolicy.Resolve(GraphicsQuality.Auto, ramMb, cores));

        [Test]
        public void ExplicitChoiceAlwaysWins_AndNeverResolvesToAuto()
        {
            Assert.AreEqual(GraphicsQuality.High, GraphicsPolicy.Resolve(GraphicsQuality.High, 1000, 2));
            Assert.AreEqual(GraphicsQuality.Low, GraphicsPolicy.Resolve(GraphicsQuality.Low, 12000, 8));
            foreach (GraphicsQuality q in Enum.GetValues(typeof(GraphicsQuality)))
                Assert.AreNotEqual(GraphicsQuality.Auto, GraphicsPolicy.Resolve(q, 4000, 8));
        }

        [Test]
        public void LowQuality_CutsTheExpensiveThings()
        {
            Assert.IsFalse(GraphicsPolicy.Shadows(GraphicsQuality.Low));
            Assert.IsFalse(GraphicsPolicy.Motes(GraphicsQuality.Low));
            Assert.AreEqual(0.5f, GraphicsPolicy.ParticleScale(GraphicsQuality.Low));
            Assert.IsTrue(GraphicsPolicy.Shadows(GraphicsQuality.High));
            Assert.AreEqual(1f, GraphicsPolicy.ParticleScale(GraphicsQuality.High));
        }

        // ------------------------------------------------------------------ adaptive downgrade

        static FrameSummary Window(double ms, int frames = 60)
        {
            var s = new FrameStats(200);
            for (int i = 0; i < frames; i++) s.Add(ms);
            return s.Summarize();
        }

        [Test]
        public void Adaptive_IgnoresStartupNoise_ThenNeedsAStreakOfBadSeconds()
        {
            var a = new AdaptiveQuality();
            for (int i = 0; i < AdaptiveQuality.WarmupWindowsToIgnore; i++) Assert.IsFalse(a.Report(Window(80)), "warm-up window " + i);
            for (int i = 0; i < AdaptiveQuality.BadWindowsInARow - 1; i++) Assert.IsFalse(a.Report(Window(80)));
            Assert.IsTrue(a.Report(Window(80)), "fourth consecutive bad second triggers the downgrade");
            Assert.IsTrue(a.Downgraded);
            Assert.IsFalse(a.Report(Window(80)), "fires exactly once");
        }

        [Test]
        public void Adaptive_AGoodSecondResetsTheStreak_SoOneHitchNeverTriggers()
        {
            var a = new AdaptiveQuality();
            for (int i = 0; i < AdaptiveQuality.WarmupWindowsToIgnore; i++) a.Report(Window(16));
            for (int round = 0; round < 20; round++)
            {
                Assert.IsFalse(a.Report(Window(80))); Assert.IsFalse(a.Report(Window(80))); Assert.IsFalse(a.Report(Window(80)));
                Assert.IsFalse(a.Report(Window(16)));
            }
            Assert.IsFalse(a.Downgraded);
        }

        [Test]
        public void Adaptive_NeverFiresOnASmoothGame_AndIgnoresTinyWindows()
        {
            var a = new AdaptiveQuality();
            for (int i = 0; i < 200; i++) Assert.IsFalse(a.Report(Window(16.6)));
            Assert.IsFalse(a.Report(Window(500, frames: 5)), "a window with almost no frames carries no information");
        }

        [Test]
        public void Adaptive_ResetStartsOver()
        {
            var a = new AdaptiveQuality();
            for (int i = 0; i < 20; i++) a.Report(Window(80));
            Assert.IsTrue(a.Downgraded);
            a.Reset();
            Assert.IsFalse(a.Downgraded);
        }
    }
}
