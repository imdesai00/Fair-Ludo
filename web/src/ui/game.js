// The match screen, pause dialog and results/celebration.
import { h, btn, icon } from './dom.js';
import { avatarEl } from './avatars.js';
import { sfx } from './audio.js';
import { SEAT_COLORS, SEAT_NAMES } from './theme.js';
import { MatchController } from './match.js';
import { SEAT_INFO, routePercent } from '../core/seats.js';
import { LudoGame, Phase } from '../core/rules.js';
import { recordMatch } from '../core/stats.js';
import { cleanAvatar, cleanName } from '../core/store.js';
import { SEATS, TOKENS } from '../core/board.js';

const DIE_PIPS = { 1: [4], 2: [0, 8], 3: [0, 4, 8], 4: [0, 2, 6, 8], 5: [0, 2, 4, 6, 8], 6: [0, 2, 3, 5, 6, 8] };
const rgbOf = (hex) => { const n = parseInt(hex.slice(1), 16); return `${n >> 16},${(n >> 8) & 255},${n & 255}`; };

export function startMatch(app) {
  const d = app.data, players = [null, null, null, null];
  if (d.setup.filter((s) => s.kind === 'human').length < 1) return app.nav.setup();
  let botNo = 0;
  d.setup.forEach((s, i) => {
    const info = SEAT_INFO[i];
    const who = s.kind === 'bot' ? d.bots[botNo++] : d.profiles.find((p) => p.id === s.profileId);
    if (who) players[info.engine] = { id: who.id, name: who.name, avatar: who.avatar, bot: s.kind === 'bot', seatNo: info.no };
  });
  app.persist();
  launch(app, { players }, null);
}

export function resume(app) {
  const m = app.data.match, g = m && LudoGame.restore(m.snapshot);
  const ok = g && Array.isArray(m.players) && m.players.length === 4 && m.players.every((p, i) => (p === null) === !g.active[i]);
  if (!ok) { app.data.match = null; app.persist(); return app.nav.home(); }
  const players = m.players.map((p) => p && { id: String(p.id), name: cleanName(p.name, 'Player'), avatar: cleanAvatar(p.avatar), bot: !!p.bot, seatNo: p.seatNo });
  launch(app, { players, mstats: m.mstats }, g);
}

