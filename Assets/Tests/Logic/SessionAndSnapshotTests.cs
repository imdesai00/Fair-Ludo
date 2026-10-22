using System.Collections.Generic;
using NUnit.Framework;
using static Ludo.Logic.Tests.T;

namespace Ludo.Logic.Tests
{
    [TestFixture]
    public class SessionAndSnapshotTests
    {
        static GameSession NewSession(RuleSettings rules = null, int players = 4)
        {
            var game = new LudoGame(MatchConfig.ForPlayerCount(players, rules));
            return new GameSession(game, new DiceService(new DiceStats()));
        }

        // ---------------------------------------------------------------- input lock (fairness rule 4)

        [Test]
        public void SpammingTheRollButton_DrawsExactlyOneRoll()
        {
            var session = NewSession();
            int accepted = 0;
            for (int i = 0; i < 200; i++) if (session.TryRoll(out _)) accepted++;

            Assert.AreEqual(1, accepted);
            Assert.AreEqual(1, session.Dice.Stats.Session.TotalRolls, "refused taps never touch the dice");
        }

        [Test]
        public void AfterPlaybackEnds_NextRollIsAccepted()
        {
            var session = NewSession();
            Assert.IsTrue(session.TryRoll(out _));
            Assert.IsFalse(session.CanRoll);
            session.EndPlayback();
            Assert.IsTrue(session.CanRoll);
            Assert.IsTrue(session.TryRoll(out _));
            Assert.AreEqual(2, session.Dice.Stats.Session.TotalRolls);
        }

        [Test]
        public void MoveIsRefusedWhileBusy_AndWhenNotAwaitingMove()
        {
            var session = NewSession();
            Assert.IsFalse(session.TryMove(0, out _), "no roll yet");
            session.TryRoll(out _);
            Assert.IsFalse(session.TryMove(0, out _), "still busy");
        }

        [Test]
        public void StateChanged_FiresBeforePlayback_WithTheRollAlreadyRecorded()
        {
            var session = NewSession();
            int fired = 0;
            int rollsAtSave = -1;
            bool busyAtSave = false;
            session.StateChanged += s =>
            {
                fired++;
                rollsAtSave = s.Dice.Stats.Session.TotalRolls;
                busyAtSave = s.Busy;
                Assert.IsNotNull(s.Game.ToSnapshot());
            };

            session.TryRoll(out _);
            Assert.AreEqual(1, fired);
            Assert.AreEqual(1, rollsAtSave);
            Assert.IsTrue(busyAtSave, "saved while the animation is still pending");
        }

        [Test]
        public void SessionPlaysCompleteGamesWithRealDice()
        {
            for (int n = 0; n < 5; n++)
            {
                var session = NewSession(null, 2 + n % 3);
                var bot = Bots.BotFactory.Create(Bots.BotDifficulty.Medium, n);
                int guard = 0;
                while (session.Game.Phase != GamePhase.GameOver && guard++ < 100000)
                {
                    if (session.CanRoll) Assert.IsTrue(session.TryRoll(out _));
                    else if (session.CanMove) Assert.IsTrue(session.TryMove(bot.ChooseToken(session.Game), out _));
                    session.EndPlayback();
                }
                Assert.AreEqual(GamePhase.GameOver, session.Game.Phase, "game must terminate");
            }
        }

        // ---------------------------------------------------------------- save / resume

        [Test]
        public void Snapshot_MidDecision_RestoresExactly_IncludingTheRolledNumber()
        {
            var g = Setup(Rules(r => r.AutoMoveSingle = false), 4, 0, (0, 0, 10), (0, 1, 20));
            g.ApplyRoll(R(0, 3));

            var snap = g.ToSnapshot();
            Assert.IsTrue(LudoGame.TryRestore(snap, out LudoGame restored));

            Assert.AreEqual(GamePhase.AwaitingMove, restored.Phase);
            Assert.AreEqual(3, restored.LastRoll, "killing the app after a roll cannot reroll it");
            Assert.AreEqual(g.LegalMoves.Count, restored.LegalMoves.Count);
            AssertSnapshotsEqual(snap, restored.ToSnapshot());

            var a = g.ApplyMove(1);
            var b = restored.ApplyMove(1);
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++) Assert.AreEqual(a[i].ToString(), b[i].ToString());
        }

