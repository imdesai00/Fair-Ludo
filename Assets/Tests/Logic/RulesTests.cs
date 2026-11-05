using System;
using NUnit.Framework;
using static Ludo.Logic.Tests.T;

namespace Ludo.Logic.Tests
{
    [TestFixture]
    public class RulesTests
    {
        static RuleSettings Manual() => Rules(r => r.AutoMoveSingle = false);

        // ---------------------------------------------------------------- geometry

        [Test]
        public void SafeSquares_AreStartsAndStars()
        {
            var safe = new[] { 0, 8, 13, 21, 26, 34, 39, 47 };
            for (int i = 0; i < Board.TrackLength; i++)
                Assert.AreEqual(Array.IndexOf(safe, i) >= 0, Board.IsSafeIndex(i), "ring " + i);
        }

        [Test]
        public void RingIndex_WrapsAroundForLaterSeats()
        {
            Assert.AreEqual(13, Board.RingIndex(1, 0));
            Assert.AreEqual(0, Board.RingIndex(1, 39));
            Assert.AreEqual(37, Board.RingIndex(3, 50));
            Assert.AreEqual(11, Board.RingIndex(0, 11));
        }

        // ---------------------------------------------------------------- basic flow

        [Test]
        public void NewGame_StartsWithFirstActiveSeatAwaitingRoll()
        {
            var g = new LudoGame(MatchConfig.ForPlayerCount(2));
            Assert.AreEqual(0, g.CurrentSeat);
            Assert.AreEqual(GamePhase.AwaitingRoll, g.Phase);
            Assert.IsTrue(g.IsSeatActive(2));
            Assert.IsFalse(g.IsSeatActive(1));
        }

        [Test]
        public void NonSixWithAllTokensInBase_PassesTheTurn()
        {
            var g = new LudoGame(MatchConfig.ForPlayerCount(4));
            var ev = g.ApplyRoll(R(0, 4));
            Assert.IsTrue(Has(ev, GameEventKind.NoLegalMove));
            Assert.AreEqual(1, g.CurrentSeat);
            Assert.AreEqual(GamePhase.AwaitingRoll, g.Phase);
        }

        [Test]
        public void TwoPlayerGame_AlternatesBetweenOppositeSeats()
        {
            var g = new LudoGame(MatchConfig.ForPlayerCount(2));
            g.ApplyRoll(R(0, 2));
            Assert.AreEqual(2, g.CurrentSeat);
            g.ApplyRoll(R(2, 2));
            Assert.AreEqual(0, g.CurrentSeat);
        }

        [Test]
        public void SixWithAllInBase_AutoReleasesAndRollsAgain()
        {
            var g = new LudoGame(MatchConfig.ForPlayerCount(4));
            var ev = g.ApplyRoll(R(0, 6));
            Assert.AreEqual(0, g.GetProgress(0, 0), "lowest-index base token is released");
            Assert.AreEqual(Board.InBase, g.GetProgress(0, 1));
            Assert.IsTrue(Has(ev, GameEventKind.TokenReleased));
            Assert.AreEqual((int)ExtraRollReason.Six, First(ev, GameEventKind.ExtraRoll).Value);
            Assert.AreEqual(0, g.CurrentSeat);
            Assert.AreEqual(GamePhase.AwaitingRoll, g.Phase);
        }

        [Test]
        public void SixWithAutoMoveOff_OffersAllFourBaseTokens()
        {
            var g = new LudoGame(MatchConfig.ForPlayerCount(4, Manual()));
            g.ApplyRoll(R(0, 6));
            Assert.AreEqual(GamePhase.AwaitingMove, g.Phase);
            Assert.AreEqual(4, g.LegalMoves.Count);
        }

        [Test]
        public void ExtraRollOnSixOff_SixDoesNotRepeatTheTurn()
        {
            var g = new LudoGame(MatchConfig.ForPlayerCount(4, Rules(r => r.ExtraRollOnSix = false)));
            g.ApplyRoll(R(0, 6));
            Assert.AreEqual(1, g.CurrentSeat);
        }

