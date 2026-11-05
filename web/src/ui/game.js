// The match screen, pause dialog and results/celebration.
import { h, btn, icon } from './dom.js';
import { avatarEl } from './avatars.js';
import { sfx } from './audio.js';
import { SEAT_COLORS, SEAT_NAMES } from './theme.js';
import { MatchController } from './match.js';
import { SEAT_INFO, routePercent } from '../core/seats.js';
import { LudoGame, Phase } from '../core/rules.js';
import { recordMatch } from '../core/stats.js';
import { cleanAvatar, cleanName, cleanStyle } from '../core/store.js';
import { SEATS, TOKENS } from '../core/board.js';
import { mulberry32, clockSeed } from '../core/prng.js';
const rnd = mulberry32(clockSeed());      // cosmetic randomness only (fireworks); never used for dice

export const DIE_PIPS = { 1: [4], 2: [0, 8], 3: [0, 4, 8], 4: [0, 2, 6, 8], 5: [0, 2, 4, 6, 8], 6: [0, 2, 3, 5, 6, 8] };
// 3D die: the cube is turned so that the rolled face points at the player. Opposite faces add up to 7 (1 front, 6 back, 2 top, 5 bottom, 3 right, 4 left).
const ORIENT = { 1: [0, 0], 2: [-90, 0], 3: [0, -90], 4: [0, 90], 5: [90, 0], 6: [0, 180] };
export const makeCube = () => h('div', { class: 'scene' }, h('div', { class: 'cube' }, [1, 2, 3, 4, 5, 6].map((f) => h('div', { class: `dcore c${f}` })).concat([1, 2, 3, 4, 5, 6].map((f) => h('div', { class: `dface f${f}`, 'data-face': f }, Array.from({ length: 9 }, (_, i) => h('i', { class: DIE_PIPS[f].includes(i) ? 'p' : '' })))))));
const spins = [];
const rgbOf = (hex) => { const n = parseInt(hex.slice(1), 16); return `${n >> 16},${(n >> 8) & 255},${n & 255}`; };

export function startMatch(app) {
  const d = app.data, players = [null, null, null, null];
  if (d.setup.filter((s) => s.kind === 'human').length < 1) return app.nav.setup();
  let botNo = 0;
  d.setup.forEach((s, i) => {
    const info = SEAT_INFO[i];
    const who = s.kind === 'bot' ? d.bots[botNo++] : d.profiles.find((p) => p.id === s.profileId);
    if (who) players[info.engine] = { id: who.id, name: who.name, avatar: who.avatar, bot: s.kind === 'bot', seatNo: info.no, style: cleanStyle(who.style) };
  });
  app.persist();
  launch(app, { players }, null);
}

export function resume(app) {
  const m = app.data.match, g = m && LudoGame.restore(m.snapshot);
  const ok = g && Array.isArray(m.players) && m.players.length === 4 && m.players.every((p, i) => (p === null) === !g.active[i]);
  if (!ok) { app.data.match = null; app.persist(); return app.nav.home(); }
  const players = m.players.map((p) => p && { id: String(p.id), name: cleanName(p.name, 'Player'), avatar: cleanAvatar(p.avatar), bot: !!p.bot, seatNo: p.seatNo, style: cleanStyle(p.style) });
  launch(app, { players, mstats: m.mstats }, g);
}

