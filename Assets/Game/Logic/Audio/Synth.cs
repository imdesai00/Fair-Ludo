using System;

namespace Ludo.Logic.Audio
{
    /// <summary>Deterministic noise for sound design only (never used for gameplay).</summary>
    public sealed class Xorshift
    {
        uint state;
        public Xorshift(uint seed) { state = seed == 0 ? 2463534242u : seed; }

        /// <summary>Uniform in [-1, 1).</summary>
        public float Next()
        {
            state ^= state << 13; state ^= state >> 17; state ^= state << 5;
            return (state / (float)uint.MaxValue) * 2f - 1f;
        }
    }

    /// <summary>Small DSP toolbox: oscillators, envelopes, one-pole filters. All mono float, 22.05 kHz.</summary>
    public static class Synth
    {
        public const int Rate = 22050;
        const double TwoPi = Math.PI * 2.0;

        public static float[] Buffer(double seconds) => new float[(int)Math.Round(seconds * Rate)];

        public static double MidiToHz(double midi) => 440.0 * Math.Pow(2.0, (midi - 69.0) / 12.0);

        public static float Sine(double phase) => (float)Math.Sin(phase * TwoPi);

        public static float Triangle(double phase)
        {
            double p = phase - Math.Floor(phase);
            return (float)(p < 0.5 ? 4 * p - 1 : 3 - 4 * p);
        }

        /// <summary>Band-limited-ish saw: the first <paramref name="harmonics"/> partials (a soft "brass" colour).</summary>
        public static float Saw(double phase, int harmonics)
        {
            double sum = 0;
            for (int n = 1; n <= harmonics; n++) sum += Math.Sin(phase * TwoPi * n) / n;
            return (float)(sum * 0.6);
        }

        /// <summary>Exponential decay: 1 at t=0, ~0.37 after <paramref name="tau"/> seconds.</summary>
        public static float Decay(double t, double tau) => (float)Math.Exp(-t / tau);

        /// <summary>Linear attack then caller-defined body.</summary>
        public static float Attack(double t, double seconds) => t >= seconds ? 1f : (float)(t / seconds);

        /// <summary>Adds <paramref name="src"/> into <paramref name="dst"/> starting at <paramref name="startSec"/>.</summary>
        public static void Mix(float[] dst, float[] src, double startSec, float gain = 1f)
        {
            int start = (int)Math.Round(startSec * Rate);
            for (int i = 0; i < src.Length && start + i < dst.Length; i++)
                if (start + i >= 0) dst[start + i] += src[i] * gain;
        }

        public static void OnePoleLowPass(float[] x, float cutoffHz)
        {
            float a = (float)(1.0 - Math.Exp(-TwoPi * cutoffHz / Rate));
            float y = 0f;
            for (int i = 0; i < x.Length; i++) { y += a * (x[i] - y); x[i] = y; }
        }

        public static void OnePoleHighPass(float[] x, float cutoffHz)
        {
            float a = (float)(1.0 - Math.Exp(-TwoPi * cutoffHz / Rate));
            float low = 0f;
            for (int i = 0; i < x.Length; i++) { low += a * (x[i] - low); x[i] = x[i] - low; }
        }

        /// <summary>Fades the very start and end to exactly zero (no clicks) and scales the peak to <paramref name="peak"/>.</summary>
        public static void Finish(float[] x, double peak, double fadeInSec = 0.002, double fadeOutSec = 0.01)
        {
            float max = 0f;
            for (int i = 0; i < x.Length; i++) max = Math.Max(max, Math.Abs(x[i]));
            float scale = max > 1e-9f ? (float)peak / max : 0f;

            int fin = Math.Max(1, (int)(fadeInSec * Rate)), fout = Math.Max(1, (int)(fadeOutSec * Rate));
            for (int i = 0; i < x.Length; i++)
            {
                float g = scale;
                if (i < fin) g *= i / (float)fin;
                int fromEnd = x.Length - 1 - i;
                if (fromEnd < fout) g *= fromEnd / (float)fout;
                x[i] *= g;
            }
        }
    }
}
