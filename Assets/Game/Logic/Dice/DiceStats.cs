using System;

namespace Ludo.Logic
{
    /// <summary>Plain serialisable counters (JsonUtility-friendly: public fields, arrays, no properties).</summary>
    [Serializable]
    public sealed class DiceStatsData
    {
        /// <summary>[seat * 6 + (face - 1)]</summary>
        public int[] SeatFaceCounts = new int[Board.SeatCount * 6];

        /// <summary>Longest run of consecutive non-six rolls, per seat.</summary>
        public int[] LongestSixGap = new int[Board.SeatCount];

        /// <summary>Non-six rolls since this seat last rolled a six.</summary>
        public int[] CurrentSixGap = new int[Board.SeatCount];

        public int FaceCount(int face)
        {
            int sum = 0;
            for (int s = 0; s < Board.SeatCount; s++) sum += SeatFaceCounts[s * 6 + face - 1];
            return sum;
        }

        public int SeatFaceCount(int seat, int face) => SeatFaceCounts[seat * 6 + face - 1];

        public int TotalRolls
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < SeatFaceCounts.Length; i++) sum += SeatFaceCounts[i];
                return sum;
            }
        }

        public int SeatTotalRolls(int seat)
        {
            int sum = 0;
            for (int f = 1; f <= 6; f++) sum += SeatFaceCounts[seat * 6 + f - 1];
            return sum;
        }

        /// <summary>Percentage (0-100) of all rolls that were this face; 0 when nothing was rolled.</summary>
        public double FacePercent(int face)
        {
            int total = TotalRolls;
            return total == 0 ? 0.0 : 100.0 * FaceCount(face) / total;
        }

        /// <summary>Repairs arrays of the wrong length (corrupt or older save files).</summary>
        public void Normalize()
        {
            if (SeatFaceCounts == null || SeatFaceCounts.Length != Board.SeatCount * 6) SeatFaceCounts = new int[Board.SeatCount * 6];
            if (LongestSixGap == null || LongestSixGap.Length != Board.SeatCount) LongestSixGap = new int[Board.SeatCount];
            if (CurrentSixGap == null || CurrentSixGap.Length != Board.SeatCount) CurrentSixGap = new int[Board.SeatCount];
        }

        internal void Record(int seat, int face)
        {
            SeatFaceCounts[seat * 6 + face - 1]++;
            if (face == 6)
            {
                CurrentSixGap[seat] = 0;
            }
            else
            {
                int gap = ++CurrentSixGap[seat];
                if (gap > LongestSixGap[seat]) LongestSixGap[seat] = gap;
            }
        }
    }

    /// <summary>
    /// Session + lifetime statistics. Write-only from the game's point of view:
    /// nothing in the rules engine or the bots can read these, so they cannot influence play.
    /// </summary>
    public sealed class DiceStats
    {
        public DiceStatsData Session { get; private set; } = new DiceStatsData();
        public DiceStatsData Lifetime { get; }

        public DiceStats() : this(new DiceStatsData()) { }

        public DiceStats(DiceStatsData lifetime)
        {
            Lifetime = lifetime ?? new DiceStatsData();
            Lifetime.Normalize();
        }

        public void ResetSession() => Session = new DiceStatsData();

        internal void Record(int seat, int face)
        {
            Session.Record(seat, face);
            Lifetime.Record(seat, face);
        }
    }
}