export function launch(app, cfg, game) {
  app.stopMatch();
  const m = (app.match = new MatchController(app, cfg, game));
  const panels = [], dies = [], bubbles = [];
  const setDie = (seat, v, six) => { const die = dies[seat]; die.classList.toggle('six', !!six); die.replaceChildren(...Array.from({ length: 9 }, (_, i) => h('i', { class: v && DIE_PIPS[v].includes(i) ? 'p' : '' })), ...(v ? [] : [h('em', {}, '?')])); die.dataset.value = v || ''; };
  const hint = h('div', { class: 'hint', 'aria-live': 'polite' }, '');
  for (let seat = 0; seat < SEATS; seat++) {
    const p = cfg.players[seat], info = SEAT_INFO.find((x) => x.engine === seat);
    const top = info.no <= 2, left = info.no === 1 || info.no === 4;
    const pct = h('span', { class: 'pct' }, '0%'), fill = h('i', { style: 'width:0%' });
    dies[seat] = h('button', { class: 'die', 'aria-label': p ? `${p.name}: roll the dice` : 'dice', disabled: true, 'data-seat': info.no, onclick: () => m.humanRoll() });
    setDie(seat, 0);
    panels[seat] = { el: h('div', { class: `gp ${left ? 'left' : 'right'} ${top ? 'top' : 'bot'} ${p ? '' : 'empty'}`, 'data-seat': info.no, style: `--c:${SEAT_COLORS[seat]};--c-rgb:${rgbOf(SEAT_COLORS[seat])}` },
      p ? avatarEl(p.avatar, 58, 'gav') : h('span'), h('div', { class: 'gmid' }, h('div', { class: 'gname' }, p ? p.name : ''), h('div', { class: 'pbar' }, h('span', { class: 'flag' }, icon('flag')), fill, pct)),
      dies[seat]), fill, pct };
    bubbles[seat] = null;
  }
  const canvas = h('canvas', { class: 'board', 'aria-label': 'Ludo board' });
  canvas.addEventListener('pointerdown', (e) => { const r = canvas.getBoundingClientRect(); m.humanTap(e.clientX - r.left, e.clientY - r.top); });
  let last = -1;
  const refresh = () => {
    for (let seat = 0; seat < SEATS; seat++) if (cfg.players[seat]) { const v = routePercent(m.game, seat); if (panels[seat].pct.textContent !== `${v}%`) { panels[seat].pct.textContent = `${v}%`; panels[seat].fill.style.width = `${v}%`; } }
  };
  app.ui = {
    turn(seat, g) {
      panels.forEach((p, s) => p.el.classList.toggle('active', s === seat)); refresh();
      const p = cfg.players[seat]; if (last !== seat) { last = seat; sfx.turn(); }
      hint.textContent = g.phase === Phase.AwaitingRoll ? (p.bot ? `${p.name} is rolling…` : `${p.name}: tap your dice`) : (p.bot ? `${p.name} is thinking…` : `${p.name}: choose a token`);
    },
    hint(t) { hint.textContent = t; },
    dieReady(seat, on) { dies[seat].classList.toggle('ready', on); dies[seat].disabled = !on; },
    async rollDie(seat, value) {
      const die = dies[seat]; sfx.roll(); die.classList.add('rolling'); die.classList.remove('ready');
      const cyc = [3, 5, 2, 6, 1, 4], frames = app.e2e ? 1 : (app.data.settings.reduceMotion ? 3 : 9);   // cosmetic, fixed order: the value was drawn before this started
      for (let i = 0; i < frames; i++) { setDie(seat, cyc[i % 6], false); await new Promise((r) => setTimeout(r, app.e2e ? 1 : 62)); }
      setDie(seat, value, value === 6); die.classList.remove('rolling'); die.dataset.last = value;
    },
    toast(t) { document.querySelectorAll('.toast').forEach((n) => n.remove()); const el = h('div', { class: 'toast', role: 'status' }, t); document.body.append(el); setTimeout(() => el.remove(), app.e2e ? 50 : 1400); },
    banner(t, seat) { const el = h('div', { class: 'vbanner', style: `--c:${SEAT_COLORS[seat]}`, role: 'status' }, icon('crown'), h('b', {}, t)); document.body.append(el); setTimeout(() => el.remove(), app.e2e ? 80 : 1900); },
  };
  const top = [2, 3].map((s) => panels[s].el), bot = [1, 0].map((s) => panels[s].el);       // Seat 1/2 above, Seat 4/3 below
  app.show(h('div', { class: 'game', 'data-screen': 'game' },
    h('div', { class: 'gtop' }, h('button', { class: 'iconbtn', 'aria-label': 'Pause', onclick: () => { sfx.click(); pause(app, m); } }, icon('pause')), h('div', { class: 'gtitle' }, 'LUDO'), h('span', { class: 'gspacer' })),
    h('div', { class: 'gmain' },
      h('div', { class: 'gpanels t' }, top), h('div', { class: 'boardwrap' }, canvas), h('div', { class: 'gpanels b' }, bot), hint)));
  let prev = performance.now();
  const frame = (t) => { const dt = Math.min(50, t - prev); prev = t; if (app.match === m) { m.draw(canvas, dt); refresh(); app.raf = requestAnimationFrame(frame); } };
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
      btn('Dice Fairness', () => app.nav.fairness(home), 'alt', 'dice'), btn('Sound & Feedback', () => app.nav.soundFeedback(home), 'alt', 'sound'), btn('Themes', () => app.nav.appearance(home), 'alt', 'palette'),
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
  const winner = ranking[0];
  const confetti = h('div', { class: 'confetti', 'aria-hidden': 'true' }, Array.from({ length: 46 }, (_, i) => h('i', { style: `left:${(i * 37) % 100}%;background:${SEAT_COLORS[i % 4]};animation-delay:${((i * 53) % 100) / 60}s;animation-duration:${2.4 + ((i * 29) % 10) / 6}s` })));
  const modal = h('div', { class: 'modal results', 'data-modal': 'results' }, confetti, h('div', { class: 'card surface' },
    h('div', { class: 'victory' }, icon('crown', 'huge'), h('h2', {}, `${winner.p.name} wins!`), h('small', {}, `${SEAT_NAMES[winner.info.engine]} · Seat ${winner.info.no}`)),
    h('div', { class: 'podium' }, ranking.map((r) => h('div', { class: `pod p${r.rank}`, style: `--c:${SEAT_COLORS[r.info.engine]}` }, avatarEl(r.p.avatar, r.rank === 1 ? 64 : 50), h('b', {}, `#${r.rank}`), h('span', {}, r.p.name), h('small', {}, `${r.ms.captures} capture${r.ms.captures === 1 ? '' : 's'}`)))),
    btn('Play again', () => { modal.remove(); launch(app, { players: m.players }, null); }, 'primary', 'play'), btn('Dice Fairness', () => { modal.remove(); app.nav.fairness(app.nav.home); }, 'alt', 'dice'), btn('Home', () => { modal.remove(); app.nav.home(); }, 'alt')));
  document.body.append(modal);
}
export { TOKENS };
