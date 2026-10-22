namespace Ludo.Logic
{
    public readonly struct GridPoint
    {
        public readonly float X;
        public readonly float Y;
        public GridPoint(float x, float y) { X = x; Y = y; }
        public override string ToString() => $"({X:0.##},{Y:0.##})";
    }

    /// <summary>
    /// Maps a token's (seat, token, progress) to a point on the classic 15x15 cross board.
    /// Units: cell (c, r) has its centre at (c, r); y grows upward; the board centre is (7, 7).
    ///
    /// Only the first quarter of the ring is written down. The other three are rotated copies,
    /// so the board is symmetric by construction (and tests prove adjacency, uniqueness and entry points).
    /// Ring travel is counter-clockwise on screen. Seat 0 = bottom-left, 1 = bottom-right, 2 = top-right, 3 = top-left.
    /// </summary>
    public static class BoardLayout
    {
        public const int GridSize = 15;
        public const float Center = 7f;
        public const int ColumnLength = 5;

        // Ring squares 0..12, starting on seat 0's start square (second cell of the left arm's bottom row).
        static readonly int[,] Quarter =
        {
            { 1, 6 }, { 2, 6 }, { 3, 6 }, { 4, 6 }, { 5, 6 },
            { 6, 5 }, { 6, 4 }, { 6, 3 }, { 6, 2 }, { 6, 1 }, { 6, 0 },
            { 7, 0 }, { 8, 0 }
        };

        static readonly GridPoint[] Ring = BuildRing();
        static readonly GridPoint[] Columns = BuildColumns();

        // 90 degrees counter-clockwise around the board centre.
        static GridPoint Rotate(GridPoint p, int quarterTurns)
        {
            float x = p.X, y = p.Y;
            for (int i = 0; i < ((quarterTurns % 4) + 4) % 4; i++)
            {
                float nx = 2f * Center - y;
                float ny = x;
                x = nx; y = ny;
            }
            return new GridPoint(x, y);
        }

        /// <summary>Rotates a grid point 90 degrees counter-clockwise about the board centre, <paramref name="quarterTurns"/> times.</summary>
        public static GridPoint RotateAboutCenter(float x, float y, int quarterTurns) => Rotate(new GridPoint(x, y), quarterTurns);

        // Same rotation for a direction vector (no translation).
        static GridPoint RotateVector(float dx, float dy, int quarterTurns)
        {
            for (int i = 0; i < ((quarterTurns % 4) + 4) % 4; i++)
            {
                float nx = -dy;
                float ny = dx;
                dx = nx; dy = ny;
            }
            return new GridPoint(dx, dy);
        }

        static GridPoint[] BuildRing()
        {
            var ring = new GridPoint[Board.TrackLength];
            for (int i = 0; i < Board.TrackLength; i++)
            {
                int q = i / Board.SeatSpacing;
                int k = i % Board.SeatSpacing;
                ring[i] = Rotate(new GridPoint(Quarter[k, 0], Quarter[k, 1]), q);
            }
            return ring;
        }

        static GridPoint[] BuildColumns()
        {
            var cols = new GridPoint[Board.SeatCount * ColumnLength];
            for (int seat = 0; seat < Board.SeatCount; seat++)
                for (int k = 0; k < ColumnLength; k++)
                    cols[seat * ColumnLength + k] = Rotate(new GridPoint(1 + k, 7), seat);
            return cols;
        }

        public static GridPoint RingCell(int ringIndex) => Ring[ringIndex];

        /// <summary>k = 0..4, nearest the ring first.</summary>
        public static GridPoint ColumnCell(int seat, int k) => Columns[seat * ColumnLength + k];

        /// <summary>The centre-square cell a seat's column points at.</summary>
        public static GridPoint HomeSpot(int seat) => Rotate(new GridPoint(6, 7), seat);

        /// <summary>Where a token rests in its base (token 0..3), 2x2 inside the 6x6 corner.</summary>
        public static GridPoint BaseSlot(int seat, int token)
        {
            float x = 1.5f + 2f * (token & 1);
            float y = 1.5f + 2f * (token >> 1);
            return Rotate(new GridPoint(x, y), seat);
        }

        public static GridPoint BaseCenter(int seat) => Rotate(new GridPoint(2.5f, 2.5f), seat);

        public static GridPoint TokenPosition(int seat, int token, int progress)
        {
            if (progress == Board.InBase) return BaseSlot(seat, token);
            if (Board.IsOnRing(progress)) return Ring[Board.RingIndex(seat, progress)];
            if (Board.IsInHomeColumn(progress)) return ColumnCell(seat, progress - Board.HomeColumnStart);

            // Home: four tokens share the home cell in a small 2x2 cluster.
            var spot = HomeSpot(seat);
            var off = RotateVector(0.22f * ((token & 1) * 2 - 1), 0.22f * ((token >> 1) * 2 - 1), seat);
            return new GridPoint(spot.X + off.X, spot.Y + off.Y);
        }
    }
}
