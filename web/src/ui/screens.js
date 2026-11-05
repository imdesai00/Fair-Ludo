// Menu-level screens: home, match setup, profiles, appearance, sound & feedback, settings, history.
import { h, btn, iconBtn, icon, seg, toggle, slider, progressBlur } from './dom.js';
import { avatarEl, AVATARS } from './avatars.js';
import { cropPhoto } from './crop.js';
import { sfx, EVENTS, VARIANTS, play, synth, playClip, configure, context, forgetBuffer } from './audio.js';
import { library, MAX_PER_EVENT, MAX_SECONDS } from './soundlib.js';
import { THEMES, SEAT_COLORS, resolveMode, boardPalette } from './theme.js';
import { paintStatic, toScreen, yardSlot, geom, paintCoinAt, COIN_NAMES } from './render.js';
import { makeCube } from './game.js';
import { artSvg, ART_KINDS, ART_NAMES } from './art.js';
import { LIVE_KINDS, LIVE_NAMES } from './live.js';
import { THEME_ART, THEME_LIVE, previewLive } from './bg.js';
import { SEAT_INFO, engineSeatForNo } from '../core/seats.js';
import { LudoGame } from '../core/rules.js';
import { allPlayers, playerById, cleanName, newProfileId, PROFILE_MAX, defaultSave, load, cleanStyle, COIN_SHAPES, DICE_THEMES } from '../core/store.js';
import { resetStats, emptyStats } from '../core/stats.js';

const seatColour = (no) => SEAT_COLORS[SEAT_INFO[no - 1].engine];

/** A screen with a header (back + title) and progressive blur under it. */
export function screen(app, name, title, onBack, ...body) {
  const bodyEl = h('div', { class: 'body' }, ...body);
  const el = h('div', { class: 'screen', 'data-screen': name }, h('div', { class: 'head' }, iconBtn('back', 'Back', onBack), h('h1', {}, title)), progressBlur(), bodyEl);
  bodyEl.addEventListener('scroll', () => el.classList.toggle('scrolled', bodyEl.scrollTop > 4));      // progressive blur only appears once content slides under the header
  return el;
}

// ------------------------------------------------------------------ home
export function home(app) {
  app.stopMatch();
  const d = app.data, saved = d.match && LudoGame.restore(d.match.snapshot);
  const tile = (ic, label, sub, fn) => h('button', { class: 'tile surface', onclick: () => { sfx.click(); fn(); } }, icon(ic, 'big'), h('b', {}, label), h('small', {}, sub));
  app.show(h('div', { class: 'screen home', 'data-screen': 'menu' },
    h('div', { class: 'brand' }, h('div', { class: 'logo' }, icon('dice')), h('h1', { class: 'wordmark' }, 'LUDO')),
    h('div', { class: 'homegrid' },
      h('button', { class: 'hero surface accent', onclick: () => { sfx.click(); app.nav.setup(); } }, icon('play', 'huge'), h('div', {}, h('b', {}, 'New Match'), h('small', {}, 'Four seats, friends and bots'))),
      saved && h('button', { class: 'hero surface', 'data-continue': '1', onclick: () => { sfx.click(); app.nav.resume(); } }, icon('resume', 'huge'),
        h('div', {}, h('b', {}, 'Continue Match'), h('small', {}, `${d.match.players.filter(Boolean).map((p) => p.name).join(' · ')}`)), h('div', { class: 'avs' }, d.match.players.filter(Boolean).map((p) => avatarEl(p.avatar, 34)))),
      tile('users', 'Profiles', `${d.profiles.length} players · 3 bots`, () => app.nav.profiles(app.nav.home)),
      tile('chart', 'Statistics', 'Leaderboard and analytics', () => app.nav.stats(app.nav.home)),
      tile('clock', 'Match History', `${d.history.length} matches`, () => app.nav.history()),
      tile('dice', 'Dice Fairness', 'Verify every roll', () => app.nav.fairness(app.nav.home)),
      tile('gear', 'Settings', 'Themes, sound, data', () => app.nav.settings(app.nav.home)))));
}

// ------------------------------------------------------------------ match setup
function normalizedSetup(app) {
  const d = app.data, used = new Set();
  d.setup.forEach((s) => { if (s.kind === 'human' && s.profileId) used.add(s.profileId); });
  for (const s of d.setup) if (s.kind === 'human' && !s.profileId) { const p = d.profiles.find((x) => !used.has(x.id)); if (p) { s.profileId = p.id; used.add(p.id); } }
  return d.setup;
}

