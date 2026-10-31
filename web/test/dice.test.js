import test from 'node:test';
import assert from 'node:assert/strict';
import { DiceService, drawFace, totalRolls, faceCount, seatFaceCount } from '../src/core/dice.js';
import { fairnessReport, chiSquareP, Verdict } from '../src/core/fairness.js';
import { LudoGame, makeConfig, defaultRules } from '../src/core/rules.js';
import { isIssuedRoll } from '../src/core/rolltoken.js';

test('1,000,000 rolls: uniform by chi-square, every face within 0.5% of 1/6', () => {
  const d = new DiceService();
  for (let i = 0; i < 1_000_000; i++) d.roll(i & 3);
  assert.equal(totalRolls(d.session), 1_000_000);
  const r = fairnessReport(d.session);
  assert.ok(r.chiSquare < 20.515, `chi-square ${r.chiSquare} (p=${r.p}) too high`);   // p > 0.001
  for (let f = 1; f <= 6; f++) assert.ok(Math.abs(faceCount(d.session, f) / 1e6 - 1 / 6) < 0.005);
  // per seat counts add up, lifetime tracks session
  for (let s = 0; s < 4; s++) assert.equal([1, 2, 3, 4, 5, 6].reduce((a, f) => a + seatFaceCount(d.session, s, f), 0), 250_000);
  assert.deepEqual(d.lifetime.seatFaceCounts, d.session.seatFaceCounts);
});

test('no serial dependence: P(6 after 6) is about 1/6 and there is no rubber-banding', () => {
  let prev = 0, afterSix = 0, sixAfterSix = 0;
  for (let i = 0; i < 600_000; i++) { const v = drawFace(); if (prev === 6) { afterSix++; if (v === 6) sixAfterSix++; } prev = v; }
  assert.ok(Math.abs(sixAfterSix / afterSix - 1 / 6) < 0.006);
});

test('chi-square p-value matches known critical values', () => {
  assert.ok(Math.abs(chiSquareP(11.0705) - 0.05) < 1e-3);
  assert.ok(Math.abs(chiSquareP(15.0863) - 0.01) < 1e-4);
  assert.ok(Math.abs(chiSquareP(20.5150) - 0.001) < 1e-5);
});

test('a rigged die is detected; a tiny sample is not judged', () => {
  const d = new DiceService();
  d.session.seatFaceCounts[0] = 500; for (let i = 1; i < 6; i++) d.session.seatFaceCounts[i] = 100;
  assert.equal(fairnessReport(d.session).verdict, Verdict.VeryUnusual);
  const e = new DiceService(); for (let i = 0; i < 10; i++) e.roll(0);
  assert.equal(fairnessReport(e.session).verdict, Verdict.NotEnoughData);
});

test('rolls are issued tokens; forged rolls are rejected by the engine', () => {
  const g = new LudoGame(makeConfig([true, false, true, false], defaultRules()));
  assert.throws(() => g.applyRoll({ seat: 0, value: 6 }), /issued/);
  const d = new DiceService();
  assert.ok(isIssuedRoll(d.roll(0)));
  assert.throws(() => g.applyRoll(d.roll(2)), /different seat/);   // a roll for the wrong seat
});

test('the roll value exists before anything else can observe it (no animation involvement)', () => {
  const d = new DiceService();
  const r = d.roll(1);
  assert.ok(Object.isFrozen(r) && r.value >= 1 && r.value <= 6);
});
