// Runs one match: turn loop, input lock, animation. The dice are drawn by DiceService BEFORE the cosmetic roll animation starts.
import { LudoGame, makeConfig, Phase, classicRules } from '../core/rules.js';
import { SEATS, TOKENS, tokenSlot, HOME, tokenPosition, IN_BASE, rotate } from '../core/board.js';

// Where a coin is DRAWN for a given progress (view layer: pulled-in yard slots, one shared centre spot at home).
const visualPos = (seat, token, progress) => (progress === IN_BASE ? yardSlot(seat, token) : progress === HOME ? homeCentre(seat) : tokenPosition(seat, token, progress));
import { createBot } from '../core/bots.js';
import { clockSeed } from '../core/prng.js';
import { sfx } from './audio.js';
import { boardPalette, SEAT_COLORS } from './theme.js';
import { SEAT_INFO } from '../core/seats.js';
import { paintStatic, drawToken, toScreen, fromScreen, geom, yardSlot, homeCell, homeCentre, YARD_WHITE } from './render.js';
import { stackLayout } from './stack.js';

const sleepReal = (ms) => new Promise((r) => setTimeout(r, ms));
const FACE_CYCLE = [3, 5, 2, 6, 1, 4];       // fixed cosmetic tumble order, deliberately not random

const YARD_COIN = 1.36;      // coins waiting in the yard are drawn larger (they fit their coloured spot)
const YARD_WHITE_CELLS = YARD_WHITE;

export class MatchController {
  /** match = {players: [4 x null | {id, name, avatar, bot, seatNo}], mstats?}  (indexed by ENGINE seat) */
  constructor(app, match, game) {
    this.app = app; this.players = match.players;
    const active = this.players.map(Boolean);
    const first = SEAT_INFO.map((i) => i.engine).find((e) => active[e]);            // Seat 1 (top-left) starts, else the next clockwise
    this.game = game || new LudoGame(makeConfig(active, classicRules(), first));
    this.mstats = match.mstats || { seats: [0, 1, 2, 3].map(() => ({ captures: 0, captured: 0, home: 0 })), cap: {} };
    this.bots = this.players.map((p, i) => (p && p.bot ? createBot(clockSeed() + i * 7919) : null));
    this.pos = []; this.fx = []; this.highlight = []; this.alive = true; this.busy = true; this.waiter = null; this.paused = false;
    this.size = 0; this.staticCv = null; this.staticKey = ''; this.tNow = 0; this.shake = 0; this.over = false; this.rings = []; this.trails = [];
    this.syncPositions();
  }

