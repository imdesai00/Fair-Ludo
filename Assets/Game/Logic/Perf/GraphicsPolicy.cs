namespace Ludo.Logic.Perf
{
    public enum GraphicsQuality { Auto = 0, High = 1, Low = 2 }

    /// <summary>Decides High vs Low graphics. Low = no real-time shadows, no ambient motes, half the particles.</summary>
    public static class GraphicsPolicy
    {
        public const int LowRamBelowMb = 3000;   // a "4 GB" phone reports roughly 3.6-3.9 GB, so it stays High
        public const int LowCoresAtMost = 4;

        /// <summary>The quality actually used (never Auto).</summary>
        public static GraphicsQuality Resolve(GraphicsQuality preference, int systemMemoryMb, int cpuCores)
        {
            if (preference == GraphicsQuality.High || preference == GraphicsQuality.Low) return preference;
            if (systemMemoryMb > 0 && systemMemoryMb < LowRamBelowMb) return GraphicsQuality.Low;
            if (cpuCores > 0 && cpuCores <= LowCoresAtMost) return GraphicsQuality.Low;
            return GraphicsQuality.High;
        }

        public static float ParticleScale(GraphicsQuality resolved) => resolved == GraphicsQuality.Low ? 0.5f : 1f;
        public static bool Shadows(GraphicsQuality resolved) => resolved != GraphicsQuality.Low;
        public static bool Motes(GraphicsQuality resolved) => resolved != GraphicsQuality.Low;
    }

    /// <summary>
    /// Watches one-second performance windows while on High and decides when to drop to Low - once, never back up
    /// (flip-flopping would itself cause stutter). Needs several bad windows in a row so a single hitch cannot trigger it.
    /// </summary>
    public sealed class AdaptiveQuality
    {
        public const double BadAverageFps = 45.0;
        public const double BadP99Ms = 40.0;
        public const int BadWindowsInARow = 4;
        public const int WarmupWindowsToIgnore = 5; // startup / shader compilation noise

        int seen, badStreak;
        public bool Downgraded { get; private set; }

        /// <summary>Feed one window. Returns true exactly once: the moment quality should be reduced.</summary>
        public bool Report(FrameSummary window)
        {
            if (Downgraded || window.Frames < 20) return false;
            if (++seen <= WarmupWindowsToIgnore) return false;

            bool bad = window.AverageFps < BadAverageFps || window.P99Ms > BadP99Ms;
            badStreak = bad ? badStreak + 1 : 0;
            if (badStreak < BadWindowsInARow) return false;

            Downgraded = true;
            return true;
        }

        public void Reset()
        {
            seen = 0; badStreak = 0; Downgraded = false;
        }
    }
}
