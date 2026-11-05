using System;
using System.Collections.Generic;

namespace Ludo.Logic
{
    public enum GamePhase { AwaitingRoll = 0, AwaitingMove = 1, GameOver = 2 }

    /// <summary>Read-only window onto a match. This is all a bot is ever given.</summary>
    public interface IGameView
    {
        RuleSettings Rules { get; }
        GamePhase Phase { get; }
        int CurrentSeat { get; }
        int LastRoll { get; }
        bool IsSeatActive(int seat);
        int GetProgress(int seat, int token);
        IReadOnlyList<Move> LegalMoves { get; }
    }

    /// <summary>
    /// The rules engine. Pure C#, no Unity, no randomness: it consumes RollResults (which only
    /// DiceService can create) and token choices, mutates state, and returns an ordered event list.
    /// </summary>
    public sealed class LudoGame : IGameView
    {
        readonly bool[] active;
        readonly RuleSettings rules;
        readonly int[] progress = new int[Board.SeatCount * Board.TokensPerSeat];
        readonly List<int> finishOrder = new List<int>();
        readonly List<Move> legal = new List<Move>(Board.TokensPerSeat);

        int currentSeat;
        GamePhase phase;
        int lastRoll;
        int consecutiveSixes;

        public LudoGame(MatchConfig config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            active = (bool[])config.ActiveSeats.Clone();
            rules = config.Rules.Clone();
            for (int i = 0; i < progress.Length; i++) progress[i] = Board.InBase;
            currentSeat = NextActiveSeatFrom(-1);
            phase = GamePhase.AwaitingRoll;
        }

        LudoGame(GameSnapshot s)
        {
            active = (bool[])s.ActiveSeats.Clone();
            rules = s.Rules.Clone();
            Array.Copy(s.Progress, progress, progress.Length);
            finishOrder.AddRange(s.FinishOrder);
            currentSeat = s.CurrentSeat;
            phase = (GamePhase)s.Phase;
            lastRoll = s.LastRoll;
            consecutiveSixes = s.ConsecutiveSixes;
        }

        public RuleSettings Rules => rules;
        public GamePhase Phase => phase;
        public int CurrentSeat => currentSeat;
        public int LastRoll => lastRoll;
        public int ConsecutiveSixes => consecutiveSixes;
        public IReadOnlyList<Move> LegalMoves => legal;
        public IReadOnlyList<int> FinishOrder => finishOrder;

