// The main app shell (round 5): a floating glass tab bar (Play/Resume, Profiles, Leaderboard, Stats, History) with a separate
// round Settings button, and the pages behind it.
import { h, btn, icon, seg, progressBlur } from './dom.js';
import { avatarEl } from './avatars.js';
import { sfx } from './audio.js';
import { SEAT_COLORS } from './theme.js';
import { LudoGame } from '../core/rules.js';
import { allPlayers, PROFILE_MAX } from '../core/store.js';
import { emptyStats, sortedRows, COLUMNS } from '../core/stats.js';
import { playerById } from '../core/store.js';
import { SEAT_INFO } from '../core/seats.js';
import { statsView, fairnessView } from './stats.js';

const TABS = [['play', 'Play', 'play'], ['profiles', 'Profiles', 'users'], ['leaderboard', 'Leaderboard', 'crown'], ['stats', 'Stats', 'chart'], ['history', 'History', 'clock']];
const PASTELS = ['#ffd9dc', '#d6e8ff', '#d9f2d9', '#fff0c2', '#e6dcff', '#cdf2ee'];

/** The LUDO wordmark: each letter in a board colour, the O is a coin. */
export function logo(small = false) {
  const coin = h('span', { class: 'lg lo', html: '<svg viewBox="0 0 64 64" aria-hidden="true"><defs><linearGradient id="lgc" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#7fb2ff"/><stop offset=".55" stop-color="#1769e0"/><stop offset="1" stop-color="#0b3f96"/></linearGradient></defs><circle cx="32" cy="32" r="28" fill="url(#lgc)" stroke="#0b2a66" stroke-width="3"/><circle cx="32" cy="32" r="17" fill="#fff" opacity=".92"/><path d="M32 19l3.9 8 8.8 1.1-6.4 6 1.7 8.7L32 38.5 24 42.8l1.7-8.7-6.4-6 8.8-1.1z" fill="#1769e0"/></svg>' });
  return h('div', { class: `wordmark3d ${small ? 'small' : ''}`, role: 'img', 'aria-label': 'LUDO' },
    h('span', { class: 'lg ll' }, 'L'), h('span', { class: 'lg lu' }, 'U'), h('span', { class: 'lg ld' }, 'D'), coin, h('i', { class: 'spark s1' }), h('i', { class: 'spark s2' }));
}

/** A tab page: header with the small logo, scrolling body, progressive blur and the floating tab bar. */
function shell(app, tab, title, ...body) {
  const saved = app.data.match && LudoGame.restore(app.data.match.snapshot);
  const bodyEl = h('div', { class: 'body' }, ...body);
  bodyEl.addEventListener('scroll', () => el.classList.toggle('scrolled', bodyEl.scrollTop > 4));
  const go = (name) => { sfx.click(); if (name === tab) { bodyEl.scrollTo({ top: 0, behavior: 'smooth' }); return; } app.nav.tab(name); };
  const bar = h('nav', { class: 'tabbar', 'aria-label': 'Main' },
    h('div', { class: 'tabpill' }, TABS.map(([id, label, ic]) => h('button', { class: `tabbtn ${id === tab ? 'on' : ''}`, 'data-tab': id, 'aria-label': id === 'play' && saved ? 'Resume' : label, 'aria-current': id === tab ? 'page' : null, onclick: () => go(id) },
      icon(id === 'play' && saved ? 'resume' : ic), h('span', {}, id === 'play' && saved ? 'Resume' : label)))),
    h('button', { class: 'roundbtn', 'data-tab': 'settings', 'aria-label': 'Settings', onclick: () => { sfx.click(); app.nav.settings(() => app.nav.tab(tab)); } }, icon('gear')));
  const el = h('div', { class: 'screen tabscreen', 'data-screen': tab === 'play' ? 'menu' : tab },
    tab === 'play' ? null : h('div', { class: 'head thead' }, logo(true), h('h1', {}, title)), tab === 'play' ? null : progressBlur(), bodyEl, bar);
  return el;
}

