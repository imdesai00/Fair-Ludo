using System;
using Ludo.Logic.Bots;
using NUnit.Framework;
using static Ludo.Logic.Tests.T;

namespace Ludo.Logic.Tests
{
    [TestFixture]
    public class BotTests
    {
        static RuleSettings Manual() => Rules(r => r.AutoMoveSingle = false);

        /// <summary>Position, then roll, leaving the game awaiting a decision for seat 0.</summary>
        static LudoGame Decision(int roll, params (int seat, int token, int progress)[] at)
        {
            var g = Setup(Manual(), 4, 0, at);
            g.ApplyRoll(R(0, roll));
            Assert.AreEqual(GamePhase.AwaitingMove, g.Phase);
            return g;
        }

        static IBot Hard(int seed = 1) => BotFactory.Create(BotDifficulty.Hard, seed);

        // ---------------------------------------------------------------- Hard: each priority in isolation

        [Test]
        public void Hard_CapturesWhenItCan()
        {
            // token0 7 -> 10 hits seat1@49 (ring 10); token1 48 -> 51 would only enter the home column.
            var g = Decision(3, (0, 0, 7), (0, 1, 48), (1, 0, 49));
            for (int seed = 0; seed < 20; seed++) Assert.AreEqual(0, Hard(seed).ChooseToken(g));
        }

        [Test]
        public void Hard_PrefersCapturingOverReleasing()
        {
            var g = Decision(6, (0, 0, 4), (1, 0, 49)); // 4 + 6 = ring 10 = capture; tokens 1-3 could be released
            Assert.AreEqual(0, Hard().ChooseToken(g));
        }

        [Test]
        public void Hard_FinishesATokenRatherThanAdvancingAnother()
        {
            var g = Decision(3, (0, 0, 53), (0, 1, 5));
            Assert.AreEqual(0, Hard().ChooseToken(g));
        }

        [Test]
        public void Hard_ReleasesATokenOnASixWhenNothingBetterExists()
        {
            var g = Decision(6, (0, 0, 10));
            Assert.That(Hard().ChooseToken(g), Is.GreaterThan(0), "any of the three base tokens is a release; token 0 is the one already out");
        }

        [Test]
        public void Hard_RunsAwayFromATokenThreateningIt()
        {
            // seat1@ring17 is 3 behind our token0@ring20. Same raw progress either way, so only safety separates them.
            var g = Decision(5, (0, 0, 20), (0, 1, 30), (1, 0, 4));
            for (int seed = 0; seed < 20; seed++) Assert.AreEqual(0, Hard(seed).ChooseToken(g));
        }

        [Test]
        public void Hard_DoesNotStepOutOfASafeSquareIntoRange()
        {
            // token0 sits on a star with seat1 on the same square. Moving 3 lands 3 in front of it; token1 is free to move.
            var g = Decision(3, (0, 0, 8), (0, 1, 30), (1, 0, 47));
            for (int seed = 0; seed < 20; seed++) Assert.AreEqual(1, Hard(seed).ChooseToken(g));
        }

        [Test]
        public void ThreatModel_HonoursTheSafeSquareToggle()
        {
            // seat1 progress 45 = ring 6, two squares behind the star at ring 8.
            var on = Setup(Manual(), 4, 0, (1, 0, 45));
            var off = Setup(Rules(r => { r.AutoMoveSingle = false; r.SafeSquares = false; }), 4, 0, (1, 0, 45));

            Assert.AreEqual(0f, Bots.MoveEvaluator.HitChance(on, 0, 8), "star square is safe");
            Assert.AreEqual(1f / 6f, Bots.MoveEvaluator.HitChance(off, 0, 8), 1e-6, "a 2 hits it when stars are not safe");
            Assert.AreEqual(1f / 6f, Bots.MoveEvaluator.HitChance(on, 0, 9), 1e-6, "ordinary square 3 ahead of the rival");
            Assert.AreEqual(0f, Bots.MoveEvaluator.HitChance(on, 0, 5), "squares behind a rival are never hit by it");
            Assert.AreEqual(0f, Bots.MoveEvaluator.HitChance(on, 0, 14), "more than 6 away");
        }

        [Test]
        public void ThreatModel_CountsDistinctFacesNotTokens_AndIgnoresOvershootIntoHomeColumn()
        {
            // Two rival tokens on the same square threaten with the same face: still 1/6.
            var g = Setup(Manual(), 4, 0, (1, 0, 45), (1, 1, 45));
            Assert.AreEqual(1f / 6f, Bots.MoveEvaluator.HitChance(g, 0, 9), 1e-6);

            // Rival at progress 49 (ring 10) is about to turn into its home column, so it cannot reach ring 14 (49+4 > 50).
            var h = Setup(Manual(), 4, 0, (1, 0, 49));
            Assert.AreEqual(0f, Bots.MoveEvaluator.HitChance(h, 0, 14));
        }