  // ---------------------------------------------------------------- helpers
  async sleep(ms) { await sleepReal((this.app.e2e && this.app.e2e.fast) ? 1 : ms); await this.gate(); }
  async gate() { while (this.paused && this.alive) await sleepReal(40); }
  syncPositions() {
    for (let s = 0; s < SEATS; s++) for (let t = 0; t < TOKENS; t++) {
      const p = visualPos(s, t, this.game.getProgress(s, t));
      this.pos[tokenSlot(s, t)] = { x: p.x, y: p.y, lift: 0, dx: 0, dy: 0, sc: 1, moving: false, home: this.game.getProgress(s, t) === HOME, base: this.game.getProgress(s, t) === IN_BASE };
    }
  }
  tween(ms, fn) {
    ms = (this.app.e2e && this.app.e2e.fast) ? 1 : ms;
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
        else { await this.sleep(bot ? 450 : 200); if (!this.alive) return; }
        this.busy = true; app.ui.dieReady(seat, false);
        const restricted = g.mustRestrictRoll();           // Ludo: no third six, so after two sixes the draw is 1-5
        const roll = app.dice.roll(seat, p.id, restricted);   // <- the value is final here; everything below is presentation
        if (restricted) sfx.restricted();
        await app.ui.rollDie(seat, roll.value);
        if (!this.alive) return;
        await this.play(g.applyRoll(roll));
      } else {
        this.highlight = g.legalMoves.map((m) => m.token);
        let token;
        if (auto) { await this.sleep(400); token = (bot || (this.autoBot ||= createBot(99))).chooseToken(g); }
        else { this.busy = false; token = await this.waitInput('token'); if (token === null) return; }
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
    const { app } = this, ms = this.mstats;
    for (let idx = 0; idx < events.length; idx++) {
      const e = events[idx];
      if (!this.alive) return;
      if (e.kind === 'TokenCaptured' && !(idx > 0 && events[idx - 1].kind === 'TokenCaptured')) {          // all kills of one move play together
        const batch = []; for (let j = idx; j < events.length && events[j].kind === 'TokenCaptured'; j++) batch.push(events[j]);
        await this.killBatch(batch);
        continue;
      }
      switch (e.kind) {
        case 'Rolled': if (e.value === 6) sfx.six(); await this.sleep(120); break;
        case 'NoLegalMove': sfx.noMove(); await this.sleep(500); break;
        case 'TokenReleased': {
          sfx.release(); const slot = tokenSlot(e.seat, e.token), to = tokenPosition(e.seat, e.token, 0), from = this.pos[slot]; from.moving = true; from.base = false;
          const a0 = { x: from.x, y: from.y };
          await this.tween(560, (k) => { const e2 = k < 0.5 ? 2 * k * k : 1 - ((-2 * k + 2) ** 2) / 2; from.x = a0.x + (to.x - a0.x) * e2; from.y = a0.y + (to.y - a0.y) * e2; from.lift = Math.sin(k * Math.PI) * 14; });
          from.lift = 0; from.moving = false; break;
        }
        case 'TokenMoved': await this.walk(e.seat, e.token, e.from, e.to); break;
        case 'TokenCaptured': break;     // handled together with the other kills of the same move (below)
        case 'TokenReachedHome': {
          sfx.home(); ms.seats[e.seat].home++; const p = this.pos[tokenSlot(e.seat, e.token)];
          this.burst(p.x, p.y, SEAT_COLORS[e.seat], 20); await this.sleep(350); break;
        }
        case 'PlayerFinished': sfx.finish(); app.ui.banner(`${this.players[e.seat].name} finished #${e.value}`, e.seat); this.confetti(); await this.sleep(1100); break;
        case 'ExtraRoll': await this.sleep(300); break;
        default: break;
      }
    }
  }

  async walk(seat, token, from, to) {
    const slot = tokenSlot(seat, token), p = this.pos[slot];
    p.moving = true; p.home = false; p.base = false;
    for (let step = from + 1; step <= to; step++) {
      const a = { x: p.x, y: p.y }, b = visualPos(seat, token, step);
      sfx.step();
      await this.tween(190, (k) => { p.x = a.x + (b.x - a.x) * k; p.y = a.y + (b.y - a.y) * k; p.lift = Math.sin(k * Math.PI) * 11; this.trail(p, seat); });
      p.pop = 0.22;                                          // small squash when the token lands on each square
    }
    p.lift = 0; p.moving = false; p.home = to === HOME; p.pop = 0.3;
  }

  /** Kills: each killed token travels BACK along its own path, square by square, to its start square, then slides into its yard. */
  async killBatch(batch) {
    const ms = this.mstats, first = batch[0];
    sfx.kill(); this.shake = 1;
    for (const e of batch) {
      ms.seats[e.seat].captures++; ms.seats[e.otherSeat].captured++;
      const key = `${e.seat}>${e.otherSeat}`; ms.cap[key] = (ms.cap[key] || 0) + 1;
      const q = this.pos[tokenSlot(e.otherSeat, e.otherToken)]; this.burst(q.x, q.y, SEAT_COLORS[e.otherSeat], 14); this.ring(q.x, q.y);
    }
    await this.sleep(320);                                    // let the kill register before the victims head home
    await Promise.all(batch.map((e) => this.traceBack(e.otherSeat, e.otherToken, e.from)));
    void first;
  }

