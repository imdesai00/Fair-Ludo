import { DiceService, faceCount, seatFaceCount, seatTotalRolls, totalRolls } from './core/dice.js';
import { fairnessReport, EXPLAINER, Verdict } from './core/fairness.js';
import { LudoGame, Phase, countChangedRules, defaultRules } from './core/rules.js';
import { Difficulty } from './core/bots.js';
import { load, save, cleanName, cleanAvatar, newProfileId, PROFILE_MAX, THEMES as THEME_NAMES } from './core/store.js';
import { SEATS, TOKENS, HOME } from './core/board.js';
import { THEMES, SEAT_NAMES, applyTheme } from './ui/theme.js';
import { audio, sfx } from './ui/audio.js';
import { MatchController, defaultMatchPlayers } from './ui/match.js';
import { AVATARS, avatarEl } from './ui/avatars.js';

const $app = document.getElementById('app');
const params = new URLSearchParams(location.search);
const storage = (() => { try { const s = globalThis.localStorage; s.getItem('x'); return s; } catch { const m = new Map(); return { getItem: (k) => m.get(k) ?? null, setItem: (k, v) => m.set(k, v) }; } })();

function h(tag, attrs, ...kids) {
  const el = document.createElement(tag);
  for (const [k, v] of Object.entries(attrs || {})) {
    if (k === 'class') el.className = v; else if (k.startsWith('on')) el.addEventListener(k.slice(2), v);
    else if (k === 'style') el.style.cssText = v; else if (v !== false && v != null) el.setAttribute(k, v === true ? '' : v);
  }
  for (const kid of kids.flat()) if (kid != null && kid !== false) el.append(kid.nodeType ? kid : document.createTextNode(String(kid)));
  return el;
}

const app = {
  data: load(storage), e2e: params.get('e2e') ? { auto: params.get('e2e') === 'auto' } : null,
  match: null, stack: [], raf: 0, ui: null,
};
app.dice = new DiceService(app.data.dice);
app.data.dice = app.dice.lifetime;
const persist = () => save(storage, app.data);
const applySettings = () => { applyTheme(app.data.settings.theme); audio.enabled = app.data.settings.sound; audio.haptics = app.data.settings.haptics; };
applySettings();

let overlay = null;      // when set, screens render inside the pause dialog and the game underneath stays alive
function show(screen) { if (overlay) { overlay.replaceChildren(screen); return; } stopLoop(); $app.replaceChildren(screen); }
function stopLoop() { cancelAnimationFrame(app.raf); app.raf = 0; }
const btn = (label, fn, cls = '') => h('button', { class: `btn ${cls}`, onclick: () => { sfx.click(); fn(); } }, label);
const back = (fn) => h('button', { class: 'iconbtn', 'aria-label': 'Back', onclick: () => { sfx.click(); fn(); } }, '‹');
const head = (title, onBack) => h('div', { class: 'topbar' }, back(onBack), h('h2', {}, title));

// ------------------------------------------------------------------ menu
function menu() {
  app.match && (app.match.stop(), app.match = null);
  const resumable = app.data.match && LudoGame.restore(app.data.match.snapshot);
  show(h('div', { class: 'screen', 'data-screen': 'menu' },
    h('div', { class: 'title' }, 'Fair Ludo', h('small', {}, 'PROVABLY FAIR DICE · OFFLINE')),
    h('div', { class: 'menu' },
      resumable && btn('▶  Resume game', resume),
      btn('Play vs Bots', () => setup('bots'), resumable ? 'alt' : ''),
      btn('Pass & Play', () => setup('pass'), 'alt'),
      btn('👤  Profiles', () => profiles(menu), 'alt'),
      h('div', { class: 'row' }, btn('🎲 Dice Fairness', () => fairness(menu), 'alt sm'), btn('📊 Stats', stats, 'alt sm')),
      h('div', { class: 'row' }, btn('🕘 History', history, 'alt sm'), btn('⚙ Settings', () => settings(menu), 'alt sm')),
      h('div', { class: 'lbl', style: 'text-align:center' }, 'No ads · no accounts · no internet'))));
}

// ------------------------------------------------------------------ profiles
const guestAvatar = (seat) => ({ t: 'e', i: [0, 4, 7, 12][seat] });
const profileById = (id) => app.data.profiles.find((p) => p.id === id) || null;

