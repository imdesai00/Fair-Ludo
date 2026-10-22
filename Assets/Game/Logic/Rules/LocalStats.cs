using System;
using System.Collections.Generic;

namespace Ludo.Logic
{
    /// <summary>On-device gameplay statistics. Plain fields so JsonUtility can persist them. Dice stats are separate (DiceStats).</summary>
    [Serializable]
    public sealed class LocalStatsData
    {
        public int MatchesPlayed;
        /// <summary>First places, indexed by seat (= colour).</summary>
        public int[] WinsBySeat = new int[Board.SeatCount];
        public int[] CapturesBySeat = new int[Board.SeatCount];
        public int[] TimesCapturedBySeat = new int[Board.SeatCount];

        public int TotalCaptures
        {
            get { int n = 0; foreach (int c in CapturesBySeat) n += c; return n; }
        }

        public int TotalWins
        {
            get { int n = 0; foreach (int c in WinsBySeat) n += c; return n; }
        }

        public void Normalize()
        {
            if (WinsBySeat == null || WinsBySeat.Length != Board.SeatCount) WinsBySeat = new int[Board.SeatCount];
            if (CapturesBySeat == null || CapturesBySeat.Length != Board.SeatCount) CapturesBySeat = new int[Board.SeatCount];
            if (TimesCapturedBySeat == null || TimesCapturedBySeat.Length != Board.SeatCount) TimesCapturedBySeat = new int[Board.SeatCount];
            if (MatchesPlayed < 0) MatchesPlayed = 0;
        }

        public void Reset()
        {
            MatchesPlayed = 0;
            WinsBySeat = new int[Board.SeatCount];
            CapturesBySeat = new int[Board.SeatCount];
            TimesCapturedBySeat = new int[Board.SeatCount];
        }

        /// <summary>
        /// Counts what happened. Called once per batch of engine events, in the same step as the save,
        /// so resuming an interrupted match can never count anything twice.
        /// </summary>
        public void Record(IEnumerable<GameEvent> events)
        {
            Normalize();
            foreach (var e in events)
            {
                switch (e.Kind)
                {
                    case GameEventKind.TokenCaptured:
                        CapturesBySeat[e.Seat]++;
                        TimesCapturedBySeat[e.OtherSeat]++;
                        break;
                    case GameEventKind.PlayerFinished:
                        if (e.Value == 1) WinsBySeat[e.Seat]++;
                        break;
                    case GameEventKind.GameOver:
                        MatchesPlayed++;
                        break;
                }
            }
        }
    }
}