        // A rival still in base threatens its own start square with a 6 - only visible when safe squares are off.
        [Test]
        public void ThreatModel_RivalInBaseThreatensItsStartSquareWithASix()
        {
            var off = Setup(Rules(r => { r.AutoMoveSingle = false; r.SafeSquares = false; }), 4, 0);
            Assert.AreEqual(1f / 6f, Bots.MoveEvaluator.HitChance(off, 0, Board.StartIndex(1)), 1e-6);
        }

        // ---------------------------------------------------------------- difficulty gradient in decisions

        static double Rate(BotDifficulty d, LudoGame g, Func<int, bool> good, int trials = 6000)
        {
            var bot = BotFactory.Create(d, 4242);
            int hits = 0;
            for (int i = 0; i < trials; i++) if (good(bot.ChooseToken(g))) hits++;
            return (double)hits / trials;
        }

        [Test]
        public void Easy_IsMostlyUniformlyRandom()
        {
            var g = Decision(2, (0, 0, 10), (0, 1, 20), (0, 2, 30));
            var bot = BotFactory.Create(BotDifficulty.Easy, 11);
            var picks = new int[4];
            for (int i = 0; i < 6000; i++) picks[bot.ChooseToken(g)]++;
            for (int t = 0; t < 3; t++)
                Assert.That(picks[t] / 6000.0, Is.InRange(0.29, 0.37), "token " + t);
            Assert.AreEqual(0, picks[3]);
        }

        [Test]
        public void CaptureRate_RisesWithDifficulty()
        {
            // Two options: a capture (token0) and a plain move (token1).
            var g = Decision(3, (0, 0, 7), (0, 1, 20), (1, 0, 49));
            double easy = Rate(BotDifficulty.Easy, g, t => t == 0);
            double medium = Rate(BotDifficulty.Medium, g, t => t == 0);
            double hard = Rate(BotDifficulty.Hard, g, t => t == 0);

            Assert.That(easy, Is.InRange(0.50, 0.68), "easy " + easy);
            Assert.That(medium, Is.InRange(0.80, 0.95), "medium " + medium);
            Assert.AreEqual(1.0, hard, "hard never misses a capture");
            Assert.That(easy, Is.LessThan(medium));
            Assert.That(medium, Is.LessThan(hard));
        }

        [Test]
        public void MediumIsBlindToDanger_HardIsNot()
        {
            var g = Decision(3, (0, 0, 8), (0, 1, 30), (1, 0, 47)); // token0 would step into range
            double medium = Rate(BotDifficulty.Medium, g, t => t == 0);
            double hard = Rate(BotDifficulty.Hard, g, t => t == 0);
            Assert.That(medium, Is.GreaterThan(0.2), "medium walks into danger a fair share of the time");
            Assert.AreEqual(0.0, hard);
        }

        // ---------------------------------------------------------------- plumbing

        [Test]
        public void SameSeed_SameDecisions()
        {
            var g = Decision(2, (0, 0, 10), (0, 1, 20), (0, 2, 30));
            foreach (var d in new[] { BotDifficulty.Easy, BotDifficulty.Medium, BotDifficulty.Hard })
            {
                var a = BotFactory.Create(d, 5);
                var b = BotFactory.Create(d, 5);
                for (int i = 0; i < 200; i++) Assert.AreEqual(a.ChooseToken(g), b.ChooseToken(g));
            }
        }

        [Test]
        public void BotsRefuseToDecideWithoutAMoveToMake()
        {
            var g = new LudoGame(MatchConfig.ForPlayerCount(4));
            foreach (var d in new[] { BotDifficulty.Easy, BotDifficulty.Medium, BotDifficulty.Hard })
                Assert.Throws<InvalidOperationException>(() => BotFactory.Create(d, 1).ChooseToken(g));
        }

        [Test]
        public void EveryBotAlwaysReturnsALegalToken()
        {
            foreach (var d in new[] { BotDifficulty.Easy, BotDifficulty.Medium, BotDifficulty.Hard })
            {
                var rng = new Random(3);
                for (int game = 0; game < 30; game++)
                {
                    var g = new LudoGame(MatchConfig.ForPlayerCount(2 + game % 3, Manual()));
                    var bot = BotFactory.Create(d, game);
                    int guard = 0;
                    while (g.Phase != GamePhase.GameOver && guard++ < 50000)
                    {
                        if (g.Phase == GamePhase.AwaitingRoll) { g.ApplyRoll(R(g.CurrentSeat, rng.Next(1, 7))); continue; }
                        int token = bot.ChooseToken(g);
                        Assert.IsTrue(g.IsLegalToken(token));
                        g.ApplyMove(token);
                    }
                }
            }
        }
    }
}