function profiles(onBack) {
  const d = app.data;
  show(h('div', { class: 'screen', 'data-screen': 'profiles' }, head('Profiles', onBack),
    h('div', { class: 'menu' },
      d.profiles.length ? d.profiles.map((p) => h('button', { class: 'card row profile-row', 'data-profile': p.id, onclick: () => { sfx.click(); editProfile(p, () => profiles(onBack)); } },
        avatarEl(p.avatar, 52), h('div', { style: 'flex:1;text-align:left;min-width:0' }, h('div', { class: 'nm', style: 'font-weight:800;font-size:18px' }, p.name), h('div', { class: 'sub' }, `${p.played} played · ${p.won} won`)), h('span', {}, '✎')))
        : h('div', { class: 'card' }, 'No profiles yet. Create one so you can pick your name and picture with a single tap when you start a game.'),
      btn(d.profiles.length >= PROFILE_MAX ? `Limit of ${PROFILE_MAX} reached` : '＋ New profile', () => editProfile(null, () => profiles(onBack)), d.profiles.length >= PROFILE_MAX ? 'alt' : ''))));
  if (d.profiles.length >= PROFILE_MAX) $app.querySelector('.menu .btn:last-child').disabled = true;
}

function editProfile(existing, done) {
  const d = app.data;
  const draft = existing ? { ...existing, avatar: { ...existing.avatar } } : { id: newProfileId(), name: `Player ${d.profiles.length + 1}`, avatar: { t: 'e', i: d.profiles.length % AVATARS.length }, played: 0, won: 0 };
  const render = () => {
    const file = h('input', { type: 'file', accept: 'image/*', style: 'display:none', 'aria-label': 'Choose a photo', onchange: (e) => { const f = e.target.files && e.target.files[0]; if (f) cropPhoto(f, (av) => { draft.avatar = av; render(); }); e.target.value = ''; } });
    show(h('div', { class: 'screen', 'data-screen': 'profile-edit' }, head(existing ? 'Edit profile' : 'New profile', done),
      h('div', { class: 'menu' },
        h('div', { class: 'card', style: 'display:flex;flex-direction:column;align-items:center;gap:10px' }, avatarEl(draft.avatar, 96, 'big'),
          h('input', { type: 'text', maxlength: 12, value: draft.name, 'aria-label': 'Profile name', onchange: (e) => { draft.name = cleanName(e.target.value, 'Player'); e.target.value = draft.name; }, oninput: (e) => { draft.name = e.target.value; } })),
        h('div', { class: 'card' }, h('div', { class: 'lbl' }, 'Choose an avatar'),
          h('div', { class: 'avatar-grid' }, AVATARS.map((_, i) => h('button', { class: `av-btn ${draft.avatar.t === 'e' && draft.avatar.i === i ? 'on' : ''}`, 'aria-label': `Avatar ${i + 1}`, 'data-avatar': i, onclick: () => { sfx.click(); draft.avatar = { t: 'e', i }; render(); } }, avatarEl({ t: 'e', i }, 52)))),
          h('div', { style: 'margin-top:10px' }, btn('🖼  Photo from gallery', () => file.click(), 'alt sm'), file)),
        btn('Save profile', () => {
          draft.name = cleanName(draft.name, 'Player');
          if (existing) Object.assign(existing, draft); else d.profiles.push(draft);
          persist(); done();
        }),
        existing && btn('Delete profile', () => {
          if (!confirm(`Delete ${existing.name}?`)) return;
          d.profiles = d.profiles.filter((p) => p !== existing); d.slots = d.slots.map((id) => (id === existing.id ? null : id)); app.setupCfg = null; persist(); done();
        }, 'alt'))));
  };
  render();
}

