// Statistical audit: is the roll that enables a kill any more (or less) likely than chance?
// Plays full 4-player games (hard bots, all rules on) with the REAL dice service. Before every roll we ask, for each
// face v, "would v let the roller kill something?". If the dice are unbiased, P(roll in that set) = |set| / faces.
// We sum observed hits vs expected hits over every roll and require |z| < 4.5 (false-alarm rate ~ 7e-6).
import test from 'node:test';
import assert from 'node:assert/strict';
import { LudoGame, makeConfig, Phase } from '../src/core/rules.js';
import { DiceService } from '../src/core/dice.js';
import { mintRoll } from '../src/core/rolltoken.js';
import { createBot } from '../src/core/bots.js';

function killFaces(g, restricted) {
  const out = [];
  const faces = restricted ? 5 : 6;
  for (let v = 1; v <= faces; v++) {
    const c = LudoGame.restore(g.snapshot());
    c.applyRoll(mintRoll(c.currentSeat, v, restricted));
    if (c.phase === Phase.AwaitingMove && c.legalMoves.some((m) => m.captureCount > 0)) out.push(v);
  }
  return out;
}

test('rolls that enable a kill occur exactly as often as chance predicts', () => {
  const dice = new DiceService({});
  const GAMES = Number(process.env.RNG_GAMES || 400);
  let rolls = 0, opportunities = 0, hits = 0, expected = 0, variance = 0, killsAvail = 0;
  for (let gi = 0; gi < GAMES; gi++) {
    const g = new LudoGame(makeConfig([true, true, true, true]));
    const bots = [0, 1, 2, 3].map((s) => createBot(gi * 4 + s + 1));
    for (let step = 0; step < 20000 && g.phase !== Phase.GameOver; step++) {
      if (g.phase === Phase.AwaitingRoll) {
        const restricted = g.mustRestrictRoll(), faces = restricted ? 5 : 6;
        const set = killFaces(g, restricted);
        const roll = dice.roll(g.currentSeat, `p${g.currentSeat}`, restricted);
        rolls++;
        if (set.length) {
          opportunities++; killsAvail += set.length;
          expected += set.length / faces; variance += (set.length / faces) * (1 - set.length / faces);
          if (set.includes(roll.value)) hits++;
        }
        g.applyRoll(roll);
      } else g.applyMove(bots[g.currentSeat].chooseToken(g));
    }
  }
  const z = (hits - expected) / Math.sqrt(variance);
  console.log(`rolls=${rolls} rolls-with-a-possible-kill=${opportunities} hits=${hits} expected=${expected.toFixed(1)} z=${z.toFixed(2)}`);
  assert.ok(opportunities > 300, 'enough kill opportunities were simulated');
  assert.ok(Math.abs(z) < 4.5, `kill-enabling faces are biased (z=${z.toFixed(2)})`);
});
