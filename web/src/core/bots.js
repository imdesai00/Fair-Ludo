// Bot AI (port of Ludo.Logic.Bots). A bot only chooses WHICH token to move; it receives a read-only view of the match
// and nothing else: no dice service, no roll history, no way to roll.
import { SEATS, TOKENS, IN_BASE, HOME, LAST_RING, TRACK, isOnRing, isInHomeColumn, ringIndex, isSafeIndex, startIndex } from './board.js';
import { Phase } from './rules.js';
import { mulberry32 } from './prng.js';

export const Difficulty = Object.freeze({ Easy: 0, Medium: 1, Hard: 2 });

const CAPTURE_BASE = 60, HOME_BONUS = 70, ENTER_COLUMN = 35, RELEASE_BONUS = 40, SAFE_LANDING = 20, DANGER_WEIGHT = 1.3, THREAT_BONUS = 4, TEMPO = 8;

const popCount = (v) => { let n = 0; while (v) { v &= v - 1; n++; } return n; };

/** Probability that an opponent can capture on this ring square with their next roll (distinct die faces that hit). */
export function hitChance(view, seat, ring) {
  if (view.rules.safeSquares && isSafeIndex(ring)) return 0;
  let faces = 0;
  for (let s = 0; s < SEATS; s++) {
    if (s === seat || !view.isSeatActive(s)) continue;
    for (let t = 0; t < TOKENS; t++) {
      const p = view.getProgress(s, t);
      if (p === IN_BASE) { if (startIndex(s) === ring) faces |= 1 << 5; }      // a 6 releases onto this square
      else if (isOnRing(p)) {
        const d = (ring - ringIndex(s, p) + TRACK) % TRACK;
        if (d >= 1 && d <= 6 && p + d <= LAST_RING) faces |= 1 << (d - 1);
      }
    }
  }
  return popCount(faces) / 6;
}

function targetsAhead(view, seat, landing) {
  if (!isOnRing(landing)) return 0;
  const mine = ringIndex(seat, landing);
  let count = 0;
  for (let s = 0; s < SEATS; s++) {
    if (s === seat || !view.isSeatActive(s)) continue;
    for (let t = 0; t < TOKENS; t++) {
      const p = view.getProgress(s, t);
      if (!isOnRing(p)) continue;
      const idx = ringIndex(s, p);
      if (view.rules.safeSquares && isSafeIndex(idx)) continue;
      const d = (idx - mine + TRACK) % TRACK;
      if (d >= 1 && d <= 6 && landing + d <= LAST_RING) count++;
    }
  }
  return count;
}

/** Scores a legal move for the current seat. Higher is better. Pure function of the visible board. */
export function scoreMove(view, m, considerThreats) {
  const seat = view.currentSeat;
  let score = m.to - m.from;
  if (m.isCapture) score += CAPTURE_BASE + (m.capturedProgress + TEMPO * m.captureCount);
  if (m.reachesHome) score += HOME_BONUS;
  if (m.isRelease) score += RELEASE_BONUS;
  if (!isInHomeColumn(m.from) && isInHomeColumn(m.to)) score += ENTER_COLUMN;
  if (isOnRing(m.to) && view.rules.safeSquares && isSafeIndex(ringIndex(seat, m.to))) score += SAFE_LANDING;
  if (!considerThreats) return score;

  const before = isOnRing(m.from) ? hitChance(view, seat, ringIndex(seat, m.from)) : 0;
  const after = isOnRing(m.to) ? hitChance(view, seat, ringIndex(seat, m.to)) : 0;
  score += DANGER_WEIGHT * before * (m.from + TEMPO);
  score -= DANGER_WEIGHT * after * (m.to + TEMPO);
  score += THREAT_BONUS * targetsAhead(view, seat, m.to);
  return score;
}

function require(view) {
  if (!view || view.phase !== Phase.AwaitingMove || view.legalMoves.length === 0) throw new Error('Bot asked to choose with no legal moves.');
}

function bestScored(view, rng, considerThreats) {
  const moves = view.legalMoves;
  let best = -1, bestScore = -Infinity, ties = 0;
  for (let i = 0; i < moves.length; i++) {
    const s = scoreMove(view, moves[i], considerThreats);
    if (s > bestScore + 1e-4) { bestScore = s; best = i; ties = 1; }
    else if (Math.abs(s - bestScore) <= 1e-4 && rng.int(++ties) === 0) best = i;      // reservoir tie-break
  }
  return moves[best].token;
}

const randomLegal = (view, rng) => view.legalMoves[rng.int(view.legalMoves.length)].token;

/** @returns {{chooseToken(view): number}} */
export function createBot(difficulty, seed) {
  const rng = mulberry32(seed >>> 0);
  switch (difficulty) {
    case Difficulty.Easy:      // mostly random: takes a capture it sees only 1 time in 6
      return { chooseToken(view) {
        require(view);
        if (rng.int(6) === 0) { const c = view.legalMoves.find((m) => m.isCapture); if (c) return c.token; }
        return randomLegal(view, rng);
      } };
    case Difficulty.Medium:    // greedy on captures / progress / home, blind to danger, fumbles a quarter of the time
      return { chooseToken(view) {
        require(view);
        if (rng.int(4) === 0) return randomLegal(view, rng);
        return bestScored(view, rng, false);
      } };
    case Difficulty.Hard:      // scores every move on capture, progress, safety and threat
      return { chooseToken(view) { require(view); return bestScored(view, rng, true); } };
    default: throw new RangeError('difficulty');
  }
}
