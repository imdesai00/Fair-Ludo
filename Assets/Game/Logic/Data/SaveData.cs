using System;

namespace Ludo.Logic.Data
{
    /// <summary>
    /// Everything the app remembers, in one plain document (public fields so Unity's JsonUtility can read and write it).
    /// It lives in the app's private storage on the device. There is no server and no account.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentSchema = 2;

        /// <summary>1 = the original layout (before profile/history existed). Anything missing is filled with defaults.</summary>
        public int Version = CurrentSchema;

        public PlayerProfile Profile = new PlayerProfile();
        public MatchHistory History = new MatchHistory();

        public DiceStatsData Lifetime = new DiceStatsData();
        public LocalStatsData Stats = new LocalStatsData();
        public RuleSettings Rules = new RuleSettings();
        public MatchSetup Setup = MatchSetup.Default(SetupMode.VsBots);
        /// <summary>The setup of the match in progress (used by Rematch and by the HUD's player labels).</summary>
        public MatchSetup MatchSetup = MatchSetup.Default(SetupMode.VsBots);

        public int Theme;
        /// <summary>0 = Auto, 1 = High, 2 = Low (see GraphicsQuality).</summary>
        public int Graphics;
        /// <summary>Auto mode noticed sustained slowness and switched itself to Low.</summary>
        public bool AutoDowngraded;
        public bool PerfOverlay;
        /// <summary>0 = off, 1 = gentle pan (default), 2 = zoom.</summary>
        public int CameraFocus = 1;

        public float MusicVolume = 0.6f;
        public float SfxVolume = 0.9f;
        public bool Haptics = true;
        public bool ReduceMotion;

        public bool HasMatch;
        public GameSnapshot Match;
        /// <summary>0 = human, 1 = bot (per seat) for the match in progress.</summary>
        public int[] SeatKinds = new int[Board.SeatCount];
        public int[] BotLevels = new int[Board.SeatCount];

        /// <summary>Repairs or fills anything missing or damaged, and upgrades older saves. Safe to call any number of times.</summary>
        public void Normalize(int themeCount)
        {
            if (Profile == null) Profile = new PlayerProfile();
            Profile.Normalize();
            if (History == null) History = new MatchHistory();
            History.Normalize();
            if (Lifetime == null) Lifetime = new DiceStatsData();
            Lifetime.Normalize();
            if (Stats == null) Stats = new LocalStatsData();
            Stats.Normalize();
            if (Rules == null) Rules = new RuleSettings();
            if (Setup == null) Setup = MatchSetup.Default(SetupMode.VsBots);
            Setup.Normalize();
            if (MatchSetup == null) MatchSetup = Ludo.Logic.MatchSetup.Default(SetupMode.VsBots);
            MatchSetup.Normalize();
            if (SeatKinds == null || SeatKinds.Length != Board.SeatCount) SeatKinds = new int[Board.SeatCount];
            if (BotLevels == null || BotLevels.Length != Board.SeatCount) BotLevels = new int[Board.SeatCount];

            if (Theme < 0 || Theme >= themeCount) Theme = 0;
            if (Graphics < 0 || Graphics > 2) Graphics = 0;
            if (CameraFocus < 0 || CameraFocus > 2) CameraFocus = 1;
            MusicVolume = Clamp01(MusicVolume);
            SfxVolume = Clamp01(SfxVolume);

            // An in-progress match that cannot be restored is dropped rather than offered as "Resume".
            if (HasMatch && (Match == null || !LudoGame.TryRestore(Match, out _))) { HasMatch = false; Match = null; }
            Version = CurrentSchema;
        }

        static float Clamp01(float v) => float.IsNaN(v) ? 0f : v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