export function setup(app) {
  const d = app.data;
  const render = () => {
    const slots = normalizedSetup(app);
    const humans = slots.filter((s) => s.kind === 'human').length, bots = 4 - humans;
    let botNo = 0;
    const cards = slots.map((s, i) => {
      const info = SEAT_INFO[i];
      let who = null, name = '', sub = '';
      if (s.kind === 'bot') { who = d.bots[botNo++] || null; name = who ? who.name : 'No bot'; sub = who ? 'Bot' : 'At least one human is needed'; }
      else { who = d.profiles.find((p) => p.id === s.profileId) || null; name = who ? who.name : 'Choose a player'; sub = who ? 'Human' : 'Tap to choose'; }
      return h('div', { class: `seatcard surface seat-${info.short.toLowerCase()}`, 'data-seat': info.no, style: `--c:${SEAT_COLORS[info.engine]}` },
        h('div', { class: 'seathead' }, h('span', { class: 'chip' }, `Seat ${info.no}`), h('b', {}, info.position), h('span', { class: 'cdot' }), h('span', { class: 'cname' }, info.colour)),
        h('button', { class: 'occupant', 'aria-label': `Choose player for ${info.position}`, onclick: () => { if (s.kind === 'human') pickProfile(app, i, render); } },
          who ? avatarEl(who.avatar, 64, 'ring') : h('span', { class: 'avatar empty', style: 'width:64px;height:64px' }, '?'),
          h('div', { class: 'occ-text' }, h('b', {}, name), h('small', {}, sub))),
        seg([['Human', 'human'], ['Bot', 'bot']], s.kind, (v) => { s.kind = v; if (v === 'bot') s.profileId = s.profileId; render(); }));
    });
    const problem = humans < 1 ? 'At least one human player is needed.' : slots.some((s) => s.kind === 'human' && !s.profileId) ? (d.profiles.length ? 'Choose a player for every human seat.' : 'Create a player profile first.') : '';
    app.show(screen(app, 'setup', 'New Match', app.nav.home,
      h('p', { class: 'lead' }, 'Everyone keeps the same seat and colour every game, so sit where your colour is.'),
      h('div', { class: 'seatgrid' }, [0, 1, 3, 2].map((i) => cards[i])),            // Seat 1, Seat 2 / Seat 4 (bottom-left), Seat 3 (bottom-right)
      stylePanel(app, slots, render),
      h('div', { class: 'summary surface' }, h('span', {}, `${humans} human${humans === 1 ? '' : 's'} · ${bots} bot${bots === 1 ? '' : 's'}`),
        d.profiles.length === 0 ? btn('Create profile', () => app.nav.profileEdit(null, setup.bind(null, app)), 'alt sm', 'plus') : h('span', {})),
      problem && h('div', { class: 'problem', role: 'alert' }, problem),
      h('button', { class: 'btn primary xl', disabled: !!problem, onclick: () => { sfx.click(); app.nav.startMatch(); } }, icon('play'), 'Start game')));
  };
  render();
}

/** A name typed at match setup becomes a saved profile straight away (so it keeps stats and shows up in Profiles). */
function addTyped(app, name) {
  const d = app.data, existing = d.profiles.find((p) => p.name.toLowerCase() === name.toLowerCase());
  if (existing) return existing;
  if (d.profiles.length >= PROFILE_MAX) return null;
  const p = { id: newProfileId(), name, avatar: { t: 'e', i: d.profiles.length % AVATARS.length }, style: { coin: d.profiles.length % COIN_SHAPES, dice: 0 } };
  d.profiles.push(p); d.stats[p.id] = emptyStats(); app.persist(); return p;
}

