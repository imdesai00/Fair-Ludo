import test from 'node:test';
import assert from 'node:assert/strict';
import { pickNoRepeat } from '../src/core/shuffle.js';
import { mulberry32 } from '../src/core/prng.js';

test('custom sound pick: in range, uniform, never the same twice in a row', () => {
  const rng = mulberry32(7);
  assert.equal(pickNoRepeat(0, -1, rng), -1); assert.equal(pickNoRepeat(1, 0, rng), 0);
  for (const n of [2, 3, 8]) {
    let last = -1; const counts = new Array(n).fill(0);
    for (let i = 0; i < 20000; i++) { const k = pickNoRepeat(n, last, rng); assert.ok(k >= 0 && k < n); if (last >= 0) assert.notEqual(k, last); counts[k]++; last = k; }
    for (const c of counts) assert.ok(Math.abs(c / 20000 - 1 / n) < 0.03, `n=${n} ${counts}`);
  }
});
