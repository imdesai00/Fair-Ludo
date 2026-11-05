// Statistics dashboard (tablet-style cards: profile, rings, recent progress, donut, dice bars, leaderboard, matchups)
// and the Dice Fairness screen.
import { h, btn, icon, seg } from './dom.js';
import { avatarEl } from './avatars.js';
import { screen } from './screens.js';
import { allPlayers } from '../core/store.js';
import { emptyStats, leaderboard, winRate, averageRank, captureRatio, matchupsFor } from '../core/stats.js';
import { newDiceRecord, sumRecords } from '../core/dice.js';
import { fairnessReport, EXPLAINER, Verdict } from '../core/fairness.js';

const NS = 'http://www.w3.org/2000/svg';
const svg = (w, hgt, inner) => { const el = document.createElementNS(NS, 'svg'); el.setAttribute('viewBox', `0 0 ${w} ${hgt}`); el.setAttribute('width', '100%'); el.innerHTML = inner; return el; };
const pct = (v) => `${Math.round(v * 100)}%`;

function ring(value, label, sub) {
  const R = 38, C = 2 * Math.PI * R, v = Math.max(0, Math.min(1, value));
  return h('div', { class: 'ringcard surface' }, h('div', { class: 'ringtext' }, h('b', {}, label), h('small', {}, sub)),
    svg(100, 100, `<circle cx="50" cy="50" r="${R}" fill="none" stroke="var(--field)" stroke-width="10"/><circle cx="50" cy="50" r="${R}" fill="none" stroke="var(--accent)" stroke-width="10" stroke-linecap="round" stroke-dasharray="${(C * v).toFixed(1)} ${C.toFixed(1)}" transform="rotate(-90 50 50)"/><text x="50" y="56" text-anchor="middle" font-size="20" font-weight="800" fill="var(--text)">${Math.round(v * 100)}%</text>`));
}

function donut(values, colors) {
  const total = values.reduce((a, b) => a + b, 0), R = 36, C = 2 * Math.PI * R;
  let off = 0, arcs = '';
  if (total) values.forEach((v, i) => { const len = (v / total) * C; arcs += `<circle cx="50" cy="50" r="${R}" fill="none" stroke="${colors[i]}" stroke-width="16" stroke-dasharray="${len.toFixed(2)} ${(C - len).toFixed(2)}" stroke-dashoffset="${(-off).toFixed(2)}" transform="rotate(-90 50 50)"/>`; off += len; });
  else arcs = `<circle cx="50" cy="50" r="${R}" fill="none" stroke="var(--field)" stroke-width="16"/>`;
  return svg(100, 100, `${arcs}<text x="50" y="55" text-anchor="middle" font-size="16" font-weight="800" fill="var(--text)">${total}</text>`);
}

function area(ranks) {
  const W = 300, H = 110, pts = ranks.slice(-12);
  if (pts.length < 2) return h('div', { class: 'empty-chart' }, 'Play a few matches to see your progress.');
  const x = (i) => (i / (pts.length - 1)) * (W - 20) + 10, y = (r) => 12 + ((r - 1) / 3) * (H - 30);
  const line = pts.map((r, i) => `${i ? 'L' : 'M'}${x(i).toFixed(1)} ${y(r).toFixed(1)}`).join(' ');
  return svg(W, H, `<path d="${line} L${x(pts.length - 1)} ${H - 8} L${x(0)} ${H - 8} Z" fill="var(--accent)" opacity=".22"/><path d="${line}" fill="none" stroke="var(--accent)" stroke-width="3" stroke-linejoin="round"/>${pts.map((r, i) => `<circle cx="${x(i)}" cy="${y(r)}" r="3.5" fill="var(--accent)"/>`).join('')}<text x="4" y="10" font-size="9" fill="var(--muted)">1st</text><text x="4" y="${H - 10}" font-size="9" fill="var(--muted)">4th</text>`);
}

function bars(counts) {
  const max = Math.max(1, ...counts), W = 300, H = 110, bw = 34;
  return svg(W, H, counts.map((c, i) => { const bh = (c / max) * (H - 34), x = 12 + i * ((W - 24) / 6); return `<rect x="${x}" y="${H - 20 - bh}" width="${bw}" height="${Math.max(2, bh)}" rx="7" fill="${i === 5 ? 'var(--accent)' : 'var(--muted)'}" opacity="${i === 5 ? 1 : .55}"/><text x="${x + bw / 2}" y="${H - 6}" text-anchor="middle" font-size="11" font-weight="700" fill="var(--text)">${i + 1}</text><text x="${x + bw / 2}" y="${H - 24 - bh}" text-anchor="middle" font-size="9" fill="var(--muted)">${c}</text>`; }).join(''));
}

