using System;
using System.Security.Cryptography;

namespace Ludo.Logic
{
    /// <summary>
    /// The ONLY producer of dice values in the game - humans and bots alike.
    ///
    /// Fairness contract:
    ///  - Uniform, unbiased: RandomNumberGenerator.GetInt32 uses rejection sampling, no modulo bias.
    ///  - Not seedable, not injectable: there is deliberately no constructor that accepts a random source.
    ///  - The only input is the seat, and it is used for bookkeeping AFTER the value is drawn.
    ///    No board state, timing, history or player type is visible here.
    /// </summary>
    public sealed class DiceService
    {
        readonly DiceStats stats;

        public DiceService(DiceStats stats)
        {
            this.stats = stats ?? throw new ArgumentNullException(nameof(stats));
        }

        public DiceStats Stats => stats;

        public RollResult Roll(int seat)
        {
            if (seat < 0 || seat >= Board.SeatCount) throw new ArgumentOutOfRangeException(nameof(seat));

            int value = RandomNumberGenerator.GetInt32(1, 7); // [1, 7) -> 1..6
            stats.Record(seat, value);
            return new RollResult(seat, value);
        }
    }
}