export function launch(app, cfg, game) {
  app.stopMatch(); app.dice.resetSession();
  const m = (app.match = new MatchController(app, cfg, game));
  const panels = [], dies = [], bubbles = [];
  const pose = (seat, v) => { const sp = spins[seat] ||= { x: 0, y: 0, z: 0 }, [bx, by] = ORIENT[v]; sp.x = bx; sp.y = by; sp.z = 0; return sp; };
  const setDie = (seat, v) => {                      // show a face with no animation (nothing rolled yet when v = 0)
    const die = dies[seat], cube = die.querySelector('.cube'); die.classList.toggle('empty', !v); die.dataset.value = v || '';
    const sp = pose(seat, v || 1); cube.style.transition = 'none'; cube.style.transform = `rotateX(${sp.x}deg) rotateY(${sp.y}deg) rotateZ(${sp.z}deg)`;
  };
  for (let seat = 0; seat < SEATS; seat++) {
    const p = cfg.players[seat], info = SEAT_INFO.find((x) => x.engine === seat);
    const top = info.no <= 2, left = info.no === 1 || info.no === 4;
    const pct = h('span', { class: 'pct' }, '0%'), fill = h('i', { style: 'width:0%' });
    dies[seat] = h('button', { class: 'die', 'data-dt': (p && p.style ? p.style.dice : 0) | 0, 'aria-label': p ? `${p.name}: roll the dice` : 'dice', disabled: true, 'data-seat': info.no, onclick: () => m.humanRoll() }, makeCube());
    setDie(seat, 0);
    const mid = h('div', { class: 'gmid' }, h('div', { class: 'gname' }, p ? p.name : ''), h('div', { class: 'pbar' }, h('span', { class: 'flag' }, icon('flag')), h('div', { class: 'ptrack' }, fill, pct)));
    const group = h('div', { class: 'ggroup' }, ...(left ? [mid, p ? avatarEl(p.avatar, 58, 'gav') : h('span')] : [p ? avatarEl(p.avatar, 58, 'gav') : h('span'), mid]));
    // the die sits on the OUTER edge of the panel; the name/progress block and the avatar sit together on the inner side
    panels[seat] = { el: h('div', { class: `gp ${left ? 'left' : 'right'} ${top ? 'top' : 'bot'} ${p ? '' : 'empty'}`, 'data-seat': info.no, style: `--c:${SEAT_COLORS[seat]};--c-rgb:${rgbOf(SEAT_COLORS[seat])}` },
      ...(left ? [dies[seat], group] : [group, dies[seat]])), fill, pct };
    bubbles[seat] = null;
  }
  // two stacked canvases: the board art (painted once per size) and a transparent layer for coins and effects (the only one redrawn)
  const staticCv = h('canvas', { class: 'board', 'aria-label': 'Ludo board' }), canvas = h('canvas', { class: 'boardfx', 'aria-hidden': 'true' });
  const shakeEl = h('div', { class: 'bshake' }, staticCv, canvas); m.staticEl = staticCv; m.wrapEl = shakeEl;
  canvas.addEventListener('pointerdown', (e) => { const r = canvas.getBoundingClientRect(); m.humanTap(e.clientX - r.left, e.clientY - r.top); });
  let last = -1;
  const refresh = () => {
    for (let seat = 0; seat < SEATS; seat++) if (cfg.players[seat]) { const v = routePercent(m.game, seat); if (panels[seat].pct.textContent !== `${v}%`) { panels[seat].pct.textContent = `${v}%`; panels[seat].fill.style.width = `${v}%`; } }
  };
  app.ui = {
    turn(seat, g) {
      panels.forEach((p, s) => p.el.classList.toggle('active', s === seat)); refresh();
      if (last !== seat) { last = seat; sfx.turn(); }
    },
    dieReady(seat, on) { dies[seat].classList.toggle('ready', on); dies[seat].disabled = !on; },
    async rollDie(seat, value) {
      const die = dies[seat], cube = die.querySelector('.cube'), scene = die.querySelector('.scene'); sfx.roll(); die.classList.remove('ready', 'empty'); die.classList.add('rolling');
      const sp = spins[seat] ||= { x: 0, y: 0, z: 0 }, [bx, by] = ORIENT[value];
      const turn = (cur, base, min) => base + 360 * Math.ceil((cur + min - base) / 360);          // always spin forward by at least `min` degrees, ending exactly on the rolled face
      const fast = app.e2e && app.e2e.fast, dur = fast ? 1 : 1000;
      sp.x = turn(sp.x, bx, 900); sp.y = turn(sp.y, by, 1080); sp.z = turn(sp.z, 0, 360);
      cube.style.transition = fast ? 'none' : `transform ${dur}ms cubic-bezier(.16,.72,.28,1)`; cube.style.transform = `rotateX(${sp.x}deg) rotateY(${sp.y}deg) rotateZ(${sp.z}deg)`;
      if (!fast && scene.animate) scene.animate([{ transform: 'translateY(0)' }, { transform: 'translateY(-26%)', offset: 0.3 }, { transform: 'translateY(0)', offset: 0.55 }, { transform: 'translateY(-8%)', offset: 0.75 }, { transform: 'translateY(0)' }], { duration: dur, easing: 'ease-in-out' });
      await new Promise((r) => setTimeout(r, dur + (fast ? 0 : 40)));
      die.classList.remove('rolling'); die.dataset.value = value; die.dataset.last = value;
    },
    toast() { /* rule messages were removed on purpose: players know the rules */ },
    banner(t, seat) { const el = h('div', { class: 'vbanner', style: `--c:${SEAT_COLORS[seat]}`, role: 'status' }, icon('crown'), h('b', {}, t)); document.body.append(el); setTimeout(() => el.remove(), (app.e2e && app.e2e.fast) ? 80 : 1900); },
  };
  const top = [2, 3].map((s) => panels[s].el), bot = [1, 0].map((s) => panels[s].el);       // Seat 1/2 above, Seat 4/3 below
  const pauseZone = h('button', { class: 'pausezone', 'aria-label': 'Pause', onclick: () => { sfx.click(); pause(app, m); } });
  app.show(h('div', { class: 'game', 'data-screen': 'game' },
    h('div', { class: 'gmain' }, h('div', { class: 'gpanels t' }, top), h('div', { class: 'boardwrap' }, shakeEl, pauseZone), h('div', { class: 'gpanels b' }, bot))));
  let prev = performance.now();
  const frame = (t) => {
    if (app.match !== m) return;
    if (!m.anim && t - prev < 30) { app.raf = requestAnimationFrame(frame); return; }          // idle: ~30 fps is plenty for the soft pulses
    const dt = Math.min(50, t - prev); prev = t; m.draw(canvas, dt); refresh(); app.raf = requestAnimationFrame(frame);
  };
  app.raf = requestAnimationFrame(frame);
  m.run().catch((e) => { console.error(e); });
}

