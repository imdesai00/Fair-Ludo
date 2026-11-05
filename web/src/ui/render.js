// Canvas board renderer. Flat classic Ludo look (white cells, strong colours, outlined safe stars, coloured lanes, arrows at the
// lane mouths) with star-emblem coin tokens. Drawn at the device's full pixel density so it is crisp on a 344 PPI tablet.
import { rotate, ringCell, columnCell, baseCenter, baseSlot, startIndex, STAR_OFFSET, TRACK, SEATS, TOKENS } from '../core/board.js';
import { mix } from './art.js';

const N = 15;
export const BOARD_RADIUS = 20;
export const YARD_WHITE = 3.7;     // width of the white square inside a yard, in cells (the coloured band around it is 1.15 cells thick)
export const YARD_DISC = 0.5;      // radius of a coin spot, in cells      // css px, equals the canvas border-radius
// The board is mirrored left-right on screen so travel is CLOCKWISE (the engine's geometry is unchanged).
// The 15x15 grid is inset inside the outline so the outline never covers the edge squares: every square is exactly equal.
export function geom(size) { const pad = size * 0.0125; return { pad, c: (size - 2 * pad) / N }; }
export const toScreen = (size, x, y) => { const { pad, c } = geom(size); return { x: pad + (N - 1 - x + 0.5) * c, y: pad + (N - 1 - y + 0.5) * c }; };
export const fromScreen = (size, sx, sy) => { const { pad, c } = geom(size); return { x: N - 1 - ((sx - pad) / c - 0.5), y: N - 1 - ((sy - pad) / c - 0.5) }; };

// Where a coin sits (board coordinates). Yard coins are pulled a little toward the middle of their yard; coins at home are
// laid out symmetrically inside the home triangle (1 centred, 2 side by side, 3 and 4 mirrored). View layer only: the engine
// geometry in core/board.js (and its C# differential test) is untouched.
export const YARD_PULL = 0.16;
export function yardSlot(seat, token) {
  const a = baseSlot(seat, token), b = baseCenter(seat);
  return { x: a.x + (b.x - a.x) * YARD_PULL, y: a.y + (b.y - a.y) * YARD_PULL };
}
const HOME_LAYOUT = {
  1: [[0, 0]],
  2: [[0, -0.34], [0, 0.34]],
  3: [[-0.2, -0.44], [-0.2, 0.44], [0.24, 0]],
  4: [[-0.26, -0.5], [-0.26, 0.5], [0.2, -0.26], [0.2, 0.26]],
};
export const homeCentre = (seat) => rotate(6, 7, seat);
/** Position of the `index`-th (0-based) finished coin of `seat` when `count` coins are home. */
export function homeCell(seat, index, count) {
  const [lx, ly] = HOME_LAYOUT[Math.max(1, Math.min(4, count))][Math.min(index, count - 1)];
  return rotate(6 + lx, 7 + ly, seat);
}

function starPath(ctx, cx, cy, r, inner = 0.42) {
  ctx.beginPath();
  for (let i = 0; i < 10; i++) { const a = -Math.PI / 2 + (i * Math.PI) / 5, rad = i % 2 ? r * inner : r; ctx.lineTo(cx + Math.cos(a) * rad, cy + Math.sin(a) * rad); }
  ctx.closePath();
}

function arrow(ctx, x, y, dx, dy, size, color) {
  const l = Math.hypot(dx, dy) || 1; dx /= l; dy /= l;
  const nx = -dy, ny = dx, pt = (a, b) => [x + dx * size * a + nx * size * b, y + dy * size * a + ny * size * b];
  ctx.beginPath();
  [[1, 0], [0.1, 0.78], [0.1, 0.3], [-0.9, 0.3], [-0.9, -0.3], [0.1, -0.3], [0.1, -0.78]].forEach(([a, b], i) => { const [X, Y] = pt(a, b); i ? ctx.lineTo(X, Y) : ctx.moveTo(X, Y); });
  ctx.closePath(); ctx.fillStyle = color; ctx.fill();
}

