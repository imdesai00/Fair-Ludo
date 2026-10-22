using System;
using Ludo.Logic.Bots;
using NUnit.Framework;

namespace Ludo.Logic.Tests
{
    /// <summary>Deterministic game runner. Rolls come from a seeded generator via the test-only RollResult constructor.</summary>
    internal static class Simulator
    {
        public sealed class Result
        {
            public LudoGame Game;
            public int Turns;
        }

        public static Result Play(MatchConfig config, IBot[] botBySeat, int rollSeed, bool checkInvariants = true, int maxSteps = 200000)
        {
            var game = new LudoGame(config);
            var rolls = new Random(rollSeed);
            int steps = 0;
            while (game.Phase != GamePhase.GameOver)
            {
                if (steps++ > maxSteps) Assert.Fail("game did not terminate");
                if (game.Phase == GamePhase.AwaitingRoll)
                    game.ApplyRoll(new RollResult(game.CurrentSeat, rolls.Next(1, 7)));
                else
                    game.ApplyMove(botBySeat[game.CurrentSeat].ChooseToken(game));
                if (checkInvariants) Invariants.Check(game);
            }
            return new Result { Game = game, Turns = steps };
        }
    }

    internal static class Invariants
    {
        public static void Check(LudoGame g)
        {
            var seen = new System.Collections.Generic.Dictionary<int, int>(); // ring index -> bitmask of seats
            for (int seat = 0; seat < Board.SeatCount; seat++)
            {
                for (int t = 0; t < Board.TokensPerSeat; t++)
                {
                    int p = g.GetProgress(seat, t);
                    Assert.That(p, Is.InRange(Board.InBase, Board.Home));
                    if (!g.IsSeatActive(seat)) Assert.AreEqual(Board.InBase, p, "inactive seat holds a token");
                    if (!Board.IsOnRing(p)) continue;
                    int idx = Board.RingIndex(seat, p);
                    seen.TryGetValue(idx, out int mask);
                    seen[idx] = mask | (1 << seat);
                }
            }

            foreach (var kv in seen)
            {
                bool mixed = (kv.Value & (kv.Value - 1)) != 0; // more than one colour on the square
                if (!mixed) continue;
                Assert.IsTrue(g.Rules.SafeSquares && Board.IsSafeIndex(kv.Key),
                    $"rival tokens coexist on unsafe square {kv.Key}");
            }

            if (g.Rules.ThreeSixesForfeit) Assert.That(g.ConsecutiveSixes, Is.InRange(0, 2));
            Assert.AreEqual(g.Phase == GamePhase.GameOver, g.FinishOrder.Count == g.ActiveCount);

            if (g.Phase == GamePhase.AwaitingMove)
            {
                Assert.That(g.LegalMoves.Count, Is.GreaterThan(0));
                foreach (var m in g.LegalMoves)
                {
                    Assert.AreEqual(m.IsRelease ? 0 : m.From + g.LastRoll, m.To);
                    Assert.That(m.To, Is.LessThanOrEqualTo(Board.Home));
                }
            }
            else
            {
                Assert.AreEqual(0, g.LegalMoves.Count);
            }

            for (int i = 0; i < g.FinishOrder.Count; i++)
                Assert.AreEqual(i + 1, g.GetRank(g.FinishOrder[i]));
        }
    }
}