/** Square crop of a gallery photo with zoom + pan, exported as a 128x128 JPEG data URL. */
function cropPhoto(file, onDone) {
  const reader = new FileReader();
  reader.onerror = () => app.ui && 0;
  reader.onload = () => {
    const img = new Image();
    img.onerror = () => alert('That file could not be read as a picture.');
    img.onload = () => {
      const st = { zoom: 1, px: 0, py: 0 };
      const cv = h('canvas', { width: 240, height: 240, style: 'width:240px;height:240px;border-radius:16px;border:3px solid var(--ink);background:#000;align-self:center', 'data-crop': '1' });
      const paint = (c, size) => {
        const ctx = c.getContext('2d'), base = Math.min(img.naturalWidth, img.naturalHeight) / st.zoom;
        const sx = (img.naturalWidth - base) / 2 + (st.px * (img.naturalWidth - base)) / 2, sy = (img.naturalHeight - base) / 2 + (st.py * (img.naturalHeight - base)) / 2;
        ctx.fillStyle = '#fff'; ctx.fillRect(0, 0, size, size); ctx.drawImage(img, Math.max(0, sx), Math.max(0, sy), base, base, 0, 0, size, size);
      };
      const redraw = () => paint(cv, 240);
      const slider = (label, min, max, step, key) => h('label', { class: 'row sp' }, h('span', {}, label), h('input', { type: 'range', min, max, step, value: st[key], style: 'flex:1', 'aria-label': label, oninput: (e) => { st[key] = +e.target.value; redraw(); } }));
      const card = h('div', { class: 'card' }, h('h2', {}, 'Crop photo'), cv, slider('Zoom', 1, 4, 0.05, 'zoom'), slider('Left / right', -1, 1, 0.02, 'px'), slider('Up / down', -1, 1, 0.02, 'py'),
        btn('Use this photo', () => {
          const out = document.createElement('canvas'); out.width = out.height = 128; paint(out, 128);
          let url = out.toDataURL('image/jpeg', 0.85); if (url.length > 55000) url = out.toDataURL('image/jpeg', 0.6);
          modal.remove(); onDone(cleanAvatar({ t: 'i', d: url }));
        }), btn('Cancel', () => modal.remove(), 'alt'));
      const modal = h('div', { class: 'modal', 'data-modal': 'crop' }, card); document.body.append(modal); redraw();
    };
    img.src = reader.result;
  };
  reader.readAsDataURL(file);
}

// ------------------------------------------------------------------ setup
function initSlots() {
  const d = app.data, used = new Set(d.slots.filter(Boolean));
  const spare = d.profiles.filter((p) => !used.has(p.id));
  return [0, 1, 2, 3].map((seat) => {
    const p = profileById(d.slots[seat]);
    return p ? { profileId: p.id, name: p.name, avatar: p.avatar } : { profileId: null, name: d.names[seat], avatar: guestAvatar(seat), auto: true };
  });
}

function setup(mode) {
  const cfg = app.setupCfg && app.setupCfg.mode === mode ? app.setupCfg : (app.setupCfg = { mode, count: mode === 'bots' ? 4 : 2, difficulty: Difficulty.Medium, slots: initSlots() });
  const render = () => {
    const names = app.data.names;
    const seats = { 2: [0, 2], 3: [0, 1, 2], 4: [0, 1, 2, 3] }[cfg.count];
    const human = seats.filter((s) => mode === 'pass' || s === 0);
    // seats the player has not chosen by hand are quick-filled from saved profiles that are not already seated
    const seated = new Set(human.map((s) => cfg.slots[s].profileId).filter(Boolean));
    for (const s of human) { const sl = cfg.slots[s]; if (sl.profileId || !sl.auto) continue; const p = app.data.profiles.find((x) => !seated.has(x.id)); if (p) { seated.add(p.id); cfg.slots[s] = { profileId: p.id, name: p.name, avatar: p.avatar, auto: true }; } }
    const seg = (items, cur, set) => h('div', { class: 'seg' }, items.map(([label, v]) => h('button', { class: cur === v ? 'on' : '', onclick: () => { sfx.click(); set(v); render(); } }, label)));
    const slotRow = (s) => {
      const slot = cfg.slots[s], prof = profileById(slot.profileId);
      return h('div', { class: 'row slot', 'data-seat': s, style: 'margin-bottom:10px' },
        h('button', { class: 'avbtn', 'aria-label': `${SEAT_NAMES[s]} player picture`, style: `--c:var(--s${s})`, onclick: () => pickProfile(cfg, s, render) }, avatarEl(slot.avatar, 46)),
        prof ? h('div', { class: 'nm', style: 'flex:1;font-weight:800;font-size:17px;min-width:0' }, prof.name, h('div', { class: 'sub' }, `${SEAT_NAMES[s]} · profile`))
          : h('input', { type: 'text', maxlength: 12, value: slot.name, 'aria-label': `${SEAT_NAMES[s]} name`, style: 'flex:1', onchange: (e) => { slot.name = cleanName(e.target.value, `Player ${s + 1}`); names[s] = slot.name; e.target.value = slot.name; persist(); } }),
        h('button', { class: 'btn alt sm', onclick: () => pickProfile(cfg, s, render) }, 'Profile ▾'));
    };
    show(h('div', { class: 'screen', 'data-screen': 'setup' },
      head(mode === 'bots' ? 'Play vs Bots' : 'Pass & Play', menu),
      h('div', { class: 'menu' },
        h('div', { class: 'card' }, h('div', { class: 'lbl' }, 'Players'), seg([['2', 2], ['3', 3], ['4', 4]], cfg.count, (v) => (cfg.count = v))),
        mode === 'bots' && h('div', { class: 'card' }, h('div', { class: 'lbl' }, 'Bot level'), seg([['Easy', 0], ['Medium', 1], ['Hard', 2]], cfg.difficulty, (v) => (cfg.difficulty = v)),
          h('div', { class: 'lbl', style: 'margin-top:8px;text-transform:none' }, 'Bots only choose which token to move. They roll the same dice as you.')),
        h('div', { class: 'card' }, h('div', { class: 'lbl' }, mode === 'bots' ? 'You' : 'Players'), human.map(slotRow)),
        h('div', { class: 'card row sp' }, h('span', {}, `Rules: ${countChangedRules(app.data.settings.rules) ? countChangedRules(app.data.settings.rules) + ' changed' : 'classic'}`), btn('Edit', () => settings(() => setup(mode)), 'alt sm')),
        btn('Start game', () => start(mode, cfg)))));
  };
  render();
}

