// Fairness report: chi-square goodness-of-fit of the observed face counts against a uniform die (5 degrees of freedom).
import { faceCount, totalRolls } from './dice.js';

/** Regularised upper incomplete gamma Q(a, x) via series / continued fraction. */
function gammaQ(a, x) {
  if (x <= 0) return 1;
  const lg = lgamma(a);
  if (x < a + 1) {
    let sum = 1 / a, term = sum;
    for (let n = 1; n < 500; n++) { term *= x / (a + n); sum += term; if (Math.abs(term) < Math.abs(sum) * 1e-15) break; }
    return 1 - sum * Math.exp(-x + a * Math.log(x) - lg);
  }
  let b = x + 1 - a, c = 1e300, d = 1 / b, h = d;
  for (let i = 1; i < 500; i++) {
    const an = -i * (i - a); b += 2;
    d = an * d + b; if (Math.abs(d) < 1e-300) d = 1e-300;
    c = b + an / c; if (Math.abs(c) < 1e-300) c = 1e-300;
    d = 1 / d; const del = d * c; h *= del;
    if (Math.abs(del - 1) < 1e-15) break;
  }
  return Math.exp(-x + a * Math.log(x) - lg) * h;
}
function lgamma(z) {
  const g = 7, p = [0.99999999999980993, 676.5203681218851, -1259.1392167224028, 771.32342877765313, -176.61502916214059, 12.507343278686905, -0.13857109526572012, 9.9843695780195716e-6, 1.5056327351493116e-7];
  z -= 1; let x = p[0];
  for (let i = 1; i < g + 2; i++) x += p[i] / (z + i);
  const t = z + g + 0.5;
  return 0.5 * Math.log(2 * Math.PI) + (z + 0.5) * Math.log(t) - t + Math.log(x);
}

export const chiSquareP = (stat, dof = 5) => gammaQ(dof / 2, stat / 2);

export const Verdict = Object.freeze({ NotEnoughData: 'NotEnoughData', Consistent: 'Consistent', Unusual: 'Unusual', VeryUnusual: 'VeryUnusual' });
export const MIN_ROLLS = 60;

export function fairnessReport(stats) {
  const n = totalRolls(stats);
  const counts = [1, 2, 3, 4, 5, 6].map((f) => faceCount(stats, f));
  if (n < MIN_ROLLS) return { total: n, counts, chiSquare: 0, p: 1, verdict: Verdict.NotEnoughData };
  const expected = n / 6;
  const chi = counts.reduce((s, c) => s + ((c - expected) ** 2) / expected, 0);
  const p = chiSquareP(chi);
  const verdict = p < 0.001 ? Verdict.VeryUnusual : p < 0.01 ? Verdict.Unusual : Verdict.Consistent;
  return { total: n, counts, chiSquare: chi, p, verdict };
}

export const EXPLAINER = 'Every roll is independent. Streaks happen in real randomness.';