        [Test]
        public void SeveralChoices_WaitForThePlayer()
        {
            var g = Setup(null, 4, 0, (0, 0, 10), (0, 1, 20));
            g.ApplyRoll(R(0, 3));
            Assert.AreEqual(GamePhase.AwaitingMove, g.Phase);
            Assert.AreEqual(2, g.LegalMoves.Count);

            var ev = g.ApplyMove(1);
            Assert.AreEqual(23, g.GetProgress(0, 1));
            Assert.AreEqual(10, g.GetProgress(0, 0));
            Assert.AreEqual(1, g.CurrentSeat);
            Assert.IsTrue(Has(ev, GameEventKind.TokenMoved));
        }

        [Test]
        public void IdenticalTokens_CountAsOneChoiceAndAutoMoveTheFirst()
        {
            var g = Setup(null, 4, 0, (0, 0, 10), (0, 1, 10));
            g.ApplyRoll(R(0, 4));
            Assert.AreEqual(14, g.GetProgress(0, 0));
            Assert.AreEqual(10, g.GetProgress(0, 1));
        }

        [Test]
        public void IllegalInput_IsRejected()
        {
            var g = Setup(Manual(), 4, 0, (0, 0, 10), (0, 1, 20));
            Assert.Throws<InvalidOperationException>(() => g.ApplyMove(0), "no roll yet");
            Assert.Throws<ArgumentException>(() => g.ApplyRoll(R(1, 3)), "wrong seat");
            Assert.Throws<ArgumentException>(() => g.ApplyRoll(default), "forged zero roll");
            g.ApplyRoll(R(0, 3));
            Assert.Throws<InvalidOperationException>(() => g.ApplyRoll(R(0, 3)), "already rolled");
            Assert.Throws<ArgumentException>(() => g.ApplyMove(2), "token in base cannot move on a 3");
            Assert.IsFalse(g.IsLegalToken(2));
            Assert.IsTrue(g.IsLegalToken(0));
        }

        // ---------------------------------------------------------------- sixes

        [Test]
        public void ThirdSixInARow_ForfeitsTheTurnAndTheSixIsNotPlayed()
        {
            var g = new LudoGame(MatchConfig.ForPlayerCount(4, Manual()));
            g.ApplyRoll(R(0, 6)); g.ApplyMove(0);              // release
            g.ApplyRoll(R(0, 6)); g.ApplyMove(0);              // 0 -> 6
            Assert.AreEqual(6, g.GetProgress(0, 0));

            var ev = g.ApplyRoll(R(0, 6));                     // third six
            Assert.IsTrue(Has(ev, GameEventKind.ThreeSixesForfeit));
            Assert.AreEqual(6, g.GetProgress(0, 0), "third six moves nothing");
            Assert.AreEqual(1, g.CurrentSeat);
            Assert.AreEqual(0, g.ConsecutiveSixes);
        }

        [Test]
        public void NonSixBreaksTheSixStreak()
        {
            var g = new LudoGame(MatchConfig.ForPlayerCount(4, Manual()));
            g.ApplyRoll(R(0, 6)); g.ApplyMove(0);
            g.ApplyRoll(R(0, 6)); g.ApplyMove(0);              // 0 -> 6, two sixes banked
            g.ApplyRoll(R(0, 2)); g.ApplyMove(0);              // 6 -> 8, turn passes
            Assert.AreEqual(1, g.CurrentSeat);
            g.ApplyRoll(R(1, 3));
            g.ApplyRoll(R(2, 3));
            g.ApplyRoll(R(3, 3));
            Assert.AreEqual(0, g.CurrentSeat);
            var ev = g.ApplyRoll(R(0, 6));
            Assert.IsFalse(Has(ev, GameEventKind.ThreeSixesForfeit), "streak restarted");
        }

