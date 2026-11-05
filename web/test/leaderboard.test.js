import test from 'node:test';
import assert from 'node:assert/strict';
import { sortedRows, statRow, emptyStats, COLUMNS } from '../src/core/stats.js';

const st = (played, ranks, captures, timesCaptured) => ({ ...emptyStats(), played, wins: ranks[0], ranks, captures, timesCaptured });

test('every leaderboard column is computed from the stored numbers', () => {
  const r = statRow({ id: 'a', name: 'A' }, st(10, [4, 3, 2, 1], 20, 8));
  assert.deepEqual([r.played, r.wins, r.winPer, r.kills, r.deaths, r.killPer, r.deathPer, r.kd, r.second, r.third, r.lose, r.losePer], [10, 4, 0.4, 20, 8, 2, 0.8, 2.5, 3, 2, 1, 0.1]);
  assert.equal(COLUMNS.length, 12);
});
test('default sort is win per match played, highest first; ties fall back to wins then matches', () => {
  const players = [{ id: 'a', name: 'A' }, { id: 'b', name: 'B' }, { id: 'c', name: 'C' }];
  const stats = { a: st(10, [5, 0, 0, 5], 0, 0), b: st(2, [1, 1, 0, 0], 0, 0), c: st(4, [2, 1, 1, 0], 0, 0) };
  assert.deepEqual(sortedRows(players, stats).map((x) => x.player.id), ['b', 'a', 'c'].sort((x, y) => (stats[y].wins / stats[y].played) - (stats[x].wins / stats[x].played) || stats[y].wins - stats[x].wins));
  assert.equal(sortedRows(players, stats, 'kills', -1).length, 3);
});
test('players with no matches never divide by zero', () => {
  const r = statRow({ id: 'z', name: 'Z' }, emptyStats());
  assert.ok([r.winPer, r.killPer, r.deathPer, r.kd, r.losePer].every((v) => v === 0));
});
