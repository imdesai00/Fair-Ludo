namespace Ludo.Logic
{
    /// <summary>
    /// Board geometry as pure arithmetic. A token's position is its PROGRESS:
    ///   -1      in base
    ///   0..50   on the shared 52-square ring (0 = the owner's start square)
    ///   51..55  in the owner's private home column
    ///   56      home (finished)
    /// A token covers 51 ring squares; the ring square just behind its own start is never visited by the owner.
    /// Seats are numbered clockwise; seat s starts at ring index 13*s.
    /// </summary>
    public static class Board
    {
        public const int SeatCount = 4;
        public const int TokensPerSeat = 4;
        public const int TrackLength = 52;
        public const int SeatSpacing = 13;

        public const int InBase = -1;
        public const int LastRingProgress = 50;
        public const int HomeColumnStart = 51;
        public const int Home = 56;

        /// <summary>Star squares sit 8 squares after each start square.</summary>
        public const int StarOffset = 8;

        public static int StartIndex(int seat) => seat * SeatSpacing;

        public static bool IsOnRing(int progress) => progress >= 0 && progress <= LastRingProgress;

        public static bool IsInHomeColumn(int progress) => progress >= HomeColumnStart && progress < Home;

        /// <summary>Ring index (0..51) of a token. Only meaningful when IsOnRing(progress).</summary>
        public static int RingIndex(int seat, int progress) => (StartIndex(seat) + progress) % TrackLength;

        /// <summary>Start squares (0,13,26,39) and star squares (8,21,34,47).</summary>
        public static bool IsSafeIndex(int ringIndex)
        {
            int m = ringIndex % SeatSpacing;
            return m == 0 || m == StarOffset;
        }

        public static int TokenSlot(int seat, int token) => seat * TokensPerSeat + token;
    }
}