        [Test]
        public void ThreeSixesToggleOff_ThirdSixPlaysNormally()
        {
            var rules = Rules(r => { r.ThreeSixesForfeit = false; r.AutoMoveSingle = false; });
            var g = new LudoGame(MatchConfig.ForPlayerCount(4, rules));
            g.ApplyRoll(R(0, 6)); g.ApplyMove(0);
            g.ApplyRoll(R(0, 6)); g.ApplyMove(0);
            var ev = g.ApplyRoll(R(0, 6));
            Assert.IsFalse(Has(ev, GameEventKind.ThreeSixesForfeit));
            Assert.AreEqual(GamePhase.AwaitingMove, g.Phase);
        }

        // ---------------------------------------------------------------- capture

        // seat0 progress 7 + 3 = ring 10; seat1 progress 49 = ring (13+49)%52 = 10 (plain square)
        static LudoGame CaptureSetup(RuleSettings rules) => Setup(rules, 4, 0, (0, 0, 7), (1, 0, 49));

        [Test]
        public void Capture_SendsVictimToBaseAndGrantsExtraRoll()
        {
            var g = CaptureSetup(null);
            var ev = g.ApplyRoll(R(0, 3));

            Assert.AreEqual(10, g.GetProgress(0, 0));
            Assert.AreEqual(Board.InBase, g.GetProgress(1, 0));
            var cap = First(ev, GameEventKind.TokenCaptured);
            Assert.AreEqual(0, cap.Seat);
            Assert.AreEqual(1, cap.OtherSeat);
            Assert.AreEqual(49, cap.From, "victim progress is reported so the UI can hop the token back");
            Assert.AreEqual(10, cap.Value, "ring index of the capture");
            Assert.AreEqual((int)ExtraRollReason.Capture, First(ev, GameEventKind.ExtraRoll).Value);
            Assert.AreEqual(0, g.CurrentSeat);
        }

        [Test]
        public void Capture_ExtraRollToggleOff_PassesTheTurn()
        {
            var g = CaptureSetup(Rules(r => r.ExtraRollOnCapture = false));
            g.ApplyRoll(R(0, 3));
            Assert.AreEqual(Board.InBase, g.GetProgress(1, 0));
            Assert.AreEqual(1, g.CurrentSeat);
        }

        [Test]
        public void Capture_KillsOnlyTheMostAdvancedOpposingToken()
        {
            // pile on ring 10: seat1 tokens at 49 (x2) and seat2 token at 36 (26+36=62%52=10)
            var g = Setup(null, 4, 0, (0, 0, 7), (1, 0, 49), (1, 1, 49), (2, 0, 36));
            var ev = g.ApplyRoll(R(0, 3));
            Assert.AreEqual(1, Count(ev, GameEventKind.TokenCaptured));
            Assert.AreEqual(Board.InBase, g.GetProgress(1, 0)); // most advanced (first on a tie)
            Assert.AreEqual(49, g.GetProgress(1, 1));
            Assert.AreEqual(36, g.GetProgress(2, 0));
        }

        [Test]
        public void Capture_MixedPile_KillsTheHighestProgressAcrossColours()
        {
            var g = Setup(null, 4, 0, (0, 0, 7), (1, 0, 40), (2, 0, 36)); // ring 3+... both land on ring 10
            var ev = g.ApplyRoll(R(0, 3));
            // seat1 progress p sits on (13+p)%52; 40 -> 1, so only seat2 (36 -> 10) is on the square
            Assert.AreEqual(1, Count(ev, GameEventKind.TokenCaptured));
            Assert.AreEqual(Board.InBase, g.GetProgress(2, 0));
            Assert.AreEqual(40, g.GetProgress(1, 0));
        }

        [Test]
        public void Capture_NeverHitsYourOwnTokens()
        {
            var g = Setup(Manual(), 4, 0, (0, 0, 7), (0, 1, 10));
            g.ApplyRoll(R(0, 3));
            g.ApplyMove(0);
            Assert.AreEqual(10, g.GetProgress(0, 1));
            Assert.AreEqual(10, g.GetProgress(0, 0));
        }