export function pause(app, m) {
  if (app.overlay) return;
  m.paused = true;
  const card = h('div', { class: 'card surface' }), modal = h('div', { class: 'modal', 'data-modal': 'pause' }, card);
  const close = () => { app.overlay = null; m.paused = false; modal.remove(); };
  const home = () => {
    app.overlay = card;
    card.replaceChildren(h('h2', {}, 'Paused'), h('small', {}, 'Your match is saved automatically.'), btn('Resume', close, 'primary', 'play'),
      btn('Dice Fairness', () => app.nav.fairness(home, { match: m.players.filter(Boolean).map((p) => p.id) }), 'alt', 'dice'), btn('Sound & Feedback', () => app.nav.soundFeedback(home), 'alt', 'sound'), btn('Themes', () => app.nav.appearance(home), 'alt', 'palette'),
      btn('Save & exit', () => { app.persistMatch(m); close(); app.nav.home(); }, 'alt', 'resume'),
      btn('Abandon match', () => { if (confirm('Abandon this match? It will not be saved or counted.')) { close(); app.data.match = null; app.persist(); app.nav.home(); } }, 'alt danger', 'trash'));
  };
  document.body.append(modal); home();
}

export function persistMatch(app, m) {
  if (m.game.phase === Phase.GameOver) return;
  app.data.match = { players: m.players, snapshot: m.game.snapshot(), mstats: m.mstats };
  app.persist();
}

export function finishMatch(app, m) {
  const g = m.game, d = app.data;
  const order = g.finishOrder.slice();
  const rest = [0, 1, 2, 3].filter((s) => m.players[s] && !order.includes(s)).sort((a, b) => g.tokensHome(b) - g.tokensHome(a));
  const ranking = order.concat(rest).map((seat, i) => ({ seat, rank: i + 1, p: m.players[seat], info: SEAT_INFO.find((x) => x.engine === seat), ms: m.mstats.seats[seat] }));
  const known = (id) => !!d.stats[id];
  recordMatch(d, ranking.filter((r) => known(r.p.id)).map((r) => ({ id: r.p.id, rank: r.rank, captures: r.ms.captures, timesCaptured: r.ms.captured, tokensHome: r.ms.home })),
    Object.entries(m.mstats.cap).map(([k, n]) => { const [a, b] = k.split('>').map(Number); return { by: m.players[a].id, victim: m.players[b].id, n }; }).filter((c) => known(c.by) && known(c.victim)));
  d.history.unshift({ at: Date.now(), ranking: ranking.map((r) => ({ id: r.p.id, name: r.p.name, bot: r.p.bot, seat: r.info.no, captures: r.ms.captures })) });
  d.history.length = Math.min(d.history.length, 30);
  d.match = null; app.persist();
  sfx.win();
  const ids = ranking.map((r) => r.p.id);
  celebrate(app, ranking, () => leaderboardModal(app, m, ranking, ids));
}

