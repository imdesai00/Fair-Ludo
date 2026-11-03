import test from 'node:test';
import assert from 'node:assert/strict';
import { stackLayout, BASE_RADIUS } from '../src/ui/stack.js';

test('every stacked token stays inside its square and tokens do not overlap each other', () => {
  for (let n = 1; n <= 16; n++) {
    const { scale, offsets } = stackLayout(n), r = BASE_RADIUS * scale;
    assert.equal(offsets.length, n);
    for (const [dx, dy] of offsets) assert.ok(Math.abs(dx) + r <= 0.5 + 1e-9 && Math.abs(dy) + r <= 0.5 + 1e-9, `n=${n}`);
    for (let i = 0; i < n; i++) for (let j = i + 1; j < n; j++) assert.ok(Math.hypot(offsets[i][0] - offsets[j][0], offsets[i][1] - offsets[j][1]) >= r * 1.5, `n=${n} overlap`);
  }
  assert.deepEqual(stackLayout(1), { scale: 1, offsets: [[0, 0]] });
});