        [Test]
        public void SafeStarSquare_BlocksCapture_WhenEnabled()
        {
            // seat0 5 + 3 = ring 8 (star); seat1 progress 47 = ring (13+47)%52 = 8
            var g = Setup(null, 4, 0, (0, 0, 5), (1, 0, 47));
            var ev = g.ApplyRoll(R(0, 3));
            Assert.IsFalse(Has(ev, GameEventKind.TokenCaptured));
            Assert.AreEqual(47, g.GetProgress(1, 0));
            Assert.AreEqual(1, g.CurrentSeat, "no capture bonus, not a six");
        }

        [Test]
        public void SafeSquaresToggleOff_StarSquareIsCapturable()
        {
            var g = Setup(Rules(r => r.SafeSquares = false), 4, 0, (0, 0, 5), (1, 0, 47));
            g.ApplyRoll(R(0, 3));
            Assert.AreEqual(Board.InBase, g.GetProgress(1, 0));
        }

        [Test]
        public void ReleasingOntoAnOccupiedStartSquare_IsSafeWhenEnabled_DeadlyWhenNot()
        {
            // seat1 progress 39 = ring 0 = seat0's start square
            var safe = Setup(null, 4, 0, (1, 0, 39));
            var ev = safe.ApplyRoll(R(0, 6));
            Assert.IsFalse(Has(ev, GameEventKind.TokenCaptured));
            Assert.AreEqual(39, safe.GetProgress(1, 0));

            var open = Setup(Rules(r => r.SafeSquares = false), 4, 0, (1, 0, 39));
            open.ApplyRoll(R(0, 6));
            Assert.AreEqual(Board.InBase, open.GetProgress(1, 0));
        }

        [Test]
        public void HomeColumn_IsPrivate()
        {
            // seat0 progress 52 would alias ring 0 if the engine forgot the column is off the ring.
            // seat1 progress 38 = ring 51, rolls 1 -> ring 0 with safe squares off.
            var g = Setup(Rules(r => r.SafeSquares = false), 4, 1, (0, 0, 52), (1, 0, 38));
            var ev = g.ApplyRoll(R(1, 1));
            Assert.IsFalse(Has(ev, GameEventKind.TokenCaptured));
            Assert.AreEqual(52, g.GetProgress(0, 0));
        }

        // ---------------------------------------------------------------- home

        [Test]
        public void ExactRollIsRequiredToReachHome()
        {
            var g = Setup(null, 4, 0, (0, 0, 54));
            var ev = g.ApplyRoll(R(0, 3));
            Assert.IsTrue(Has(ev, GameEventKind.NoLegalMove), "54 + 3 overshoots");
            Assert.AreEqual(54, g.GetProgress(0, 0));
            Assert.AreEqual(1, g.CurrentSeat);

            var g2 = Setup(null, 4, 0, (0, 0, 54));
            g2.ApplyRoll(R(0, 2));
            Assert.AreEqual(Board.Home, g2.GetProgress(0, 0));
        }

        [Test]
        public void ReachingHome_GrantsExtraRoll_UnlessToggledOff()
        {
            var on = Setup(Manual(), 4, 0, (0, 0, 53), (0, 1, 5));
            on.ApplyRoll(R(0, 3));
            var ev = on.ApplyMove(0);
            Assert.IsTrue(Has(ev, GameEventKind.TokenReachedHome));
            Assert.AreEqual(0, on.CurrentSeat);
            Assert.AreEqual((int)ExtraRollReason.Home, First(ev, GameEventKind.ExtraRoll).Value);

            var off = Setup(Rules(r => { r.ExtraRollOnHome = false; r.AutoMoveSingle = false; }), 4, 0, (0, 0, 53), (0, 1, 5));
            off.ApplyRoll(R(0, 3));
            off.ApplyMove(0);
            Assert.AreEqual(1, off.CurrentSeat);
        }

        [Test]
        public void HomeColumnMovesAreLegalButNeverCapture()
        {
            var g = Setup(Manual(), 4, 0, (0, 0, 49), (0, 1, 10));
            g.ApplyRoll(R(0, 4)); // 49 -> 53 (into column)
            Assert.AreEqual(2, g.LegalMoves.Count);
            Assert.AreEqual(0, g.LegalMoves[0].CaptureCount);
        }

        // ---------------------------------------------------------------- finishing