const DICE_NAMES = ['Classic', 'Midnight', 'Ruby', 'Ocean', 'Gold', 'Neon'];
let styleSeat = 0;
/** The lower half of match setup: pick a coin shape and a dice theme for each player, with a live board preview. */
function stylePanel(app, slots, rerender) {
  const d = app.data; let botNo = 0;
  const who = slots.map((s) => (s.kind === 'bot' ? d.bots[botNo++] || null : d.profiles.find((p) => p.id === s.profileId) || null));
  if (!who[styleSeat]) styleSeat = who.findIndex(Boolean);
  const sel = who[styleSeat];
  const order = [0, 1, 3, 2];
  const chips = h('div', { class: 'chips' }, order.filter((i) => who[i]).map((i) => h('button', { class: `chip-btn avchip ${i === styleSeat ? 'on' : ''}`, 'data-style-seat': SEAT_INFO[i].no, style: `--c:${seatColour(i + 1)}`, onclick: () => { styleSeat = i; rerender(); } }, avatarEl(who[i].avatar, 26), who[i].name)));
  if (!sel) return h('div', { class: 'card surface style-panel' }, h('b', {}, 'Choose players to style their coins and dice.'));
  sel.style = cleanStyle(sel.style);
  const set = (k, v) => { sel.style = { ...sel.style, [k]: v }; app.persist(); sfx.click(); rerender(); };
  const col = SEAT_COLORS[SEAT_INFO[styleSeat].engine], pal = boardPalette();
  const coinBtn = (i) => { const cv = h('canvas', { width: 96, height: 96, style: 'width:48px;height:48px' }); const g = cv.getContext('2d'); g.scale(2, 2); paintCoinAt(g, 24, 24, 17, col, pal.seatDark[SEAT_INFO[styleSeat].engine], pal.line, i);
    return h('button', { class: `opt ${sel.style.coin === i ? 'on' : ''}`, 'data-coin': i, 'aria-label': COIN_NAMES[i], onclick: () => set('coin', i) }, cv, h('small', {}, COIN_NAMES[i])); };
  const diceBtn = (i) => h('button', { class: `opt ${sel.style.dice === i ? 'on' : ''}`, 'data-dice': i, 'aria-label': `${DICE_NAMES[i]} dice`, onclick: () => set('dice', i) }, h('div', { class: 'dpv', 'data-dt': i, style: '--d:44px' }, makeCube()), h('small', {}, DICE_NAMES[i]));
  // live preview: the real board with everyone's coins in their yards (each player's own shape) and a few on the track
  const SZ = 300, dpr = Math.min(2, globalThis.devicePixelRatio || 1), cv = h('canvas', { class: 'miniboard', width: SZ * dpr, height: SZ * dpr, style: `width:${SZ}px;height:${SZ}px` });
  const g = cv.getContext('2d'); g.scale(dpr, dpr);
  g.drawImage(paintStatic(SZ, pal, dpr, slots.map(() => true).map((_, i) => true)), 0, 0, SZ, SZ);
  const c = geom(SZ).c;
  SEAT_INFO.forEach((info, i) => { const w = who[i]; if (!w) return; const st = cleanStyle(w.style);
    for (let t = 0; t < 4; t++) { const sp = yardSlot(info.engine, t), q = toScreen(SZ, sp.x, sp.y); paintCoinAt(g, q.x, q.y, c * 0.355 * 1.36, SEAT_COLORS[info.engine], pal.seatDark[info.engine], pal.line, st.coin); } });
  return h('div', { class: 'card surface style-panel', 'data-panel': 'style' },
    h('h3', { class: 'sect' }, 'Coins & dice'), chips,
    h('div', { class: 'style-grid' }, cv, h('div', { class: 'style-opts' },
      h('div', { class: 'lbl' }, `${sel.name}'s coin`), h('div', { class: 'optrow' }, Array.from({ length: COIN_SHAPES }, (_, i) => coinBtn(i))),
      h('div', { class: 'lbl' }, `${sel.name}'s dice`), h('div', { class: 'optrow' }, Array.from({ length: DICE_THEMES }, (_, i) => diceBtn(i))))));
}

