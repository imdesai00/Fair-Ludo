import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';

const root = new URL('../src/', import.meta.url).pathname;
const files = [];
(function walk(d) { for (const f of fs.readdirSync(d)) { const p = path.join(d, f); fs.statSync(p).isDirectory() ? walk(p) : p.endsWith('.js') && files.push(p); } })(root);
const strip = (s) => s.replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '');
const rel = (p) => path.relative(root, p);

test('Math.random is banned everywhere', () => {
  for (const f of files) assert.ok(!/Math\s*\.\s*random/.test(strip(fs.readFileSync(f, 'utf8'))), rel(f));
});
test('only dice.js uses crypto.getRandomValues and only dice.js mints rolls', () => {
  for (const f of files) {
    const s = strip(fs.readFileSync(f, 'utf8')), r = rel(f);
    if (r !== 'core/dice.js') assert.ok(!/getRandomValues|secureInt\(|AndroidBridge\.secureInt/.test(s), `${r} touches the dice RNG`);
    if (r !== 'core/dice.js' && r !== 'core/rolltoken.js') assert.ok(!/mintRoll/.test(s), `${r} mints rolls`);
  }
});
test('bots and the rules engine never import the dice service', () => {
  for (const r of ['core/bots.js', 'core/rules.js', 'core/board.js']) {
    assert.ok(!/from\s+['"]\.\/dice\.js['"]/.test(fs.readFileSync(path.join(root, r), 'utf8')), r);
  }
});
test('no network APIs in the app', () => {
  for (const f of files) assert.ok(!/\b(fetch|XMLHttpRequest|WebSocket|sendBeacon|EventSource)\b/.test(strip(fs.readFileSync(f, 'utf8'))), rel(f));
});
