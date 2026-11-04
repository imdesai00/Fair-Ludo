// Menu-level screens: home, match setup, profiles, appearance, sound & feedback, settings, history.
import { h, btn, iconBtn, icon, seg, toggle, slider, progressBlur } from './dom.js';
import { avatarEl, AVATARS } from './avatars.js';
import { cropPhoto } from './crop.js';
import { sfx, hasPackedSound, audio } from './audio.js';
import { THEMES, SEAT_COLORS, applyTheme } from './theme.js';
import { SEAT_INFO, engineSeatForNo } from '../core/seats.js';
import { LudoGame } from '../core/rules.js';
import { allPlayers, playerById, cleanName, newProfileId, PROFILE_MAX, defaultSave, load } from '../core/store.js';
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
      tile('palette', 'Themes', THEMES[d.settings.theme].name, () => app.nav.appearance(app.nav.home)),
      tile('sound', 'Sound & Feedback', d.settings.sound ? 'On' : 'Off', () => app.nav.soundFeedback(app.nav.home)),
      tile('gear', 'Settings', 'Bots, animation, data', () => app.nav.settings(app.nav.home)))));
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
      h('div', { class: 'seatgrid' }, cards),
      h('div', { class: 'summary surface' }, h('span', {}, `${humans} human${humans === 1 ? '' : 's'} · ${bots} bot${bots === 1 ? '' : 's'}`),
        d.profiles.length === 0 ? btn('Create profile', () => app.nav.profileEdit(null, setup.bind(null, app)), 'alt sm', 'plus') : h('span', {})),
      problem && h('div', { class: 'problem', role: 'alert' }, problem),
      h('button', { class: 'btn primary xl', disabled: !!problem, onclick: () => { sfx.click(); app.nav.startMatch(); } }, icon('play'), 'Start game')));
  };
  render();
}