/** Everything that never moves, painted once per size. */
export function paintStatic(size, pal, dpr, activeSeats, target) {
  const cv = target || document.createElement('canvas'); cv.width = cv.height = Math.round(size * dpr);
  const ctx = cv.getContext('2d'); ctx.scale(dpr, dpr);
  const { c } = geom(size), off = '#b9bcc4';
  const col = (s) => (activeSeats[s] ? pal.soft[s] : off);       // softened board colours; the tokens keep the vivid ones
  ctx.fillStyle = pal.board; ctx.fillRect(0, 0, size, size);

  for (let s = 0; s < SEATS; s++) {                         // yards: a plain colour square with a white inner square (no wells, no pattern)
    const a = toScreen(size, ...Object.values(rotate(-0.5, -0.5, s))), b = toScreen(size, ...Object.values(rotate(5.5, 5.5, s)));
    const x0 = Math.min(a.x, b.x), y0 = Math.min(a.y, b.y);
    ctx.fillStyle = col(s); ctx.fillRect(x0, y0, c * 6, c * 6);
    const bc = toScreen(size, baseCenter(s).x, baseCenter(s).y);
    const half = c * YARD_WHITE / 2;
    ctx.beginPath(); if (ctx.roundRect) ctx.roundRect(bc.x - half, bc.y - half, half * 2, half * 2, c * 0.5); else ctx.rect(bc.x - half, bc.y - half, half * 2, half * 2);
    ctx.fillStyle = '#ffffff'; ctx.fill(); ctx.lineWidth = c * 0.05; ctx.strokeStyle = pal.line; ctx.stroke();
    for (let t = 0; t < TOKENS; t++) {                        // the four coin spots stay visible as coloured discs when a coin has left
      const sp = yardSlot(s, t), q = toScreen(size, sp.x, sp.y);
      ctx.beginPath(); ctx.arc(q.x, q.y, c * YARD_DISC, 0, 7); ctx.fillStyle = col(s); ctx.fill();
    }
  }

  const cell = (x, y, fill) => { const q = toScreen(size, x, y); ctx.fillStyle = fill; ctx.fillRect(q.x - c / 2, q.y - c / 2, c, c); ctx.lineWidth = c * 0.035; ctx.strokeStyle = pal.line; ctx.strokeRect(q.x - c / 2, q.y - c / 2, c, c); };
  for (let i = 0; i < TRACK; i++) { const p = ringCell(i); cell(p.x, p.y, '#ffffff'); }
  for (let s = 0; s < SEATS; s++) {
    for (let k = 0; k < 5; k++) { const p = columnCell(s, k); cell(p.x, p.y, col(s)); }
    const st = ringCell(startIndex(s)); cell(st.x, st.y, col(s));
  }
  for (let i = 0; i < TRACK; i++) {                          // the only four visible stars; start squares are safe too but show no star
    if (i % 13 !== STAR_OFFSET) continue; const p = ringCell(i), q = toScreen(size, p.x, p.y);
    starPath(ctx, q.x, q.y, c * 0.34); ctx.fillStyle = '#ffffff'; ctx.fill(); ctx.lineWidth = c * 0.06; ctx.strokeStyle = pal.safeStar; ctx.stroke();
  }
  for (let s = 0; s < SEATS; s++) {                          // arrow at the mouth of each home lane
    const a = rotate(0, 7, s), b = rotate(1, 7, s), qa = toScreen(size, a.x, a.y), qb = toScreen(size, b.x, b.y);
    { const dx = qb.x - qa.x, dy = qb.y - qa.y, l = Math.hypot(dx, dy), sz = c * 0.3; arrow(ctx, qa.x - (dx / l) * sz * 0.05, qa.y - (dy / l) * sz * 0.05, dx, dy, sz, col(s)); }      // bounding box centred in its own square
  }
  for (let s = 0; s < SEATS; s++) {                          // centre: four triangles meeting at the middle
    const A = toScreen(size, ...Object.values(rotate(5.5, 5.5, s))), B = toScreen(size, ...Object.values(rotate(5.5, 8.5, s))), C = toScreen(size, 7, 7);
    ctx.beginPath(); ctx.moveTo(A.x, A.y); ctx.lineTo(B.x, B.y); ctx.lineTo(C.x, C.y); ctx.closePath();
    ctx.fillStyle = col(s); ctx.fill(); ctx.lineWidth = c * 0.035; ctx.strokeStyle = pal.line; ctx.stroke();
  }
  { const { pad } = geom(size); ctx.lineWidth = pad; ctx.strokeStyle = pal.line; ctx.beginPath();            // outline lives entirely in the padding
    if (ctx.roundRect) ctx.roundRect(pad / 2, pad / 2, size - pad, size - pad, BOARD_RADIUS - pad / 2); else ctx.rect(pad / 2, pad / 2, size - pad, size - pad);
    ctx.stroke(); }
  return cv;
}