  async traceBack(seat, token, fromProgress) {
    const p = this.pos[tokenSlot(seat, token)]; p.moving = true; p.home = false; p.base = false;
    const pts = [];
    for (let step = fromProgress; step >= 0; step--) pts.push(tokenPosition(seat, token, step));
    pts.push(visualPos(seat, token, IN_BASE));            // the yard slot
    const cum = [0]; for (let i = 1; i < pts.length; i++) cum.push(cum[i - 1] + Math.hypot(pts[i].x - pts[i - 1].x, pts[i].y - pts[i - 1].y));
    const total = cum[cum.length - 1] || 1, dur = Math.min(2900, 1050 + fromProgress * 40);
    const ease = (k) => (k < 0.5 ? 4 * k * k * k : 1 - ((-2 * k + 2) ** 3) / 2);
    await this.tween(dur, (k) => {
      const d = ease(k) * total; let i = 1; while (i < cum.length - 1 && cum[i] < d) i++;
      const seg = (d - cum[i - 1]) / ((cum[i] - cum[i - 1]) || 1), a = pts[i - 1], b = pts[i];
      p.x = a.x + (b.x - a.x) * seg; p.y = a.y + (b.y - a.y) * seg;
      p.lift = 5 + Math.abs(Math.sin(d * Math.PI)) * 6 + Math.sin(k * Math.PI) * 6;      // a little hop per square, higher mid-way
      this.trail(p, seat);
    });
    p.lift = 0; p.moving = false; p.base = true; p.pop = 0.35; sfx.killedLand();
    this.burst(p.x, p.y, SEAT_COLORS[seat], 6);
  }

  trail(p, seat) { const t = this.trails[this.trails.length - 1]; if (!t || Math.hypot(t.x - p.x, t.y - p.y) > 0.05) this.trails.push({ x: p.x, y: p.y, seat, age: 0 }); }

  // ---------------------------------------------------------------- particles
  burst(x, y, color, n) {
    for (let i = 0; i < n; i++) { const a = (i / n) * Math.PI * 2 + (i % 3) * 0.2, v = 0.06 + (i % 5) * 0.018; this.fx.push({ x, y, vx: Math.cos(a) * v, vy: Math.sin(a) * v, life: 1, color, r: 0.12 + (i % 3) * 0.05 }); }
  }
  confetti() { for (let i = 0; i < 60; i++) this.burst(7 + (i % 7) - 3, 7 + ((i * 3) % 7) - 3, SEAT_COLORS[i % 4], 1); }
  /** Expanding ring where a capture happened. */
  ring(x, y) { this.rings.push({ x, y, t: 0 }); }

  // ---------------------------------------------------------------- drawing
  /** The yard (home corner) of the player whose turn it is pulses softly. */
  drawYardPulse(ctx, size, theme) {
    const g = this.game, seat = g.currentSeat; if (g.phase === Phase.GameOver || !this.players[seat]) return;
    const c = geom(size).c, a = toScreen(size, ...Object.values(rotate(-0.5, -0.5, seat))), b = toScreen(size, ...Object.values(rotate(5.5, 5.5, seat)));
    const x0 = Math.min(a.x, b.x), y0 = Math.min(a.y, b.y), w = c * 6, pulse = 0.5 + 0.5 * Math.sin(this.tNow * 0.004), inner = c * YARD_WHITE_CELLS, ix = x0 + (w - inner) / 2, iy = y0 + (w - inner) / 2;
    // only the coloured band of the yard brightens, and only very slightly (no border, no glow)
    ctx.save(); ctx.beginPath(); ctx.rect(x0, y0, w, w); if (ctx.roundRect) ctx.roundRect(ix, iy, inner, inner, c * 0.5); else ctx.rect(ix, iy, inner, inner);
    ctx.fillStyle = `rgba(255,255,255,${0.07 + 0.2 * pulse})`; ctx.fill('evenodd'); ctx.restore();
  }

