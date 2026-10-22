namespace Ludo.Logic
{
    /// <summary>
    /// A die roll. The constructor is internal, so code outside this assembly
    /// (presentation, bots) cannot fabricate a roll - the only producer is DiceService.
    /// </summary>
    public readonly struct RollResult
    {
        public int Seat { get; }
        public int Value { get; }

        internal RollResult(int seat, int value)
        {
            Seat = seat;
            Value = value;
        }
    }
}