// ---------------------------------------------------------------- Play
export function play(app) {
  app.stopMatch();
  const d = app.data, saved = d.match && LudoGame.restore(d.match.snapshot), all = allPlayers(d);
  const rows = sortedRows(all, d.stats).filter((r) => r.played > 0).slice(0, 3);
  app.show(shell(app, 'play', '',
    h('div', { class: 'hero-logo' }, logo(), h('p', { class: 'tag' }, 'Four seats. Pure luck. No internet.')),
    h('div', { class: 'homegrid' },
      h('button', { class: 'hero surface accent', onclick: () => { sfx.click(); app.nav.setup(); } }, icon('play', 'huge'), h('div', {}, h('b', {}, 'New Match'), h('small', {}, 'Four seats, friends and bots'))),
      saved && h('button', { class: 'hero surface', 'data-continue': '1', onclick: () => { sfx.click(); app.nav.resume(); } }, icon('resume', 'huge'),
        h('div', {}, h('b', {}, 'Continue Match'), h('small', {}, d.match.players.filter(Boolean).map((p) => p.name).join(' · '))), h('div', { class: 'avs' }, d.match.players.filter(Boolean).map((p) => avatarEl(p.avatar, 34))))),
    h('div', { class: 'surface card topthree' }, h('div', { class: 'row sp' }, h('h3', {}, 'Top players'), h('button', { class: 'linkbtn', onclick: () => app.nav.tab('leaderboard') }, 'See all')),
      rows.length ? rows.map((r, i) => h('div', { class: 'row mrow' }, h('b', { class: 'rk' }, i + 1), avatarEl(r.player.avatar, 40), h('span', { class: 'grow' }, r.player.name), h('b', {}, `${Math.round(r.winPer * 100)}%`), h('small', {}, `${r.wins}/${r.played} won`)))
        : h('div', { class: 'empty-chart' }, 'Finish a match to start the leaderboard.'))));
}

// ---------------------------------------------------------------- Profiles
const BADGES = [
  ['first', 'First win', 'trophy-ish', (s) => s.wins >= 1], ['five', '5 wins', 'crown', (s) => s.wins >= 5], ['ten', '10 matches', 'clock', (s) => s.played >= 10],
  ['hunter', '10 kills', 'flag', (s) => s.captures >= 10], ['unlucky', 'Survivor', 'users', (s) => s.played >= 3 && s.ranks[3] === 0],
];
export function profiles(app) {
  const d = app.data;
  const card = (p, isBot, i) => {
    const s = d.stats[p.id] || emptyStats();
    return h('button', { class: 'pcard', 'data-profile': p.id, style: `--tint:${PASTELS[i % PASTELS.length]}`, onclick: () => { sfx.click(); app.nav.profileEdit(p, () => app.nav.tab('profiles'), isBot); } },
      h('div', { class: 'pring' }, avatarEl(p.avatar, 96, 'big')), h('b', { class: 'pname' }, p.name), h('small', {}, isBot ? 'Permanent bot' : 'Player'),
      h('div', { class: 'pstats' }, h('span', {}, h('b', {}, s.played), 'matches'), h('span', {}, h('b', {}, s.wins), 'wins'), h('span', {}, h('b', {}, s.captures), 'kills')),
      h('div', { class: 'badges' }, BADGES.map(([id, label, ic, test]) => h('i', { class: `badge ${test(s) ? 'on' : ''}`, title: label, 'aria-label': `${label}${test(s) ? '' : ' (locked)'}` }, icon(ic === 'trophy-ish' ? 'crown' : ic)))));
  };
  const add = d.profiles.length >= PROFILE_MAX
    ? h('div', { class: 'card surface' }, `Limit of ${PROFILE_MAX} players reached.`)
    : h('button', { class: 'pcard padd', 'data-act': 'new-player', onclick: () => { sfx.click(); app.nav.profileEdit(null, () => app.nav.tab('profiles')); } }, icon('plus', 'huge'), h('b', {}, 'New player'));
  app.show(shell(app, 'profiles', 'Profiles',
    h('h3', { class: 'sect' }, 'Players'), h('div', { class: 'pgrid' }, d.profiles.map((p, i) => card(p, false, i)), add),
    h('h3', { class: 'sect' }, 'Bots'), h('div', { class: 'pgrid' }, d.bots.map((b, i) => card(b, true, i + 3)))));
}

