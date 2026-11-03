// Runs one match: turn loop, input lock, animation. The dice are drawn by DiceService BEFORE the cosmetic roll animation starts.
import { LudoGame, makeConfig, Phase } from '../core/rules.js';
import { SEATS, TOKENS, tokenSlot, HOME, tokenPosition, IN_BASE } from '../core/board.js';
import { createBot, Difficulty } from '../core/bots.js';
import { clockSeed } from '../core/prng.js';
import { sfx, buzz } from './audio.js';
import { THEMES } from './theme.js';
import { paintStatic, drawToken, toScreen, fromScreen } from './render.js';
import { stackLayout } from './stack.js';
import { botAvatar } from './avatars.js';

const sleepReal = (ms) => new Promise((r) => setTimeout(r, ms));
const FACE_CYCLE = [3, 5, 2, 6, 1, 4];       // fixed cosmetic tumble order, deliberately not random

/** slots[seat] = {name, avatar, profileId} for human seats. Bots get fixed names/avatars. */
export const defaultMatchPlayers = (mode, count, difficulty, slots) => {
  const seatsFor = { 2: [0, 2], 3: [0, 1, 2], 4: [0, 1, 2, 3] }[count];
  const players = [null, null, null, null];
  seatsFor.forEach((seat, i) => {
    const bot = mode === 'bots' && i > 0;
    players[seat] = bot ? { name: `Bot ${i}`, bot: true, difficulty, avatar: botAvatar(i), profileId: null }
      : { name: slots[seat].name, bot: false, difficulty, avatar: slots[seat].avatar, profileId: slots[seat].profileId || null };
  });
  return players;
};

export class MatchController {
  constructor(app, match, game) {
    this.app = app; this.mode = match.mode; this.players = match.players;
    this.game = game || new LudoGame(makeConfig(this.players.map(Boolean), app.data.settings.rules));
    this.bots = this.players.map((p, i) => (p && p.bot ? createBot(p.difficulty, clockSeed() + i * 7919) : null));
    this.pos = []; this.fx = []; this.highlight = []; this.alive = true; this.busy = true; this.waiter = null;
    this.size = 0; this.staticCv = null; this.staticKey = ''; this.tNow = 0; this.shake = 0; this.over = false;
    this.syncPositions();
  }

  // ---------------------------------------------------------------- helpers
  get speed() { const s = this.app.data.settings; return s.reduceMotion ? 0.2 : [1.5, 1, 0.45][s.botSpeed]; }
  async sleep(ms) { await sleepReal(this.app.e2e ? 1 : ms * this.speed); await this.gate(); }
  async gate() { while (this.paused && this.alive) await sleepReal(40); }
  syncPositions() {
    for (let s = 0; s < SEATS; s++) for (let t = 0; t < TOKENS; t++) {
      const p = tokenPosition(s, t, this.game.getProgress(s, t));
      this.pos[tokenSlot(s, t)] = { x: p.x, y: p.y, lift: 0, dx: 0, dy: 0, sc: 1, moving: false, home: this.game.getProgress(s, t) === HOME };
    }
  }
  tween(ms, fn) {
    ms = this.app.e2e ? 1 : ms * this.speed;
    return new Promise((res) => { const t0 = performance.now(); const tick = () => { if (this.paused) { return requestAnimationFrame(tick) && undefined; } const k = Math.min(1, (performance.now() - t0) / Math.max(1, ms)); fn(k); k < 1 && this.alive ? requestAnimationFrame(tick) : res(); }; tick(); });
  }
  waitInput(kind) { return new Promise((res) => { this.waiter = { kind, res }; }); }
  stop() { this.alive = false; if (this.waiter) { const w = this.waiter; this.waiter = null; w.res(null); } }

  // ---------------------------------------------------------------- input (ignored while busy: the input lock)
  humanRoll() { if (this.waiter && this.waiter.kind === 'roll' && !this.busy) { const w = this.waiter; this.waiter = null; w.res(true); } }
  humanTap(sx, sy) {
    if (!this.waiter || this.waiter.kind !== 'token' || this.busy) return;
    const w = fromScreen(this.size, sx, sy);
    let best = null, bd = 1.1;
    for (const m of this.game.legalMoves) {
      const p = this.pos[tokenSlot(this.game.currentSeat, m.token)], d = Math.hypot(p.x - w.x, p.y - w.y);
      if (d < bd) { bd = d; best = m.token; }
    }
    if (best !== null) { const k = this.waiter; this.waiter = null; k.res(best); }
  }

