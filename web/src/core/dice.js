// The ONE dice service. Every roll in the game - human or bot - comes from here.
//  * It is a plain random draw: no weighting, no memory, nothing about the board (captures, scores, who is near whom,
//    who is losing) is ever passed in. The only input is a seat number, used for bookkeeping AFTER the value is drawn.
//  * On Android the number comes from java.security.SecureRandom.nextInt (through the native bridge); in a browser (tests,
//    previews) it comes from crypto.getRandomValues with rejection sampling so every face is exactly equally likely.
//  * Ludo's only restriction: after two sixes in a row the next roll is drawn from 1-5 (a third six is not allowed).
import { mintRoll } from './rolltoken.js';

const LIMIT = Math.floor(0x100000000 / 6) * 6;
const buf = new Uint32Array(16);
let cursor = buf.length;

function browserInt(n) {                      // uniform 0..n-1 for n in 2..6, no modulo bias
  const limit = Math.floor(0x100000000 / n) * n;
  for (;;) {
    if (cursor >= buf.length) { globalThis.crypto.getRandomValues(buf); cursor = 0; }
    const v = buf[cursor++];
    if (v < limit) return v % n;
  }
}

/** Uniform integer in [0, n). Native SecureRandom when running inside the app. */
export function secureInt(n) {
  const bridge = globalThis.AndroidBridge;
  if (bridge && typeof bridge.secureInt === 'function') {
    const v = bridge.secureInt(n);
    if (Number.isInteger(v) && v >= 0 && v < n) return v;
  }
  return browserInt(n);
}

export const drawFace = (max = 6) => secureInt(max) + 1;
void LIMIT;

// ---------------------------------------------------------------- statistics (write-only from the game's point of view)
/** One record per player (profile id). faces = ordinary 1-6 rolls, restricted = rolls forced into 1-5 after two sixes. */
export const newDiceRecord = () => ({ faces: [0, 0, 0, 0, 0, 0], restricted: [0, 0, 0, 0, 0], longestGap: 0, currentGap: 0 });

export function normalizeDiceRecord(d) {
  const fix = (a, n) => (Array.isArray(a) && a.length === n && a.every((x) => Number.isFinite(x) && x >= 0) ? a.map(Math.floor) : new Array(n).fill(0));
  const num = (v) => (Number.isFinite(v) && v >= 0 ? Math.floor(v) : 0);
  return { faces: fix(d && d.faces, 6), restricted: fix(d && d.restricted, 5), longestGap: num(d && d.longestGap), currentGap: num(d && d.currentGap) };
}

export const recordTotal = (r) => r.faces.reduce((a, b) => a + b, 0) + r.restricted.reduce((a, b) => a + b, 0);
export const sumRecords = (list) => {
  const t = newDiceRecord();
  for (const r of list) { for (let i = 0; i < 6; i++) t.faces[i] += r.faces[i]; for (let i = 0; i < 5; i++) t.restricted[i] += r.restricted[i]; t.longestGap = Math.max(t.longestGap, r.longestGap); }
  return t;
};

function record(r, face, restricted) {
  if (restricted) r.restricted[face - 1]++; else r.faces[face - 1]++;
  if (face === 6) r.currentGap = 0;
  else { r.currentGap++; if (r.currentGap > r.longestGap) r.longestGap = r.currentGap; }
}

export class DiceService {
  /** @param lifetime {[playerId]: record}, mutated in place; session records start empty. */
  constructor(lifetime) { this.lifetime = lifetime || {}; this.session = {}; }

  resetSession() { this.session = {}; }

  /** @param seat engine seat (bookkeeping only)  @param key player id for statistics  @param restricted draw from 1-5 */
  roll(seat, key, restricted = false) {
    if (!Number.isInteger(seat) || seat < 0 || seat > 3) throw new RangeError('seat');
    const value = drawFace(restricted ? 5 : 6);          // the value is fixed here; any animation afterwards is cosmetic
    const id = String(key || `seat${seat}`);
    record(this.session[id] ||= newDiceRecord(), value, restricted);
    record(this.lifetime[id] ||= newDiceRecord(), value, restricted);
    return mintRoll(seat, value, restricted);
  }
}
