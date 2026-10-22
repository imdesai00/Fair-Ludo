using System;

namespace Ludo.Logic.Bots
{
    /// <summary>
    /// Bot randomness is for decision noise only. It is a separate System.Random from anything dice-related,
    /// and the bots never receive the DiceService, so they cannot see or influence a roll.
    /// </summary>
    abstract class BotBase : IBot
    {
        protected readonly Random Rng;

        protected BotBase(int seed) { Rng = new Random(seed); }

        public abstract int ChooseToken(IGameView view);

        protected int RandomLegal(IGameView view)
        {
            var moves = view.LegalMoves;
            return moves[Rng.Next(moves.Count)].Token;
        }

        protected static void Require(IGameView view)
        {
            if (view == null) throw new ArgumentNullException(nameof(view));
            if (view.Phase != GamePhase.AwaitingMove || view.LegalMoves.Count == 0)
                throw new InvalidOperationException("Bot asked to choose with no legal moves.");
        }

        protected int BestScored(IGameView view, bool considerThreats)
        {
            var moves = view.LegalMoves;
            int best = -1;
            float bestScore = float.NegativeInfinity;
            int ties = 0;
            for (int i = 0; i < moves.Count; i++)
            {
                float s = MoveEvaluator.Score(view, moves[i], considerThreats);
                if (s > bestScore + 1e-4f) { bestScore = s; best = i; ties = 1; }
                else if (Math.Abs(s - bestScore) <= 1e-4f && Rng.Next(++ties) == 0) best = i; // reservoir tie-break
            }
            return moves[best].Token;
        }
    }

    /// <summary>Mostly random: takes a capture when it sees one only 1 time in 6.</summary>
    sealed class EasyBot : BotBase
    {
        public EasyBot(int seed) : base(seed) { }

        public override int ChooseToken(IGameView view)
        {
            Require(view);
            var moves = view.LegalMoves;
            if (Rng.Next(6) == 0)
                for (int i = 0; i < moves.Count; i++) if (moves[i].IsCapture) return moves[i].Token;
            return RandomLegal(view);
        }
    }

    /// <summary>Greedy on captures / progress / home, blind to danger, and fumbles a quarter of the time.</summary>
    sealed class MediumBot : BotBase
    {
        public MediumBot(int seed) : base(seed) { }

        public override int ChooseToken(IGameView view)
        {
            Require(view);
            if (Rng.Next(4) == 0) return RandomLegal(view);
            return BestScored(view, considerThreats: false);
        }
    }

    /// <summary>Scores every move on capture, progress, safety and threat; random only to break exact ties.</summary>
    sealed class HardBot : BotBase
    {
        public HardBot(int seed) : base(seed) { }

        public override int ChooseToken(IGameView view)
        {
            Require(view);
            return BestScored(view, considerThreats: true);
        }
    }

    public static class BotFactory
    {
        /// <summary>Pass a fixed seed for reproducible tests; the default derives one from the clock.</summary>
        public static IBot Create(BotDifficulty difficulty, int? seed = null)
        {
            int s = seed ?? Environment.TickCount;
            switch (difficulty)
            {
                case BotDifficulty.Easy: return new EasyBot(s);
                case BotDifficulty.Medium: return new MediumBot(s);
                case BotDifficulty.Hard: return new HardBot(s);
                default: throw new ArgumentOutOfRangeException(nameof(difficulty));
            }
        }
    }
}
