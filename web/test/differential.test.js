// Replays scenarios exported by the C# engine (Assets/Tests/Logic/DifferentialExporter.cs) through the JS port and
// demands identical events and state at every step. Skipped when no reference file is present.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import zlib from 'node:zlib';
import { LudoGame, makeConfig } from '../src/core/rules.js';
import { mintRoll } from '../src/core/rolltoken.js';
import { scoreMove } from '../src/core/bots.js';
import { tokenPosition, ringCell, columnCell } from '../src/core/board.js';

const file = process.env.LUDO_DIFF_FILE || new URL('./fixtures/diff.json.gz', import.meta.url);
const exists = fs.existsSync(file);
const data = exists ? JSON.parse(String(file).endsWith('.gz') || file.pathname?.endsWith('.gz') ? zlib.gunzipSync(fs.readFileSync(file)) : fs.readFileSync(file, 'utf8')) : null;
const opts = { skip: exists ? false : 'no reference data (regenerate with the C# DifferentialExporter)' };

const evArr = (e) => [e.kind, e.seat, e.token, e.from, e.to, e.otherSeat, e.otherToken, e.value];
const state = (g) => ({ seat: g.currentSeat, phase: g.phase, lastRoll: g.lastRoll, sixes: g.consecutiveSixes, progress: g.progress.slice(), finish: g.finishOrder.slice(), legal: g.phase === 1 ? g.legalMoves.map((m) => m.token) : [] });

test('engine matches C# event for event across all rule combinations', opts, () => {
  let steps = 0;
  data.games.forEach((game, gi) => {
    const g = new LudoGame(makeConfig(game.activeSeats, game.rules));
    game.steps.forEach((s, si) => {
      const ev = s.in[0] === 'roll' ? g.applyRoll(mintRoll(g.currentSeat, s.in[1], g.mustRestrictRoll())) : g.applyMove(s.in[1]);
      assert.deepEqual(ev.map(evArr), s.events, `game ${gi} step ${si} events`);
      assert.deepEqual(state(g), s.state, `game ${gi} step ${si} state`);
      steps++;
    });
  });
  assert.ok(steps > 10000);
});

test('bot move scores match C# MoveEvaluator', opts, () => {
  let n = 0;
  for (const d of data.decisions) {
    const g = LudoGame.restore(d.snapshot);
    assert.ok(g, 'snapshot restores');
    for (const [token, hard, easy] of d.scores) {
      const m = g.legalMoves.find((x) => x.token === token);
      assert.ok(Math.abs(scoreMove(g, m, true) - hard) < 1e-3, `hard score token ${token}`);
      assert.ok(Math.abs(scoreMove(g, m, false) - easy) < 1e-3, `plain score token ${token}`);
      n++;
    }
  }
  assert.ok(n > 100);
});

test('board layout matches C#', opts, () => {
  for (const [s, t, p, x, y] of data.layout) {
    const pt = tokenPosition(s, t, p);
    assert.ok(Math.abs(pt.x - x) < 1e-3 && Math.abs(pt.y - y) < 1e-3, `seat ${s} token ${t} progress ${p}: ${pt.x},${pt.y} vs ${x},${y}`);
  }
  data.ring.forEach(([x, y], i) => { const c = ringCell(i); assert.ok(c.x === Math.round(x) && c.y === Math.round(y) || (Math.abs(c.x - x) < 1e-3 && Math.abs(c.y - y) < 1e-3), `ring ${i}`); });
  data.columns.forEach(([x, y], i) => { const c = columnCell(Math.floor(i / 5), i % 5); assert.ok(Math.abs(c.x - x) < 1e-3 && Math.abs(c.y - y) < 1e-3, `column ${i}`); });
});
