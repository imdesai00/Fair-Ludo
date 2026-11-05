// The rules engine (port of Ludo.Logic.LudoGame). Pure: no randomness, no clock, no dice statistics.
// It consumes rolls minted by dice.js and token choices, mutates state, and returns an ordered event list.
import { SEATS, TOKENS, IN_BASE, HOME, isOnRing, isInHomeColumn, ringIndex, isSafeIndex, tokenSlot } from './board.js';
import { isIssuedRoll } from './rolltoken.js';

export const Phase = Object.freeze({ AwaitingRoll: 0, AwaitingMove: 1, GameOver: 2 });
export const Extra = Object.freeze({ Six: 0, Capture: 1, Home: 2 });

export const defaultRules = () => ({
  extraRollOnSix: true, extraRollOnCapture: true, safeSquares: true, extraRollOnHome: true, autoMoveSingle: true, thirdSixRestricted: true,
});

export const RULE_KEYS = Object.keys(defaultRules());
/** The rules the app plays by: fixed, no house-rule switches in the UI. */
export const classicRules = defaultRules;

export const countChangedRules = (r) => { const d = defaultRules(); return RULE_KEYS.filter((k) => !!r[k] !== d[k]).length; };

export function normalizeRules(r) {
  const d = defaultRules();
  const out = {};
  for (const k of RULE_KEYS) out[k] = r && typeof r[k] === 'boolean' ? r[k] : d[k];
  return out;
}

// ---- events (same field layout and defaults as the C# GameEvent, so the two can be compared exactly)
const ev = (kind, seat, token, from, to, otherSeat, otherToken, value) => ({ kind, seat, token, from, to, otherSeat, otherToken, value });
const E = {
  rolled: (seat, value) => ev('Rolled', seat, -1, 0, 0, -1, -1, value),
  noLegalMove: (seat, value) => ev('NoLegalMove', seat, -1, 0, 0, -1, -1, value),
  released: (seat, token) => ev('TokenReleased', seat, token, IN_BASE, 0, -1, -1, 0),
  moved: (seat, token, from, to) => ev('TokenMoved', seat, token, from, to, -1, -1, 0),
  captured: (seat, token, vSeat, vToken, vProgress, ring) => ev('TokenCaptured', seat, token, vProgress, IN_BASE, vSeat, vToken, ring),
  reachedHome: (seat, token) => ev('TokenReachedHome', seat, token, 0, HOME, -1, -1, 0),
  finished: (seat, rank) => ev('PlayerFinished', seat, -1, 0, 0, -1, -1, rank),
  extra: (seat, reason) => ev('ExtraRoll', seat, -1, 0, 0, -1, -1, reason),
  turn: (from, to) => ev('TurnChanged', from, -1, 0, 0, to, -1, 0),
  over: () => ev('GameOver', -1, -1, 0, 0, -1, -1, 0),
};

const move = (token, from, to, captureCount, capturedProgress) => ({
  token, from, to, captureCount, capturedProgress,
  isRelease: from === IN_BASE, reachesHome: to === HOME, isCapture: captureCount > 0,
});

export function makeConfig(activeSeats, rules, startSeat) {
  if (!Array.isArray(activeSeats) || activeSeats.length !== SEATS) throw new Error('Exactly 4 seat flags required.');
  if (activeSeats.filter(Boolean).length < 2) throw new Error('At least 2 seats must be active.');
  const cfg = { activeSeats: activeSeats.map(Boolean), rules: normalizeRules(rules) };
  if (startSeat !== undefined) cfg.startSeat = startSeat;
  return cfg;
}

export class LudoGame {
  constructor(config) {
    const c = config.activeSeats ? config : makeConfig(config);
    this.active = c.activeSeats.slice();
    this.rules = normalizeRules(c.rules);
    this.progress = new Array(SEATS * TOKENS).fill(IN_BASE);
    this.finishOrder = [];
    this.legalMoves = [];
    this.currentSeat = Number.isInteger(c.startSeat) && this.active[c.startSeat] ? c.startSeat : this.active.indexOf(true);
    this.phase = Phase.AwaitingRoll;
    this.lastRoll = 0;
    this.consecutiveSixes = 0;
  }

  get activeCount() { return this.active.filter(Boolean).length; }
  isSeatActive(seat) { return seat >= 0 && seat < SEATS && this.active[seat]; }
  getProgress(seat, token) { return this.progress[tokenSlot(seat, token)]; }
  getRank(seat) { return this.finishOrder.indexOf(seat) + 1; }
  tokensHome(seat) { let n = 0; for (let t = 0; t < TOKENS; t++) if (this.getProgress(seat, t) === HOME) n++; return n; }
  /** True when the NEXT roll must come from 1-5 (the player has just rolled two sixes in a row). */
  mustRestrictRoll() { return this.rules.thirdSixRestricted && this.phase === Phase.AwaitingRoll && this.consecutiveSixes >= 2; }
  isLegalToken(token) { return this.phase === Phase.AwaitingMove && this.legalMoves.some((m) => m.token === token); }

