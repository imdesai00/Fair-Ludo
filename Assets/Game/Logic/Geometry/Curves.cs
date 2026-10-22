using System;

namespace Ludo.Logic.Geometry
{
    /// <summary>Animation curves as pure functions, so their endpoints and bounds are testable.</summary>
    public static class Curves
    {
        /// <summary>Parabolic hop, k in [0,1]: 0 at both ends, <paramref name="peak"/> at the middle.</summary>
        public static float HopHeight(float k, float peak)
        {
            k = Clamp01(k);
            return 4f * peak * k * (1f - k);
        }

        /// <summary>Stretch while airborne: tall and thin at take-off and touchdown, neutral at the apex.</summary>
        public static void FlightScale(float k, out float xz, out float y)
        {
            k = Clamp01(k);
            float stretch = 1f + 0.10f * Math.Abs((float)Math.Cos(Math.PI * k));
            y = stretch;
            xz = 1f / (float)Math.Sqrt(stretch);
        }

        /// <summary>Squash on landing, k in [0,1]: dips below 1, overshoots, settles at exactly 1. Volume is preserved.</summary>
        public static void LandingSquash(float k, out float xz, out float y)
        {
            k = Clamp01(k);
            y = 1f - 0.30f * (float)Math.Sin(2.0 * Math.PI * k) * (1f - k);
            xz = 1f / (float)Math.Sqrt(y);
        }

        /// <summary>Normalised times (0..1) at which the die touches the table. The last one is where it comes to rest.</summary>
        public static readonly float[] DiceImpactTimes = { 0.42f, 0.70f, 0.88f, 1.00f };

        static readonly float[] DicePeaks = { 0.30f, 0.12f, 0.04f };

        /// <summary>Height of the die above its resting height as a fraction of its drop height (1 at release).</summary>
        public static float DiceHeight(float t)
        {
            t = Clamp01(t);
            if (t < DiceImpactTimes[0])
            {
                float u = t / DiceImpactTimes[0];
                return 1f - u * u;
            }
            for (int i = 1; i < DiceImpactTimes.Length; i++)
            {
                if (t > DiceImpactTimes[i]) continue;
                float start = DiceImpactTimes[i - 1], end = DiceImpactTimes[i];
                float u = (t - start) / (end - start);
                return 4f * DicePeaks[i - 1] * u * (1f - u);
            }
            return 0f;
        }

        /// <summary>Remaining spin as a fraction of the full tumble: 1 at release, exactly 0 at rest (so the face is exactly up).</summary>
        public static float DiceSpinRemaining(float t)
        {
            t = Clamp01(t);
            float e = 1f - t;
            return e * e * e;
        }

        /// <summary>Ease-out for the sideways travel.</summary>
        public static float EaseOut(float t)
        {
            t = Clamp01(t);
            return 1f - (1f - t) * (1f - t);
        }

        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
