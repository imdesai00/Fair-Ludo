using System;

namespace Ludo.Logic
{
    /// <summary>Chi-square tail probability (regularised upper incomplete gamma). Pure maths, tested against published tables.</summary>
    public static class FairnessMath
    {
        /// <summary>P(X &gt;= chiSquare) for a chi-square variable with <paramref name="degrees"/> degrees of freedom.</summary>
        public static double ChiSquarePValue(double chiSquare, int degrees)
        {
            if (chiSquare <= 0) return 1.0;
            return UpperGammaQ(degrees / 2.0, chiSquare / 2.0);
        }

        static double UpperGammaQ(double a, double x)
        {
            if (x < a + 1.0) return 1.0 - LowerSeries(a, x);
            return UpperContinuedFraction(a, x);
        }

        static double LowerSeries(double a, double x)
        {
            double sum = 1.0 / a, term = sum;
            for (int n = 1; n < 500; n++)
            {
                term *= x / (a + n);
                sum += term;
                if (Math.Abs(term) < Math.Abs(sum) * 1e-15) break;
            }
            return sum * Math.Exp(-x + a * Math.Log(x) - LogGamma(a));
        }

        static double UpperContinuedFraction(double a, double x)
        {
            const double tiny = 1e-300;
            double b = x + 1.0 - a, c = 1.0 / tiny, d = 1.0 / b, h = d;
            for (int i = 1; i < 500; i++)
            {
                double an = -i * (i - a);
                b += 2.0;
                d = an * d + b; if (Math.Abs(d) < tiny) d = tiny;
                c = b + an / c; if (Math.Abs(c) < tiny) c = tiny;
                d = 1.0 / d;
                double delta = d * c;
                h *= delta;
                if (Math.Abs(delta - 1.0) < 1e-15) break;
            }
            return Math.Exp(-x + a * Math.Log(x) - LogGamma(a)) * h;
        }

        // Lanczos approximation.
        static double LogGamma(double z)
        {
            double[] g = { 676.5203681218851, -1259.1392167224028, 771.32342877765313, -176.61502916214059, 12.507343278686905, -0.13857109526572012, 9.9843695780195716e-6, 1.5056327351493116e-7 };
            if (z < 0.5) return Math.Log(Math.PI / Math.Sin(Math.PI * z)) - LogGamma(1 - z);
            z -= 1;
            double x = 0.99999999999980993;
            for (int i = 0; i < g.Length; i++) x += g[i] / (z + i + 1);
            double t = z + g.Length - 0.5;
            return 0.5 * Math.Log(2 * Math.PI) + (z + 0.5) * Math.Log(t) - t + Math.Log(x);
        }
    }

    public readonly struct FairnessRow
    {
        public readonly int Face;
        public readonly int Count;
        public readonly double Percent;
        /// <summary>0..1 bar length; 30% of all rolls = full bar, so the fair level (16.7%) sits at 0.56.</summary>
        public readonly float Bar;

        public FairnessRow(int face, int count, double percent)
        {
            Face = face; Count = count; Percent = percent;
            Bar = (float)Math.Min(1.0, percent / 30.0);
        }
    }

    /// <summary>Everything the Dice Fairness screen shows, computed from the raw counters (no UI types).</summary>
    public sealed class FairnessReport
    {
        public const int MinRollsForVerdict = 120;
        public const double ExpectedPercent = 100.0 / 6.0;
        public const string Explainer = "Every roll is independent. Streaks happen in real randomness.";

        public FairnessRow[] Rows { get; private set; }
        public int TotalRolls { get; private set; }
        public double ChiSquare { get; private set; }
        public double PValue { get; private set; }
        public bool HasVerdict { get; private set; }
        public string Verdict { get; private set; }
        public int[] LongestSixGap { get; private set; }
        public int[] RollsBySeat { get; private set; }

        public static float ExpectedBar => (float)(ExpectedPercent / 30.0);

        public static FairnessReport Build(DiceStatsData data)
        {
            data.Normalize();
            var r = new FairnessReport { TotalRolls = data.TotalRolls, Rows = new FairnessRow[6] };
            for (int face = 1; face <= 6; face++) r.Rows[face - 1] = new FairnessRow(face, data.FaceCount(face), data.FacePercent(face));

            r.LongestSixGap = (int[])data.LongestSixGap.Clone();
            r.RollsBySeat = new int[Board.SeatCount];
            for (int s = 0; s < Board.SeatCount; s++) r.RollsBySeat[s] = data.SeatTotalRolls(s);

            if (r.TotalRolls < MinRollsForVerdict)
            {
                r.Verdict = $"Roll at least {MinRollsForVerdict} times for a meaningful fairness test ({r.TotalRolls} so far).";
                return r;
            }

            double expected = r.TotalRolls / 6.0, chi = 0;
            foreach (var row in r.Rows) chi += (row.Count - expected) * (row.Count - expected) / expected;
            r.ChiSquare = chi;
            r.PValue = FairnessMath.ChiSquarePValue(chi, 5);
            r.HasVerdict = true;
            r.Verdict = r.PValue >= 0.01
                ? $"Consistent with a fair die (chi-square {chi:0.0}, p = {r.PValue:0.00})."
                : $"Unusually uneven (chi-square {chi:0.0}, p = {r.PValue:0.0000}). Rare patterns do happen by chance - check the lifetime view.";
            return r;
        }
    }
}