// ---------------------------------------------------------------- coins (5 shapes, drawn once into a sprite and blitted)
export const COIN_NAMES = ['Round', 'Hex', 'Shield', 'Diamond', 'Scallop'];

function polyPath(ctx, pts, rr) {            // polygon with rounded corners
  const n = pts.length; ctx.beginPath();
  for (let i = 0; i < n; i++) {
    const p0 = pts[(i + n - 1) % n], p1 = pts[i], p2 = pts[(i + 1) % n];
    const m0 = [(p0[0] + p1[0]) / 2, (p0[1] + p1[1]) / 2];
    if (i === 0) ctx.moveTo(m0[0], m0[1]); else ctx.lineTo(m0[0], m0[1]);
    ctx.arcTo(p1[0], p1[1], (p1[0] + p2[0]) / 2, (p1[1] + p2[1]) / 2, rr);
  }
  ctx.closePath();
}
function shapePath(ctx, x, y, R, shape) {
  switch (shape) {
    case 1: polyPath(ctx, Array.from({ length: 6 }, (_, i) => [x + Math.cos(Math.PI / 6 + i * Math.PI / 3) * R * 1.06, y + Math.sin(Math.PI / 6 + i * Math.PI / 3) * R * 1.06]), R * 0.22); break;
    case 2: polyPath(ctx, [[x - R * 0.98, y - R * 0.9], [x + R * 0.98, y - R * 0.9], [x + R * 0.98, y + R * 0.1], [x, y + R * 1.12], [x - R * 0.98, y + R * 0.1]], R * 0.3); break;
    case 3: polyPath(ctx, [[x, y - R * 1.16], [x + R * 1.16, y], [x, y + R * 1.16], [x - R * 1.16, y]], R * 0.2); break;
    case 4: { ctx.beginPath(); const n = 10; for (let i = 0; i < n; i++) { const a0 = (i / n) * Math.PI * 2, a1 = ((i + 0.5) / n) * Math.PI * 2, a2 = ((i + 1) / n) * Math.PI * 2; if (i === 0) ctx.moveTo(x + Math.cos(a0) * R * 0.93, y + Math.sin(a0) * R * 0.93); ctx.quadraticCurveTo(x + Math.cos(a1) * R * 1.2, y + Math.sin(a1) * R * 1.2, x + Math.cos(a2) * R * 0.93, y + Math.sin(a2) * R * 0.93); } ctx.closePath(); break; }
    default: ctx.beginPath(); ctx.arc(x, y, R, 0, 7);
  }
}

function paintCoin(ctx, x, y, R, color, dark, ink, shape) {
  const light = mix(color, '#ffffff', 0.55), pale = mix(color, '#ffffff', 0.86);
  const rim = ctx.createLinearGradient(x - R, y - R, x + R, y + R); rim.addColorStop(0, light); rim.addColorStop(0.5, color); rim.addColorStop(1, dark);
  shapePath(ctx, x, y, R, shape); ctx.fillStyle = rim; ctx.fill();
  ctx.lineWidth = Math.max(1, R * 0.07); ctx.strokeStyle = ink; ctx.stroke();
  const bev = ctx.createLinearGradient(x - R, y - R, x + R, y + R); bev.addColorStop(0, dark); bev.addColorStop(1, light);
  shapePath(ctx, x, y, R * 0.8, shape); ctx.fillStyle = bev; ctx.fill();
  const dish = ctx.createRadialGradient(x - R * 0.2, y - R * 0.25, R * 0.05, x, y, R * 0.68); dish.addColorStop(0, '#ffffff'); dish.addColorStop(1, pale);
  shapePath(ctx, x, y, R * 0.66, shape); ctx.fillStyle = dish; ctx.fill();
  starPath(ctx, x, y + R * 0.03, R * 0.46, 0.46); ctx.fillStyle = mix(color, dark, 0.15); ctx.fill();
  starPath(ctx, x - R * 0.02, y - R * 0.01, R * 0.3, 0.46); ctx.fillStyle = 'rgba(255,255,255,.28)'; ctx.fill();
  ctx.beginPath(); ctx.arc(x, y, R * 0.9, Math.PI * 1.08, Math.PI * 1.62); ctx.lineWidth = R * 0.09; ctx.lineCap = 'round'; ctx.strokeStyle = 'rgba(255,255,255,.65)'; ctx.stroke();
}

