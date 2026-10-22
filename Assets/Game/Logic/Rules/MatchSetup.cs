using System;

namespace Ludo.Logic
{
    public enum SeatRole { Empty = 0, Human = 1, Bot = 2 }

    public enum SetupMode { VsBots = 0, PassAndPlay = 1 }

    /// <summary>
    /// Who sits where. The rules of the two modes live here (not in the UI) so they can be tested:
    ///  Vs Bots:      exactly one human (seat 0) + 1-3 bots, remaining seats empty.
    ///  Pass &amp; Play: 2-4 humans; the other seats may stay empty or be filled with bots.
    /// Public fields + int enums so Unity's JsonUtility can persist it.
    /// </summary>
    [Serializable]
    public sealed class MatchSetup
    {
        public int Mode;
        public int[] Roles = new int[Board.SeatCount];
        public int[] BotLevels = { 1, 1, 1, 1 };

        public SetupMode ModeValue => (SetupMode)Mode;

        public static MatchSetup Default(SetupMode mode)
        {
            var s = new MatchSetup { Mode = (int)mode };
            if (mode == SetupMode.VsBots)
            {
                s.Roles = new[] { (int)SeatRole.Human, (int)SeatRole.Bot, (int)SeatRole.Bot, (int)SeatRole.Bot };
            }
            else
            {
                s.Roles = new[] { (int)SeatRole.Human, (int)SeatRole.Human, (int)SeatRole.Empty, (int)SeatRole.Empty };
            }
            return s;
        }

        public MatchSetup Clone() => new MatchSetup { Mode = Mode, Roles = (int[])Roles.Clone(), BotLevels = (int[])BotLevels.Clone() };

        public void SwitchMode(SetupMode mode)
        {
            if (Mode == (int)mode) return;
            var fresh = Default(mode);
            fresh.BotLevels = (int[])BotLevels.Clone();
            Mode = fresh.Mode;
            Roles = fresh.Roles;
            BotLevels = fresh.BotLevels;
        }

        /// <summary>Repairs a damaged save: wrong array lengths, unknown values, a missing human in Vs Bots.</summary>
        public void Normalize()
        {
            if (Mode != 0 && Mode != 1) Mode = 0;
            if (Roles == null || Roles.Length != Board.SeatCount) Roles = Default(ModeValue).Roles;
            if (BotLevels == null || BotLevels.Length != Board.SeatCount) BotLevels = new[] { 1, 1, 1, 1 };
            for (int i = 0; i < Board.SeatCount; i++)
            {
                if (Roles[i] < 0 || Roles[i] > 2) Roles[i] = (int)SeatRole.Empty;
                if (BotLevels[i] < 0 || BotLevels[i] > 2) BotLevels[i] = 1;
            }
            if (ModeValue == SetupMode.VsBots) Roles[0] = (int)SeatRole.Human;
            if (!IsValid(out _)) { var d = Default(ModeValue); Roles = d.Roles; }
        }

        public SeatRole RoleOf(int seat) => (SeatRole)Roles[seat];

        /// <summary>In Vs Bots the human always sits at seat 0 and cannot be changed.</summary>
        public bool IsLocked(int seat) => ModeValue == SetupMode.VsBots && seat == 0;

        /// <summary>Advance one seat to its next role (and bot level).</summary>
        public void Cycle(int seat)
        {
            if (seat < 0 || seat >= Board.SeatCount) throw new ArgumentOutOfRangeException(nameof(seat));
            if (IsLocked(seat)) return;

            var role = RoleOf(seat);
            bool pass = ModeValue == SetupMode.PassAndPlay;

            switch (role)
            {
                case SeatRole.Empty:
                    if (pass) Roles[seat] = (int)SeatRole.Human;
                    else { Roles[seat] = (int)SeatRole.Bot; BotLevels[seat] = 0; }
                    break;
                case SeatRole.Human:
                    Roles[seat] = (int)SeatRole.Bot; BotLevels[seat] = 0;
                    break;
                default:
                    if (BotLevels[seat] < 2) BotLevels[seat]++;
                    else Roles[seat] = (int)SeatRole.Empty;
                    break;
            }
        }

        public int Count(SeatRole role)
        {
            int n = 0;
            for (int i = 0; i < Board.SeatCount; i++) if (Roles[i] == (int)role) n++;
            return n;
        }

        public int ActiveCount => Count(SeatRole.Human) + Count(SeatRole.Bot);

        public bool IsValid(out string reason)
        {
            int humans = Count(SeatRole.Human), bots = Count(SeatRole.Bot);
            if (ModeValue == SetupMode.VsBots)
            {
                if (Roles[0] != (int)SeatRole.Human || humans != 1) { reason = "Vs Bots needs exactly one human player."; return false; }
                if (bots < 1) { reason = "Add at least one bot."; return false; }
            }
            else if (humans < 2)
            {
                reason = "Pass & Play needs at least 2 human players.";
                return false;
            }
            reason = null;
            return true;
        }

        public bool[] ActiveSeats()
        {
            var a = new bool[Board.SeatCount];
            for (int i = 0; i < a.Length; i++) a[i] = Roles[i] != (int)SeatRole.Empty;
            return a;
        }

        /// <summary>0 = human, 1 = bot (same encoding the save file uses).</summary>
        public int[] SeatKinds()
        {
            var k = new int[Board.SeatCount];
            for (int i = 0; i < k.Length; i++) k[i] = Roles[i] == (int)SeatRole.Bot ? 1 : 0;
            return k;
        }

        public MatchConfig ToConfig(RuleSettings rules) => new MatchConfig(ActiveSeats(), rules);

        public string Describe(int seat)
        {
            switch (RoleOf(seat))
            {
                case SeatRole.Human: return IsLocked(seat) ? "You" : "Human";
                case SeatRole.Bot: return "Bot - " + new[] { "Easy", "Medium", "Hard" }[BotLevels[seat]];
                default: return "Empty";
            }
        }
    }
}
