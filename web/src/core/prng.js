// Small seeded PRNG for DECISION NOISE ONLY (bot choices, particle variety). It is never used for dice:
// dice.js uses crypto.getRandomValues, and a source-guard test forbids Math.random everywhere.
export function mulberry32(seed) {
  let a = seed >>> 0;
  const next = () => {
    a = (a + 0x6D2B79F5) >>> 0;
    let t = a;
    t = Math.imul(t ^ (t >>> 15), t | 1);
    t ^= t + Math.imul(t ^ (t >>> 7), t | 61);
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
  return {
    /** float in [0, 1) */ float: next,
    /** int in [0, n) */ int: (n) => Math.floor(next() * n),
  };
}

/** A seed for bots: from the clock, not from anything dice-related. */
export const clockSeed = () => (Date.now() ^ (performance.now() * 1000)) >>> 0;