export function stats(app, onBack) {
  const d = app.data, players = allPlayers(d);
  let sel = app.statsSel && players.some((p) => p.id === app.statsSel) ? app.statsSel : (players[0] ? players[0].id : 'bot1');
  const render = () => {
    app.statsSel = sel;
    const p = players.find((x) => x.id === sel), s = d.stats[sel] || emptyStats(), rec = d.dice[sel] || newDiceRecord();
    const fr = fairnessReport(rec), lb = leaderboard(players, d.stats), mu = matchupsFor(sel, d.matchups, players);
    const posColors = ['#ffd23f', '#c9d1db', '#d9894a', '#7b8794'];
    app.show(screen(app, 'stats', 'Statistics', onBack,
      h('div', { class: 'chips scroll' }, players.map((x) => h('button', { class: `chip-btn avchip ${x.id === sel ? 'on' : ''}`, 'data-player': x.id, onclick: () => { sel = x.id; render(); } }, avatarEl(x.avatar, 30), x.name, x.bot ? h('i', { class: 'botmark' }, 'BOT') : null))),
      h('div', { class: 'dash' },
        h('div', { class: 'surface card profilecard' }, avatarEl(p.avatar, 84, 'big'), h('div', { class: 'grow' }, h('b', { class: 'big' }, p.name), h('small', {}, p.bot ? 'Permanent bot' : 'Player'),
          h('div', { class: 'minis' }, h('div', {}, h('b', {}, s.played), h('small', {}, 'Matches')), h('div', {}, h('b', {}, s.wins), h('small', {}, 'Wins')), h('div', {}, h('b', {}, s.captures), h('small', {}, 'Kills')), h('div', {}, h('b', {}, s.tokensHome), h('small', {}, 'Tokens home'))))),
        h('div', { class: 'rings' }, ring(winRate(s), 'Win rate', `${s.wins} of ${s.played}`), ring(s.played ? (4 - averageRank(s)) / 3 : 0, 'Avg. rank', s.played ? `${averageRank(s).toFixed(2)} (1 = best)` : '—'), ring(captureRatio(s), 'Kill share', `${s.captures} kills · killed ${s.timesCaptured} times`)),
        h('div', { class: 'surface card' }, h('h3', {}, 'Recent progress'), h('small', {}, 'Finishing place in the last matches (higher is better)'), area(s.recent)),
        h('div', { class: 'surface card donutcard' }, h('h3', {}, 'Finishing positions'), h('div', { class: 'row' }, h('div', { style: 'width:130px;flex:none' }, donut(s.ranks, posColors)),
          h('div', { class: 'legend' }, ['1st', '2nd', '3rd', '4th'].map((l, i) => h('div', {}, h('i', { style: `background:${posColors[i]}` }), `${l}  `, h('b', {}, s.ranks[i])))))),
        h('div', { class: 'surface card' }, h('h3', {}, 'Dice'), h('small', {}, `${fr.total} rolls · average ${fr.total ? fr.mean.toFixed(2) : '—'} · median ${fr.total ? fr.median : '—'} · longest run without a six ${fr.longestGap}`), bars(fr.all),
          h('small', {}, `Sixes ${fr.counts[5]} · rolls forced to 1-5 after two sixes ${fr.restricted}`)),
        h('div', { class: 'surface card' }, h('h3', {}, 'Leaderboard'), h('small', {}, 'Humans and bots, ranked together'),
          lb.map((x, i) => h('button', { class: `lbrow ${x.player.id === sel ? 'on' : ''}`, onclick: () => { sel = x.player.id; render(); } }, h('span', { class: 'lbrank' }, i === 0 && x.s.wins ? icon('crown') : `${i + 1}`), avatarEl(x.player.avatar, 34), h('span', { class: 'grow' }, x.player.name, x.player.bot ? h('i', { class: 'botmark' }, 'BOT') : null),
            h('small', {}, `${x.s.played} played`), h('b', {}, `${x.s.wins} wins`), h('small', {}, pct(winRate(x.s)))))),
        h('div', { class: 'surface card' }, h('h3', {}, 'Who killed whom'), h('small', {}, `${p.name} against every opponent`),
          mu.length ? mu.map((m) => h('div', { class: 'row mrow' }, avatarEl(m.player.avatar, 30), h('span', { class: 'grow' }, m.player.name), h('small', {}, 'killed'), h('b', {}, m.by), h('small', {}, 'killed by'), h('b', {}, m.against))) : h('div', { class: 'empty-chart' }, 'No kills recorded yet.'))),
      btn('Reset statistics', () => { if (confirm('Reset all statistics, leaderboard and history? Players, bots, names and pictures are kept.')) { app.resetAllStats(); render(); } }, 'alt danger', 'refresh')));
  };
  render();
}