function pickProfile(cfg, seat, rerender) {
  const d = app.data, usedElsewhere = new Set(cfg.slots.filter((_, s) => s !== seat).map((x) => x.profileId).filter(Boolean));
  const close = () => modal.remove();
  const choose = (p) => { cfg.slots[seat] = p ? { profileId: p.id, name: p.name, avatar: p.avatar } : { profileId: null, name: d.names[seat], avatar: guestAvatar(seat), auto: false }; close(); rerender(); };
  const modal = h('div', { class: 'modal', 'data-modal': 'pick', onclick: (e) => e.target === modal && close() }, h('div', { class: 'card' }, h('h2', {}, `${SEAT_NAMES[seat]} player`),
    d.profiles.map((p) => h('button', { class: 'card row profile-row', 'data-profile': p.id, disabled: usedElsewhere.has(p.id), onclick: () => { sfx.click(); choose(p); } }, avatarEl(p.avatar, 44), h('div', { style: 'flex:1;text-align:left' }, h('b', {}, p.name), h('div', { class: 'sub' }, usedElsewhere.has(p.id) ? 'already playing' : `${p.played} played · ${p.won} won`)))),
    h('button', { class: 'card row profile-row', 'data-guest': '1', onclick: () => { sfx.click(); choose(null); } }, avatarEl(guestAvatar(seat), 44), h('b', {}, 'Guest (type a name)')),
    btn('＋ New profile', () => { close(); editProfile(null, () => { app.setupCfg = cfg; const p = d.profiles[d.profiles.length - 1]; if (p) cfg.slots[seat] = { profileId: p.id, name: p.name, avatar: p.avatar }; setup(cfg.mode); }); }, 'alt sm'),
    btn('Close', close, 'alt sm')));
  document.body.append(modal);
}

function start(mode, cfg) {
  const players = defaultMatchPlayers(mode, cfg.count, cfg.difficulty, cfg.slots);
  app.data.slots = cfg.slots.map((x) => x.profileId || null); persist();
  launch({ mode, players }, null);
}
function resume() {
  const m = app.data.match, g = m && LudoGame.restore(m.snapshot);
  if (!g) { app.data.match = null; persist(); return menu(); }
  launch({ mode: m.mode, players: m.players.map((p) => p && { ...p, avatar: cleanAvatar(p.avatar), bot: !!p.bot }) }, g);
}

// ------------------------------------------------------------------ game screen
const EMOTES = ['😀', '😂', '😎', '😭', '👏', '🔥'];
const DIE_PIPS = { 1: [4], 2: [0, 8], 3: [0, 4, 8], 4: [0, 2, 6, 8], 5: [0, 2, 4, 6, 8], 6: [0, 2, 3, 5, 6, 8] };

