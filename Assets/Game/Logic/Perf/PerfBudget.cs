using System.Collections.Generic;

namespace Ludo.Logic.Perf
{
    /// <summary>The performance promise from the brief ("60 FPS, no frame drops during animations") as testable numbers.</summary>
    public static class PerfBudget
    {
        public const double MinAverageFps = 57.0;
        public const double MaxP99Ms = 25.0;          // 1% low of at least 40 fps
        public const double MaxJankPercent = 2.0;
        public const double MaxHitchesPerMinute = 2.0;
        public const int MinFramesForVerdict = 600;   // about 10 seconds at 60 fps

        public sealed class Verdict
        {
            public bool Enough;
            public bool Pass;
            public readonly List<string> Failures = new List<string>();
            public string Headline;
        }

        public static Verdict Evaluate(FrameSummary s)
        {
            var v = new Verdict();
            if (s.Frames < MinFramesForVerdict)
            {
                v.Headline = $"Too few frames for a verdict ({s.Frames}; need {MinFramesForVerdict}).";
                return v;
            }
            v.Enough = true;

            if (s.AverageFps < MinAverageFps) v.Failures.Add($"average {s.AverageFps:0.0} fps is below {MinAverageFps:0}");
            if (s.P99Ms > MaxP99Ms) v.Failures.Add($"slowest 1% of frames take {s.P99Ms:0.0} ms (limit {MaxP99Ms:0})");
            if (s.JankPercent > MaxJankPercent) v.Failures.Add($"{s.JankPercent:0.0}% of frames janked (limit {MaxJankPercent:0.#}%)");
            double perMinute = s.Seconds > 0 ? s.Hitches / (s.Seconds / 60.0) : 0;
            if (perMinute > MaxHitchesPerMinute) v.Failures.Add($"{perMinute:0.0} hitches (>50 ms) per minute (limit {MaxHitchesPerMinute:0})");

            v.Pass = v.Failures.Count == 0;
            v.Headline = v.Pass ? "PASS: meets the 60 fps budget." : "FAIL: " + string.Join("; ", v.Failures) + ".";
            return v;
        }
    }
}
