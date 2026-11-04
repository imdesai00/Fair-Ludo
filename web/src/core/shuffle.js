// Picks one of `count` custom sounds at random, never the same one twice in a row (when there is more than one).
// `rng` is the cosmetic generator from prng.js (never the dice).
export function pickNoRepeat(count, last, rng) {
  if (count <= 0) return -1;
  if (count === 1) return 0;
  const i = rng.int(count - 1);
  return last >= 0 && last < count && i >= last ? i + 1 : i;
}
