using System;

namespace Ludo.Logic.Perf
{
    public readonly struct FrameSummary
    {
        public readonly int Frames;
        public readonly double Seconds;
        public readonly double AverageFps;
        public readonly double P50Ms, P95Ms, P99Ms, MaxMs;
        /// <summary>Frames slower than 1.5 x the 60 fps budget (25 ms): visible stutter.</summary>
        public readonly int JankFrames;
        /// <summary>Frames slower than 50 ms: a visible hitch.</summary>
        public readonly int Hitches;

        public FrameSummary(int frames, double seconds, double avgFps, double p50, double p95, double p99, double max, int jank, int hitches)
        {
            Frames = frames; Seconds = seconds; AverageFps = avgFps; P50Ms = p50; P95Ms = p95; P99Ms = p99; MaxMs = max; JankFrames = jank; Hitches = hitches;
        }

        public double JankPercent => Frames == 0 ? 0 : 100.0 * JankFrames / Frames;

        /// <summary>The frame rate you get on the worst 1% of frames ("1% low").</summary>
        public double OnePercentLowFps => P99Ms <= 0 ? 0 : 1000.0 / P99Ms;
    }

    /// <summary>Collects frame times (milliseconds) and summarises them. Allocation-free after construction.</summary>
    public sealed class FrameStats
    {
        public const double JankMs = 25.0;
        public const double HitchMs = 50.0;

        readonly float[] samples;
        readonly float[] scratch;
        int count;
        int next;

        /// <param name="capacity">Maximum frames kept; older frames are overwritten (a rolling window).</param>
        public FrameStats(int capacity)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            samples = new float[capacity];
            scratch = new float[capacity];
        }

        public int Count => count;

        public void Clear()
        {
            count = 0; next = 0;
        }

        public void Add(double frameMs)
        {
            if (double.IsNaN(frameMs) || double.IsInfinity(frameMs) || frameMs < 0) return; // ignore garbage, never poison the stats
            samples[next] = (float)frameMs;
            next = (next + 1) % samples.Length;
            if (count < samples.Length) count++;
        }

        public FrameSummary Summarize()
        {
            if (count == 0) return new FrameSummary(0, 0, 0, 0, 0, 0, 0, 0, 0);

            double total = 0, max = 0;
            int jank = 0, hitch = 0;
            for (int i = 0; i < count; i++)
            {
                float v = samples[i];
                scratch[i] = v;
                total += v;
                if (v > max) max = v;
                if (v > JankMs) jank++;
                if (v > HitchMs) hitch++;
            }
            Array.Sort(scratch, 0, count);

            double seconds = total / 1000.0;
            double avgFps = total > 0 ? count / seconds : 0;
            return new FrameSummary(count, seconds, avgFps, Percentile(0.50), Percentile(0.95), Percentile(0.99), max, jank, hitch);
        }

        // Nearest-rank percentile on the sorted scratch buffer.
        double Percentile(double p)
        {
            int rank = (int)Math.Ceiling(p * count);
            if (rank < 1) rank = 1;
            if (rank > count) rank = count;
            return scratch[rank - 1];
        }
    }
}