// ---------------------------------------------------------------- celebration: fireworks, confetti, crown, winner avatar
function celebrate(app, ranking, done) {
  const winner = ranking[0], fast = app.e2e && app.e2e.fast;
  const cv = h('canvas', { class: 'fw', 'aria-hidden': 'true' });
  const go = h('button', { class: 'btn primary xl cel-go', 'data-act': 'continue', onclick: () => { finish(); } }, 'See the results');
  const wc = SEAT_COLORS[winner.info.engine];
  const box = h('div', { class: 'celebrate', 'data-modal': 'celebrate', style: `--c:${wc}` }, cv,
    h('div', { class: 'cel-card' },
      h('div', { class: 'crown-wrap' }, icon('crown', 'huge')),
      h('div', { class: 'cel-av' }, h('i', { class: 'cel-ring' }), avatarEl(winner.p.avatar, 148, 'big')),
      h('small', { class: 'cel-kicker' }, 'WINNER'), h('h2', {}, winner.p.name), h('small', {}, `${SEAT_NAMES[winner.info.engine]} · Seat ${winner.info.no}`), go));
  document.body.append(box);
  let raf = 0, alive = true;
  const finish = () => { if (!alive) return; alive = false; cancelAnimationFrame(raf); box.remove(); done(); };
  if (fast) { setTimeout(() => { go.style.opacity = 1; }, 0); return; }
  const dpr = Math.min(2, globalThis.devicePixelRatio || 1);
  let W = 0, H = 0; const fit = () => { W = innerWidth; H = innerHeight; cv.width = W * dpr; cv.height = H * dpr; }; fit();
  const ctx = cv.getContext('2d'), parts = [], rockets = [], conf = [], pal = ['#ff4d5a', '#34c759', '#ffd23f', '#3aa0ff', '#ffffff', wc];
  const burst = (x, y) => { const col = pal[(rnd() * pal.length) | 0], n = 46; for (let i = 0; i < n; i++) { const a = (i / n) * Math.PI * 2 + rnd() * 0.2, v = 2.2 + rnd() * 3.4; parts.push({ x, y, vx: Math.cos(a) * v, vy: Math.sin(a) * v, life: 1, col, r: 1.6 + rnd() * 1.6 }); } };
  const launch = () => rockets.push({ x: W * (0.15 + rnd() * 0.7), y: H, vy: -(H / 52) * (0.75 + rnd() * 0.3), top: H * (0.14 + rnd() * 0.3) });
  for (let i = 0; i < 90; i++) conf.push({ x: rnd() * W, y: -rnd() * H, vy: 1.2 + rnd() * 2.4, vx: (rnd() - 0.5) * 1.2, rot: rnd() * 6, vr: (rnd() - 0.5) * 0.2, w: 6 + rnd() * 7, c: pal[(rnd() * pal.length) | 0] });
  let t0 = performance.now(), nextLaunch = 0, prev = t0;
  const frame = (t) => {
    if (!alive) return; const dt = Math.min(2.2, (t - prev) / 16.67); prev = t;
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0); ctx.clearRect(0, 0, W, H);
    if (t - t0 > nextLaunch) { launch(); nextLaunch = t - t0 + 380 + rnd() * 420; }
    for (const r of rockets) { r.y += r.vy * dt; ctx.fillStyle = '#fff'; ctx.fillRect(r.x - 1.5, r.y, 3, 14); if (r.y <= r.top) { r.dead = true; burst(r.x, r.y); } }
    for (let i = rockets.length - 1; i >= 0; i--) if (rockets[i].dead) rockets.splice(i, 1);
    ctx.lineCap = 'round';
    for (const p of parts) { ctx.globalAlpha = Math.max(0, p.life); ctx.strokeStyle = p.col; ctx.lineWidth = p.r; ctx.beginPath(); ctx.moveTo(p.x, p.y); p.x += p.vx * dt; p.y += p.vy * dt; p.vy += 0.06 * dt; p.vx *= 0.992; ctx.lineTo(p.x, p.y); ctx.stroke(); p.life -= 0.011 * dt; }
    for (let i = parts.length - 1; i >= 0; i--) if (parts[i].life <= 0) parts.splice(i, 1);
    ctx.globalAlpha = 1;
    for (const c of conf) { c.x += c.vx * dt; c.y += c.vy * dt; c.rot += c.vr * dt; if (c.y > H + 20) { c.y = -20; c.x = rnd() * W; } ctx.save(); ctx.translate(c.x, c.y); ctx.rotate(c.rot); ctx.fillStyle = c.c; ctx.fillRect(-c.w / 2, -c.w / 4, c.w, c.w / 2); ctx.restore(); }
    raf = requestAnimationFrame(frame);
  };
  raf = requestAnimationFrame(frame);
  go.style.opacity = 0; setTimeout(() => { go.style.opacity = 1; go.style.pointerEvents = 'auto'; }, 1600); go.style.pointerEvents = 'none';
  addEventListener('resize', fit, { once: true });
}