function launch(matchCfg, game) {
  if (app.match) app.match.stop();
  const m = (app.match = new MatchController(app, matchCfg, game));
  const cards = [], bubbles = [], dies = [];
  const setDie = (s, v, six) => { const die = dies[s]; die.classList.toggle('six', !!six); die.replaceChildren(...Array.from({ length: 9 }, (_, i) => h('i', { class: v && DIE_PIPS[v].includes(i) ? 'p' : '' })), ...(v ? [] : [h('em', {}, '?')])); die.dataset.value = v || ''; };
  const hint = h('div', { class: 'hint', 'aria-live': 'polite' }, '');
  for (let s = 0; s < SEATS; s++) {
    const p = matchCfg.players[s];
    const sub = h('div', { class: 'sub' }), bub = h('span', { class: 'bubble', style: 'display:none' });
    bubbles[s] = bub;
    dies[s] = h('button', { class: 'die', 'aria-label': p ? `${p.name}: roll the dice` : 'dice', disabled: true, 'data-seat': s, onclick: () => m.humanRoll() });
    setDie(s, 0);
    cards[s] = { el: h('div', { class: `pcard ${p ? '' : 'empty'}`, 'data-seat': s, style: `--c:var(--s${s})` }, p ? avatarEl(p.avatar, 36, 'ring') : h('span'),
      h('div', { style: 'min-width:0;flex:1' }, h('div', { class: 'nm' }, p ? p.name : ''), sub), dies[s], bub), sub };
  }
  const canvas = h('canvas', { class: 'board', 'aria-label': 'Ludo board' });
  canvas.addEventListener('pointerdown', (e) => { const r = canvas.getBoundingClientRect(); m.humanTap(e.clientX - r.left, e.clientY - r.top); });
  const refresh = () => { for (let s = 0; s < SEATS; s++) if (matchCfg.players[s]) cards[s].sub.textContent = `${m.game.tokensHome(s)}/${TOKENS} home${m.game.getRank(s) ? ' · #' + m.game.getRank(s) : ''}`; };
  let toastEl = null;
  app.ui = {
    turn(seat, g) { cards.forEach((c, s) => c.el.classList.toggle('turn', s === seat)); refresh(); const p = matchCfg.players[seat]; hint.textContent = g.phase === Phase.AwaitingRoll ? (p.bot ? `${p.name} is rolling…` : `${p.name}: tap the die`) : (p.bot ? `${p.name} is thinking…` : `${p.name}: choose a token`); },
    hint(t) { hint.textContent = t; },
    dieReady(seat, on) { dies[seat].classList.toggle('ready', on); dies[seat].disabled = !on; },
    async rollDie(seat, value) {
      const die = dies[seat]; sfx.roll(); die.classList.add('rolling'); die.classList.remove('ready');
      const cyc = [3, 5, 2, 6, 1, 4]; const frames = app.e2e ? 1 : (app.data.settings.reduceMotion ? 3 : 8);
      for (let i = 0; i < frames; i++) { setDie(seat, cyc[i % 6], false); await new Promise((r) => setTimeout(r, app.e2e ? 1 : 65)); }
      setDie(seat, value, value === 6); die.classList.remove('rolling'); die.dataset.last = value;
    },
    toast(t) { toastEl && toastEl.remove(); toastEl = h('div', { class: 'toast', role: 'status' }, t); document.body.append(toastEl); const mine = toastEl; setTimeout(() => mine.remove(), app.e2e ? 50 : 1300); },
    emote(seat, g) { const b = bubbles[seat]; b.textContent = g; b.style.display = ''; b.style.animation = 'none'; void b.offsetWidth; b.style.animation = ''; clearTimeout(b._t); b._t = setTimeout(() => (b.style.display = 'none'), 1800); },
  };
  const humanSeat = matchCfg.players.findIndex((p) => p && !p.bot);
  const menuBtn = h('button', { class: 'iconbtn', 'aria-label': 'Pause', onclick: () => pause(m) }, '☰');
  const emoteBtn = h('button', { class: 'iconbtn', 'aria-label': 'Emotes', onclick: () => emoteMenu(m) }, '😀');
  const top = [2, 3].map((s) => cards[s].el), bot = [1, 0].map((s) => cards[s].el);
  show(h('div', { class: 'game', 'data-screen': 'game' },
    h('div', { class: 'topbar' }, menuBtn, h('h2', { style: 'text-align:center' }, matchCfg.mode === 'bots' ? 'vs Bots' : 'Pass & Play'), emoteBtn),
    h('div', { class: 'main' },
      h('div', { class: 'cards ct' }, top), h('div', { class: 'boardwrap' }, canvas), h('div', { class: 'cards cb' }, bot),
      h('div', { class: 'dock' }, hint))));
  void humanSeat;
  let last = performance.now();
  const frame = (t) => { const dt = Math.min(50, t - last); last = t; if (app.match === m) { m.draw(canvas, dt); app.raf = requestAnimationFrame(frame); } };
  app.raf = requestAnimationFrame(frame);
  m.run().catch((e) => { console.error(e); });
}

