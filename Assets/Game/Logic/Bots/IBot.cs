namespace Ludo.Logic.Bots
{
    /// <summary>
    /// A bot decides WHICH token to move. It receives a read-only view of the match and nothing else:
    /// no dice service, no roll history, no ability to roll.
    /// </summary>
    public interface IBot
    {
        /// <summary>Returns the Token index of one of view.LegalMoves. Only call in GamePhase.AwaitingMove.</summary>
        int ChooseToken(IGameView view);
    }
}