const sprites = new Map(), glows = new Map();
const MARGIN = 1.32;
function coinSprite(color, dark, ink, shape, R, dpr) {
  const key = `${color}|${dark}|${shape}|${Math.round(R * dpr)}`;
  let sp = sprites.get(key);
  if (!sp) {
    const side = Math.ceil(2 * R * MARGIN * dpr), cv = document.createElement('canvas'); cv.width = cv.height = side;
    const g = cv.getContext('2d'); g.scale(dpr, dpr); paintCoin(g, side / dpr / 2, side / dpr / 2, R, color, dark, ink, shape);
    sp = { cv, w: side / dpr }; sprites.set(key, sp); if (sprites.size > 400) sprites.delete(sprites.keys().next().value);
  }
  return sp;
}
function glowSprite(R, dpr) {
  const key = Math.round(R * dpr); let sp = glows.get(key);
  if (!sp) {
    const side = Math.ceil(R * 4.6 * dpr), cv = document.createElement('canvas'); cv.width = cv.height = side;
    const g = cv.getContext('2d'); g.scale(dpr, dpr); const m = side / dpr / 2, g0 = g.createRadialGradient(m, m, R * 0.5, m, m, R * 2.2);
    g0.addColorStop(0, 'rgba(255,236,150,.8)'); g0.addColorStop(0.45, 'rgba(255,214,90,.34)'); g0.addColorStop(1, 'rgba(255,214,90,0)');
    g.fillStyle = g0; g.beginPath(); g.arc(m, m, R * 2.2, 0, 7); g.fill();
    sp = { cv, w: side / dpr }; glows.set(key, sp);
  }
  return sp;
}

/** A glossy button-style coin (round, hex, shield, diamond or scallop): bevelled rim, light dish, star. Cached as a sprite, so
 *  a frame costs one drawImage per coin. `glow` (0..1) adds a soft pulsing halo for movable coins. */
export function drawToken(ctx, x, y, r, color, dark, ink, lift = 0, scale = 1, glow = 0, shape = 0) {
  const dpr = ctx.getTransform().a || 1, cy = y - lift;
  if (glow > 0) { const gs = glowSprite(r, dpr), k = scale; ctx.globalAlpha = Math.min(1, glow); ctx.drawImage(gs.cv, x - gs.w * k / 2, cy - gs.w * k / 2, gs.w * k, gs.w * k); ctx.globalAlpha = 1; }
  const sq = scale > 1 ? Math.ceil(scale * 8) / 8 : 1;           // sprites for enlarged coins are rendered large (stay sharp), small ones are scaled down
  const sp = coinSprite(color, dark, ink, shape, r * sq, dpr), k = scale / sq;
  ctx.drawImage(sp.cv, x - sp.w * k / 2, cy - sp.w * k / 2, sp.w * k, sp.w * k);
}
/** Direct (uncached) coin, used for previews at arbitrary sizes. */
export function paintCoinAt(ctx, x, y, R, color, dark, ink, shape) { paintCoin(ctx, x, y, R, color, dark, ink, shape); }

/** Paint the board and every coin sprite once at the size the match screen will use, so the first match starts without a hitch. */
export function warmBoard(data) {
  try {
    const dpr = Math.min(3.5, globalThis.devicePixelRatio || 1), size = Math.round(Math.min(innerWidth - 24, innerHeight * 0.62, 1100));
    if (size < 100) return;
    const pal = boardPaletteLazy(); if (!pal) return;
    paintStatic(size, pal, dpr, [true, true, true, true]);
    const c = geom(size).c, g = document.createElement('canvas').getContext('2d'); g.scale(dpr, dpr);
    for (let s = 0; s < SEATS; s++) for (let shape = 0; shape < 5; shape++) { drawToken(g, 40, 40, c * 0.355, pal.seats[s], pal.seatDark[s], pal.line, 0, 1, 0, shape); drawToken(g, 40, 40, c * 0.355, pal.seats[s], pal.seatDark[s], pal.line, 0, 1.36, 0, shape); }
  } catch { /* warming is only an optimisation */ }
  void data;
}
let boardPaletteLazy = () => null;
export const setPaletteSource = (fn) => { boardPaletteLazy = fn; };
