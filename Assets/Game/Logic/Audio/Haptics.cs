namespace Ludo.Logic.Audio
{
    public enum HapticKind { Tick, Thud, Bonk, Celebrate }

    /// <summary>Vibration recipes as data (alternating off/on milliseconds, plus peak amplitude 1-255), so they can be tested.</summary>
    public static class HapticPatterns
    {
        public static void Get(HapticKind kind, out long[] timings, out int amplitude)
        {
            switch (kind)
            {
                case HapticKind.Tick: timings = new long[] { 0, 12 }; amplitude = 70; break;
                case HapticKind.Thud: timings = new long[] { 0, 22 }; amplitude = 140; break;
                case HapticKind.Bonk: timings = new long[] { 0, 45, 40, 25 }; amplitude = 230; break;
                default: timings = new long[] { 0, 40, 60, 40, 60, 40, 60, 120 }; amplitude = 190; break;
            }
        }
    }
}
