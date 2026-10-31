// Board geometry as pure arithmetic (port of Ludo.Logic.Board).
// A token's position is its PROGRESS: -1 in base, 0..50 on the shared 52-square ring (0 = the owner's start square),
// 51..55 in the owner's private home column, 56 home. Seats are numbered clockwise; seat s starts at ring index 13*s.

export const SEATS = 4;
export const TOKENS = 4;
export const TRACK = 52;
export const SPACING = 13;
export const IN_BASE = -1;
export const LAST_RING = 50;
export const COLUMN_START = 51;
export const HOME = 56;
export const STAR_OFFSET = 8;

export const startIndex = (seat) => seat * SPACING;
export const isOnRing = (p) => p >= 0 && p <= LAST_RING;
export const isInHomeColumn = (p) => p >= COLUMN_START && p < HOME;
export const ringIndex = (seat, p) => (startIndex(seat) + p) % TRACK;
export const isSafeIndex = (i) => { const m = i % SPACING; return m === 0 || m === STAR_OFFSET; };
export const tokenSlot = (seat, token) => seat * TOKENS + token;

// ---- screen layout of the classic 15 x 15 cross board (port of BoardLayout).
// Cell (c, r) has its centre at (c, r); y grows upward; the board centre is (7, 7). Counter-clockwise travel.
const QUARTER = [[1, 6], [2, 6], [3, 6], [4, 6], [5, 6], [6, 5], [6, 4], [6, 3], [6, 2], [6, 1], [6, 0], [7, 0], [8, 0]];

export function rotate(x, y, quarterTurns) {
  const n = ((quarterTurns % 4) + 4) % 4;
  for (let i = 0; i < n; i++) { const nx = 14 - y, ny = x; x = nx; y = ny; }
  return { x, y };
}

function rotateVector(dx, dy, quarterTurns) {
  const n = ((quarterTurns % 4) + 4) % 4;
  for (let i = 0; i < n; i++) { const nx = -dy, ny = dx; dx = nx; dy = ny; }
  return { x: dx, y: dy };
}

export const COLUMN_LENGTH = 5;

const RING = Array.from({ length: TRACK }, (_, i) => {
  const q = Math.floor(i / SPACING), k = i % SPACING;
  return rotate(QUARTER[k][0], QUARTER[k][1], q);
});

export const ringCell = (index) => RING[index];
export const columnCell = (seat, k) => rotate(1 + k, 7, seat);
export const homeSpot = (seat) => rotate(6, 7, seat);
export const baseSlot = (seat, token) => rotate(1.5 + 2 * (token & 1), 1.5 + 2 * (token >> 1), seat);
export const baseCenter = (seat) => rotate(2.5, 2.5, seat);

export function tokenPosition(seat, token, progress) {
  if (progress === IN_BASE) return baseSlot(seat, token);
  if (isOnRing(progress)) return RING[ringIndex(seat, progress)];
  if (isInHomeColumn(progress)) return columnCell(seat, progress - COLUMN_START);
  const spot = homeSpot(seat);
  const off = rotateVector(0.22 * ((token & 1) * 2 - 1), 0.22 * ((token >> 1) * 2 - 1), seat);
  return { x: spot.x + off.x, y: spot.y + off.y };
}