function pickProfile(app, slotIndex, rerender) {
  const d = app.data, used = new Set(d.setup.filter((s, i) => i !== slotIndex && s.kind === 'human').map((s) => s.profileId));
  const close = () => modal.remove();
  const nm = h('input', { type: 'text', maxlength: 12, placeholder: 'Type a new name', 'aria-label': 'New player name', 'data-field': 'typed-name' });
  const modal = h('div', { class: 'modal', 'data-modal': 'pick', onclick: (e) => e.target === modal && close() }, h('div', { class: 'card surface' },
    h('h2', {}, `${SEAT_INFO[slotIndex].position} · ${SEAT_INFO[slotIndex].colour}`),
    d.profiles.length ? d.profiles.map((p) => h('button', { class: 'row profile-row', 'data-profile': p.id, disabled: used.has(p.id), onclick: () => { sfx.click(); d.setup[slotIndex].profileId = p.id; app.persist(); close(); rerender(); } },
      avatarEl(p.avatar, 48), h('div', { class: 'grow' }, h('b', {}, p.name), h('small', {}, used.has(p.id) ? 'Already seated' : `${app.data.stats[p.id] ? app.data.stats[p.id].played : 0} played`)))) : h('p', {}, 'No players yet.'),
    h('form', { class: 'typed', onsubmit: (e) => { e.preventDefault(); const v = cleanName(nm.value, ''); if (!v) return; sfx.click(); const p = addTyped(app, v); d.setup[slotIndex].profileId = p.id; close(); rerender(); } }, nm, h('button', { class: 'btn primary sm', type: 'submit' }, 'Add & seat')),
    btn('New player', () => { close(); app.nav.profileEdit(null, () => { const p = d.profiles[d.profiles.length - 1]; if (p && !d.setup[slotIndex].profileId) d.setup[slotIndex].profileId = p.id; setup(app); }); }, 'alt', 'plus'),
    btn('Close', close, 'alt sm')));
  document.body.append(modal);
}

// ------------------------------------------------------------------ profiles
export function profiles(app, onBack) {
  const d = app.data;
  const row = (p, isBot) => h('button', { class: 'card surface row profile-row', 'data-profile': p.id, onclick: () => { sfx.click(); app.nav.profileEdit(p, () => profiles(app, onBack), isBot); } },
    avatarEl(p.avatar, 56), h('div', { class: 'grow', style: 'text-align:left' }, h('b', { class: 'big' }, p.name),
      h('small', {}, `${(d.stats[p.id] || emptyStats()).played} played · ${(d.stats[p.id] || emptyStats()).wins} won${isBot ? ' · permanent bot' : ''}`)), icon('edit'));
  app.show(screen(app, 'profiles', 'Profiles', onBack,
    h('h3', { class: 'sect' }, 'Players'),
    d.profiles.length ? d.profiles.map((p) => row(p, false)) : h('div', { class: 'card surface' }, 'No players yet. Create one so you can pick your name and picture with a single tap when you start a match.'),
    btn(d.profiles.length >= PROFILE_MAX ? `Limit of ${PROFILE_MAX} reached` : 'New player', () => app.nav.profileEdit(null, () => profiles(app, onBack)), d.profiles.length >= PROFILE_MAX ? 'alt' : 'primary', 'plus'),
    h('h3', { class: 'sect' }, 'Bots'), d.bots.map((b) => row(b, true))));
  if (d.profiles.length >= PROFILE_MAX) { const last = document.querySelector('[data-screen=profiles] .body > .btn'); if (last) last.disabled = true; }
}

export function profileEdit(app, existing, done, isBot = false) {
  const d = app.data;
  const draft = existing ? { ...existing, avatar: { ...existing.avatar } } : { id: newProfileId(), name: `Player ${d.profiles.length + 1}`, avatar: { t: 'e', i: d.profiles.length % AVATARS.length } };
  let error = '';
  const render = () => {
    const file = h('input', { type: 'file', accept: 'image/jpeg,image/png,image/webp', style: 'display:none', 'aria-label': 'Choose a photo',
      onchange: (e) => { const f = e.target.files && e.target.files[0]; e.target.value = ''; if (f) cropPhoto(f, (av) => { draft.avatar = av; error = ''; render(); }, () => { error = 'That file could not be read as a picture.'; render(); }); } });
    app.show(screen(app, 'profile-edit', existing ? (isBot ? 'Edit bot' : 'Edit player') : 'New player', done,
      h('div', { class: 'card surface center' }, avatarEl(draft.avatar, 112, 'big'),
        h('input', { type: 'text', maxlength: 12, value: draft.name, 'aria-label': 'Profile name', oninput: (e) => { draft.name = e.target.value; } }),
        isBot && h('small', {}, 'Bots are permanent: you can rename them and change their picture, but not delete them.')),
      h('div', { class: 'card surface' }, h('div', { class: 'lbl' }, 'Choose an avatar'),
        h('div', { class: 'avatar-grid' }, AVATARS.map((_, i) => h('button', { class: `av-btn ${draft.avatar.t === 'e' && draft.avatar.i === i ? 'on' : ''}`, 'aria-label': `Avatar ${i + 1}`, 'data-avatar': i, onclick: () => { sfx.click(); draft.avatar = { t: 'e', i }; render(); } }, avatarEl({ t: 'e', i }, 60)))),
        h('div', { style: 'margin-top:12px' }, btn('Photo from gallery', () => file.click(), 'alt', 'image'), file), error && h('div', { class: 'problem' }, error)),
      btn('Save', () => {
        draft.name = cleanName(draft.name, isBot ? existing.name : 'Player');
        if (existing) { existing.name = draft.name; existing.avatar = draft.avatar; } else { d.profiles.push({ id: draft.id, name: draft.name, avatar: draft.avatar }); d.stats[draft.id] = emptyStats(); }
        app.persist(); done();
      }, 'primary', 'check'),
      existing && !isBot && btn('Delete player', () => {
        if (!confirm(`Delete ${existing.name} and their statistics?`)) return;
        d.profiles = d.profiles.filter((p) => p !== existing); delete d.stats[existing.id]; delete d.dice[existing.id];
        for (const k of Object.keys(d.matchups)) if (k.split('>').includes(existing.id)) delete d.matchups[k];
        d.setup.forEach((s) => { if (s.profileId === existing.id) s.profileId = null; });
        app.persist(); done();
      }, 'alt danger', 'trash')));
  };
  render();
}

