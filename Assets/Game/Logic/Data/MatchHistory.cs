using System;
using System.Collections.Generic;

namespace Ludo.Logic.Data
{
    /// <summary>One finished match, kept on the device.</summary>
    [Serializable]
    public sealed class MatchRecord
    {
        /// <summary>When it ended (UTC ticks). Supplied by the app: the logic layer never reads the clock.</summary>
        public long UtcTicks;
        public int Mode;                       // SetupMode
        public int[] Roles = new int[Board.SeatCount];   // SeatRole per seat
        /// <summary>Seats in finishing order, first place first.</summary>
        public int[] Order = new int[0];

        public int WinnerSeat => Order != null && Order.Length > 0 ? Order[0] : -1;

        public void Normalize()
        {
            if (Roles == null || Roles.Length != Board.SeatCount) Roles = new int[Board.SeatCount];
            if (Order == null) Order = new int[0];
            var clean = new List<int>();
            foreach (int s in Order) if (s >= 0 && s < Board.SeatCount && !clean.Contains(s)) clean.Add(s);
            Order = clean.ToArray();
        }

        /// <summary>1-based place of a seat, or 0 when it did not finish.</summary>
        public int PlaceOf(int seat) => Array.IndexOf(Order, seat) + 1;
    }

    /// <summary>The most recent matches, newest first, capped so the save file stays tiny.</summary>
    [Serializable]
    public sealed class MatchHistory
    {
        public const int MaxEntries = 50;
        public List<MatchRecord> Entries = new List<MatchRecord>();

        public void Normalize()
        {
            if (Entries == null) Entries = new List<MatchRecord>();
            Entries.RemoveAll(e => e == null);
            foreach (var e in Entries) e.Normalize();
            if (Entries.Count > MaxEntries) Entries.RemoveRange(MaxEntries, Entries.Count - MaxEntries);
        }

        public void Add(MatchRecord record)
        {
            if (record == null) throw new ArgumentNullException(nameof(record));
            record.Normalize();
            Entries.Insert(0, record);
            if (Entries.Count > MaxEntries) Entries.RemoveRange(MaxEntries, Entries.Count - MaxEntries);
        }

        public void Clear() => Entries.Clear();

        /// <summary>Builds a record from a finished game.</summary>
        public static MatchRecord Record(LudoGame finished, MatchSetup setup, long utcTicks)
        {
            var r = new MatchRecord { UtcTicks = utcTicks, Mode = setup.Mode, Roles = (int[])setup.Roles.Clone() };
            var order = new int[finished.FinishOrder.Count];
            for (int i = 0; i < order.Length; i++) order[i] = finished.FinishOrder[i];
            r.Order = order;
            return r;
        }

        public static string ModeName(MatchRecord r) => r.Mode == (int)SetupMode.VsBots ? "Vs Bots" : "Pass & Play";

        /// <summary>The seats as they were set up, enough to look names up (bot levels are not needed for names).</summary>
        static MatchSetup SetupOf(MatchRecord r) => new MatchSetup { Mode = r.Mode, Roles = (int[])r.Roles.Clone() };

        /// <summary>One-line summary for the history list. In Vs Bots it speaks to "you"; in Pass &amp; Play it names the winner.</summary>
        public static string Detail(MatchRecord r, string profileName, long nowTicks)
        {
            var setup = SetupOf(r);
            string ago = TimeAgo(nowTicks, r.UtcTicks);
            int players = 0;
            for (int s = 0; s < Board.SeatCount; s++) if (r.Roles[s] != (int)SeatRole.Empty) players++;

            if (r.Mode == (int)SetupMode.VsBots)
            {
                int place = r.PlaceOf(0);
                if (place == 1) return "You won! - " + ago;
                string winner = r.WinnerSeat >= 0 ? PlayerNames.For(setup, r.WinnerSeat, profileName) : "?";
                return (place > 0 ? "You finished " + Ordinal.Of(place) : "You did not finish") + " - " + winner + " won - " + ago;
            }
            string who = r.WinnerSeat >= 0 ? PlayerNames.For(setup, r.WinnerSeat, profileName) : "?";
            return who + " won - " + players + " players - " + ago;
        }

        /// <summary>"just now", "5 min ago", "3 h ago", "2 days ago", "over a month ago". Pure: both times are passed in.</summary>
        public static string TimeAgo(long nowTicks, long thenTicks)
        {
            long seconds = (nowTicks - thenTicks) / TimeSpan.TicksPerSecond;
            if (seconds < 0) return "just now";
            if (seconds < 60) return "just now";
            if (seconds < 3600) return (seconds / 60) + " min ago";
            if (seconds < 86400) return (seconds / 3600) + " h ago";
            long days = seconds / 86400;
            if (days == 1) return "yesterday";
            if (days < 30) return days + " days ago";
            return "over a month ago";
        }
    }
}