// ---------------------------------------------------------------- Leaderboard
const fmt = (key, v) => (key === 'winPer' || key === 'losePer' ? `${Math.round(v * 100)}%` : Number.isInteger(v) ? String(v) : v.toFixed(2));
export function leaderboard(app) {
  const d = app.data, sort = (app.lbSort ||= { key: 'winPer', dir: -1 });
  const rows = sortedRows(allPlayers(d), d.stats, sort.key, sort.dir);
  const th = (key, label) => h('th', { class: `sortable ${sort.key === key ? 'on' : ''}`, 'data-sort': key, onclick: () => { sfx.click(); if (sort.key === key) sort.dir *= -1; else { sort.key = key; sort.dir = (key === 'deaths' || key === 'deathPer' || key === 'lose' || key === 'losePer') ? 1 : -1; } leaderboard(app); } }, label, sort.key === key ? (sort.dir < 0 ? ' ▼' : ' ▲') : '');
  app.show(shell(app, 'leaderboard', 'Leaderboard',
    h('small', { class: 'hintline' }, 'Humans and bots together. Tap a column to sort; the default is wins per match played.'),
    h('div', { class: 'card surface lbwrap' }, h('div', { class: 'lbscroll' }, h('table', { class: 'lbtable' },
      h('thead', {}, h('tr', {}, h('th', { class: 'stick0' }, '#'), h('th', { class: 'stick1' }, 'Player'), COLUMNS.map(([k, l]) => th(k, l)))),
      h('tbody', {}, rows.map((r, i) => h('tr', { 'data-player': r.player.id, class: i < 3 && r.played ? `top top${i + 1}` : '' },
        h('td', { class: 'stick0' }, h('span', { class: 'medal' }, i + 1)),
        h('td', { class: 'stick1 who' }, avatarEl(r.player.avatar, 38), h('span', {}, h('b', {}, r.player.name), r.player.bot ? h('small', {}, 'Bot') : null)),
        COLUMNS.map(([k]) => h('td', { class: sort.key === k ? 'on' : '' }, fmt(k, r[k])))))))))));
}

// ---------------------------------------------------------------- Stats
export function stats(app) {
  const render = () => app.show(shell(app, 'stats', 'Stats', ...statsView(app, render)));
  render();
}

// ---------------------------------------------------------------- History: Matches + Dice fairness
export function history(app) {
  const d = app.data, state = (app.histState ||= { view: 'matches', fair: {} });
  const render = () => {
    const live = (r) => playerById(d, r.id);
    const matches = d.history.length ? d.history.map((e) => h('details', { class: 'card surface hist' },
      h('summary', {}, h('div', { class: 'row' }, avatarEl((live(e.ranking[0]) || {}).avatar, 44), h('div', { class: 'grow' }, h('b', {}, `${e.ranking[0].name} won`), h('small', {}, new Date(e.at).toLocaleString())), icon('crown'))),
      e.ranking.map((r, i) => h('div', { class: 'row hrow' }, h('b', { class: 'rk' }, `#${i + 1}`), avatarEl((live(r) || {}).avatar, 34), h('span', { class: 'grow' }, `${r.name}${r.bot ? ' (bot)' : ''}`),
        h('small', {}, `${SEAT_INFO[r.seat - 1].colour} · ${r.captures} kill${r.captures === 1 ? '' : 's'}`))))) : [h('div', { class: 'card surface' }, 'No finished matches yet.')];
    app.show(shell(app, 'history', 'History',
      seg([['Matches', 'matches'], ['Dice fairness', 'fairness']], state.view, (v) => { state.view = v; render(); }),
      ...(state.view === 'matches' ? matches : fairnessView(app, { state: state.fair }, render))));
  };
  render();
}
void SEAT_COLORS;