// ------------------------------------------------------------------ appearance (themes, light/dark, glass, backgrounds)
export function appearance(app, onBack) {
  const s = app.data.settings, g = s.glass;
  const render = () => {
    const apply = () => { app.persist(); app.applySettings(); };
    const mode = resolveMode(s.appearance);
    const thumb = (kind, themeIdx) => { const el = h('div', { class: 'thumb' }); el.innerHTML = artSvg(kind, THEMES[themeIdx][mode], mode); return el; };
    const live = s.bg.live === 'theme' ? THEME_LIVE[s.theme] : s.bg.live;
    app.show(screen(app, 'appearance', 'Themes', onBack,
      h('div', { class: 'themegrid' }, THEMES.map((t, i) => h('button', { class: `themecard ${s.theme === i ? 'on' : ''}`, 'data-theme': i, 'aria-label': `${t.name} theme`, onclick: () => { sfx.click(); s.theme = i; apply(); render(); } },
        thumb(THEME_ART[i], i), h('b', {}, t.name), s.theme === i ? icon('check') : null))),
      h('div', { class: 'card surface' }, h('div', { class: 'lbl' }, 'Appearance'), seg([['System', 'system'], ['Light', 'light'], ['Dark', 'dark']], s.appearance, (v) => { s.appearance = v; apply(); render(); })),
      h('div', { class: 'card surface' }, h('div', { class: 'lbl' }, 'Glass effect'),
        seg([['No glass', 'none'], ['Glass', 'glass']], g.mode === 'none' ? 'none' : 'glass', (v) => { g.mode = v === 'none' ? 'none' : (g.last || 'frosted'); apply(); render(); }),
        g.mode !== 'none' && h('div', { class: 'sliders' },
          seg([['Frosted', 'frosted'], ['Liquid', 'liquid']], g.mode, (v) => { g.mode = v; g.last = v; apply(); render(); }),
          slider('Blur intensity', 4, 40, 1, g.blur, (v) => `${v}px`, (v) => { g.blur = v; apply(); })),
        h('small', { class: 'hintline' }, 'Glass is only used on menus and panels. The board, coins and dice always stay crisp.')),
      h('div', { class: 'card surface' }, h('div', { class: 'lbl' }, 'Menu background'),
        h('div', { class: 'bggrid' }, ['theme', ...ART_KINDS].map((k) => h('button', { class: `bgtile ${s.bg.kind === k ? 'on' : ''}`, 'data-bg': k, 'aria-label': `${k === 'theme' ? 'Theme default' : ART_NAMES[k]} background`, onclick: () => { sfx.click(); s.bg.kind = k; apply(); render(); } },
          thumb(k === 'theme' ? THEME_ART[s.theme] : k, s.theme), h('span', {}, k === 'theme' ? 'Theme default' : ART_NAMES[k])))),
        toggle('Change on every screen', 'A different picture each time you open a screen (not during a match)', s.bg.rotate, (v) => { s.bg.rotate = v; apply(); render(); })),
      h('div', { class: 'card surface' }, h('div', { class: 'lbl' }, 'During a match'),
        seg([['Live wallpaper', 'live'], ['Static picture', 'static']], s.bg.game, (v) => { s.bg.game = v; apply(); render(); }),
        s.bg.game === 'live' ? h('div', { class: 'chips', style: 'margin-top:10px' }, ['theme', ...LIVE_KINDS].map((k) => h('button', { class: `chip-btn ${s.bg.live === k ? 'on' : ''}`, 'data-live': k, onclick: () => { sfx.click(); s.bg.live = k; apply(); render(); previewLive(k === 'theme' ? THEME_LIVE[s.theme] : k); } }, k === 'theme' ? 'Theme default' : LIVE_NAMES[k])))
          : h('small', { class: 'hintline', style: 'margin-top:8px' }, 'The match uses the same picture as the menus.'),
        s.bg.game === 'live' && h('small', { class: 'hintline' }, `Tap a wallpaper to preview it behind this screen. Now: ${LIVE_NAMES[live]}. It follows light and dark mode.`)),
      h('div', { class: 'card surface preview' }, h('b', {}, 'Preview'), h('div', { class: 'row' }, avatarEl({ t: 'e', i: 0 }, 44), h('div', { class: 'grow' }, h('b', {}, 'Glass surface'), h('small', {}, 'Text stays readable in every combination')), h('span', { class: 'pill' }, 'Live')))));
  };
  render();
}