        static (int, int, int)[] HomeTokens(int seat, int count)
        {
            var list = new (int, int, int)[count];
            for (int i = 0; i < count; i++) list[i] = (seat, i, Board.Home);
            return list;
        }

        [Test]
        public void FinishingWithASix_DoesNotGrantAnExtraRoll()
        {
            var g = Setup(null, 4, 0, (0, 0, Board.Home), (0, 1, Board.Home), (0, 2, Board.Home), (0, 3, 50));
            var ev = g.ApplyRoll(R(0, 6));
            Assert.AreEqual(1, First(ev, GameEventKind.PlayerFinished).Value);
            Assert.IsFalse(Has(ev, GameEventKind.ExtraRoll));
            Assert.AreEqual(1, g.CurrentSeat);
            Assert.AreEqual(GamePhase.AwaitingRoll, g.Phase);
            Assert.AreEqual(1, g.GetRank(0));
        }

        [Test]
        public void FinishedSeats_AreSkippedInTurnOrder()
        {
            // seat 1 already finished; seat 0 passes the turn.
            var placements = new[]
            {
                (1, 0, Board.Home), (1, 1, Board.Home), (1, 2, Board.Home), (1, 3, Board.Home)
            };
            var g = Setup(null, 4, 0, new[] { 1 }, placements);
            g.ApplyRoll(R(0, 2));
            Assert.AreEqual(2, g.CurrentSeat);
        }

        [Test]
        public void FourPlayerGame_EndsWhenThirdPlayerFinishes_AndLastSeatIsFourth()
        {
            var placements = new[]
            {
                (1, 0, Board.Home), (1, 1, Board.Home), (1, 2, Board.Home), (1, 3, Board.Home),
                (2, 0, Board.Home), (2, 1, Board.Home), (2, 2, Board.Home), (2, 3, Board.Home),
                (0, 0, Board.Home), (0, 1, Board.Home), (0, 2, Board.Home), (0, 3, 55),
                (3, 0, 20)
            };
            var g = Setup(null, 4, 0, new[] { 1, 2 }, placements);
            var ev = g.ApplyRoll(R(0, 1));

            Assert.AreEqual(GamePhase.GameOver, g.Phase);
            Assert.IsTrue(Has(ev, GameEventKind.GameOver));
            CollectionAssert.AreEqual(new[] { 1, 2, 0, 3 }, g.FinishOrder);
            Assert.AreEqual(1, g.GetRank(1));
            Assert.AreEqual(3, g.GetRank(0));
            Assert.AreEqual(4, g.GetRank(3));
            Assert.Throws<InvalidOperationException>(() => g.ApplyRoll(R(0, 1)));
        }

        [Test]
        public void TwoPlayerGame_EndsAtFirstFinisher()
        {
            var g = Setup(null, 2, 0, (0, 0, Board.Home), (0, 1, Board.Home), (0, 2, Board.Home), (0, 3, 55), (2, 0, 30));
            var ev = g.ApplyRoll(R(0, 1));
            Assert.AreEqual(GamePhase.GameOver, g.Phase);
            Assert.AreEqual(1, g.GetRank(0));
            Assert.AreEqual(2, g.GetRank(2));
            Assert.AreEqual(2, Count(ev, GameEventKind.PlayerFinished));
        }

        // ---------------------------------------------------------------- config

        [Test]
        public void MatchConfig_RejectsNonsense()
        {
            Assert.Throws<ArgumentException>(() => new MatchConfig(new[] { true, false, false, false }, null));
            Assert.Throws<ArgumentException>(() => new MatchConfig(new[] { true, true }, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => MatchConfig.ForPlayerCount(1));
            Assert.Throws<ArgumentOutOfRangeException>(() => MatchConfig.ForPlayerCount(5));
        }

        [Test]
        public void RulesAreCopiedIntoTheMatch_LaterEditsDoNotLeakIn()
        {
            var rules = new RuleSettings();
            var g = new LudoGame(MatchConfig.ForPlayerCount(4, rules));
            rules.SafeSquares = false;
            Assert.IsTrue(g.Rules.SafeSquares);
        }
    }
}
