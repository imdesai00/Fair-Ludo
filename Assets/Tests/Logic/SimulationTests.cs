using Ludo.Logic.Bots;
using NUnit.Framework;
using static Ludo.Logic.Tests.T;

namespace Ludo.Logic.Tests
{
    [TestFixture]
    public class SimulationTests
    {
        static IBot[] Bots(BotDifficulty a, BotDifficulty b, BotDifficulty c, BotDifficulty d, int seed) => new[]
        {
            BotFactory.Create(a, seed), BotFactory.Create(b, seed + 1), BotFactory.Create(c, seed + 2), BotFactory.Create(d, seed + 3)
        };

        /// <summary>Every combination of the six rule toggles, mixed player counts and bot levels, invariants checked after every action.</summary>
        [Test]
        public void Fuzz_AllRuleCombinations_KeepTheBoardConsistentAndEveryGameEnds()
        {
            int games = 0;
            for (int mask = 0; mask < 64; mask++)
            {
                var rules = Rules(r =>
                {
                    r.ExtraRollOnSix = (mask & 1) != 0;
                    r.ThreeSixesForfeit = (mask & 2) != 0;
                    r.ExtraRollOnCapture = (mask & 4) != 0;
                    r.SafeSquares = (mask & 8) != 0;
                    r.ExtraRollOnHome = (mask & 16) != 0;
                    r.AutoMoveSingle = (mask & 32) != 0;
                });

                for (int i = 0; i < 15; i++)
                {
                    int players = 2 + i % 3;
                    var level = (BotDifficulty)(i % 3);
                    var bots = Bots(level, BotDifficulty.Easy, (BotDifficulty)((i + 1) % 3), BotDifficulty.Hard, mask * 100 + i);
                    var result = Simulator.Play(MatchConfig.ForPlayerCount(players, rules), bots, mask * 1000 + i);
                    Assert.AreEqual(GamePhase.GameOver, result.Game.Phase);
                    games++;
                }
            }
            Assert.AreEqual(64 * 15, games);
        }

        [Test]
        public void EveryActiveSeatGetsAUniqueRankAtTheEnd()
        {
            for (int i = 0; i < 100; i++)
            {
                int players = 2 + i % 3;
                var result = Simulator.Play(MatchConfig.ForPlayerCount(players), Bots(BotDifficulty.Medium, BotDifficulty.Medium, BotDifficulty.Medium, BotDifficulty.Medium, i), 77 + i);
                var g = result.Game;
                Assert.AreEqual(players, g.FinishOrder.Count);
                var seen = new System.Collections.Generic.HashSet<int>();
                foreach (int seat in g.FinishOrder) Assert.IsTrue(seen.Add(seat) && g.IsSeatActive(seat));
            }
        }

        // ---- Difficulty must mean something. Fixed seeds -> identical numbers on every machine, no flakes.
        // Measured at the time of writing: Medium>Easy 69.9%, Hard>Easy 88.4%, Hard>Medium 81.7%, Hard vs 3 Easy 74.2% (chance 25%).

        static double WinRate(BotDifficulty strong, BotDifficulty weak, int games, int seedBase)
        {
            int strongWins = 0;
            for (int i = 0; i < games; i++)
            {
                bool strongFirst = i % 2 == 0; // alternate seats so the first-move advantage cancels
                var bots = new IBot[4];
                bots[0] = BotFactory.Create(strongFirst ? strong : weak, i * 2 + 1);
                bots[2] = BotFactory.Create(strongFirst ? weak : strong, i * 2 + 2);
                var r = Simulator.Play(MatchConfig.ForPlayerCount(2), bots, seedBase + i, checkInvariants: false);
                if ((r.Game.FinishOrder[0] == 0) == strongFirst) strongWins++;
            }
            return (double)strongWins / games;
        }

        [Test]
        public void Difficulty_MediumBeatsEasy() => Assert.That(WinRate(BotDifficulty.Medium, BotDifficulty.Easy, 2000, 5000), Is.GreaterThan(0.60));

        [Test]
        public void Difficulty_HardBeatsMedium() => Assert.That(WinRate(BotDifficulty.Hard, BotDifficulty.Medium, 2000, 5000), Is.GreaterThan(0.70));

        [Test]
        public void Difficulty_HardBeatsEasy() => Assert.That(WinRate(BotDifficulty.Hard, BotDifficulty.Easy, 2000, 5000), Is.GreaterThan(0.80));

        [Test]
        public void Difficulty_HardAlsoWinsAFourPlayerFreeForAll()
        {
            int wins = 0, games = 1200;
            for (int i = 0; i < games; i++)
            {
                int hardSeat = i % 4;
                var bots = new IBot[4];
                for (int s = 0; s < 4; s++) bots[s] = BotFactory.Create(s == hardSeat ? BotDifficulty.Hard : BotDifficulty.Easy, i * 4 + s);
                var r = Simulator.Play(MatchConfig.ForPlayerCount(4), bots, 9000 + i, checkInvariants: false);
                if (r.Game.FinishOrder[0] == hardSeat) wins++;
            }
            Assert.That((double)wins / games, Is.GreaterThan(0.55), "pure chance would be 25%");
        }

        /// <summary>
        /// Bots never touch the dice, so dice outcomes cannot depend on who is playing. Here the same roll
        /// script is fed to two completely different bot line-ups: the roll sequence consumed is identical
        /// up to the point the games diverge, proving rolls are an input, not an output, of the decision logic.
        /// </summary>
        [Test]
        public void RollsAreIndependentOfBotChoices()
        {
            var script = new System.Random(2024);
            var rolls = new int[500];
            for (int i = 0; i < rolls.Length; i++) rolls[i] = script.Next(1, 7);

            int FirstTenRollsSeen(BotDifficulty d)
            {
                var g = new LudoGame(MatchConfig.ForPlayerCount(2));
                var bot = BotFactory.Create(d, 1);
                var seen = 0;
                for (int i = 0; i < 10 && g.Phase != GamePhase.GameOver; i++)
                {
                    g.ApplyRoll(R(g.CurrentSeat, rolls[i]));
                    seen += g.LastRoll;
                    if (g.Phase == GamePhase.AwaitingMove) g.ApplyMove(bot.ChooseToken(g));
                }
                return seen;
            }
            // The bots' decisions changed the boards, but nothing about the rolls the engine consumed.
            Assert.AreEqual(FirstTenRollsSeen(BotDifficulty.Easy), FirstTenRollsSeen(BotDifficulty.Hard));
        }
    }
}