// ------------------------------------------------------------------ sound & feedback
export function soundFeedback(app, onBack) {
  const st = app.data.settings, open = new Set(app.soundOpen || []);
  let problem = '';
  const save = () => { app.persist(); configure(st); };
  const render = () => {
    app.soundOpen = [...open];
    const events = EVENTS.map((ev) => {
      const clips = library.clips(ev.id), custom = clips.length > 0, variant = st.variants[ev.id] || 0;
      const file = h('input', { type: 'file', accept: 'audio/*', multiple: true, style: 'display:none', 'aria-label': `Add sounds for ${ev.label}`,
        onchange: async (e) => {
          const files = [...e.target.files]; e.target.value = ''; if (!files.length) return;
          const c = context(); problem = '';
          const res = await library.add(ev.id, files, async (buf) => { const b = await c.decodeAudioData(buf); return b.duration; });
          problem = res.errors.join('  '); open.add(ev.id); render();
        } });
      return h('details', { class: 'card surface evcard', 'data-event': ev.id, open: open.has(ev.id), ontoggle: (e) => { e.target.open ? open.add(ev.id) : open.delete(ev.id); } },
        h('summary', {}, h('span', { class: 'grow' }, h('b', {}, ev.label), h('small', {}, custom ? `${clips.length} of your sound${clips.length === 1 ? '' : 's'} (random)` : `Built-in: ${VARIANTS[variant]}`)), icon('sound')),
        custom ? h('div', { class: 'note' }, 'Your sounds play for this event. The built-in sound is off.') : h('div', { class: 'seg' }, VARIANTS.map((vn, i) => h('button', { class: variant === i ? 'on' : '', 'data-variant': i, onclick: () => { st.variants[ev.id] = i; save(); synth(ev.id, i); render(); } }, vn))),
        clips.map((c) => h('div', { class: 'row cliprow', 'data-clip': c.id }, h('span', { class: 'grow' }, c.name, h('small', {}, `${c.dur.toFixed(1)} s · ${(c.size / 1024).toFixed(0)} KB`)),
          iconBtn('play', `Play ${c.name}`, () => playClip(c.id)), iconBtn('trash', `Delete ${c.name}`, async () => { await library.remove(c.id); forgetBuffer(c.id); render(); }))),
        h('div', { class: 'row' }, btn('Play', () => play(ev.id), 'alt sm', 'play'), clips.length < MAX_PER_EVENT ? btn('Add my sound', () => file.click(), 'alt sm', 'plus') : h('small', {}, `Limit of ${MAX_PER_EVENT} reached`), file),
        h('small', { class: 'hintline' }, `Up to ${MAX_PER_EVENT} sounds, each ${MAX_SECONDS} s and 2 MB at most. One plays at random.`));
    });
    app.show(screen(app, 'sound', 'Sound & Feedback', onBack,
      h('div', { class: 'card surface' },
        toggle('Game sound', 'Dice, moves, kills, victory', st.gameSound, (v) => { st.gameSound = v; save(); render(); }),
        st.gameSound && slider('Game volume', 0, 100, 1, st.gameVolume, (v) => `${v}%`, (v) => { st.gameVolume = v; save(); }),
        toggle('Music', 'Calm background music', st.music, (v) => { st.music = v; save(); render(); }),
        st.music && slider('Music volume', 0, 100, 1, st.musicVolume, (v) => `${v}%`, (v) => { st.musicVolume = v; save(); })),
      problem && h('div', { class: 'problem', role: 'alert' }, problem),
      h('h3', { class: 'sect' }, 'Sound for each action'), ...events,
      h('small', { class: 'hintline' }, 'Your own sounds are stored on this device only. Uninstalling the app removes them.')));
  };
  render();
}

