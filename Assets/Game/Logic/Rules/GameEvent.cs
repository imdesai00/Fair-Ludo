namespace Ludo.Logic
{
    public enum GameEventKind
    {
        /// <summary>Seat rolled Value.</summary>
        Rolled,
        /// <summary>Seat had no legal move for the roll; turn passes.</summary>
        NoLegalMove,
        /// <summary>Third six in a row: nothing moves, turn passes.</summary>
        ThreeSixesForfeit,
        /// <summary>Seat/Token left base onto its start square.</summary>
        TokenReleased,
        /// <summary>Seat/Token moved From -> To (progress values; hop once per square).</summary>
        TokenMoved,
        /// <summary>Seat/Token captured OtherSeat/OtherToken (victim progress in From, ring index in Value).</summary>
        TokenCaptured,
        TokenReachedHome,
        /// <summary>Seat finished with rank Value (1-based).</summary>
        PlayerFinished,
        /// <summary>Seat rolls again. Value is an ExtraRollReason.</summary>
        ExtraRoll,
        /// <summary>Turn moved from Seat to OtherSeat.</summary>
        TurnChanged,
        GameOver
    }

    public enum ExtraRollReason { Six = 0, Capture = 1, Home = 2 }

    /// <summary>
    /// Everything the presentation layer needs to animate, in order. The engine has already
    /// applied the state change; events are a replay script, not a request.
    /// </summary>
    public readonly struct GameEvent
    {
        public GameEventKind Kind { get; }
        public int Seat { get; }
        public int Token { get; }
        public int From { get; }
        public int To { get; }
        public int OtherSeat { get; }
        public int OtherToken { get; }
        public int Value { get; }

        GameEvent(GameEventKind kind, int seat, int token, int from, int to, int otherSeat, int otherToken, int value)
        {
            Kind = kind;
            Seat = seat;
            Token = token;
            From = from;
            To = to;
            OtherSeat = otherSeat;
            OtherToken = otherToken;
            Value = value;
        }

        internal static GameEvent Rolled(int seat, int value) => new GameEvent(GameEventKind.Rolled, seat, -1, 0, 0, -1, -1, value);
        internal static GameEvent NoLegalMove(int seat, int value) => new GameEvent(GameEventKind.NoLegalMove, seat, -1, 0, 0, -1, -1, value);
        internal static GameEvent ThreeSixes(int seat) => new GameEvent(GameEventKind.ThreeSixesForfeit, seat, -1, 0, 0, -1, -1, 6);
        internal static GameEvent Released(int seat, int token) => new GameEvent(GameEventKind.TokenReleased, seat, token, Board.InBase, 0, -1, -1, 0);
        internal static GameEvent Moved(int seat, int token, int from, int to) => new GameEvent(GameEventKind.TokenMoved, seat, token, from, to, -1, -1, 0);
        internal static GameEvent Captured(int seat, int token, int victimSeat, int victimToken, int victimProgress, int ringIndex) =>
            new GameEvent(GameEventKind.TokenCaptured, seat, token, victimProgress, Board.InBase, victimSeat, victimToken, ringIndex);
        internal static GameEvent ReachedHome(int seat, int token) => new GameEvent(GameEventKind.TokenReachedHome, seat, token, 0, Board.Home, -1, -1, 0);
        internal static GameEvent Finished(int seat, int rank) => new GameEvent(GameEventKind.PlayerFinished, seat, -1, 0, 0, -1, -1, rank);
        internal static GameEvent Extra(int seat, ExtraRollReason reason) => new GameEvent(GameEventKind.ExtraRoll, seat, -1, 0, 0, -1, -1, (int)reason);
        internal static GameEvent Turn(int from, int to) => new GameEvent(GameEventKind.TurnChanged, from, -1, 0, 0, to, -1, 0);
        internal static GameEvent Over() => new GameEvent(GameEventKind.GameOver, -1, -1, 0, 0, -1, -1, 0);

        public override string ToString() =>
            $"{Kind} seat={Seat} token={Token} from={From} to={To} other={OtherSeat}/{OtherToken} value={Value}";
    }
}