function pause(m) {
  if (overlay) return;
  m.paused = true;
  const card = h('div', { class: 'card' }), modal = h('div', { class: 'modal', 'data-modal': 'pause' }, card);
  const close = () => { overlay = null; m.paused = false; modal.remove(); };
  const home = () => {
    overlay = card;
    card.replaceChildren(h('h2', {}, 'Paused'), btn('Resume', close), btn('Dice Fairness', () => fairness(home), 'alt'), btn('Settings', () => settings(home), 'alt'),
      btn('Save & quit to menu', () => { const keep = m; close(); app.persistMatch(keep); menu(); }, 'alt'));
  };
  document.body.append(modal); home();
}
function emoteMenu(m) {
  const seat = m.game.currentSeat;
  const close = () => modal.remove();
  const modal = h('div', { class: 'modal', onclick: (e) => e.target === modal && close() }, h('div', { class: 'card' }, h('h2', {}, 'Emote'),
    h('div', { class: 'emotes' }, EMOTES.map((g) => h('button', { 'aria-label': g, onclick: () => { sfx.emote(); app.ui.emote(m.players[seat].bot ? m.players.findIndex((p) => p && !p.bot) : seat, g); close(); } }, g)))));
  document.body.append(modal);
}

app.persistMatch = (m) => {
  if (m.game.phase === Phase.GameOver) return;
  app.data.match = { mode: m.mode, players: m.players, snapshot: m.game.snapshot() };
  persist();
};

app.finishMatch = (m) => {
  const g = m.game, st = app.data.stats;
  const order = g.finishOrder.slice();
  const rest = [0, 1, 2, 3].filter((s) => m.players[s] && !order.includes(s)).sort((a, b) => g.tokensHome(b) - g.tokensHome(a));
  const ranking = order.concat(rest).map((seat) => ({ seat, name: m.players[seat].name, bot: !!m.players[seat].bot, avatar: m.players[seat].avatar }));
  const winner = ranking[0];
  st.gamesPlayed++; if (!winner.bot) st.gamesWon++; st.wins[winner.seat]++;
  for (const r of ranking) { const pr = !r.bot && m.players[r.seat].profileId && profileById(m.players[r.seat].profileId); if (pr) { pr.played++; if (r === winner) pr.won++; } }
  app.data.history.unshift({ at: Date.now(), mode: m.mode, ranking: ranking.map(({ seat, name, bot }) => ({ seat, name, bot })) }); app.data.history.length = Math.min(app.data.history.length, 30);
  app.data.match = null; persist();
  sfx.win();
  const colors = ['gold', 'silver', '#c58a4a', '#888'];
  const modal = h('div', { class: 'modal', 'data-modal': 'results' }, h('div', { class: 'card' }, h('h2', { style: 'text-align:center' }, `🏆 ${winner.name} wins!`),
    h('div', { class: 'podium' }, [1, 0, 2, 3].filter((i) => ranking[i]).map((i) => h('div', { style: `height:${[100, 80, 60, 44][i]}%;background:var(--s${ranking[i].seat})` }, `#${i + 1}`, avatarEl(ranking[i].avatar, 34), h('span', {}, ranking[i].name)))),
    ranking.map((r, i) => h('div', { class: 'row' }, h('span', { class: 'dot', style: `background:${colors[i]}` }), avatarEl(r.avatar, 30), h('span', { style: 'flex:1' }, `${i + 1}. ${r.name}${r.bot ? ' (bot)' : ''}`))),
    btn('Play again', () => { modal.remove(); launch({ mode: m.mode, players: m.players }, null); }), btn('Dice Fairness', () => { modal.remove(); fairness(menu); }, 'alt'), btn('Main menu', () => { modal.remove(); menu(); }, 'alt')));
  document.body.append(modal);
};