  // ------------------------------------------------------------ actions

  applyRoll(roll) {
    if (this.phase !== Phase.AwaitingRoll) throw new Error('Not waiting for a roll.');
    if (!isIssuedRoll(roll)) throw new Error('Not a roll issued by the dice service.');
    if (roll.seat !== this.currentSeat) throw new Error('Roll belongs to a different seat.');
    if (!(roll.value >= 1 && roll.value <= 6)) throw new Error('Roll value must be 1..6.');

    // Ludo rule: no more than two sixes in a row. The dice service draws the roll after two sixes from 1-5, so a third six
    // can never reach the engine; this check is the engine's own guarantee of that.
    if (this.mustRestrictRoll() && roll.value === 6) throw new Error('A third consecutive six is not possible.');

    const events = [];
    this.lastRoll = roll.value;
    events.push(E.rolled(this.currentSeat, this.lastRoll));
    this.consecutiveSixes = this.lastRoll === 6 ? this.consecutiveSixes + 1 : 0;

    this._computeLegalMoves();
    if (this.legalMoves.length === 0) {
      events.push(E.noLegalMove(this.currentSeat, this.lastRoll));
      this._advanceTurn(events);
      return events;
    }

    if (this.rules.autoMoveSingle && this._distinctOutcomes() === 1) {
      this._executeMove(this.legalMoves[0], events);
      return events;
    }

    this.phase = Phase.AwaitingMove;
    return events;
  }

  applyMove(token) {
    if (this.phase !== Phase.AwaitingMove) throw new Error('Not waiting for a move.');
    const m = this.legalMoves.find((x) => x.token === token);
    if (!m) throw new Error('Token has no legal move for this roll.');
    const events = [];
    this._executeMove(m, events);
    return events;
  }

  // ------------------------------------------------------------ internals

  _computeLegalMoves() {
    this.legalMoves = [];
    for (let t = 0; t < TOKENS; t++) {
      const from = this.progress[tokenSlot(this.currentSeat, t)];
      let to;
      if (from === HOME) continue;
      if (from === IN_BASE) { if (this.lastRoll !== 6) continue; to = 0; }
      else { to = from + this.lastRoll; if (to > HOME) continue; }   // exact roll needed to finish
      const v = this._victims(this.currentSeat, to);
      this.legalMoves.push(move(t, from, to, v.count, v.progress));
    }
  }

  // Tokens at the same progress are interchangeable, so they count as one choice.
  _distinctOutcomes() {
    return new Set(this.legalMoves.map((m) => m.from)).size;
  }

  // Only the single most advanced opponent token on the square is killed.
  _victimSlot(seat, landing) {
    if (!isOnRing(landing)) return -1;
    const index = ringIndex(seat, landing);
    if (this.rules.safeSquares && isSafeIndex(index)) return -1;
    let best = -1, bestP = -1;
    for (let s = 0; s < SEATS; s++) {
      if (s === seat || !this.active[s]) continue;
      for (let t = 0; t < TOKENS; t++) {
        const slot = tokenSlot(s, t);
        const p = this.progress[slot];
        if (isOnRing(p) && ringIndex(s, p) === index && p > bestP) { best = slot; bestP = p; }
      }
    }
    return best;
  }
  _victims(seat, landing) {
    const slot = this._victimSlot(seat, landing);
    return slot < 0 ? { count: 0, progress: 0 } : { count: 1, progress: this.progress[slot] };
  }

