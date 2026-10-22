using System;

namespace Ludo.Logic
{
    public enum EmoteId
    {
        Laugh = 0, Cry, Angry, ThumbsUp, Shocked, Taunt, Clap, Heart, Cool, Sleepy
    }

    public static class Emotes
    {
        public const int Count = 10;
        public const int Frames = 4;

        public static readonly string[] Names =
        {
            "Laugh", "Cry", "Angry", "Thumbs up", "Shocked", "Taunt", "Clap", "Heart", "Cool", "Sleepy"
        };
    }

    /// <summary>
    /// Who says what. Pure and deterministic (indexed by a running counter), because emotes are decoration -
    /// but they must still never touch the dice, so nothing here is random.
    /// </summary>
    public static class EmoteReactions
    {
        static readonly EmoteId[] Gloats = { EmoteId.Taunt, EmoteId.Laugh, EmoteId.Cool };
        static readonly EmoteId[] Sulks = { EmoteId.Cry, EmoteId.Angry, EmoteId.Shocked };
        static readonly EmoteId[] Cheers = { EmoteId.Heart, EmoteId.ThumbsUp, EmoteId.Cool };
        static readonly EmoteId[] Applause = { EmoteId.Clap, EmoteId.Shocked, EmoteId.ThumbsUp };

        static int Wrap(int i, int n) => ((i % n) + n) % n;

        /// <summary>The attacker's reaction to a capture.</summary>
        public static EmoteId Gloat(int counter) => Gloats[Wrap(counter, Gloats.Length)];

        /// <summary>The victim's reaction to being captured.</summary>
        public static EmoteId Sulk(int counter) => Sulks[Wrap(counter, Sulks.Length)];

        /// <summary>A bot's reaction to finishing all four tokens.</summary>
        public static EmoteId Cheer(int counter) => Cheers[Wrap(counter, Cheers.Length)];

        /// <summary>A bot's reaction to someone else finishing.</summary>
        public static EmoteId Applaud(int counter) => Applause[Wrap(counter, Applause.Length)];
    }
}