// ------------------------------------------------------------------ dice fairness
/** opts.match = array of player ids: show only the current match (no Lifetime tab, only those players). */
export function fairness(app, onBack, opts = {}) {
  let tab = 'session', who = 'all';
  const only = Array.isArray(opts.match) ? new Set(opts.match) : null;
  const render = () => {
    const d = app.data, players = allPlayers(d).filter((p) => !only || only.has(p.id)), src = tab === 'session' ? app.dice.session : app.dice.lifetime;
    const rec = who === 'all' ? sumRecords(players.map((p) => src[p.id]).filter(Boolean)) : src[who] || newDiceRecord(), rep = fairnessReport(rec);
    const maxc = Math.max(1, ...rep.all), exp = rep.ordinary / 6;
    const v = { [Verdict.NotEnoughData]: ['Need more rolls', 'warn', 'Too few rolls to judge. Play a few turns.'], [Verdict.Consistent]: ['Consistent with a fair die', 'good', ''], [Verdict.Unusual]: ['Unusual (1 in 100)', 'warn', 'Uncommon, but honest dice do this about 1% of the time.'], [Verdict.VeryUnusual]: ['Very unusual', 'bad', 'Rare for a fair die, though possible by chance.'] }[rep.verdict];
    const rows = players.filter((p) => src[p.id] && sumRecords([src[p.id]]).faces.some(Boolean) || src[p.id] && src[p.id].restricted.some(Boolean));
    app.show(screen(app, 'fairness', only ? 'Dice Fairness · this match' : 'Dice Fairness', onBack,
      only ? null : seg([['This session', 'session'], ['Lifetime', 'lifetime']], tab, (t) => { tab = t; render(); }),
      h('div', { class: 'chips scroll' }, h('button', { class: `chip-btn ${who === 'all' ? 'on' : ''}`, onclick: () => { who = 'all'; render(); } }, 'All players'), players.map((x) => h('button', { class: `chip-btn avchip ${who === x.id ? 'on' : ''}`, onclick: () => { who = x.id; render(); } }, avatarEl(x.avatar, 26), x.name))),
      h('div', { class: 'card surface' }, h('div', { class: 'row sp' }, h('b', { class: 'big' }, `${rep.total.toLocaleString()} ${rep.total === 1 ? 'roll' : 'rolls'}`), h('span', { class: `pill ${v[1]}` }, v[0])),
        v[2] && h('small', {}, v[2]),
        [1, 2, 3, 4, 5, 6].map((f) => h('div', { class: 'row barrow' }, h('b', { class: 'face' }, f), h('div', { class: 'bar' }, h('b', { style: `width:${(100 * rep.all[f - 1]) / maxc}%` }), h('span', {}, `${rep.all[f - 1]} · ${rep.total ? ((100 * rep.all[f - 1]) / rep.total).toFixed(1) : '0.0'}%`)), h('small', { class: 'expd' }, `exp ${exp ? exp.toFixed(0) : '0'}`))),
        h('small', { class: 'hintline' }, `Fair share is 16.7% each. Average ${rep.total ? rep.mean.toFixed(2) : '—'}, median ${rep.total ? rep.median : '—'}, longest run without a six ${rep.longestGap}.${rep.verdict !== Verdict.NotEnoughData ? ` Chi-square ${rep.chiSquare.toFixed(2)} (5 d.f.), p = ${rep.p.toFixed(3)}.` : ''}`),
        rep.restricted ? h('small', { class: 'hintline' }, `${rep.restricted} roll${rep.restricted === 1 ? ' was' : 's were'} drawn from 1-5 because of the two-sixes rule. They are shown in the bars but kept out of the chi-square test.`) : null),
      h('div', { class: 'card surface' }, h('table', {}, h('tr', {}, h('th', {}, 'Player'), h('th', {}, 'Rolls'), h('th', {}, 'Sixes'), h('th', {}, 'Longest gap w/o 6')),
        rows.length ? rows.map((p) => { const r = fairnessReport(src[p.id]); return h('tr', {}, h('td', {}, p.name), h('td', {}, r.total), h('td', {}, r.counts[5]), h('td', {}, r.longestGap)); }) : h('tr', {}, h('td', { colspan: 4 }, 'No rolls yet')))),
      h('div', { class: 'card surface center strong' }, EXPLAINER),
      h('small', { class: 'hintline' }, 'Every roll comes straight from the device’s secure random generator, before the dice animation plays. Nothing on the board (kills, positions, who is ahead) can influence it.')));
  };
  render();
}