  _executeMove(m, events) {
    const seat = this.currentSeat;
    this.progress[tokenSlot(seat, m.token)] = m.to;
    this.legalMoves = [];

    events.push(m.isRelease ? E.released(seat, m.token) : E.moved(seat, m.token, m.from, m.to));

    let captured = false;
    if (m.captureCount > 0) {
      const index = ringIndex(seat, m.to);
      const slot = this._victimSlot(seat, m.to);
      if (slot >= 0) {
        const s = Math.floor(slot / TOKENS), t = slot % TOKENS;
        const p = this.progress[slot];
        this.progress[slot] = IN_BASE;
        events.push(E.captured(seat, m.token, s, t, p, index));
        captured = true;
      }
    }

    const reachedHome = m.reachesHome;
    if (reachedHome) events.push(E.reachedHome(seat, m.token));

    let finishedNow = false;
    if (reachedHome && this.tokensHome(seat) === TOKENS) {
      this.finishOrder.push(seat);
      events.push(E.finished(seat, this.finishOrder.length));
      finishedNow = true;

      if (this.finishOrder.length >= this.activeCount - 1) {
        for (let s = 0; s < SEATS; s++) {            // everyone still playing is last by elimination
          if (!this.active[s] || this.finishOrder.includes(s)) continue;
          this.finishOrder.push(s);
          events.push(E.finished(s, this.finishOrder.length));
        }
        this.phase = Phase.GameOver;
        events.push(E.over());
        return;
      }
    }

    if (!finishedNow) {
      const bySix = this.lastRoll === 6 && this.rules.extraRollOnSix;
      const byCapture = captured && this.rules.extraRollOnCapture;
      const byHome = reachedHome && this.rules.extraRollOnHome;
      if (bySix || byCapture || byHome) {
        events.push(E.extra(seat, bySix ? Extra.Six : byCapture ? Extra.Capture : Extra.Home));
        this.phase = Phase.AwaitingRoll;
        return;
      }
    }
    this._advanceTurn(events);
  }

  _advanceTurn(events) {
    const from = this.currentSeat;
    let next = from;
    do { next = (next + 1) % SEATS; } while (!this.active[next] || this.finishOrder.includes(next));
    this.consecutiveSixes = 0;
    this.currentSeat = next;
    this.phase = Phase.AwaitingRoll;
    this.legalMoves = [];
    events.push(E.turn(from, next));
  }

  // ------------------------------------------------------------ persistence

  snapshot() {
    return {
      version: 1, activeSeats: this.active.slice(), rules: { ...this.rules }, progress: this.progress.slice(),
      currentSeat: this.currentSeat, phase: this.phase, lastRoll: this.lastRoll, consecutiveSixes: this.consecutiveSixes,
      finishOrder: this.finishOrder.slice(),
    };
  }

  /** Rebuilds a match from a save. Returns null (never throws) for a corrupt or inconsistent save. */
  static restore(s) {
    if (!LudoGame._structurallyValid(s)) return null;
    const g = new LudoGame({ activeSeats: s.activeSeats, rules: s.rules });
    g.progress = s.progress.slice();
    g.finishOrder = s.finishOrder.slice();
    g.currentSeat = s.currentSeat; g.phase = s.phase; g.lastRoll = s.lastRoll; g.consecutiveSixes = s.consecutiveSixes;
    if (g.phase === Phase.AwaitingMove) { g._computeLegalMoves(); if (g.legalMoves.length === 0) return null; }
    return g;
  }

  static _structurallyValid(s) {
    try {
      if (!s || s.version !== 1 || !s.rules) return false;
      if (!Array.isArray(s.activeSeats) || s.activeSeats.length !== SEATS) return false;
      if (!Array.isArray(s.progress) || s.progress.length !== SEATS * TOKENS) return false;
      if (!Array.isArray(s.finishOrder)) return false;
      const activeCount = s.activeSeats.filter(Boolean).length;
      if (activeCount < 2) return false;
      for (let seat = 0; seat < SEATS; seat++)
        for (let t = 0; t < TOKENS; t++) {
          const p = s.progress[tokenSlot(seat, t)];
          if (!Number.isInteger(p) || p < IN_BASE || p > HOME) return false;
          if (!s.activeSeats[seat] && p !== IN_BASE) return false;
        }
      if (!Number.isInteger(s.phase) || s.phase < 0 || s.phase > 2) return false;
      if (!Number.isInteger(s.currentSeat) || s.currentSeat < 0 || s.currentSeat >= SEATS || !s.activeSeats[s.currentSeat]) return false;
      if (!Number.isInteger(s.consecutiveSixes) || s.consecutiveSixes < 0 || (s.rules.thirdSixRestricted && s.consecutiveSixes > 2)) return false;
      if (s.phase === Phase.AwaitingMove && !(s.lastRoll >= 1 && s.lastRoll <= 6)) return false;
      const seen = new Set();
      for (const seat of s.finishOrder) {
        if (!Number.isInteger(seat) || seat < 0 || seat >= SEATS || !s.activeSeats[seat] || seen.has(seat)) return false;
        seen.add(seat);
      }
      const over = s.phase === Phase.GameOver;
      if (over && s.finishOrder.length !== activeCount) return false;
      if (!over && (s.finishOrder.length > activeCount - 2 || seen.has(s.currentSeat))) return false;
      return true;
    } catch { return false; }
  }
}