// ------------------------------------------------------------------ settings
function settings(onBack) {
  const s = app.data.settings, render = () => {
    const tog = (label, sub, on, set) => h('button', { class: 'toggle', role: 'switch', 'aria-checked': on, onclick: () => { sfx.click(); set(!on); persist(); applySettings(); render(); } }, h('span', {}, label, sub && h('small', {}, sub)), h('span', { class: `sw ${on ? 'on' : ''}` }));
    const ruleDefs = [['extraRollOnSix', 'Extra roll on a six', ''], ['threeSixesForfeit', 'Three sixes lose the turn', ''], ['extraRollOnCapture', 'Extra roll on capture', ''], ['extraRollOnHome', 'Extra roll when a token gets home', ''], ['safeSquares', 'Safe squares (stars)', 'Tokens on a star cannot be captured'], ['autoMoveSingle', 'Auto-move when only one move', '']];
    show(h('div', { class: 'screen', 'data-screen': 'settings' }, head('Settings', onBack),
      h('div', { class: 'menu' },
        h('div', { class: 'card' }, tog('Sound effects', '', s.sound, (v) => (s.sound = v)), tog('Vibration', '', s.haptics, (v) => (s.haptics = v)), tog('Reduce motion', 'Shorter, calmer animations', s.reduceMotion, (v) => (s.reduceMotion = v))),
        h('div', { class: 'card' }, h('div', { class: 'lbl' }, 'Theme'), h('div', { class: 'seg' }, THEME_NAMES.map((n, i) => h('button', { class: s.theme === i ? 'on' : '', onclick: () => { s.theme = i; persist(); applySettings(); render(); } }, n)))),
        h('div', { class: 'card' }, h('div', { class: 'lbl' }, 'Bot speed'), h('div', { class: 'seg' }, ['Relaxed', 'Normal', 'Fast'].map((n, i) => h('button', { class: s.botSpeed === i ? 'on' : '', onclick: () => { s.botSpeed = i; persist(); render(); } }, n)))),
        h('div', { class: 'card' }, h('div', { class: 'lbl' }, 'Rules'), ruleDefs.map(([k, l, sub]) => tog(l, sub, s.rules[k], (v) => (s.rules[k] = v))),
          btn('Reset to classic', () => { s.rules = defaultRules(); persist(); render(); }, 'alt sm'),
          h('div', { class: 'lbl', style: 'text-transform:none' }, 'Rule changes apply to new games. A saved game keeps the rules it started with.')),
        h('div', { class: 'card' }, btn('Erase all local data', () => { if (confirm('Erase stats, history, names and the saved game on this device?')) { try { storage.removeItem && ['fairludo.save.v1', 'fairludo.save.v1.bak'].forEach((k) => storage.removeItem(k)); } catch { /* ignore */ } app.data = load({ getItem: () => null }); app.dice = new DiceService(app.data.dice); app.data.dice = app.dice.lifetime; persist(); applySettings(); menu(); } }, 'alt sm')))));
  };
  render();
}