  // ---------------------------------------------------------------- main loop
  async run() {
    const { app } = this;
    this.busy = false;
    while (this.alive && this.game.phase !== Phase.GameOver) {
      await this.gate();
      const g = this.game, seat = g.currentSeat, p = this.players[seat], bot = this.bots[seat];
      const auto = !!bot || (app.e2e && app.e2e.auto);
      app.ui.turn(seat, g);
      if (g.phase === Phase.AwaitingRoll) {
        this.highlight = [];
        if (!auto) { app.ui.dieReady(seat, true); await this.waitInput('roll'); if (!this.alive) return; }
        else { await this.sleep(bot ? 520 : 200); if (!this.alive) return; }
        this.busy = true; app.ui.dieReady(seat, false);
        const roll = app.dice.roll(seat);              // <- the value is final here; everything below is presentation
        await app.ui.rollDie(seat, roll.value);
        if (!this.alive) return;
        await this.play(g.applyRoll(roll));
      } else {
        this.highlight = g.legalMoves.map((m) => m.token);
        let token;
        if (auto) { await this.sleep(420); token = (bot || (this.autoBot ||= createBot(Difficulty.Hard, 99))).chooseToken(g); }
        else { this.busy = false; app.ui.hint('Tap a glowing token'); token = await this.waitInput('token'); if (token === null) return; }
        if (!this.alive) return;
        this.busy = true; this.highlight = [];
        await this.play(g.applyMove(token));
      }
      this.busy = false;
      this.syncPositions();
      app.persistMatch(this);
    }
    if (this.alive && this.game.phase === Phase.GameOver) { this.over = true; app.finishMatch(this); }
  }

  // ---------------------------------------------------------------- event playback
  async play(events) {
    const { app } = this, st = app.data.stats;
    for (const e of events) {
      if (!this.alive) return;
      const human = this.players[e.seat] && !this.players[e.seat].bot;
      switch (e.kind) {
        case 'Rolled': if (e.value === 6) st.sixes++; sfx.land(e.value); await this.sleep(160); break;
        case 'NoLegalMove': app.ui.toast('No move', e.seat); await this.sleep(480); break;
        case 'ThreeSixesForfeit': app.ui.toast('Three sixes - turn lost', e.seat); sfx.forfeit(); await this.sleep(700); break;
        case 'TokenReleased': {
          sfx.release(); const slot = tokenSlot(e.seat, e.token), to = tokenPosition(e.seat, e.token, 0), from = this.pos[slot]; from.moving = true;
          await this.tween(260, (k) => { from.x += (to.x - from.x) * k; from.y += (to.y - from.y) * k; from.lift = Math.sin(k * Math.PI) * 10; });
          from.lift = 0; from.moving = false; break;
        }
        case 'TokenMoved': await this.walk(e.seat, e.token, e.from, e.to); break;
        case 'TokenCaptured': {
          sfx.capture(); this.shake = 1; if (human) st.captures++; const vh = this.players[e.otherSeat] && !this.players[e.otherSeat].bot; if (vh) st.timesCaptured++;
          const slot = tokenSlot(e.otherSeat, e.otherToken), p = this.pos[slot]; p.moving = true; const back = tokenPosition(e.otherSeat, e.otherToken, IN_BASE);
          this.burst(p.x, p.y, THEMES[app.data.settings.theme].seats[e.otherSeat], 14);
          await this.tween(380, (k) => { p.x += (back.x - p.x) * k; p.y += (back.y - p.y) * k; p.lift = Math.sin(k * Math.PI) * 26; });
          p.lift = 0; p.moving = false; break;
        }
        case 'TokenReachedHome': {
          sfx.home(); if (human) st.tokensHome++; const p = this.pos[tokenSlot(e.seat, e.token)];
          this.burst(p.x, p.y, THEMES[app.data.settings.theme].seats[e.seat], 20); await this.sleep(350); break;
        }
        case 'PlayerFinished': sfx.win(); app.ui.toast(`${this.players[e.seat].name} finished #${e.value}`, e.seat); this.confetti(); await this.sleep(900); break;
        case 'ExtraRoll': app.ui.toast(['Six! Roll again', 'Capture! Roll again', 'Home! Roll again'][e.value] || 'Roll again', e.seat); await this.sleep(420); break;
        case 'TurnChanged': break;
        default: break;
      }
    }
  }

  async walk(seat, token, from, to) {
    const slot = tokenSlot(seat, token), p = this.pos[slot];
    p.moving = true; p.home = false;
    for (let step = from + 1; step <= to; step++) {
      const a = { x: p.x, y: p.y }, b = tokenPosition(seat, token, step);
      sfx.step();
      await this.tween(110, (k) => { p.x = a.x + (b.x - a.x) * k; p.y = a.y + (b.y - a.y) * k; p.lift = Math.sin(k * Math.PI) * 9; });
    }
    p.lift = 0; p.moving = false; p.home = to === HOME;
    if (to === HOME) { /* home sound comes from the next event */ } else buzz(10);
  }

