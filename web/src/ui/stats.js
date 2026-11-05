// Statistics dashboard (tablet-style cards: profile, rings, recent progress, donut, dice bars, leaderboard, matchups)
// and the Dice Fairness screen.
import { h, btn, icon, seg } from './dom.js';
import { avatarEl } from './avatars.js';
import { screen } from './screens.js';
import { allPlayers } from '../core/store.js';
import { emptyStats, winRate, kdRatio, matchupsFor } from '../core/stats.js';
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

/** Per-player statistics page content (Stats tab). */
export function statsView(app, rerender) {
  const d = app.data, players = allPlayers(d);
  let sel = app.statsSel && players.some((p) => p.id === app.statsSel) ? app.statsSel : (players[0] ? players[0].id : 'bot1');
  app.statsSel = sel;
  const p = players.find((x) => x.id === sel), s = d.stats[sel] || emptyStats(), rec = d.dice[sel] || newDiceRecord(), fr = fairnessReport(rec), mu = matchupsFor(sel, d.matchups, players);
  const posColors = ['#ffd23f', '#c9d1db', '#d9894a', '#e0646a'], names = ['#1 Won', '#2', '#3', 'Lose (last)'];
  const kd = kdRatio(s), vcls = { [Verdict.NotEnoughData]: 'warn', [Verdict.Consistent]: 'good', [Verdict.Unusual]: 'warn', [Verdict.VeryUnusual]: 'bad' }[fr.verdict];
  const vtxt = { [Verdict.NotEnoughData]: 'Need more rolls', [Verdict.Consistent]: 'Consistent with a fair die', [Verdict.Unusual]: 'Unusual (1 in 100)', [Verdict.VeryUnusual]: 'Very unusual' }[fr.verdict];
  const big = (v, l) => h('div', { class: 'bigstat' }, h('b', {}, v), h('small', {}, l));
  return [
    h('div', { class: 'chips scroll' }, players.map((x) => h('button', { class: `chip-btn avchip ${x.id === sel ? 'on' : ''}`, 'data-player': x.id, onclick: () => { app.statsSel = x.id; rerender(); } }, avatarEl(x.avatar, 30), x.name, x.bot ? h('i', { class: 'botmark' }, 'BOT') : null))),
    h('div', { class: 'dash' },
      h('div', { class: 'surface card herocard' }, avatarEl(p.avatar, 104, 'big'), h('div', { class: 'grow' }, h('b', { class: 'big' }, p.name), h('small', {}, p.bot ? 'Permanent bot' : 'Player'),
        h('div', { class: 'bigstats' }, big(s.played, 'Matches'), big(s.wins, 'Wins'), big(s.captures, 'Kills')))),
      h('div', { class: 'surface card' }, h('h3', {}, 'Win breakdown'), h('small', {}, `${s.played} matches · win rate ${pct(winRate(s))}`),
        names.map((l, i) => h('div', { class: 'row barrow' }, h('b', { class: 'rk' }, l), h('div', { class: 'bar' }, h('b', { style: `width:${s.played ? (100 * s.ranks[i]) / s.played : 0}%;background:${posColors[i]}` }), h('span', {}, `${s.ranks[i]} · ${s.played ? Math.round((100 * s.ranks[i]) / s.played) : 0}%`))))),
      h('div', { class: 'surface card' }, h('h3', {}, 'Kills and deaths'),
        h('div', { class: 'row' }, h('div', { class: 'gauge' }, svg(100, 100, `<circle cx="50" cy="50" r="38" fill="none" stroke="var(--field)" stroke-width="10"/><circle cx="50" cy="50" r="38" fill="none" stroke="var(--accent)" stroke-width="10" stroke-linecap="round" stroke-dasharray="${(2 * Math.PI * 38 * Math.min(1, kd / 3)).toFixed(1)} 999" transform="rotate(-90 50 50)"/><text x="50" y="54" text-anchor="middle" font-size="18" font-weight="800" fill="var(--text)">${kd.toFixed(2)}</text><text x="50" y="70" text-anchor="middle" font-size="9" fill="var(--muted)">K / D</text>`)),
          h('div', { class: 'grow' }, h('div', { class: 'row sp' }, h('span', {}, 'Kills'), h('b', {}, s.captures)), h('div', { class: 'row sp' }, h('span', {}, 'Deaths (killed)'), h('b', {}, s.timesCaptured)),
            h('div', { class: 'row sp' }, h('span', {}, 'Kills per match'), h('b', {}, s.played ? (s.captures / s.played).toFixed(2) : '0.00')), h('div', { class: 'row sp' }, h('span', {}, 'Deaths per match'), h('b', {}, s.played ? (s.timesCaptured / s.played).toFixed(2) : '0.00'))))),
      h('div', { class: 'surface card' }, h('div', { class: 'row sp' }, h('h3', {}, 'Dice fairness'), h('span', { class: `pill ${vcls}` }, vtxt)),
        h('small', {}, `${fr.total} rolls · average ${fr.total ? fr.mean.toFixed(2) : '—'} · longest run without a six ${fr.longestGap}${fr.verdict !== Verdict.NotEnoughData ? ` · chi-square ${fr.chiSquare.toFixed(2)}, p = ${fr.p.toFixed(3)}` : ''}`), bars(fr.all)),
      h('div', { class: 'surface card' }, h('h3', {}, 'Recent progress'), h('small', {}, 'Finishing place in the last matches (higher is better)'), area(s.recent)),
      h('div', { class: 'surface card' }, h('h3', {}, 'Who killed whom'), h('small', {}, `${p.name} against every opponent`),
        mu.length ? mu.map((m) => h('div', { class: 'row mrow' }, avatarEl(m.player.avatar, 36), h('span', { class: 'grow' }, m.player.name), h('small', {}, 'killed'), h('b', {}, m.by), h('small', {}, 'killed by'), h('b', {}, m.against))) : h('div', { class: 'empty-chart' }, 'No kills recorded yet.'))),
    btn('Reset statistics', () => { if (confirm('Reset all statistics, leaderboard and history? Players, bots, names and pictures are kept.')) { app.resetAllStats(); rerender(); } }, 'alt danger', 'refresh'),
  ];
}

