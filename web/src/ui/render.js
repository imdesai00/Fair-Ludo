// Canvas board renderer. Flat classic Ludo look (white cells, strong colours, outlined safe stars, coloured lanes, arrows at the
// lane mouths) with star-emblem coin tokens. Drawn at the device's full pixel density so it is crisp on a 344 PPI tablet.
import { rotate, ringCell, columnCell, baseCenter, baseSlot, startIndex, STAR_OFFSET, TRACK, SEATS, TOKENS } from '../core/board.js';
import { mix } from './art.js';

const N = 15;
export const BOARD_RADIUS = 20;
export const YARD_WHITE = 3.7;     // width of the white square inside a yard, in cells (the coloured band around it is 1.15 cells thick)
export const YARD_DISC = 0.5;      // radius of a coin spot, in cells      // css px, equals the canvas border-radius
// The board is mirrored left-right on screen so travel is CLOCKWISE (the engine's geometry is unchanged).
const px = (cell, x) => (N - 1 - x + 0.5) * cell;
const py = (cell, y) => (N - 1 - y + 0.5) * cell;
export const toScreen = (size, x, y) => ({ x: px(size / N, x), y: py(size / N, y) });
export const fromScreen = (size, sx, sy) => ({ x: N - 1 - (sx / (size / N) - 0.5), y: N - 1 - (sy / (size / N) - 0.5) });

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
export function paintStatic(size, pal, dpr, activeSeats) {
  const cv = document.createElement('canvas'); cv.width = cv.height = Math.round(size * dpr);
  const ctx = cv.getContext('2d'); ctx.scale(dpr, dpr);
  const c = size / N, off = '#b9bcc4';
  const col = (s) => (activeSeats[s] ? pal.soft[s] : off);       // softened board colours; the tokens keep the vivid ones
  ctx.fillStyle = pal.board; ctx.fillRect(0, 0, size, size);

  for (let s = 0; s < SEATS; s++) {                         // yards: a plain colour square with a white inner square (no wells, no pattern)
    const a = toScreen(size, ...Object.values(rotate(-0.5, -0.5, s))), b = toScreen(size, ...Object.values(rotate(5.5, 5.5, s)));
    const x0 = Math.min(a.x, b.x), y0 = Math.min(a.y, b.y);
    ctx.fillStyle = col(s); ctx.fillRect(x0, y0, c * 6, c * 6);
    const bc = toScreen(size, baseCenter(s).x, baseCenter(s).y);
    const half = c * YARD_WHITE / 2;
    ctx.fillStyle = '#ffffff'; ctx.fillRect(bc.x - half, bc.y - half, half * 2, half * 2);
    ctx.lineWidth = c * 0.05; ctx.strokeStyle = pal.line; ctx.strokeRect(bc.x - half, bc.y - half, half * 2, half * 2);
    for (let t = 0; t < TOKENS; t++) {                        // the four coin spots stay visible as coloured discs when a coin has left
      const sp = baseSlot(s, t), q = toScreen(size, sp.x, sp.y);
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
  ctx.lineWidth = c * 0.12; ctx.strokeStyle = pal.line; ctx.beginPath();            // outline that follows the rounded frame exactly
  if (ctx.roundRect) ctx.roundRect(c * 0.06, c * 0.06, size - c * 0.12, size - c * 0.12, BOARD_RADIUS - c * 0.06); else ctx.rect(c * 0.06, c * 0.06, size - c * 0.12, size - c * 0.12);
  ctx.stroke();
  return cv;
}

/** A glossy button-style coin: bevelled rim, light dish, star. No ground shadow. `glow` (0..1) adds a soft pulsing glow for movable coins. */
export function drawToken(ctx, x, y, r, color, dark, ink, lift = 0, scale = 1, glow = 0) {
  const R = r * scale, cy = y - lift;
  if (glow > 0) {
    const g0 = ctx.createRadialGradient(x, cy, R * 0.5, x, cy, R * 2.2);
    g0.addColorStop(0, `rgba(255,236,150,${0.8 * glow})`); g0.addColorStop(0.45, `rgba(255,214,90,${0.34 * glow})`); g0.addColorStop(1, 'rgba(255,214,90,0)');
    ctx.fillStyle = g0; ctx.beginPath(); ctx.arc(x, cy, R * 2.2, 0, 7); ctx.fill();
  }
  const light = mix(color, '#ffffff', 0.55), pale = mix(color, '#ffffff', 0.86);
  // outer bevelled rim
  const rim = ctx.createLinearGradient(x - R, cy - R, x + R, cy + R); rim.addColorStop(0, light); rim.addColorStop(0.5, color); rim.addColorStop(1, dark);
  ctx.beginPath(); ctx.arc(x, cy, R, 0, 7); ctx.fillStyle = rim; ctx.fill();
  ctx.lineWidth = Math.max(1, R * 0.07); ctx.strokeStyle = ink; ctx.stroke();
  // lower inner bevel (reverse light) gives the pressed-in look
  const bev = ctx.createLinearGradient(x - R, cy - R, x + R, cy + R); bev.addColorStop(0, dark); bev.addColorStop(1, light);
  ctx.beginPath(); ctx.arc(x, cy, R * 0.8, 0, 7); ctx.fillStyle = bev; ctx.fill();
  // light dish
  const dish = ctx.createRadialGradient(x - R * 0.2, cy - R * 0.25, R * 0.05, x, cy, R * 0.68); dish.addColorStop(0, '#ffffff'); dish.addColorStop(1, pale);
  ctx.beginPath(); ctx.arc(x, cy, R * 0.66, 0, 7); ctx.fillStyle = dish; ctx.fill();
  // star in the coin colour
  starPath(ctx, x, cy + R * 0.03, R * 0.46, 0.46); ctx.fillStyle = mix(color, dark, 0.15); ctx.fill();
  starPath(ctx, x - R * 0.02, cy - R * 0.01, R * 0.3, 0.46); ctx.fillStyle = 'rgba(255,255,255,.28)'; ctx.fill();
  // gloss on the rim
  ctx.beginPath(); ctx.arc(x, cy, R * 0.9, Math.PI * 1.08, Math.PI * 1.62); ctx.lineWidth = R * 0.09; ctx.lineCap = 'round'; ctx.strokeStyle = 'rgba(255,255,255,.65)'; ctx.stroke();
}
