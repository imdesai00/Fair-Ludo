using System;

namespace Ludo.Logic.Bots
{
    /// <summary>Scores a legal move for the current seat. Higher is better. Pure function of the visible board.</summary>
    public static class MoveEvaluator
    {
        public const float CaptureBase = 60f;
        public const float HomeBonus = 70f;
        public const float EnterHomeColumnBonus = 35f;
        public const float ReleaseBonus = 40f;
        public const float SafeLandingBonus = 20f;
        public const float DangerWeight = 1.3f;
        public const float ThreatBonus = 4f;

        /// <summary>Cost of losing a token beyond its progress: you need a 6 to bring it back.</summary>
        const int Tempo = 8;

        public static float Score(IGameView view, Move move, bool considerThreats)
        {
            int seat = view.CurrentSeat;
            float score = move.To - move.From; // raw progress (release counts as 1 square)

            if (move.IsCapture) score += CaptureBase + (move.CapturedProgress + Tempo * move.CaptureCount);
            if (move.ReachesHome) score += HomeBonus;
            if (move.IsRelease) score += ReleaseBonus;
            if (!Board.IsInHomeColumn(move.From) && Board.IsInHomeColumn(move.To)) score += EnterHomeColumnBonus;

            if (Board.IsOnRing(move.To) && view.Rules.SafeSquares && Board.IsSafeIndex(Board.RingIndex(seat, move.To)))
                score += SafeLandingBonus;

            if (!considerThreats) return score;

            float before = Board.IsOnRing(move.From) ? HitChance(view, seat, Board.RingIndex(seat, move.From)) : 0f;
            float after = Board.IsOnRing(move.To) ? HitChance(view, seat, Board.RingIndex(seat, move.To)) : 0f;

            // Leaving a threatened square is worth what we'd lose there; entering one costs what we'd lose here.
            score += DangerWeight * before * (move.From + Tempo);
            score -= DangerWeight * after * (move.To + Tempo);

            score += ThreatBonus * CountTargetsAhead(view, seat, move.To);
            return score;
        }

        /// <summary>
        /// Probability (0..1) that an opponent can capture on this ring square with their next roll.
        /// Counts distinct die faces that let some opponent token land here.
        /// </summary>
        public static float HitChance(IGameView view, int seat, int ringIndex)
        {
            if (view.Rules.SafeSquares && Board.IsSafeIndex(ringIndex)) return 0f;

            int faces = 0; // bit d-1 set => rolling d hits
            for (int s = 0; s < Board.SeatCount; s++)
            {
                if (s == seat || !view.IsSeatActive(s)) continue;
                for (int t = 0; t < Board.TokensPerSeat; t++)
                {
                    int p = view.GetProgress(s, t);
                    if (p == Board.InBase)
                    {
                        if (Board.StartIndex(s) == ringIndex) faces |= 1 << 5; // a 6 releases onto this square
                    }
                    else if (Board.IsOnRing(p))
                    {
                        int d = (ringIndex - Board.RingIndex(s, p) + Board.TrackLength) % Board.TrackLength;
                        if (d >= 1 && d <= 6 && p + d <= Board.LastRingProgress) faces |= 1 << (d - 1);
                    }
                }
            }
            return PopCount(faces) / 6f;
        }

        /// <summary>Opponent tokens 1-6 squares ahead of our landing square that we could hit next turn.</summary>
        static int CountTargetsAhead(IGameView view, int seat, int landingProgress)
        {
            if (!Board.IsOnRing(landingProgress)) return 0;
            int mine = Board.RingIndex(seat, landingProgress);
            int count = 0;
            for (int s = 0; s < Board.SeatCount; s++)
            {
                if (s == seat || !view.IsSeatActive(s)) continue;
                for (int t = 0; t < Board.TokensPerSeat; t++)
                {
                    int p = view.GetProgress(s, t);
                    if (!Board.IsOnRing(p)) continue;
                    int idx = Board.RingIndex(s, p);
                    if (view.Rules.SafeSquares && Board.IsSafeIndex(idx)) continue;
                    int d = (idx - mine + Board.TrackLength) % Board.TrackLength;
                    if (d >= 1 && d <= 6 && landingProgress + d <= Board.LastRingProgress) count++;
                }
            }
            return count;
        }

        static int PopCount(int v)
        {
            int n = 0;
            while (v != 0) { v &= v - 1; n++; }
            return n;
        }
    }
}