// ------------------------------------------------------------------ fairness
function fairness(onBack) {
  let tab = 'session';
  const render = () => {
    const d = tab === 'session' ? app.dice.session : app.dice.lifetime, total = totalRolls(d), rep = fairnessReport(d);
    const maxc = Math.max(1, ...rep.counts);
    const verdictText = { [Verdict.NotEnoughData]: ['Need more rolls', 'warn', 'Too few rolls to judge. Play a few turns.'], [Verdict.Consistent]: ['Consistent with a fair die', 'good', ''], [Verdict.Unusual]: ['Unusual (1 in 100)', 'warn', 'Uncommon but it still happens in honest dice about 1% of the time.'], [Verdict.VeryUnusual]: ['Very unusual', 'bad', 'Rare for a fair die, possible by chance.'] }[rep.verdict];
    const active = [0, 1, 2, 3].filter((s) => seatTotalRolls(d, s) > 0);
    show(h('div', { class: 'screen', 'data-screen': 'fairness' }, head('Dice Fairness', onBack),
      h('div', { class: 'menu' },
        h('div', { class: 'seg' }, [['session', 'This session'], ['lifetime', 'Lifetime']].map(([k, l]) => h('button', { class: tab === k ? 'on' : '', onclick: () => { tab = k; render(); } }, l))),
        h('div', { class: 'card' }, h('div', { class: 'row sp' }, h('b', {}, `${total.toLocaleString()} ${total === 1 ? "roll" : "rolls"}`), h('span', { class: `pill ${verdictText[1]}` }, verdictText[0])),
          verdictText[2] && h('div', { class: 'lbl', style: 'text-transform:none;margin-top:6px' }, verdictText[2]),
          [1, 2, 3, 4, 5, 6].map((f) => h('div', { class: 'row', style: 'margin-top:6px' }, h('b', { style: 'width:18px' }, f), h('div', { class: 'bar' }, h('b', { style: `width:${(100 * faceCount(d, f)) / maxc}%` }), h('span', {}, `${faceCount(d, f)} · ${total ? ((100 * faceCount(d, f)) / total).toFixed(1) : '0.0'}%`)))),
          h('div', { class: 'lbl', style: 'margin-top:8px;text-transform:none' }, `Fair share is 16.7% each.${rep.verdict !== Verdict.NotEnoughData ? ` Chi-square ${rep.chiSquare.toFixed(2)} (5 d.f.), p = ${rep.p.toFixed(3)}.` : ''}`)),
        h('div', { class: 'card' }, h('table', {}, h('tr', {}, h('th', {}, 'Player'), h('th', {}, 'Rolls'), h('th', {}, 'Sixes'), h('th', {}, 'Longest gap w/o 6')),
          active.length ? active.map((s) => h('tr', {}, h('td', {}, h('span', { class: 'dot', style: `display:inline-block;vertical-align:middle;margin-right:6px;background:var(--s${s})` }), SEAT_NAMES[s]), h('td', {}, seatTotalRolls(d, s)), h('td', {}, seatFaceCount(d, s, 6)), h('td', {}, d.longestSixGap[s]))) : h('tr', {}, h('td', { colspan: 4 }, 'No rolls yet')))),
        h('div', { class: 'card', style: 'font-weight:700;text-align:center' }, EXPLAINER),
        h('div', { class: 'lbl', style: 'text-transform:none' }, 'Each roll is drawn from the phone’s cryptographic random generator, before the dice animation plays. Nothing about the score, turn order or bot level influences it.'))));
  };
  render();
}

// ------------------------------------------------------------------ stats + history
function stats() {
  const st = app.data.stats, rows = [['Games played', st.gamesPlayed], ['Games won', st.gamesWon], ['Captures', st.captures], ['Times captured', st.timesCaptured], ['Tokens home', st.tokensHome], ['Sixes rolled', st.sixes]];
  show(h('div', { class: 'screen', 'data-screen': 'stats' }, head('Stats', menu), h('div', { class: 'menu' },
    h('div', { class: 'card' }, rows.map(([l, v]) => h('div', { class: 'row sp', style: 'padding:8px 0' }, h('span', {}, l), h('b', {}, v))), h('div', { class: 'lbl' }, 'Stored only on this device')),
    h('div', { class: 'card' }, h('div', { class: 'lbl' }, 'Wins by colour'), [0, 1, 2, 3].map((s) => h('div', { class: 'row sp' }, h('span', {}, h('span', { class: 'dot', style: `display:inline-block;margin-right:8px;background:var(--s${s})` }), SEAT_NAMES[s]), h('b', {}, st.wins[s])))))));
}
function history() {
  const hs = app.data.history;
  show(h('div', { class: 'screen', 'data-screen': 'history' }, head('History', menu), h('div', { class: 'menu' },
    hs.length ? hs.map((e) => h('div', { class: 'card' }, h('div', { class: 'lbl' }, `${new Date(e.at).toLocaleString()} · ${e.mode === 'bots' ? 'vs Bots' : 'Pass & Play'}`), e.ranking.map((r, i) => h('div', {}, `${i + 1}. ${r.name}${r.bot ? ' (bot)' : ''}`)))) : h('div', { class: 'card' }, 'No finished games yet.'))));
}

// ------------------------------------------------------------------ back button (Android) + boot
globalThis.__ludoBack = () => {
  const modal = document.querySelector('.modal');
  if (modal) { if (overlay) { const c = modal.querySelector('[data-screen]'); if (c && c.dataset.screen !== 'pause') { document.querySelector('[data-screen] .iconbtn').click(); return true; } const r = modal.querySelector('.btn'); r && r.click(); return true; } modal.remove(); return true; }
  const screen = document.querySelector('[data-screen]');
  if (!screen) return false;
  if (screen.dataset.screen === 'menu') return false;
  if (screen.dataset.screen === 'game') { pause(app.match); return true; }
  menu(); return true;
};
globalThis.__ludo = app;            // read-only handle used by the automated UI tests
document.addEventListener('visibilitychange', () => { if (document.hidden && app.match) app.persistMatch(app.match); });
menu();
