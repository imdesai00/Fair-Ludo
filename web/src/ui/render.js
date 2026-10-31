// Canvas board renderer: a toon-shaded top-down board drawn from the same geometry the rules engine uses.
import { rotate, ringCell, columnCell, homeSpot, baseSlot, baseCenter, startIndex, isSafeIndex, TRACK, SEATS, TOKENS } from '../core/board.js';

const N = 15;
const px = (cell, x) => (x + 0.5) * cell;
const py = (cell, y) => (N - 1 - y + 0.5) * cell;
export const toScreen = (size, x, y) => ({ x: px(size / N, x), y: py(size / N, y) });
export const fromScreen = (size, sx, sy) => ({ x: sx / (size / N) - 0.5, y: N - 1 - (sy / (size / N) - 0.5) });

function rr(ctx, x, y, w, h, r) { ctx.beginPath(); ctx.roundRect ? ctx.roundRect(x, y, w, h, r) : ctx.rect(x, y, w, h); }

function star(ctx, cx, cy, r, color) {
  ctx.beginPath();
  for (let i = 0; i < 10; i++) { const a = -Math.PI / 2 + (i * Math.PI) / 5, rad = i % 2 ? r * 0.42 : r; ctx.lineTo(cx + Math.cos(a) * rad, cy + Math.sin(a) * rad); }
  ctx.closePath(); ctx.fillStyle = color; ctx.fill();
}

/** Paints everything that never moves into a canvas, once per size/theme. */
export function paintStatic(size, theme, dpr, activeSeats) {
  const cv = document.createElement('canvas'); cv.width = cv.height = Math.round(size * dpr);
  const ctx = cv.getContext('2d'); ctx.scale(dpr, dpr);
  const c = size / N;
  rr(ctx, 0, 0, size, size, c * 0.6); ctx.fillStyle = theme.board; ctx.fill();
  ctx.lineWidth = Math.max(2, c * 0.14); ctx.strokeStyle = theme.line; ctx.stroke();

  for (let s = 0; s < SEATS; s++) {
    const on = activeSeats[s], col = on ? theme.seats[s] : theme.line;
    const a = rotate(0, 0, s), b = rotate(5, 5, s);       // base quarter: cells 0..5 rotated
    const x0 = Math.min(px(c, a.x), px(c, b.x)) - c / 2, y0 = Math.min(py(c, a.y), py(c, b.y)) - c / 2;
    ctx.globalAlpha = on ? 1 : 0.35;
    rr(ctx, x0 + c * 0.1, y0 + c * 0.1, c * 5.8, c * 5.8, c * 0.7); ctx.fillStyle = col; ctx.fill();
    ctx.lineWidth = c * 0.1; ctx.strokeStyle = theme.line; ctx.stroke();
    const bc = baseCenter(s); rr(ctx, px(c, bc.x) - c * 2.1, py(c, bc.y) - c * 2.1, c * 4.2, c * 4.2, c * 0.9); ctx.fillStyle = theme.cell; ctx.fill();
    for (let t = 0; t < TOKENS; t++) { const p = baseSlot(s, t); ctx.beginPath(); ctx.arc(px(c, p.x), py(c, p.y), c * 0.52, 0, 7); ctx.fillStyle = on ? theme.seats[s] + '55' : theme.line + '33'; ctx.fill(); ctx.lineWidth = c * 0.06; ctx.strokeStyle = col; ctx.stroke(); }
    ctx.globalAlpha = 1;
  }

  const cell = (x, y, fill) => { rr(ctx, px(c, x) - c / 2 + c * 0.04, py(c, y) - c / 2 + c * 0.04, c * 0.92, c * 0.92, c * 0.16); ctx.fillStyle = fill; ctx.fill(); ctx.lineWidth = c * 0.05; ctx.strokeStyle = theme.line; ctx.stroke(); };
  for (let i = 0; i < TRACK; i++) { const p = ringCell(i); cell(p.x, p.y, theme.cell); }
  for (let s = 0; s < SEATS; s++) {
    for (let k = 0; k < 5; k++) { const p = columnCell(s, k); cell(p.x, p.y, activeSeats[s] ? theme.seats[s] : theme.cell); }
    const st = ringCell(startIndex(s)); cell(st.x, st.y, activeSeats[s] ? theme.seats[s] : theme.cell);
  }
  for (let i = 0; i < TRACK; i++) {
    if (!isSafeIndex(i)) continue; const p = ringCell(i);
    const own = i % 13 === 0 && activeSeats[i / 13];
    star(ctx, px(c, p.x), py(c, p.y), c * 0.34, own ? theme.cell : theme.seatDark[Math.floor(i / 13)]);
  }
  // centre: four triangles meeting at the middle
  for (let s = 0; s < SEATS; s++) {
    const A = rotate(5.5, 5.5, s), B = rotate(5.5, 8.5, s), C = rotate(7, 7, s);
    ctx.beginPath(); ctx.moveTo(px(c, A.x) - c / 2 + c / 2, py(c, A.y)); ctx.lineTo(px(c, B.x), py(c, B.y)); ctx.lineTo(px(c, C.x), py(c, C.y)); ctx.closePath();
    ctx.fillStyle = activeSeats[s] ? theme.seats[s] : theme.line; ctx.fill(); ctx.lineWidth = c * 0.06; ctx.strokeStyle = theme.line; ctx.stroke();
  }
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
