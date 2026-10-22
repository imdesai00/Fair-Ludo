using System;

namespace Ludo.Logic
{
    /// <summary>
    /// Complete serialisable match state. Includes the LAST ROLL so that killing the app after a
    /// bad roll and relaunching cannot re-roll it: resume restores "rolled 3, choose a token".
    /// </summary>
    [Serializable]
    public sealed class GameSnapshot
    {
        public int Version = 1;
        public bool[] ActiveSeats;
        public RuleSettings Rules;
        public int[] Progress;
        public int CurrentSeat;
        public int Phase;
        public int LastRoll;
        public int ConsecutiveSixes;
        /// <summary>Seats in finishing order (index 0 = 1st place).</summary>
        public int[] FinishOrder;
    }
}
