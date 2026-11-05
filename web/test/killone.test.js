// Round 5 rule: landing on a pile kills ONLY the single most advanced opponent coin (also for mixed piles).
import test from 'node:test';
import assert from 'node:assert/strict';
import { LudoGame, makeConfig, Phase } from '../src/core/rules.js';
import { mintRoll } from '../src/core/rolltoken.js';
import { tokenSlot, ringIndex } from '../src/core/board.js';

function setup(placements, roller = 0) {
  const g = new LudoGame(makeConfig([true, true, true, true], { autoMoveSingle: false }));
  g.currentSeat = roller;
  for (const [s, t, p] of placements) g.progress[tokenSlot(s, t)] = p;
  return g;
}
const kills = (ev) => ev.filter((e) => e.kind === 'TokenCaptured');

test('a pile of two coins of one colour: only one dies', () => {
  const g = setup([[0, 0, 7], [1, 0, 49], [1, 1, 49]]);
  assert.equal(ringIndex(0, 10), ringIndex(1, 49), 'both rivals sit on the landing square');
  g.applyRoll(mintRoll(0, 3, false));
  const k = kills(g.applyMove(0));
  assert.equal(k.length, 1);
  const left = [g.progress[tokenSlot(1, 0)], g.progress[tokenSlot(1, 1)]].sort((x, y) => x - y);
  assert.deepEqual(left, [-1, 49], 'one rival went to the yard, the other survives on the square');
});

test('mixed pile: the most advanced coin (highest progress) is the one that dies', () => {
  // seat 0 lands on ring 10. Seat 1 progress p sits on ring (13+p)%52 -> p=49; seat 2 progress p on (26+p)%52 -> p=36.
  const g = setup([[0, 0, 7], [1, 0, 49], [2, 0, 36]]);
  g.applyRoll(mintRoll(0, 3, false));
  const k = kills(g.applyMove(0));
  assert.equal(k.length, 1);
  assert.equal(k[0].otherSeat, 1, 'seat 1 (progress 49) is more advanced than seat 2 (36)');
  assert.equal(g.progress[tokenSlot(1, 0)], -1);
  assert.equal(g.progress[tokenSlot(2, 0)], 36);
});

test('the capture bonus roll and the move score still count one kill', () => {
  const g = setup([[0, 0, 7], [1, 0, 49], [1, 1, 49]]);
  g.applyRoll(mintRoll(0, 3, false));
  assert.equal(g.legalMoves.find((m) => m.token === 0).captureCount, 1);
  g.applyMove(0);
  assert.equal(g.phase, Phase.AwaitingRoll);
  assert.equal(g.currentSeat, 0, 'a kill earns another roll');
});
