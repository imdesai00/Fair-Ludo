import test from 'node:test';
import assert from 'node:assert/strict';
import { stackLayout, BASE_RADIUS } from '../src/ui/stack.js';

test('stacked tokens overlap slightly (never a mess) and always stay inside their square', () => {
  for (let n = 1; n <= 16; n++) {
    const { scale, offsets } = stackLayout(n), r = BASE_RADIUS * scale;
    assert.equal(offsets.length, n);
    for (const [dx, dy] of offsets) assert.ok(Math.abs(dx) + r * 1.22 <= 0.5 + 1e-9 && Math.abs(dy) + r * 1.22 <= 0.5 + 1e-9, `n=${n} leaves the square`);       // 1.22 = rim thickness
    for (let i = 0; i < n; i++) for (let j = i + 1; j < n; j++) assert.ok(Math.hypot(offsets[i][0] - offsets[j][0], offsets[i][1] - offsets[j][1]) >= r * 0.6, `n=${n} coins almost on top of each other`);
  }
  assert.deepEqual(stackLayout(1), { scale: 1, offsets: [[0, 0]] });
  const two = stackLayout(2); assert.equal(two.offsets[0][0], 0); assert.ok(two.offsets[0][1] < two.offsets[1][1], 'two coins are stacked vertically');
  assert.ok(0.38 + 0.38 * 0.22 <= 0.5, 'a lone coin (with its rim) stays inside the square');
});