// ------------------------------------------------------------------ settings
export function settings(app, onBack) {
  const s = app.data.settings;
  const render = () => app.show(screen(app, 'settings', 'Settings', onBack,
    h('div', { class: 'card surface' }, h('div', { class: 'lbl' }, 'Look & sound'),
      h('button', { class: 'row profile-row', 'data-go': 'themes', onclick: () => { sfx.click(); app.nav.appearance(() => app.nav.settings(onBack)); } }, icon('palette', 'big'), h('div', { class: 'grow', style: 'text-align:left' }, h('b', {}, 'Themes'), h('small', {}, `${THEMES[s.theme].name} · light, dark, glass, wallpapers`)), icon('edit')),
      h('button', { class: 'row profile-row', 'data-go': 'sound', onclick: () => { sfx.click(); app.nav.soundFeedback(() => app.nav.settings(onBack)); } }, icon('sound', 'big'), h('div', { class: 'grow', style: 'text-align:left' }, h('b', {}, 'Sound & Feedback'), h('small', {}, s.gameSound === false ? 'Off' : 'On')), icon('edit'))),
    h('div', { class: 'card surface' }, h('div', { class: 'lbl' }, 'Rules'), h('p', { class: 'rules' },
      'Classic Ludo. A six lets you leave the yard and roll again. A kill or a token reaching home gives another roll. Stars and start squares are safe. You need the exact number to finish. No more than two sixes in a row: after two, the next roll is 1-5. Tap to move; if only one move exists it is played for you.')),
    h('div', { class: 'card surface' }, h('div', { class: 'lbl' }, 'Data on this device'),
      btn('Reset statistics', () => { if (confirm('Reset all statistics, leaderboard and history? Players, bots, names and pictures are kept.')) { resetStats(app.data); for (const id of Object.keys(app.data.dice)) app.data.dice[id] = { faces: [0, 0, 0, 0, 0, 0], restricted: [0, 0, 0, 0, 0], longestGap: 0, currentGap: 0 }; app.dice.resetSession(); app.persist(); alert('Statistics reset.'); } }, 'alt', 'refresh'),
      btn('Erase everything', () => { if (confirm('Erase ALL data on this device: players, bots, statistics, history and the saved match?')) { app.erase(); } }, 'alt danger', 'trash')),
    h('div', { class: 'about' }, 'LUDO · fully offline · no ads, accounts or tracking')));
  render();
}

// ------------------------------------------------------------------ history
export function history(app) {
  const d = app.data;
  app.show(screen(app, 'history', 'Match History', app.nav.home,
    d.history.length ? d.history.map((e) => {
      const live = (r) => playerById(d, r.id);
      return h('details', { class: 'card surface hist' },
        h('summary', {}, h('div', { class: 'row' }, avatarEl((live(e.ranking[0]) || {}).avatar, 40), h('div', { class: 'grow' }, h('b', {}, `${e.ranking[0].name} won`), h('small', {}, new Date(e.at).toLocaleString())), icon('crown'))),
        e.ranking.map((r, i) => h('div', { class: 'row hrow' }, h('b', { class: 'rk' }, `#${i + 1}`), avatarEl((live(r) || {}).avatar, 34), h('span', { class: 'grow' }, `${r.name}${r.bot ? ' (bot)' : ''}`),
          h('small', {}, `${SEAT_INFO[r.seat - 1].colour} · ${r.captures} kill${r.captures === 1 ? '' : 's'}`))));
    }) : h('div', { class: 'card surface' }, 'No finished matches yet.')));
}
export { engineSeatForNo, defaultSave, load };
