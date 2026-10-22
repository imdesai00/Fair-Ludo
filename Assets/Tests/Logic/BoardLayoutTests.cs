using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Ludo.Logic.Tests
{
    [TestFixture]
    public class BoardLayoutTests
    {
        static double Dist(GridPoint a, GridPoint b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
        static string Key(GridPoint p) => $"{p.X:0.###},{p.Y:0.###}";

        [Test]
        public void Ring_Has52DistinctCellsInsideTheGrid()
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < Board.TrackLength; i++)
            {
                var p = BoardLayout.RingCell(i);
                Assert.That(p.X, Is.InRange(0, 14));
                Assert.That(p.Y, Is.InRange(0, 14));
                Assert.IsTrue(seen.Add(Key(p)), "duplicate ring cell " + i);
            }
        }

        [Test]
        public void Ring_ConsecutiveCellsTouch_OnlyFourDiagonalCornerSteps()
        {
            int diagonals = 0;
            for (int i = 0; i < Board.TrackLength; i++)
            {
                double d = Dist(BoardLayout.RingCell(i), BoardLayout.RingCell((i + 1) % Board.TrackLength));
                if (Math.Abs(d - 1.0) < 1e-6) continue;
                Assert.AreEqual(Math.Sqrt(2), d, 1e-6, "gap after ring " + i);
                diagonals++;
            }
            Assert.AreEqual(4, diagonals, "one corner cut per arm junction");
        }

        [Test]
        public void Ring_IsFourFoldRotationallySymmetric()
        {
            for (int i = 0; i < Board.SeatSpacing; i++)
                for (int q = 1; q < 4; q++)
                {
                    var a = BoardLayout.RingCell(i);
                    var b = BoardLayout.RingCell(i + q * Board.SeatSpacing);
                    // rotate a by q quarter turns CCW about (7,7) by hand
                    float x = a.X, y = a.Y;
                    for (int r = 0; r < q; r++) { float nx = 14 - y, ny = x; x = nx; y = ny; }
                    Assert.AreEqual(x, b.X, 1e-5);
                    Assert.AreEqual(y, b.Y, 1e-5);
                }
        }

        [Test]
        public void EachSeatEntersItsHomeColumnOrthogonallyFromItsLastRingSquare()
        {
            for (int seat = 0; seat < Board.SeatCount; seat++)
            {
                var last = BoardLayout.TokenPosition(seat, 0, Board.LastRingProgress);
                var firstColumn = BoardLayout.TokenPosition(seat, 0, Board.HomeColumnStart);
                Assert.AreEqual(1.0, Dist(last, firstColumn), 1e-6, "seat " + seat + " ring end -> column");
            }
        }

        [Test]
        public void ColumnsAreContiguousPrivateAndEndAtTheHomeSpot()
        {
            var ring = new HashSet<string>();
            for (int i = 0; i < Board.TrackLength; i++) ring.Add(Key(BoardLayout.RingCell(i)));

            var all = new HashSet<string>();
            for (int seat = 0; seat < Board.SeatCount; seat++)
            {
                for (int k = 0; k < BoardLayout.ColumnLength; k++)
                {
                    var c = BoardLayout.ColumnCell(seat, k);
                    Assert.IsFalse(ring.Contains(Key(c)), "column cell on the ring");
                    Assert.IsTrue(all.Add(Key(c)), "column cells overlap");
                    var next = k + 1 < BoardLayout.ColumnLength ? BoardLayout.ColumnCell(seat, k + 1) : BoardLayout.HomeSpot(seat);
                    Assert.AreEqual(1.0, Dist(c, next), 1e-6);
                }
            }
        }

        [Test]
        public void StartSquaresAreOnTheCorrectArms()
        {
            Assert.AreEqual(Key(new GridPoint(1, 6)), Key(BoardLayout.RingCell(0)));
            Assert.AreEqual(Key(new GridPoint(8, 1)), Key(BoardLayout.RingCell(13)));
            Assert.AreEqual(Key(new GridPoint(13, 8)), Key(BoardLayout.RingCell(26)));
            Assert.AreEqual(Key(new GridPoint(6, 13)), Key(BoardLayout.RingCell(39)));
        }

        [Test]
        public void EveryStepOfEveryTokenIsOneHop_ExceptTheReleaseJumpAndTheFinalTuck()
        {
            for (int seat = 0; seat < Board.SeatCount; seat++)
                for (int p = 0; p < Board.Home; p++)
                {
                    double d = Dist(BoardLayout.TokenPosition(seat, 0, p), BoardLayout.TokenPosition(seat, 0, p + 1));
                    Assert.That(d, Is.LessThanOrEqualTo(1.5), $"seat {seat} progress {p}->{p + 1}");
                }
        }

        [Test]
        public void BaseSlots_AreDistinctAndInsideTheirOwnCorner()
        {
            var seen = new HashSet<string>();
            for (int seat = 0; seat < Board.SeatCount; seat++)
            {
                var centre = BoardLayout.BaseCenter(seat);
                for (int t = 0; t < Board.TokensPerSeat; t++)
                {
                    var p = BoardLayout.BaseSlot(seat, t);
                    Assert.IsTrue(seen.Add(Key(p)));
                    Assert.That(Dist(p, centre), Is.LessThan(2.2));
                }
            }
            // Seat 0 is bottom-left, seat 2 top-right.
            Assert.That(BoardLayout.BaseCenter(0).X, Is.LessThan(7));
            Assert.That(BoardLayout.BaseCenter(0).Y, Is.LessThan(7));
            Assert.That(BoardLayout.BaseCenter(2).X, Is.GreaterThan(7));
            Assert.That(BoardLayout.BaseCenter(2).Y, Is.GreaterThan(7));
        }

        [Test]
        public void FinishedTokensOfOneSeatDoNotOverlap()
        {
            var seen = new HashSet<string>();
            for (int t = 0; t < 4; t++) Assert.IsTrue(seen.Add(Key(BoardLayout.TokenPosition(2, t, Board.Home))));
        }
    }
}
