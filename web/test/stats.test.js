import test from 'node:test';
import assert from 'node:assert/strict';
import { defaultSave, allPlayers } from '../src/core/store.js';
import { recordMatch, resetStats, leaderboard, averageRank, winRate, matchupsFor, emptyStats } from '../src/core/stats.js';
import { SEAT_INFO, routePercent, engineSeatForNo } from '../src/core/seats.js';
import { LudoGame, makeConfig, defaultRules } from '../src/core/rules.js';

const mk = () => { const d = defaultSave(); d.profiles.push({ id: 'ann', name: 'Ann', avatar: { t: 'e', i: 0 } }, { id: 'raj', name: 'Raj', avatar: { t: 'e', i: 1 } }); for (const p of d.profiles) d.stats[p.id] = emptyStats(); return d; };

test('humans and bots are recorded identically and share one leaderboard', () => {
  const d = mk();
  recordMatch(d, [{ id: 'ann', rank: 1, captures: 3, timesCaptured: 0, tokensHome: 4 }, { id: 'bot1', rank: 2, captures: 1, timesCaptured: 2, tokensHome: 4 }, { id: 'raj', rank: 3, captures: 0, timesCaptured: 1, tokensHome: 2 }, { id: 'bot2', rank: 4, captures: 0, timesCaptured: 1, tokensHome: 0 }],
    [{ by: 'ann', victim: 'bot1', n: 2 }, { by: 'bot1', victim: 'ann', n: 1 }]);
  assert.equal(d.stats.ann.wins, 1); assert.equal(d.stats.bot1.played, 1); assert.deepEqual(d.stats.bot1.ranks, [0, 1, 0, 0]);
  const lb = leaderboard(allPlayers(d), d.stats);
  assert.equal(lb[0].player.id, 'ann'); assert.ok(lb.some((x) => x.player.bot), 'bots are in the same list');
  assert.equal(averageRank(d.stats.ann), 1); assert.equal(winRate(d.stats.raj), 0);
  const mu = matchupsFor('ann', d.matchups, allPlayers(d)); assert.deepEqual(mu.map((m) => [m.player.id, m.by, m.against]), [['bot1', 2, 1]]);
});

test('reset clears numbers, keeps identity (ids, names, avatars, bots)', () => {
  const d = mk(); d.bots[0].name = 'Rex'; d.bots[0].avatar = { t: 'e', i: 7 };
  recordMatch(d, [{ id: 'ann', rank: 1, captures: 1, timesCaptured: 0, tokensHome: 4 }], [{ by: 'ann', victim: 'bot1', n: 1 }]);
  resetStats(d);
  assert.equal(d.stats.ann.played, 0); assert.deepEqual(d.matchups, {}); assert.equal(d.history.length, 0);
  assert.equal(d.profiles[0].id, 'ann'); assert.equal(d.profiles[0].name, 'Ann'); assert.equal(d.bots[0].name, 'Rex'); assert.deepEqual(d.bots[0].avatar, { t: 'e', i: 7 });
});

test('seat numbering: Seat 1 top-left, clockwise; colours fixed', () => {
  assert.deepEqual(SEAT_INFO.map((s) => [s.no, s.position, s.colour]), [[1, 'Top-left', 'Red'], [2, 'Top-right', 'Green'], [3, 'Bottom-right', 'Yellow'], [4, 'Bottom-left', 'Blue']]);
  assert.equal(new Set(SEAT_INFO.map((s) => s.engine)).size, 4);
});

test('route percent is distance travelled, 0..100', () => {
  const g = new LudoGame(makeConfig([true, true, true, true], defaultRules(), engineSeatForNo(1)));
  assert.equal(g.currentSeat, engineSeatForNo(1));
  assert.equal(routePercent(g, 0), 0);
  for (let t = 0; t < 4; t++) g.progress[t] = 56; assert.equal(routePercent(g, 0), 100);
  g.progress[0] = 0; g.progress[1] = -1; g.progress[2] = -1; g.progress[3] = -1; assert.equal(routePercent(g, 0), Math.floor((100 * (1 / 57)) / 4));
  for (let t = 0; t < 3; t++) g.progress[t] = 56; g.progress[3] = 55; assert.equal(routePercent(g, 0), 99, 'three home + one on the last square is NOT 100%');
  g.progress[3] = 56; assert.equal(routePercent(g, 0), 100);
});