function pickProfile(app, slotIndex, rerender) {
  const d = app.data, used = new Set(d.setup.filter((s, i) => i !== slotIndex && s.kind === 'human').map((s) => s.profileId));
  const close = () => modal.remove();
  const modal = h('div', { class: 'modal', 'data-modal': 'pick', onclick: (e) => e.target === modal && close() }, h('div', { class: 'card surface' },
    h('h2', {}, `${SEAT_INFO[slotIndex].position} · ${SEAT_INFO[slotIndex].colour}`),
    d.profiles.length ? d.profiles.map((p) => h('button', { class: 'row profile-row', 'data-profile': p.id, disabled: used.has(p.id), onclick: () => { sfx.click(); d.setup[slotIndex].profileId = p.id; app.persist(); close(); rerender(); } },
      avatarEl(p.avatar, 48), h('div', { class: 'grow' }, h('b', {}, p.name), h('small', {}, used.has(p.id) ? 'Already seated' : `${app.data.stats[p.id] ? app.data.stats[p.id].played : 0} played`)))) : h('p', {}, 'No players yet.'),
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

// ------------------------------------------------------------------ appearance (themes, light/dark, glass)
export function appearance(app, onBack) {
  const s = app.data.settings, g = s.glass;
  const render = () => {
    const apply = () => { app.persist(); applyTheme(s); };
    app.show(screen(app, 'appearance', 'Themes', onBack,
      h('div', { class: 'themegrid' }, THEMES.map((t, i) => h('button', { class: `themecard ${s.theme === i ? 'on' : ''}`, 'data-theme': i, 'aria-label': `${t.name} theme`, style: `--s1:${t.swatch[0]};--s2:${t.swatch[1]}`, onclick: () => { sfx.click(); s.theme = i; apply(); render(); } },
        h('span', { class: 'swatch' }), h('b', {}, t.name), s.theme === i ? icon('check') : null))),
      h('div', { class: 'card surface' }, h('div', { class: 'lbl' }, 'Appearance'), seg([['System', 'system'], ['Light', 'light'], ['Dark', 'dark']], s.appearance, (v) => { s.appearance = v; apply(); render(); })),
      h('div', { class: 'card surface' }, h('div', { class: 'lbl' }, 'Glass effect'), seg([['No glass', 'none'], ['Frosted', 'frosted'], ['Liquid', 'liquid']], g.mode, (v) => { g.mode = v; apply(); render(); }),
        g.mode !== 'none' && h('div', { class: 'sliders' },
          slider('Blur intensity', 0, 40, 1, g.blur, (v) => `${v}px`, (v) => { g.blur = v; apply(); }),
          slider('Transparency', 10, 90, 1, g.transparency, (v) => `${v}%`, (v) => { g.transparency = v; apply(); }),
          g.mode === 'liquid' && slider('Liquid refraction', 0, 100, 1, g.refraction, (v) => `${v}%`, (v) => { g.refraction = v; apply(); }),
          toggle('Progressive blur', 'Headers fade smoothly into the content', g.progressive, (v) => { g.progressive = v; apply(); render(); })),
        h('small', { class: 'hintline' }, 'Glass is only used on menus and panels. The board, tokens and dice always stay crisp.')),
      h('div', { class: 'card surface preview' }, h('b', {}, 'Preview'), h('div', { class: 'row' }, avatarEl({ t: 'e', i: 0 }, 44), h('div', { class: 'grow' }, h('b', {}, 'Glass surface'), h('small', {}, 'Text stays readable in every combination')), h('span', { class: 'pill' }, 'Live')))));
  };
  render();
}

// ------------------------------------------------------------------ sound & feedback
const SOUND_EVENTS = [['roll', 'Dice roll'], ['six', 'Six'], ['step', 'Token step'], ['release', 'Token out'], ['capture', 'Capture'], ['home', 'Token home'], ['finish', 'Player finished'], ['win', 'Victory'], ['noMove', 'No move'], ['restricted', 'Two sixes in a row']];
export function soundFeedback(app, onBack) {
  const s = app.data.settings;
  const render = () => app.show(screen(app, 'sound', 'Sound & Feedback', onBack,
    h('div', { class: 'card surface' },
      toggle('Sound effects', 'Dice, moves, captures, victory', s.sound, (v) => { s.sound = v; audio.enabled = v; app.persist(); render(); }),
      toggle('Vibration', 'Haptic feedback on roll, capture and home', s.haptics, (v) => { s.haptics = v; audio.haptics = v; app.persist(); render(); })),
    h('div', { class: 'card surface' }, h('div', { class: 'lbl' }, 'Test the sounds'),
      h('div', { class: 'chips' }, SOUND_EVENTS.map(([e, label]) => h('button', { class: 'chip-btn', onclick: () => { audio.enabled = s.sound; sfx[e](3); } }, label, hasPackedSound(e) ? h('i', { class: 'dot-custom', title: 'custom sound' }) : null))),
      h('small', { class: 'hintline' }, 'Want funny sounds? Put a file named after the event (for example capture.mp3) into web/assets/sfx and rebuild. It replaces the built-in sound for that event.'))));
  render();
}

// ------------------------------------------------------------------ settings
export function settings(app, onBack) {
  const s = app.data.settings;
  const render = () => app.show(screen(app, 'settings', 'Settings', onBack,
    h('div', { class: 'card surface' }, h('div', { class: 'lbl' }, 'Bot speed'), seg([['Relaxed', 0], ['Normal', 1], ['Fast', 2]], s.botSpeed, (v) => { s.botSpeed = v; app.persist(); render(); }),
      toggle('Reduce motion', 'Shorter, calmer animations', s.reduceMotion, (v) => { s.reduceMotion = v; app.persist(); render(); })),
    h('div', { class: 'card surface' }, h('div', { class: 'lbl' }, 'Rules'), h('p', { class: 'rules' },
      'Classic Ludo. A six lets you leave the yard and roll again. A capture or a token reaching home gives another roll. Stars and start squares are safe. You need the exact number to finish. No more than two sixes in a row: after two, the next roll is 1-5. Tap to move; if only one move exists it is played for you.')),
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
          h('small', {}, `${SEAT_INFO[r.seat - 1].colour} · ${r.captures} capture${r.captures === 1 ? '' : 's'}`))));
    }) : h('div', { class: 'card surface' }, 'No finished matches yet.')));
}
export { engineSeatForNo, defaultSave, load };
