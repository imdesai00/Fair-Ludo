using System;

namespace Ludo.Logic.Data
{
    public static class GameInfo
    {
        /// <summary>The working title shown in menus. Change it here (and in Player Settings) when you pick the real name.</summary>
        public const string Title = "Fair Ludo";
        public const string Tagline = "The dice you can trust";
    }

    /// <summary>The player's local identity. No account, no server: just a name and an avatar stored on the device.</summary>
    [Serializable]
    public sealed class PlayerProfile
    {
        public string Name = Names[0];
        /// <summary>Avatar = one of the four seat shapes/colours (0..3).</summary>
        public int Avatar;

        public static readonly string[] Names =
        {
            "Player", "Ace", "Lucky", "Sunny", "Maple", "Comet", "Zippy", "Panda",
            "Ginger", "Jumbo", "Pebble", "Rocket", "Biscuit", "Orbit", "Tango", "Wiz"
        };

        public const int MaxNameLength = 16;

        public void Normalize()
        {
            Name = string.IsNullOrWhiteSpace(Name) ? Names[0] : Name.Trim();
            if (Name.Length > MaxNameLength) Name = Name.Substring(0, MaxNameLength);
            if (Avatar < 0 || Avatar >= Board.SeatCount) Avatar = 0;
        }

        /// <summary>Steps through the preset names (wraps). A custom name that is not in the list steps to the first preset.</summary>
        public void StepName(int direction)
        {
            int i = Array.IndexOf(Names, Name);
            i = i < 0 ? 0 : ((i + direction) % Names.Length + Names.Length) % Names.Length;
            Name = Names[i];
        }

        public void StepAvatar(int direction) => Avatar = ((Avatar + direction) % Board.SeatCount + Board.SeatCount) % Board.SeatCount;
    }

    /// <summary>Who is who on the board: your profile name for you, fixed friendly names for bots and extra humans.</summary>
    public static class PlayerNames
    {
        public static readonly string[] Bots = { "Bolt", "Pixel", "Nova", "Mochi" };

        public static string For(MatchSetup setup, int seat, string profileName)
        {
            switch (setup.RoleOf(seat))
            {
                case SeatRole.Bot: return Bots[seat];
                case SeatRole.Human:
                    if (seat == FirstHumanSeat(setup)) return string.IsNullOrEmpty(profileName) ? "You" : profileName;
                    return "Player " + (HumanNumber(setup, seat));
                default: return "";
            }
        }

        static int FirstHumanSeat(MatchSetup setup)
        {
            for (int s = 0; s < Board.SeatCount; s++) if (setup.RoleOf(s) == SeatRole.Human) return s;
            return -1;
        }

        static int HumanNumber(MatchSetup setup, int seat)
        {
            int n = 0;
            for (int s = 0; s <= seat; s++) if (setup.RoleOf(s) == SeatRole.Human) n++;
            return n;
        }

        /// <summary>"Easy" / "Medium" / "Hard" for bots, "You" / "Human" for people, "" for empty seats.</summary>
        public static string Subtitle(MatchSetup setup, int seat)
        {
            switch (setup.RoleOf(seat))
            {
                case SeatRole.Bot: return new[] { "Easy", "Medium", "Hard" }[setup.BotLevels[seat]] + " bot";
                case SeatRole.Human: return seat == FirstHumanSeat(setup) && setup.ModeValue == SetupMode.VsBots ? "You" : "Human";
                default: return "";
            }
        }
    }
}
