// The ONE dice service. Every roll in the game - human or bot - comes from here.
//  * Uniform and unbiased: crypto.getRandomValues + rejection sampling (no modulo bias).
//  * Never Math.random, never a seeded PRNG, not injectable.
//  * Nothing but the seat goes in, and the seat is used only for bookkeeping AFTER the value is drawn.
import { mintRoll } from './rolltoken.js';
import { SEATS } from './board.js';

const LIMIT = Math.floor(0x100000000 / 6) * 6;   // values >= LIMIT are rejected so 0..5 are exactly equally likely
const buffer = new Uint32Array(16);
let cursor = buffer.length;

function nextUint32() {
  if (cursor >= buffer.length) { globalThis.crypto.getRandomValues(buffer); cursor = 0; }
  return buffer[cursor++];
}

/** 1..6, uniform. */
export function drawFace() {
  let v;
  do { v = nextUint32(); } while (v >= LIMIT);
  return (v % 6) + 1;
}

// ---------------------------------------------------------------- statistics (write-only from the game's point of view)

export function newDiceStatsData() {
  return { seatFaceCounts: new Array(SEATS * 6).fill(0), longestSixGap: new Array(SEATS).fill(0), currentSixGap: new Array(SEATS).fill(0) };
}

export function normalizeDiceStats(d) {
  const fix = (a, n) => (Array.isArray(a) && a.length === n && a.every((x) => Number.isFinite(x) && x >= 0) ? a : new Array(n).fill(0));
  return { seatFaceCounts: fix(d && d.seatFaceCounts, SEATS * 6), longestSixGap: fix(d && d.longestSixGap, SEATS), currentSixGap: fix(d && d.currentSixGap, SEATS) };
}

export const faceCount = (d, face) => { let s = 0; for (let seat = 0; seat < SEATS; seat++) s += d.seatFaceCounts[seat * 6 + face - 1]; return s; };
export const seatFaceCount = (d, seat, face) => d.seatFaceCounts[seat * 6 + face - 1];
export const totalRolls = (d) => d.seatFaceCounts.reduce((a, b) => a + b, 0);
export const seatTotalRolls = (d, seat) => { let s = 0; for (let f = 1; f <= 6; f++) s += d.seatFaceCounts[seat * 6 + f - 1]; return s; };
export const facePercent = (d, face) => { const t = totalRolls(d); return t === 0 ? 0 : (100 * faceCount(d, face)) / t; };

function record(d, seat, face) {
  d.seatFaceCounts[seat * 6 + face - 1]++;
  if (face === 6) d.currentSixGap[seat] = 0;
  else { const g = ++d.currentSixGap[seat]; if (g > d.longestSixGap[seat]) d.longestSixGap[seat] = g; }
}

export class DiceService {
  /** @param lifetime the persisted lifetime counters (mutated in place); session counters start at zero. */
  constructor(lifetime) {
    this.lifetime = lifetime || newDiceStatsData();
    this.session = newDiceStatsData();
  }

  resetSession() { this.session = newDiceStatsData(); }

  roll(seat) {
    if (!Number.isInteger(seat) || seat < 0 || seat >= SEATS) throw new RangeError('seat');
    const value = drawFace();                 // the value is fixed here; any animation afterwards is cosmetic
    record(this.session, seat, value);
    record(this.lifetime, seat, value);
    return mintRoll(seat, value);
  }
}
