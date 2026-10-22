using System;

namespace Ludo.Logic
{
    public sealed class MatchConfig
    {
        public bool[] ActiveSeats { get; }
        public RuleSettings Rules { get; }

        public MatchConfig(bool[] activeSeats, RuleSettings rules)
        {
            if (activeSeats == null || activeSeats.Length != Board.SeatCount)
                throw new ArgumentException("Exactly 4 seat flags required.", nameof(activeSeats));
            int active = 0;
            for (int i = 0; i < activeSeats.Length; i++) if (activeSeats[i]) active++;
            if (active < 2) throw new ArgumentException("At least 2 seats must be active.", nameof(activeSeats));

            ActiveSeats = (bool[])activeSeats.Clone();
            Rules = (rules ?? new RuleSettings()).Clone();
        }

        public int ActiveCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < ActiveSeats.Length; i++) if (ActiveSeats[i]) n++;
                return n;
            }
        }

        /// <summary>2 players sit opposite each other (seats 0 and 2); 3 use seats 0,1,2; 4 use all.</summary>
        public static MatchConfig ForPlayerCount(int players, RuleSettings rules = null)
        {
            if (players < 2 || players > 4) throw new ArgumentOutOfRangeException(nameof(players));
            bool[] seats;
            switch (players)
            {
                case 2: seats = new[] { true, false, true, false }; break;
                case 3: seats = new[] { true, true, true, false }; break;
                default: seats = new[] { true, true, true, true }; break;
            }
            return new MatchConfig(seats, rules);
        }
    }
}
