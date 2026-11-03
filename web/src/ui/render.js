// Canvas board renderer: a toon-shaded top-down board drawn from the same geometry the rules engine uses.
import { rotate, ringCell, columnCell, homeSpot, baseSlot, baseCenter, startIndex, isSafeIndex, TRACK, SEATS, TOKENS } from '../core/board.js';

const N = 15;
// The board is mirrored left-right on screen so travel is CLOCKWISE (the engine's geometry is unchanged):
// seat 0 = bottom-right, 1 = bottom-left, 2 = top-left, 3 = top-right.
const px = (cell, x) => (N - 1 - x + 0.5) * cell;
const py = (cell, y) => (N - 1 - y + 0.5) * cell;
export const toScreen = (size, x, y) => ({ x: px(size / N, x), y: py(size / N, y) });
export const fromScreen = (size, sx, sy) => ({ x: N - 1 - (sx / (size / N) - 0.5), y: N - 1 - (sy / (size / N) - 0.5) });

function rr(ctx, x, y, w, h, r) { ctx.beginPath(); ctx.roundRect ? ctx.roundRect(x, y, w, h, r) : ctx.rect(x, y, w, h); }

function star(ctx, cx, cy, r, color) {
  ctx.beginPath();
  for (let i = 0; i < 10; i++) { const a = -Math.PI / 2 + (i * Math.PI) / 5, rad = i % 2 ? r * 0.42 : r; ctx.lineTo(cx + Math.cos(a) * rad, cy + Math.sin(a) * rad); }
  ctx.closePath(); ctx.fillStyle = color; ctx.fill();
}

function arrow(ctx, x, y, dx, dy, size, color) {
  const l = Math.hypot(dx, dy) || 1; dx /= l; dy /= l;
  const nx = -dy, ny = dx;
  ctx.beginPath();
  ctx.moveTo(x + dx * size, y + dy * size);
  ctx.lineTo(x - dx * size * 0.2 + nx * size * 0.75, y - dy * size * 0.2 + ny * size * 0.75);
  ctx.lineTo(x - dx * size * 0.2 + nx * size * 0.3, y - dy * size * 0.2 + ny * size * 0.3);
  ctx.lineTo(x - dx * size * 0.9 + nx * size * 0.3, y - dy * size * 0.9 + ny * size * 0.3);
  ctx.lineTo(x - dx * size * 0.9 - nx * size * 0.3, y - dy * size * 0.9 - ny * size * 0.3);
  ctx.lineTo(x - dx * size * 0.2 - nx * size * 0.3, y - dy * size * 0.2 - ny * size * 0.3);
  ctx.lineTo(x - dx * size * 0.2 - nx * size * 0.75, y - dy * size * 0.2 - ny * size * 0.75);
  ctx.closePath(); ctx.fillStyle = color; ctx.fill();
}