// ------------------------------------------------------------------ dice fairness
/** opts.match = array of player ids: show only the current match (no Lifetime tab, only those players). */
export function fairness(app, onBack, opts = {}) {
  const state = {}, render = () => app.show(screen(app, 'fairness', opts.match ? 'Dice Fairness · this match' : 'Dice Fairness', onBack, ...fairnessView(app, { ...opts, state }, render)));
  render();
}

/** The fairness content as a list of elements (pause menu, History tab, results). `opts.state` keeps the tab and player filter. */
export function fairnessView(app, opts, rerender) {
  const st = opts.state || (opts.state = {});
  let tab = st.tab || 'session', who = st.who || 'all';
  const only = Array.isArray(opts.match) ? new Set(opts.match) : null;
  const render = () => { st.tab = tab; st.who = who; rerender(); };
  {
    const d = app.data, players = allPlayers(d).filter((p) => !only || only.has(p.id)), src = tab === 'session' ? app.dice.session : app.dice.lifetime;
    const rec = who === 'all' ? sumRecords(players.map((p) => src[p.id]).filter(Boolean)) : src[who] || newDiceRecord(), rep = fairnessReport(rec);
    const maxc = Math.max(1, ...rep.all), exp = rep.ordinary / 6;
    const v = { [Verdict.NotEnoughData]: ['Need more rolls', 'warn', 'Too few rolls to judge. Play a few turns.'], [Verdict.Consistent]: ['Consistent with a fair die', 'good', ''], [Verdict.Unusual]: ['Unusual (1 in 100)', 'warn', 'Uncommon, but honest dice do this about 1% of the time.'], [Verdict.VeryUnusual]: ['Very unusual', 'bad', 'Rare for a fair die, though possible by chance.'] }[rep.verdict];
    const rows = players.filter((p) => src[p.id] && sumRecords([src[p.id]]).faces.some(Boolean) || src[p.id] && src[p.id].restricted.some(Boolean));
    return [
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
      h('small', { class: 'hintline' }, 'Every roll comes straight from the device’s secure random generator, before the dice animation plays. Nothing on the board (kills, positions, who is ahead) can influence it.')];
  }
}
