using System;
using System.Collections.Generic;

namespace Ludo.Logic
{
    /// <summary>
    /// Glue between DiceService and LudoGame, and the single gate for player input.
    ///
    /// Why this exists: the engine applies a roll instantly but the 3D dice takes ~1.5s to tumble.
    /// Without a lock, a second tap would draw (and burn) another roll. The presentation layer calls
    /// EndPlayback() when the animation queue for the returned events has finished; until then every
    /// TryRoll/TryMove is refused BEFORE the dice is touched, so a spammed button cannot reroll.
    /// </summary>
    public sealed class GameSession
    {
        public LudoGame Game { get; }
        public DiceService Dice { get; }
        public bool Busy { get; private set; }

        /// <summary>
        /// Raised after every state change, BEFORE animations start. Persist the match here:
        /// if the app dies mid-animation the roll that was drawn is already saved and cannot be re-rolled.
        /// </summary>
        public event Action<GameSession> StateChanged;

        /// <summary>
        /// Raised with the events of each action immediately BEFORE <see cref="StateChanged"/>. Record statistics here:
        /// the very next thing that happens is the save, so stats and match state are always written together.
        /// </summary>
        public event Action<List<GameEvent>> EventsProduced;

        public GameSession(LudoGame game, DiceService dice)
        {
            Game = game ?? throw new ArgumentNullException(nameof(game));
            Dice = dice ?? throw new ArgumentNullException(nameof(dice));
        }

        public bool CanRoll => !Busy && Game.Phase == GamePhase.AwaitingRoll;

        public bool CanMove => !Busy && Game.Phase == GamePhase.AwaitingMove;

        public bool TryRoll(out List<GameEvent> events)
        {
            events = null;
            if (!CanRoll) return false;

            Busy = true;
            RollResult roll = Dice.Roll(Game.CurrentSeat); // value is fixed here; animation is cosmetic
            events = Game.ApplyRoll(roll);
            EventsProduced?.Invoke(events);
            StateChanged?.Invoke(this);
            return true;
        }

        public bool TryMove(int token, out List<GameEvent> events)
        {
            events = null;
            if (!CanMove || !Game.IsLegalToken(token)) return false;

            Busy = true;
            events = Game.ApplyMove(token);
            EventsProduced?.Invoke(events);
            StateChanged?.Invoke(this);
            return true;
        }

        /// <summary>Call when the animations for the last returned events are done (or skipped).</summary>
        public void EndPlayback() => Busy = false;
    }
}