        [Test]
        public void Snapshot_SurvivesALongStreakOfSixes_WhenTheForfeitRuleIsOff()
        {
            var rules = Rules(r => { r.ThreeSixesForfeit = false; r.AutoMoveSingle = false; });
            var g = new LudoGame(MatchConfig.ForPlayerCount(4, rules));
            g.ApplyRoll(R(0, 6)); g.ApplyMove(0);
            for (int i = 0; i < 4; i++) { g.ApplyRoll(R(0, 6)); g.ApplyMove(0); }
            Assert.AreEqual(5, g.ConsecutiveSixes);

            Assert.IsTrue(LudoGame.TryRestore(g.ToSnapshot(), out LudoGame restored), "a legitimate save must always resume");
            Assert.AreEqual(5, restored.ConsecutiveSixes);
        }

        [Test]
        public void Snapshot_IsADeepCopy()
        {
            var g = new LudoGame(MatchConfig.ForPlayerCount(4));
            var snap = g.ToSnapshot();
            snap.Progress[0] = 30;
            snap.Rules.SafeSquares = false;
            Assert.AreEqual(Board.InBase, g.GetProgress(0, 0));
            Assert.IsTrue(g.Rules.SafeSquares);
        }

        [Test]
        public void Snapshot_RoundTripsAtEveryStepOfRandomGames()
        {
            var rng = new System.Random(99);
            for (int game = 0; game < 40; game++)
            {
                var g = new LudoGame(MatchConfig.ForPlayerCount(2 + game % 3, Rules(r => r.AutoMoveSingle = game % 2 == 0)));
                var bot = Bots.BotFactory.Create(Bots.BotDifficulty.Easy, game);
                int guard = 0;
                while (g.Phase != GamePhase.GameOver && guard++ < 50000)
                {
                    var snap = g.ToSnapshot();
                    Assert.IsTrue(LudoGame.TryRestore(snap, out LudoGame copy), "step " + guard);
                    AssertSnapshotsEqual(snap, copy.ToSnapshot());
                    Assert.AreEqual(g.LegalMoves.Count, copy.LegalMoves.Count);

                    if (g.Phase == GamePhase.AwaitingRoll) g.ApplyRoll(R(g.CurrentSeat, rng.Next(1, 7)));
                    else g.ApplyMove(bot.ChooseToken(g));
                }
                Assert.AreEqual(GamePhase.GameOver, g.Phase);
            }
        }

        [Test]
        public void CorruptSaves_AreRejectedWithoutThrowing()
        {
            var good = new LudoGame(MatchConfig.ForPlayerCount(4)).ToSnapshot();
            Assert.IsTrue(LudoGame.TryRestore(good, out _));

            var cases = new List<System.Action<GameSnapshot>>
            {
                s => s.Version = 2,
                s => s.Progress = new int[3],
                s => s.Progress[5] = 57,
                s => s.Progress[5] = -2,
                s => s.CurrentSeat = 7,
                s => s.Phase = 9,
                s => s.Phase = (int)GamePhase.AwaitingMove,        // move phase but no roll recorded
                s => s.ConsecutiveSixes = 3,
                s => s.FinishOrder = new[] { 0, 0 },
                s => s.FinishOrder = new[] { 0, 1, 2 },             // too many finishers for a live game
                s => s.Rules = null,
                s => s.ActiveSeats = new[] { true, false, false, false },
            };

            for (int i = 0; i < cases.Count; i++)
            {
                var s = new LudoGame(MatchConfig.ForPlayerCount(4)).ToSnapshot();
                cases[i](s);
                Assert.IsFalse(LudoGame.TryRestore(s, out LudoGame g), "case " + i);
                Assert.IsNull(g);
            }

            Assert.IsFalse(LudoGame.TryRestore(null, out _));

            // A token parked on a seat that is not playing is inconsistent.
            var ghost = new LudoGame(MatchConfig.ForPlayerCount(2)).ToSnapshot();
            ghost.Progress[Board.TokenSlot(1, 0)] = 5;
            Assert.IsFalse(LudoGame.TryRestore(ghost, out _));
        }

        [Test]
        public void AwaitingMoveSnapshot_WithNoLegalMoves_IsRejected()
        {
            var s = new LudoGame(MatchConfig.ForPlayerCount(4)).ToSnapshot();
            s.Phase = (int)GamePhase.AwaitingMove;
            s.LastRoll = 3; // everything in base: a 3 can't move anything
            Assert.IsFalse(LudoGame.TryRestore(s, out _));
        }
    }
}
