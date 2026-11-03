import test from 'node:test';
import assert from 'node:assert/strict';
import { tokenPosition, baseCenter, ringCell } from '../src/core/board.js';
import { toScreen, fromScreen } from '../src/ui/render.js';

const S = 1500, C = S / 2;
const scr = (p) => toScreen(S, p.x, p.y);

test('tokens travel CLOCKWISE on screen, monotonically, for every seat', () => {
  for (let seat = 0; seat < 4; seat++) {
    let prev = null, total = 0;
    for (let p = 0; p <= 50; p++) {
      const q = scr(tokenPosition(seat, 0, p)), a = Math.atan2(q.y - C, q.x - C);   // y grows downward, so increasing angle = clockwise
      if (prev !== null) { let d = a - prev; while (d < -Math.PI) d += 2 * Math.PI; while (d > Math.PI) d -= 2 * Math.PI; assert.ok(d > 0, `seat ${seat} step ${p} goes anticlockwise`); total += d; }
      prev = a;
    }
    assert.ok(total > 2 * Math.PI * 0.9 && total < 2 * Math.PI * 1.02, `seat ${seat} goes about once round (${(total / Math.PI / 2).toFixed(2)})`);
  }
});

test('yards: seat0 bottom-right (blue), 1 bottom-left (red), 2 top-left (green), 3 top-right (yellow)', () => {
  const quad = (s) => { const q = scr(baseCenter(s)); return [q.x < C ? 'L' : 'R', q.y < C ? 'T' : 'B'].join(''); };
  assert.deepEqual([0, 1, 2, 3].map(quad), ['RB', 'LB', 'LT', 'RT']);
});

test('screen <-> board mapping round trips', () => {
  for (const [x, y] of [[0, 0], [7, 7], [14, 3], [5.5, 12]]) { const q = toScreen(S, x, y), b = fromScreen(S, q.x, q.y); assert.ok(Math.abs(b.x - x) < 1e-9 && Math.abs(b.y - y) < 1e-9); }
  const c = ringCell(0); assert.ok(c);
});