        public int ActiveCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < active.Length; i++) if (active[i]) n++;
                return n;
            }
        }

        public bool IsSeatActive(int seat) => seat >= 0 && seat < Board.SeatCount && active[seat];

        public int GetProgress(int seat, int token) => progress[Board.TokenSlot(seat, token)];

        /// <summary>1-based placement, or 0 if the seat has not finished.</summary>
        public int GetRank(int seat) => finishOrder.IndexOf(seat) + 1;

        public int TokensHome(int seat)
        {
            int n = 0;
            for (int t = 0; t < Board.TokensPerSeat; t++) if (GetProgress(seat, t) == Board.Home) n++;
            return n;
        }

        // ---------------------------------------------------------------- actions

        public List<GameEvent> ApplyRoll(RollResult roll)
        {
            if (phase != GamePhase.AwaitingRoll) throw new InvalidOperationException("Not waiting for a roll.");
            if (roll.Seat != currentSeat) throw new ArgumentException("Roll belongs to a different seat.", nameof(roll));
            if (roll.Value < 1 || roll.Value > 6) throw new ArgumentException("Roll value must be 1..6.", nameof(roll));

            var events = new List<GameEvent>(8);
            lastRoll = roll.Value;
            events.Add(GameEvent.Rolled(currentSeat, lastRoll));

            consecutiveSixes = lastRoll == 6 ? consecutiveSixes + 1 : 0;
            if (rules.ThreeSixesForfeit && consecutiveSixes >= 3)
            {
                events.Add(GameEvent.ThreeSixes(currentSeat));
                AdvanceTurn(events);
                return events;
            }

            ComputeLegalMoves();
            if (legal.Count == 0)
            {
                events.Add(GameEvent.NoLegalMove(currentSeat, lastRoll));
                AdvanceTurn(events);
                return events;
            }

            if (rules.AutoMoveSingle && DistinctOutcomes() == 1)
            {
                ExecuteMove(legal[0], events);
                return events;
            }

            phase = GamePhase.AwaitingMove;
            return events;
        }

        public bool IsLegalToken(int token)
        {
            if (phase != GamePhase.AwaitingMove) return false;
            for (int i = 0; i < legal.Count; i++) if (legal[i].Token == token) return true;
            return false;
        }

        public List<GameEvent> ApplyMove(int token)
        {
            if (phase != GamePhase.AwaitingMove) throw new InvalidOperationException("Not waiting for a move.");
            for (int i = 0; i < legal.Count; i++)
            {
                if (legal[i].Token != token) continue;
                var events = new List<GameEvent>(8);
                ExecuteMove(legal[i], events);
                return events;
            }
            throw new ArgumentException("Token has no legal move for this roll.", nameof(token));
        }

        // ---------------------------------------------------------------- internals

        void ComputeLegalMoves()
        {
            legal.Clear();
            for (int t = 0; t < Board.TokensPerSeat; t++)
            {
                int from = progress[Board.TokenSlot(currentSeat, t)];
                int to;
                if (from == Board.Home) continue;
                if (from == Board.InBase)
                {
                    if (lastRoll != 6) continue;
                    to = 0;
                }
                else
                {
                    to = from + lastRoll;
                    if (to > Board.Home) continue; // exact roll needed to finish
                }

                CountVictims(currentSeat, to, out int count, out int victimProgress);
                legal.Add(new Move(t, from, to, count, victimProgress));
            }
        }

        // Tokens at the same progress are interchangeable, so they count as one choice.
        int DistinctOutcomes()
        {
            int distinct = 0;
            for (int i = 0; i < legal.Count; i++)
            {
                bool seen = false;
                for (int j = 0; j < i; j++) if (legal[j].From == legal[i].From) { seen = true; break; }
                if (!seen) distinct++;
            }
            return distinct;
        }

        void CountVictims(int seat, int landingProgress, out int count, out int victimProgress)
        {
            count = 0;
            victimProgress = 0;
            if (!Board.IsOnRing(landingProgress)) return;
            int index = Board.RingIndex(seat, landingProgress);
            if (rules.SafeSquares && Board.IsSafeIndex(index)) return;

            // Only the single most advanced opponent token on the square is killed.
            int slot = VictimSlot(seat, landingProgress);
            if (slot >= 0) { count = 1; victimProgress = progress[slot]; }
        }

        int VictimSlot(int seat, int landingProgress)
        {
            if (!Board.IsOnRing(landingProgress)) return -1;
            int index = Board.RingIndex(seat, landingProgress);
            if (rules.SafeSquares && Board.IsSafeIndex(index)) return -1;
            int best = -1, bestP = -1;
            for (int s = 0; s < Board.SeatCount; s++)
            {
                if (s == seat || !active[s]) continue;
                for (int t = 0; t < Board.TokensPerSeat; t++)
                {
                    int slot = Board.TokenSlot(s, t);
                    int p = progress[slot];
                    if (Board.IsOnRing(p) && Board.RingIndex(s, p) == index && p > bestP) { best = slot; bestP = p; }
                }
            }
            return best;
        }

        void ExecuteMove(Move move, List<GameEvent> events)
        {
            int seat = currentSeat;
            progress[Board.TokenSlot(seat, move.Token)] = move.To;
            legal.Clear();

            events.Add(move.IsRelease
                ? GameEvent.Released(seat, move.Token)
                : GameEvent.Moved(seat, move.Token, move.From, move.To));

            bool captured = false;
            if (move.CaptureCount > 0)
            {
                int index = Board.RingIndex(seat, move.To);
                int slot = VictimSlot(seat, move.To);
                if (slot >= 0)
                {
                    int s = slot / Board.TokensPerSeat, t = slot % Board.TokensPerSeat;
                    int p = progress[slot];
                    progress[slot] = Board.InBase;
                    events.Add(GameEvent.Captured(seat, move.Token, s, t, p, index));
                    captured = true;
                }
            }

            bool reachedHome = move.ReachesHome;
            if (reachedHome) events.Add(GameEvent.ReachedHome(seat, move.Token));

            bool finishedNow = false;
            if (reachedHome && TokensHome(seat) == Board.TokensPerSeat)
            {
                finishOrder.Add(seat);
                events.Add(GameEvent.Finished(seat, finishOrder.Count));
                finishedNow = true;

                if (finishOrder.Count >= ActiveCount - 1)
                {
                    // Everyone still playing is last by elimination.
                    for (int s = 0; s < Board.SeatCount; s++)
                    {
                        if (!active[s] || finishOrder.Contains(s)) continue;
                        finishOrder.Add(s);
                        events.Add(GameEvent.Finished(s, finishOrder.Count));
                    }
                    phase = GamePhase.GameOver;
                    events.Add(GameEvent.Over());
                    return;
                }
            }

            if (!finishedNow)
            {
                bool bySix = lastRoll == 6 && rules.ExtraRollOnSix;
                bool byCapture = captured && rules.ExtraRollOnCapture;
                bool byHome = reachedHome && rules.ExtraRollOnHome;
                if (bySix || byCapture || byHome)
                {
                    var reason = bySix ? ExtraRollReason.Six : byCapture ? ExtraRollReason.Capture : ExtraRollReason.Home;
                    events.Add(GameEvent.Extra(seat, reason));
                    phase = GamePhase.AwaitingRoll;
                    return;
                }
            }

            AdvanceTurn(events);
        }

        void AdvanceTurn(List<GameEvent> events)
        {
            int from = currentSeat;
            int next = from;
            do { next = (next + 1) % Board.SeatCount; }
            while (!active[next] || finishOrder.Contains(next));

            consecutiveSixes = 0;
            currentSeat = next;
            phase = GamePhase.AwaitingRoll;
            legal.Clear();
            events.Add(GameEvent.Turn(from, next));
        }

        int NextActiveSeatFrom(int seat)
        {
            for (int i = 1; i <= Board.SeatCount; i++)
            {
                int s = (seat + i + Board.SeatCount) % Board.SeatCount;
                if (active[s]) return s;
            }
            throw new InvalidOperationException("No active seats.");
        }

        // ---------------------------------------------------------------- persistence

        public GameSnapshot ToSnapshot() => new GameSnapshot
        {
            Version = 1,
            ActiveSeats = (bool[])active.Clone(),
            Rules = rules.Clone(),
            Progress = (int[])progress.Clone(),
            CurrentSeat = currentSeat,
            Phase = (int)phase,
            LastRoll = lastRoll,
            ConsecutiveSixes = consecutiveSixes,
            FinishOrder = finishOrder.ToArray()
        };

        /// <summary>Rebuilds a match from a save. Returns false (never throws) for a corrupt or inconsistent save.</summary>
        public static bool TryRestore(GameSnapshot s, out LudoGame game)
        {
            game = null;
            if (!IsStructurallyValid(s)) return false;

            var candidate = new LudoGame(s);
            if (candidate.phase == GamePhase.AwaitingMove)
            {
                candidate.ComputeLegalMoves();
                if (candidate.legal.Count == 0) return false;
            }
            game = candidate;
            return true;
        }

        static bool IsStructurallyValid(GameSnapshot s)
        {
            if (s == null || s.Version != 1 || s.Rules == null) return false;
            if (s.ActiveSeats == null || s.ActiveSeats.Length != Board.SeatCount) return false;
            if (s.Progress == null || s.Progress.Length != Board.SeatCount * Board.TokensPerSeat) return false;
            if (s.FinishOrder == null) return false;

            int activeCount = 0;
            for (int i = 0; i < Board.SeatCount; i++) if (s.ActiveSeats[i]) activeCount++;
            if (activeCount < 2) return false;

            for (int seat = 0; seat < Board.SeatCount; seat++)
                for (int t = 0; t < Board.TokensPerSeat; t++)
                {
                    int p = s.Progress[Board.TokenSlot(seat, t)];
                    if (p < Board.InBase || p > Board.Home) return false;
                    if (!s.ActiveSeats[seat] && p != Board.InBase) return false;
                }

            if (s.Phase < 0 || s.Phase > 2) return false;
            if (s.CurrentSeat < 0 || s.CurrentSeat >= Board.SeatCount || !s.ActiveSeats[s.CurrentSeat]) return false;
            if (s.ConsecutiveSixes < 0 || (s.Rules.ThreeSixesForfeit && s.ConsecutiveSixes > 2)) return false;
            if (s.Phase == (int)GamePhase.AwaitingMove && (s.LastRoll < 1 || s.LastRoll > 6)) return false;

            var seen = new bool[Board.SeatCount];
            for (int i = 0; i < s.FinishOrder.Length; i++)
            {
                int seat = s.FinishOrder[i];
                if (seat < 0 || seat >= Board.SeatCount || !s.ActiveSeats[seat] || seen[seat]) return false;
                seen[seat] = true;
            }

            bool over = s.Phase == (int)GamePhase.GameOver;
            if (over && s.FinishOrder.Length != activeCount) return false;
            if (!over && (s.FinishOrder.Length > activeCount - 2 || seen[s.CurrentSeat])) return false;
            return true;
        }
    }
}
