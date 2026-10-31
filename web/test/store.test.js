import test from 'node:test';
import assert from 'node:assert/strict';
import { defaultSave, load, save, normalizeSave, KEY, BACKUP, cleanName } from '../src/core/store.js';

const mem = () => { const m = new Map(); return { getItem: (k) => (m.has(k) ? m.get(k) : null), setItem: (k, v) => m.set(k, v), removeItem: (k) => m.delete(k), m }; };

test('round trip', () => {
  const s = mem(), d = defaultSave(); d.names[0] = 'Asha'; d.stats.gamesWon = 3;
  assert.ok(save(s, d));
  const back = load(s);
  assert.equal(back.names[0], 'Asha'); assert.equal(back.stats.gamesWon, 3);
});
test('corrupt primary falls back to backup, total garbage to defaults', () => {
  const s = mem(); const d = defaultSave(); d.names[1] = 'Ravi';
  save(s, d); save(s, d);
  s.setItem(KEY, '{"version":1,"settings":');                 // torn write
  assert.equal(load(s).names[1], 'Ravi');
  s.setItem(BACKUP, 'not json'); assert.deepEqual(load(s), defaultSave());
});
test('hostile values are clamped', () => {
  const n = normalizeSave({ version: 1, settings: { theme: 99, rules: { safeSquares: 'yes' }, botSpeed: 7 }, names: ['<b>x</b>'.repeat(10), 5, null], stats: { gamesWon: -4, captures: 'x', wins: [1, -1] }, history: [{ ranking: 'no' }, null] });
  assert.equal(n.settings.theme, 0); assert.equal(n.settings.rules.safeSquares, true); assert.equal(n.settings.botSpeed, 1);
  assert.ok(n.names[0].length <= 12 && !/[<>]/.test(n.names[0]));
  assert.equal(n.stats.gamesWon, 0); assert.equal(n.stats.captures, 0); assert.deepEqual(n.stats.wins, [1, 0, 0, 0]);
  assert.deepEqual(n.history, []);
});
test('storage that throws never crashes the game', () => {
  const bad = { getItem() { throw new Error('denied'); }, setItem() { throw new Error('quota'); } };
  assert.deepEqual(load(bad), defaultSave()); assert.equal(save(bad, defaultSave()), false);
});
test('names', () => { assert.equal(cleanName('   ', 'P'), 'P'); assert.equal(cleanName('A  B', 'P'), 'A B'); });
