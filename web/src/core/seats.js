// Seat numbering (clockwise from the top-left corner) and the fixed stock colours.
// The rules engine numbers its seats 0..3 in travel order (0 = bottom-right); the game's Seat 1..4 maps onto those.
import { SEATS, TOKENS, HOME } from './board.js';

export const SEAT_INFO = [
  { engine: 2, no: 1, position: 'Top-left', short: 'TL', colour: 'Red' },
  { engine: 3, no: 2, position: 'Top-right', short: 'TR', colour: 'Green' },
  { engine: 0, no: 3, position: 'Bottom-right', short: 'BR', colour: 'Yellow' },
  { engine: 1, no: 4, position: 'Bottom-left', short: 'BL', colour: 'Blue' },
];
export const infoForEngine = (engineSeat) => SEAT_INFO.find((s) => s.engine === engineSeat);
export const engineSeatForNo = (no) => SEAT_INFO[no - 1].engine;

/** Route distance travelled by a player's four tokens, 0..100 (yard = 0%, home = 100% per token). Never a win probability. */
export function routePercent(game, engineSeat) {
  let sum = 0, home = 0;
  for (let t = 0; t < TOKENS; t++) { const p = game.getProgress(engineSeat, t); sum += p < 0 ? 0 : (p + 1) / (HOME + 1); if (p === HOME) home++; }
  if (home === TOKENS) return 100;                          // 100% only when all four coins are at the final home
  return Math.min(99, Math.floor((100 * sum) / TOKENS));
}
export { SEATS };