/** Paints everything that never moves into a canvas, once per size/theme. Flat "classic Ludo" look. */
export function paintStatic(size, theme, dpr, activeSeats) {
  const cv = document.createElement('canvas'); cv.width = cv.height = Math.round(size * dpr);
  const ctx = cv.getContext('2d'); ctx.scale(dpr, dpr);
  const c = size / N, off = '#b9b9b9';
  const col = (s) => (activeSeats[s] ? theme.seats[s] : off);
  ctx.fillStyle = theme.board; ctx.fillRect(0, 0, size, size);

  // corner yards: a coloured square, a white inner square, four solid discs
  for (let s = 0; s < SEATS; s++) {
    const a = toScreen(size, ...Object.values(rotate(-0.5, -0.5, s))), b = toScreen(size, ...Object.values(rotate(5.5, 5.5, s)));
    const x0 = Math.min(a.x, b.x), y0 = Math.min(a.y, b.y);
    ctx.fillStyle = col(s); ctx.fillRect(x0, y0, c * 6, c * 6);
    const bc = toScreen(size, baseCenter(s).x, baseCenter(s).y);
    ctx.fillStyle = theme.board; ctx.fillRect(bc.x - c * 2.1, bc.y - c * 2.1, c * 4.2, c * 4.2);
    ctx.lineWidth = c * 0.05; ctx.strokeStyle = theme.line; ctx.strokeRect(bc.x - c * 2.1, bc.y - c * 2.1, c * 4.2, c * 4.2);
    for (let t = 0; t < TOKENS; t++) { const p = baseSlot(s, t), q = toScreen(size, p.x, p.y); ctx.beginPath(); ctx.arc(q.x, q.y, c * 0.62, 0, 7); ctx.fillStyle = col(s); ctx.fill(); ctx.lineWidth = c * 0.04; ctx.strokeStyle = theme.line; ctx.stroke(); }
  }

  const cell = (x, y, fill) => { const q = toScreen(size, x, y); ctx.fillStyle = fill; ctx.fillRect(q.x - c / 2, q.y - c / 2, c, c); ctx.lineWidth = c * 0.04; ctx.strokeStyle = theme.line; ctx.strokeRect(q.x - c / 2, q.y - c / 2, c, c); return q; };
  for (let i = 0; i < TRACK; i++) { const p = ringCell(i); cell(p.x, p.y, isSafeIndex(i) && i % 13 !== 0 ? theme.safe : theme.cell); }
  for (let s = 0; s < SEATS; s++) {
    for (let k = 0; k < 5; k++) { const p = columnCell(s, k); cell(p.x, p.y, col(s)); }
    const st = ringCell(startIndex(s)); cell(st.x, st.y, col(s));
  }
  for (let i = 0; i < TRACK; i++) {
    if (!isSafeIndex(i)) continue; const p = ringCell(i), q = toScreen(size, p.x, p.y), start = i % 13 === 0;
    star(ctx, q.x, q.y, c * 0.32, start ? '#ffffffd0' : theme.safeStar);
  }
  // arrows at the mouth of each home column
  for (let s = 0; s < SEATS; s++) {
    const a = rotate(0, 7, s), b = rotate(1, 7, s), qa = toScreen(size, a.x, a.y), qb = toScreen(size, b.x, b.y);
    arrow(ctx, qa.x + (qb.x - qa.x) * 0.15, qa.y + (qb.y - qa.y) * 0.15, qb.x - qa.x, qb.y - qa.y, c * 0.36, col(s));
  }
  // centre: four triangles meeting at the middle
  for (let s = 0; s < SEATS; s++) {
    const A = toScreen(size, ...Object.values(rotate(5.5, 5.5, s))), B = toScreen(size, ...Object.values(rotate(5.5, 8.5, s))), C = toScreen(size, 7, 7);
    ctx.beginPath(); ctx.moveTo(A.x, A.y); ctx.lineTo(B.x, B.y); ctx.lineTo(C.x, C.y); ctx.closePath();
    ctx.fillStyle = col(s); ctx.fill(); ctx.lineWidth = c * 0.04; ctx.strokeStyle = theme.line; ctx.stroke();
  }
  ctx.lineWidth = c * 0.08; ctx.strokeStyle = theme.line; ctx.strokeRect(0, 0, size, size);
  return cv;
}

export function drawToken(ctx, x, y, r, color, dark, ink, lift = 0, scale = 1) {
  const rr_ = r * scale;
  ctx.beginPath(); ctx.ellipse(x, y + rr_ * 0.55, rr_ * 0.9, rr_ * 0.42, 0, 0, 7); ctx.fillStyle = 'rgba(0,0,0,.28)'; ctx.fill();
  const cy = y - lift;
  const g = ctx.createRadialGradient(x - rr_ * 0.35, cy - rr_ * 0.4, rr_ * 0.1, x, cy, rr_);
  g.addColorStop(0, '#ffffffcc'); g.addColorStop(0.25, color); g.addColorStop(1, dark);
  ctx.beginPath(); ctx.arc(x, cy, rr_, 0, 7); ctx.fillStyle = g; ctx.fill();
  ctx.lineWidth = Math.max(1.5, rr_ * 0.16); ctx.strokeStyle = ink; ctx.stroke();
  ctx.beginPath(); ctx.arc(x, cy, rr_ * 0.42, 0, 7); ctx.fillStyle = 'rgba(255,255,255,.28)'; ctx.fill();
}