// ---------------------------------------------------------------- match leaderboard with detailed stats
function leaderboardModal(app, m, ranking, ids) {
  const sess = (id) => app.dice.session[id] || null, sum = (a) => a.reduce((x, y) => x + y, 0);
  const rows = ranking.map((r) => {
    const k = r.ms.captures, dth = r.ms.captured, rec = sess(r.p.id), rolls = rec ? sum(rec.faces) + sum(rec.restricted) : 0, sixes = rec ? rec.faces[5] : 0;
    let most = null; for (const [key, n] of Object.entries(m.mstats.cap)) { const [a, b] = key.split('>').map(Number); if (a === r.seat && (!most || n > most.n)) most = { seat: b, n }; }
    return { r, k, dth, kd: k / Math.max(1, dth), rolls, sixes, home: r.ms.home, most };
  });
  const medal = ['#f5c542', '#c0c6d0', '#cd8b4a', '#8f98a8'];
  const modal = h('div', { class: 'modal results', 'data-modal': 'results' }, h('div', { class: 'card surface lb-card' },
    h('h2', {}, 'Match leaderboard'),
    h('div', { class: 'lbscroll' }, h('table', { class: 'lb' },
      h('thead', {}, h('tr', {}, ['#', 'Player', 'Kills', 'Killed', 'K/D', 'Home', 'Rolls', 'Sixes'].map((t) => h('th', {}, t)))),
      h('tbody', {}, rows.map((x) => h('tr', { style: `--c:${SEAT_COLORS[x.r.info.engine]};--m:${medal[x.r.rank - 1]}` },
        h('td', {}, h('span', { class: 'medal' }, x.r.rank)),
        h('td', { class: 'who' }, avatarEl(x.r.p.avatar, 34), h('span', {}, h('b', {}, x.r.p.name), h('small', {}, x.most ? `Killed ${m.players[x.most.seat].name} most (${x.most.n})` : 'No kills'))),
        h('td', {}, x.k), h('td', {}, x.dth), h('td', {}, x.kd.toFixed(2)), h('td', {}, `${x.home}/4`), h('td', {}, x.rolls), h('td', {}, x.sixes)))))),
    h('div', { class: 'row actions' },
      btn('Play again', () => { modal.remove(); launch(app, { players: m.players }, null); }, 'primary', 'play'),
      btn('Dice Fairness', () => { modal.remove(); app.nav.fairness(app.nav.home, { match: ids }); }, 'alt', 'dice'),
      btn('Home', () => { modal.remove(); app.nav.home(); }, 'alt'))));
  document.body.append(modal);
}
export { TOKENS };
