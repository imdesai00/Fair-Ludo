import test from 'node:test';
import assert from 'node:assert/strict';
import { DiceService, drawFace, recordTotal, sumRecords, newDiceRecord, normalizeDiceRecord } from '../src/core/dice.js';
import { fairnessReport, chiSquareP, Verdict } from '../src/core/fairness.js';
import { LudoGame, makeConfig, defaultRules } from '../src/core/rules.js';
import { isIssuedRoll } from '../src/core/rolltoken.js';

test('1,000,000 rolls: uniform by chi-square, every face within 0.5% of 1/6', () => {
  const d = new DiceService();
  for (let i = 0; i < 1_000_000; i++) d.roll(i & 3, 'p' + (i & 3));
  const all = sumRecords(Object.values(d.session));
  assert.equal(recordTotal(all), 1_000_000);
  const r = fairnessReport(all);
  assert.ok(r.chiSquare < 20.515, `chi-square ${r.chiSquare} (p=${r.p}) too high`);   // p > 0.001
  for (let f = 0; f < 6; f++) assert.ok(Math.abs(all.faces[f] / 1e6 - 1 / 6) < 0.005);
  assert.deepEqual(d.lifetime.p0.faces, d.session.p0.faces);
});

test('restricted draws (after two sixes) are 1-5, uniform, and never a six', () => {
  const d = new DiceService(); const counts = [0, 0, 0, 0, 0];
  for (let i = 0; i < 500_000; i++) { const r = d.roll(0, 'a', true); assert.ok(r.restricted && r.value >= 1 && r.value <= 5); counts[r.value - 1]++; }
  for (const c of counts) assert.ok(Math.abs(c / 500_000 - 0.2) < 0.005);
  assert.equal(d.session.a.faces.reduce((x, y) => x + y, 0), 0);          // not mixed into the ordinary 1-6 test
});

test('no serial dependence in ordinary draws: P(6 after 6) is about 1/6', () => {
  let prev = 0, afterSix = 0, sixAfterSix = 0;
  for (let i = 0; i < 600_000; i++) { const v = drawFace(); if (prev === 6) { afterSix++; if (v === 6) sixAfterSix++; } prev = v; }
  assert.ok(Math.abs(sixAfterSix / afterSix - 1 / 6) < 0.006);
});

test('native bridge is used when present and its answers are validated', () => {
  const calls = []; globalThis.AndroidBridge = { secureInt: (n) => { calls.push(n); return n - 1; } };
  try { assert.equal(drawFace(6), 6); assert.equal(drawFace(5), 5); assert.deepEqual(calls, [6, 5]); } finally { delete globalThis.AndroidBridge; }
  globalThis.AndroidBridge = { secureInt: () => 99 };                         // nonsense from the bridge -> safe fallback
  try { const v = drawFace(6); assert.ok(v >= 1 && v <= 6); } finally { delete globalThis.AndroidBridge; }
});

test('chi-square p-value matches known critical values', () => {
  assert.ok(Math.abs(chiSquareP(11.0705) - 0.05) < 1e-3);
  assert.ok(Math.abs(chiSquareP(15.0863) - 0.01) < 1e-4);
  assert.ok(Math.abs(chiSquareP(20.5150) - 0.001) < 1e-5);
});

test('a rigged die is detected; a tiny sample is not judged; mean/median/gap reported', () => {
  const rec = newDiceRecord(); rec.faces = [500, 100, 100, 100, 100, 100];
  assert.equal(fairnessReport(rec).verdict, Verdict.VeryUnusual);
  const e = new DiceService(); for (let i = 0; i < 10; i++) e.roll(0, 'x');
  assert.equal(fairnessReport(e.session.x).verdict, Verdict.NotEnoughData);
  const m = newDiceRecord(); m.faces = [1, 1, 1, 1, 1, 1]; m.longestGap = 4;
  const rp = fairnessReport(m); assert.equal(rp.mean, 3.5); assert.equal(rp.median, 3); assert.equal(rp.longestGap, 4);
  assert.deepEqual(normalizeDiceRecord({ faces: 'x' }), newDiceRecord());
});

test('rolls are issued tokens; forged, wrong-seat and third-six rolls are rejected by the engine', () => {
  const g = new LudoGame(makeConfig([true, false, true, false], defaultRules()));
  assert.throws(() => g.applyRoll({ seat: 0, value: 6 }), /issued/);
  const d = new DiceService();
  assert.ok(isIssuedRoll(d.roll(0, 'a')));
  assert.throws(() => g.applyRoll(d.roll(2, 'b')), /different seat/);
});

test('the rule: after two sixes the dice draw from 1-5, so a third six can never happen', () => {
  const g = new LudoGame(makeConfig([true, true, false, false], defaultRules()));
  const d = new DiceService();
  g.consecutiveSixes = 2;
  assert.ok(g.mustRestrictRoll());
  for (let i = 0; i < 1000; i++) { const r = d.roll(0, 'a', g.mustRestrictRoll()); assert.ok(r.value <= 5); }
  const six = (() => { let r; do { r = new DiceService().roll(0, 'z'); } while (r.value !== 6); return r; })();
  assert.throws(() => g.applyRoll(six), /third consecutive six/);
  g.consecutiveSixes = 1; assert.ok(!g.mustRestrictRoll());
});

test('the roll value is final the moment it is issued', () => {
  const r = new DiceService().roll(1, 'q');
  assert.ok(Object.isFrozen(r) && r.value >= 1 && r.value <= 6);
});