  draw(canvas, dt) {
    const dpr = Math.min(3.5, globalThis.devicePixelRatio || 1), size = Math.round(canvas.clientWidth);
    if (size < 40) return;
    if (canvas.width !== Math.round(size * dpr)) { canvas.width = canvas.height = Math.round(size * dpr); this.staticKey = ''; }
    this.size = size; this.tNow += dt;
    const theme = boardPalette(), key = `${size}|${dpr}|${this.players.map(Boolean)}`;
    if (key !== this.staticKey) { this.staticCv = paintStatic(size, theme, dpr, this.players.map(Boolean), this.staticEl); this.staticKey = key; }
    const ctx = canvas.getContext('2d');
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0); ctx.clearRect(0, 0, size, size);
    const sh = this.shake > 0 ? Math.sin(this.tNow * 0.06) * this.shake * 3 : 0; this.shake = Math.max(0, this.shake - dt / 350);
    if (this.wrapEl && sh !== this.lastShake) { this.wrapEl.style.transform = sh ? `translateX(${sh.toFixed(2)}px)` : ''; this.lastShake = sh; }
    ctx.save();
    this.drawYardPulse(ctx, size, theme);
    const c = geom(size).c, g = this.game;
    // Tokens sharing a square are shrunk and spread INSIDE that square (stack.js). A token that is travelling is never part of
    // a stack, and every token eases to its target size/offset, so nothing ever jumps from one square to another.
    const groups = new Map();
    for (let s = 0; s < SEATS; s++) for (let t = 0; t < TOKENS; t++) {
      if (!this.players[s]) continue; const p = this.pos[tokenSlot(s, t)];
      if (p.moving || p.home) continue;
      const k = `${Math.round(p.x * 20)},${Math.round(p.y * 20)}`;
      (groups.get(k) || groups.set(k, []).get(k)).push(p);
    }
    const ease = 1 - Math.exp(-dt / 70);
    for (const p of this.pos) { p.tdx = 0; p.tdy = 0; p.tsc = p.home ? 0.62 : p.base ? YARD_COIN : 1; }
    for (let s = 0; s < SEATS; s++) {                         // finished coins: symmetric layout inside the home triangle
      const done = []; for (let t = 0; t < TOKENS; t++) { const p = this.pos[tokenSlot(s, t)]; if (this.players[s] && p.home && !p.moving) done.push(p); }
      if (!done.length) continue;
      const centre = toScreen(size, homeCentre(s).x, homeCentre(s).y);
      done.forEach((p, i) => { const hc = homeCell(s, i, done.length), q = toScreen(size, hc.x, hc.y); p.tdx = (q.x - centre.x) / c; p.tdy = (q.y - centre.y) / c; p.tsc = done.length > 2 ? 0.55 : 0.62; });
    }
    for (const arr of groups.values()) {
      if (arr.length < 2) continue;
      const L = stackLayout(arr.length);
      arr.forEach((p, i) => { p.tdx = L.offsets[i][0]; p.tdy = L.offsets[i][1]; p.tsc = L.scale * (p.home ? 0.9 : 1); });
    }
    // comet-style trail: a tapering ribbon in the coin's colour. Plain alpha blending (an additive glow is invisible on the white
    // squares), a darker edge for contrast on white and a lighter core.
    const TRAIL_MS = 760;
    for (const t of this.trails) t.age += dt; this.trails = this.trails.filter((t) => t.age < TRAIL_MS);
    if (this.trails.length > 1) {
      ctx.save(); ctx.lineCap = 'round'; ctx.lineJoin = 'round';
      for (let i = 1; i < this.trails.length; i++) {
        const a0 = this.trails[i - 1], b0 = this.trails[i]; if (a0.seat !== b0.seat || Math.hypot(a0.x - b0.x, a0.y - b0.y) > 1.6) continue;
        const k = 1 - b0.age / TRAIL_MS, qa = toScreen(size, a0.x, a0.y), qb = toScreen(size, b0.x, b0.y);
        ctx.beginPath(); ctx.moveTo(qa.x, qa.y); ctx.lineTo(qb.x, qb.y);
        ctx.strokeStyle = theme.seatDark[b0.seat]; ctx.globalAlpha = 0.5 * k; ctx.lineWidth = c * 0.46 * k + 1; ctx.stroke();
        ctx.strokeStyle = theme.seats[b0.seat]; ctx.globalAlpha = 0.9 * k; ctx.lineWidth = c * 0.34 * k + 1; ctx.stroke();
        ctx.strokeStyle = '#ffffff'; ctx.globalAlpha = 0.5 * k; ctx.lineWidth = c * 0.1 * k; ctx.stroke();
      }
      ctx.restore();
    }
    ctx.globalAlpha = 1;
    const list = [];
    for (let s = 0; s < SEATS; s++) for (let t = 0; t < TOKENS; t++) {
      if (!this.players[s]) continue; const p = this.pos[tokenSlot(s, t)];
      p.dx += (p.tdx - p.dx) * ease; p.dy += (p.tdy - p.dy) * ease; p.sc += (p.tsc - p.sc) * ease; p.pop = (p.pop || 0) * Math.exp(-dt / 110);
      list.push({ s, t, p });
    }
    list.sort((a, b) => (a.p.dy - a.p.y) - (b.p.dy - b.p.y));
    for (const { s, t, p } of list) {
      const q = toScreen(size, p.x, p.y), ox = q.x + p.dx * c, oy = q.y + p.dy * c;     // stack offsets are in screen space
      const hl = s === g.currentSeat && this.highlight.includes(t), pulse = 0.5 + 0.5 * Math.sin(this.tNow * 0.0065);
      const bob = hl ? Math.abs(Math.sin(this.tNow * 0.0065)) * c * 0.12 : 0;
      drawToken(ctx, ox, oy, c * 0.355, theme.seats[s], theme.seatDark[s], theme.line, (p.lift * c) / 28 + bob, p.sc * (1 + (p.pop || 0) * 0.5), hl ? 0.55 + 0.45 * pulse : 0, (this.players[s].style || {}).coin | 0);
    }
    this.rings = this.rings.filter((r) => r.t < 1);
    for (const r of this.rings) { r.t += dt / 520; const q = toScreen(size, r.x, r.y); ctx.beginPath(); ctx.arc(q.x, q.y, c * (0.4 + r.t * 1.8), 0, 7); ctx.globalAlpha = Math.max(0, 1 - r.t); ctx.lineWidth = c * 0.16 * (1 - r.t) + 1; ctx.strokeStyle = '#ffffff'; ctx.stroke(); ctx.globalAlpha = 1; }
    this.fx = this.fx.filter((f) => f.life > 0);
    for (const f of this.fx) {
      f.x += f.vx * dt / 16; f.y += f.vy * dt / 16; f.vy -= 0.0016 * dt / 16; f.life -= dt / 800;
      const q = toScreen(size, f.x, f.y); ctx.globalAlpha = Math.max(0, f.life); ctx.beginPath(); ctx.arc(q.x, q.y, f.r * c, 0, 7); ctx.fillStyle = f.color; ctx.fill(); ctx.globalAlpha = 1;
    }
    ctx.restore();
    // Does the next frame need the full 60 fps? (anything moving or easing) Otherwise the loop idles at ~30 fps.
    let easing = false; for (const p of this.pos) if (p.moving || Math.abs(p.dx - p.tdx) > 0.002 || Math.abs(p.dy - p.tdy) > 0.002 || Math.abs(p.sc - p.tsc) > 0.002 || (p.pop || 0) > 0.01) { easing = true; break; }
    this.anim = easing || this.fx.length > 0 || this.rings.length > 0 || this.trails.length > 0 || this.shake > 0;
  }
}
