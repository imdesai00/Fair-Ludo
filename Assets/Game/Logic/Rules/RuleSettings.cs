using System;

namespace Ludo.Logic
{
    /// <summary>Rule toggles. Public fields so Unity's JsonUtility can persist them.</summary>
    [Serializable]
    public sealed class RuleSettings
    {
        /// <summary>A 6 releases a token from base is always on (classic core). This toggles the bonus roll.</summary>
        public bool ExtraRollOnSix = true;

        /// <summary>The third 6 in a row forfeits the turn (that third six is not played).</summary>
        public bool ThreeSixesForfeit = true;

        public bool ExtraRollOnCapture = true;

        /// <summary>Start + star squares: no captures there. Off = every ring square is capturable.</summary>
        public bool SafeSquares = true;

        public bool ExtraRollOnHome = true;

        /// <summary>When every legal move leads to the same outcome, play it without asking.</summary>
        public bool AutoMoveSingle = true;

        public RuleSettings Clone() => (RuleSettings)MemberwiseClone();

        /// <summary>How many toggles differ from the classic defaults (all on).</summary>
        public int CountChangedFromClassic()
        {
            var classic = new RuleSettings();
            int n = 0;
            if (ExtraRollOnSix != classic.ExtraRollOnSix) n++;
            if (ThreeSixesForfeit != classic.ThreeSixesForfeit) n++;
            if (ExtraRollOnCapture != classic.ExtraRollOnCapture) n++;
            if (SafeSquares != classic.SafeSquares) n++;
            if (ExtraRollOnHome != classic.ExtraRollOnHome) n++;
            if (AutoMoveSingle != classic.AutoMoveSingle) n++;
            return n;
        }

        public void ResetToClassic()
        {
            var c = new RuleSettings();
            ExtraRollOnSix = c.ExtraRollOnSix; ThreeSixesForfeit = c.ThreeSixesForfeit; ExtraRollOnCapture = c.ExtraRollOnCapture;
            SafeSquares = c.SafeSquares; ExtraRollOnHome = c.ExtraRollOnHome; AutoMoveSingle = c.AutoMoveSingle;
        }
    }
}