  // ---------------------------------------------------------------- particles
  burst(x, y, color, n) {
    for (let i = 0; i < n; i++) { const a = (i / n) * Math.PI * 2 + (i % 3) * 0.2, v = 0.06 + (i % 5) * 0.018; this.fx.push({ x, y, vx: Math.cos(a) * v, vy: Math.sin(a) * v, life: 1, color, r: 0.12 + (i % 3) * 0.05 }); }
  }
  confetti() { const t = THEMES[this.app.data.settings.theme]; for (let i = 0; i < 36; i++) this.burst(7 + (i % 5) - 2, 7 + ((i * 3) % 5) - 2, t.seats[i % 4], 1); }

  // ---------------------------------------------------------------- drawing
  draw(canvas, dt) {
    const dpr = Math.min(2.5, globalThis.devicePixelRatio || 1), size = Math.round(canvas.clientWidth);
    if (size < 40) return;
    if (canvas.width !== Math.round(size * dpr)) { canvas.width = canvas.height = Math.round(size * dpr); }
    this.size = size; this.tNow += dt;
    const theme = THEMES[this.app.data.settings.theme], key = `${size}|${dpr}|${this.app.data.settings.theme}|${this.players.map(Boolean)}`;
    if (key !== this.staticKey) { this.staticCv = paintStatic(size, theme, dpr, this.players.map(Boolean)); this.staticKey = key; }
    const ctx = canvas.getContext('2d');
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0); ctx.clearRect(0, 0, size, size);
    const sh = this.shake > 0 ? Math.sin(this.tNow * 0.06) * this.shake * 3 : 0; this.shake = Math.max(0, this.shake - dt / 350);
    ctx.save(); ctx.translate(sh, 0); ctx.drawImage(this.staticCv, 0, 0, size, size);
    const c = size / 15, g = this.game;
    // Tokens sharing a square are shrunk and spread INSIDE that square (stack.js). A token that is travelling is never part of
    // a stack, and every token eases to its target size/offset, so nothing ever jumps from one square to another.
    const groups = new Map();
    for (let s = 0; s < SEATS; s++) for (let t = 0; t < TOKENS; t++) {
      if (!this.players[s]) continue; const p = this.pos[tokenSlot(s, t)];
      if (p.moving) continue;
      const k = `${Math.round(p.x * 20)},${Math.round(p.y * 20)}`;
      (groups.get(k) || groups.set(k, []).get(k)).push(p);
    }
    const ease = 1 - Math.exp(-dt / 70);
    for (const p of this.pos) { p.tdx = 0; p.tdy = 0; p.tsc = p.home ? 0.62 : 1; }
    for (const arr of groups.values()) {
      if (arr.length < 2) continue;
      const L = stackLayout(arr.length);
      arr.forEach((p, i) => { p.tdx = L.offsets[i][0]; p.tdy = L.offsets[i][1]; p.tsc = L.scale * (p.home ? 0.9 : 1); });
    }
    const list = [];
    for (let s = 0; s < SEATS; s++) for (let t = 0; t < TOKENS; t++) {
      if (!this.players[s]) continue; const p = this.pos[tokenSlot(s, t)];
      p.dx += (p.tdx - p.dx) * ease; p.dy += (p.tdy - p.dy) * ease; p.sc += (p.tsc - p.sc) * ease;
      list.push({ s, t, p });
    }
    list.sort((a, b) => (a.p.dy - a.p.y) - (b.p.dy - b.p.y));
    for (const { s, t, p } of list) {
      const q = toScreen(size, p.x, p.y), ox = q.x + p.dx * c, oy = q.y + p.dy * c;     // stack offsets are in screen space
      const hl = s === g.currentSeat && this.highlight.includes(t);
      if (hl) { const pulse = 0.5 + 0.5 * Math.sin(this.tNow * 0.008); ctx.beginPath(); ctx.arc(ox, oy, c * (0.62 + 0.12 * pulse) * p.sc, 0, 7); ctx.fillStyle = 'rgba(255,255,255,.55)'; ctx.fill(); ctx.lineWidth = c * 0.1; ctx.strokeStyle = theme.accent; ctx.stroke(); }
      const bob = hl ? Math.abs(Math.sin(this.tNow * 0.008)) * c * 0.18 : 0;
      drawToken(ctx, ox, oy, c * 0.36, theme.seats[s], theme.seatDark[s], theme.line, (p.lift * c) / 28 + bob, p.sc);
    }
    this.fx = this.fx.filter((f) => f.life > 0);
    for (const f of this.fx) {
      f.x += f.vx * dt / 16; f.y += f.vy * dt / 16; f.vy -= 0.0016 * dt / 16; f.life -= dt / 800;
      const q = toScreen(size, f.x, f.y); ctx.globalAlpha = Math.max(0, f.life); ctx.beginPath(); ctx.arc(q.x, q.y, f.r * c, 0, 7); ctx.fillStyle = f.color; ctx.fill(); ctx.globalAlpha = 1;
    }
    ctx.restore();
  }
}
