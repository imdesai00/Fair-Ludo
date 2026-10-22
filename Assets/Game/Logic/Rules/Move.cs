namespace Ludo.Logic
{
    /// <summary>A legal move for the current seat, with the rule outcomes already resolved.</summary>
    public readonly struct Move
    {
        public int Token { get; }
        public int From { get; }
        public int To { get; }

        /// <summary>Opposing tokens that would be sent to base.</summary>
        public int CaptureCount { get; }

        /// <summary>Sum of the progress of those victims (how much work the victim loses).</summary>
        public int CapturedProgress { get; }

        public Move(int token, int from, int to, int captureCount, int capturedProgress)
        {
            Token = token;
            From = from;
            To = to;
            CaptureCount = captureCount;
            CapturedProgress = capturedProgress;
        }

        public bool IsRelease => From == Board.InBase;
        public bool ReachesHome => To == Board.Home;
        public bool IsCapture => CaptureCount > 0;
    }
}
