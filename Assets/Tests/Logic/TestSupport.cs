using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Ludo.Logic.Tests
{
    /// <summary>Test-only helpers. RollResult's constructor is internal; this assembly is the one allowed to script rolls.</summary>
    internal static class T
    {
        public static RollResult R(int seat, int value) => new RollResult(seat, value);

        public static RuleSettings Rules(Action<RuleSettings> tweak = null)
        {
            var r = new RuleSettings();
            tweak?.Invoke(r);
            return r;
        }

        /// <summary>Builds a match, then teleports tokens: (seat, token, progress). Everything else stays in base.</summary>
        public static LudoGame Setup(RuleSettings rules, int players, int current, params (int seat, int token, int progress)[] at)
            => Setup(rules, players, current, null, at);

        public static LudoGame Setup(RuleSettings rules, int players, int current, int[] finishOrder, params (int seat, int token, int progress)[] at)
        {
            var s = new LudoGame(MatchConfig.ForPlayerCount(players, rules)).ToSnapshot();
            foreach (var a in at) s.Progress[Board.TokenSlot(a.seat, a.token)] = a.progress;
            s.CurrentSeat = current;
            if (finishOrder != null) s.FinishOrder = finishOrder;
            Assert.IsTrue(LudoGame.TryRestore(s, out LudoGame game), "test position must be a valid snapshot");
            return game;
        }

        public static bool Has(List<GameEvent> events, GameEventKind kind)
        {
            foreach (var e in events) if (e.Kind == kind) return true;
            return false;
        }

        public static int Count(List<GameEvent> events, GameEventKind kind)
        {
            int n = 0;
            foreach (var e in events) if (e.Kind == kind) n++;
            return n;
        }

        public static GameEvent First(List<GameEvent> events, GameEventKind kind)
        {
            foreach (var e in events) if (e.Kind == kind) return e;
            Assert.Fail("event not found: " + kind);
            return default;
        }

        public static void AssertSnapshotsEqual(GameSnapshot a, GameSnapshot b)
        {
            CollectionAssert.AreEqual(a.ActiveSeats, b.ActiveSeats);
            CollectionAssert.AreEqual(a.Progress, b.Progress);
            CollectionAssert.AreEqual(a.FinishOrder, b.FinishOrder);
            Assert.AreEqual(a.CurrentSeat, b.CurrentSeat);
            Assert.AreEqual(a.Phase, b.Phase);
            Assert.AreEqual(a.LastRoll, b.LastRoll);
            Assert.AreEqual(a.ConsecutiveSixes, b.ConsecutiveSixes);
            Assert.AreEqual(a.Rules.ExtraRollOnSix, b.Rules.ExtraRollOnSix);
            Assert.AreEqual(a.Rules.ThreeSixesForfeit, b.Rules.ThreeSixesForfeit);
            Assert.AreEqual(a.Rules.ExtraRollOnCapture, b.Rules.ExtraRollOnCapture);
            Assert.AreEqual(a.Rules.SafeSquares, b.Rules.SafeSquares);
            Assert.AreEqual(a.Rules.ExtraRollOnHome, b.Rules.ExtraRollOnHome);
            Assert.AreEqual(a.Rules.AutoMoveSingle, b.Rules.AutoMoveSingle);
        }
    }

    /// <summary>Goodness-of-fit helpers.</summary>
    internal static class ChiSquare
    {
        /// <summary>Critical values at p = 1e-6: a correct die fails one run in a million, so the test cannot go flaky.</summary>
        public const double Critical5Df = 35.888;
        public const double Critical25Df = 73.895;

        public static double Uniform(int[] counts)
        {
            long total = 0;
            foreach (int c in counts) total += c;
            double expected = (double)total / counts.Length;
            double chi = 0;
            foreach (int c in counts) chi += (c - expected) * (c - expected) / expected;
            return chi;
        }

        /// <summary>Independence of consecutive rolls: 6x6 table of (previous, next).</summary>
        public static double Independence(int[,] table)
        {
            int n = table.GetLength(0);
            var row = new double[n];
            var col = new double[n];
            double total = 0;
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++) { row[i] += table[i, j]; col[j] += table[i, j]; total += table[i, j]; }

            double chi = 0;
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    double expected = row[i] * col[j] / total;
                    chi += (table[i, j] - expected) * (table[i, j] - expected) / expected;
                }
            return chi;
        }

        public static int[,] Transitions(byte[] rolls)
        {
            var table = new int[6, 6];
            for (int i = 1; i < rolls.Length; i++) table[rolls[i - 1] - 1, rolls[i] - 1]++;
            return table;
        }

        public static int[] Faces(byte[] rolls)
        {
            var counts = new int[6];
            foreach (byte r in rolls) counts[r - 1]++;
            return counts;
        }
    }
}
