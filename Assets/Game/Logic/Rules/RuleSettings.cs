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
    }
}
