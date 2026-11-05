// Static background artwork, drawn as SVG from the current theme palette, so every picture follows the theme colours AND the
// light/dark mode (dark = night scenes, light = day scenes). Nothing is downloaded.
import { mulberry32 } from '../core/prng.js';

import { ART_KINDS } from '../core/bgkinds.js';
export { ART_KINDS };
export const ART_NAMES = { crowns: 'Classic', city: 'City', mountains: 'Mountains', forest: 'Forest', aurora: 'Aurora', ocean: 'Ocean', dunes: 'Dunes', orbs: 'Orbs', plain: 'Plain' };

const rgb = (h) => { const n = parseInt(h.slice(1), 16); return [n >> 16, (n >> 8) & 255, n & 255]; };
export const mix = (a, b, t) => { const x = rgb(a), y = rgb(b); return `#${x.map((v, i) => Math.round(v + (y[i] - v) * t).toString(16).padStart(2, '0')).join('')}`; };
const W = 1000, H = 1500;

function ridge(rng, y0, amp, rough, segs = 48) {              // midpoint displacement ridge line -> closed path
  let pts = [[0, y0 + (rng() - 0.5) * amp], [W, y0 + (rng() - 0.5) * amp]], d = amp;
  for (let r = 0; r < 6; r++) { const out = []; for (let i = 0; i < pts.length - 1; i++) { const [x1, y1] = pts[i], [x2, y2] = pts[i + 1]; out.push(pts[i], [(x1 + x2) / 2, (y1 + y2) / 2 + (rng() - 0.5) * d]); } out.push(pts[pts.length - 1]); pts = out; d *= rough; }
  void segs; return `M0 ${H} L${pts.map(([x, y]) => `${x.toFixed(1)} ${y.toFixed(1)}`).join(' L')} L${W} ${H}Z`;
}
const wave = (y, amp, len, phase) => { let d = `M0 ${H} L0 ${y}`; for (let x = 0; x <= W; x += 20) d += ` L${x} ${(y + Math.sin((x / len) * Math.PI * 2 + phase) * amp).toFixed(1)}`; return `${d} L${W} ${H}Z`; };

function stars(rng, n, maxY, op = 0.7) { let s = ''; for (let i = 0; i < n; i++) s += `<circle cx="${(rng() * W).toFixed(0)}" cy="${(rng() * maxY).toFixed(0)}" r="${(0.6 + rng() * 1.8).toFixed(1)}" fill="#fff" opacity="${(op * (0.3 + rng() * 0.7)).toFixed(2)}"/>`; return s; }
const glowDisc = (cx, cy, r, color) => `<circle cx="${cx}" cy="${cy}" r="${r * 3.2}" fill="url(#glow)" opacity=".55"/><circle cx="${cx}" cy="${cy}" r="${r}" fill="${color}"/>`;

/** @returns an SVG string (viewBox 1000x1500, scales with `slice`) */
export function artSvg(kind, p, mode, seed = 7) {
  const dark = mode === 'dark', rnd = mulberry32(seed + ART_KINDS.indexOf(kind) * 101), rng = () => rnd.float();
  const skyTop = dark ? mix(p.b, '#000000', 0.25) : mix(p.a, '#ffffff', 0.15), skyMid = dark ? mix(p.b, p.a, 0.55) : p.c, skyBot = dark ? mix(p.a, p.blob1, 0.3) : mix(p.c, p.blob2, 0.35);
  const orb = dark ? mix(p.accent, '#ffffff', 0.75) : mix(p.accent, '#ffffff', 0.55);
  const defs = `<defs><linearGradient id="sky" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="${skyTop}"/><stop offset=".55" stop-color="${skyMid}"/><stop offset="1" stop-color="${skyBot}"/></linearGradient>
    <radialGradient id="glow"><stop offset="0" stop-color="${orb}" stop-opacity=".9"/><stop offset="1" stop-color="${orb}" stop-opacity="0"/></radialGradient>
    <linearGradient id="rib" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="${p.blob1}" stop-opacity="0"/><stop offset=".3" stop-color="${p.blob1}"/><stop offset=".65" stop-color="${p.blob2}"/><stop offset="1" stop-color="${p.blob2}" stop-opacity="0"/></linearGradient>
    <filter id="blur40" x="-20%" y="-20%" width="140%" height="140%"><feGaussianBlur stdDeviation="38"/></filter><filter id="blur8"><feGaussianBlur stdDeviation="7"/></filter></defs>`;
  const sky = `<rect width="${W}" height="${H}" fill="url(#sky)"/>`;
  let body = '';
  const layerColor = (i, n) => { const t = 1 - i / (n - 1 || 1); return dark ? mix(mix(p.b, '#000000', 0.35), mix(p.blob1, p.b, 0.55), t) : mix(mix(p.blob1, '#24344f', 0.28), mix(p.blob1, '#ffffff', 0.72), t); };

  if (kind === 'plain') body = `<circle cx="180" cy="260" r="520" fill="${p.blob1}" opacity="${dark ? 0.35 : 0.4}" filter="url(#blur40)"/><circle cx="860" cy="1260" r="560" fill="${p.blob2}" opacity="${dark ? 0.3 : 0.4}" filter="url(#blur40)"/>`;
  if (kind === 'orbs') {
    body = `<circle cx="140" cy="200" r="460" fill="${p.blob1}" opacity=".3" filter="url(#blur40)"/><circle cx="900" cy="1300" r="520" fill="${p.blob2}" opacity=".28" filter="url(#blur40)"/>`;
    for (let i = 0; i < 18; i++) { const r = 30 + rng() * 120, c = [p.blob1, p.blob2, p.accent][i % 3]; body += `<circle cx="${(rng() * W).toFixed(0)}" cy="${(rng() * H).toFixed(0)}" r="${r.toFixed(0)}" fill="${c}" opacity="${(0.1 + rng() * 0.28).toFixed(2)}" filter="url(#blur8)"/>`; }
  }
  if (kind === 'crowns') {
    body = `<circle cx="500" cy="-120" r="760" fill="${p.blob1}" opacity="${dark ? 0.32 : 0.35}" filter="url(#blur40)"/><circle cx="900" cy="1500" r="560" fill="${p.accent}" opacity="${dark ? 0.16 : 0.2}" filter="url(#blur40)"/>`;
    const op = dark ? 0.07 : 0.1, ink = dark ? '#ffffff' : p.text;
    for (let y = 0; y < H; y += 250) for (let x = (y / 250) % 2 ? -60 : 60; x < W + 100; x += 250) {
      body += (x / 250 + y / 250) % 2 < 1 ? `<rect x="${x}" y="${y + 30}" width="70" height="70" rx="16" fill="${ink}" opacity="${op}" transform="rotate(${((x + y) % 5) * 7 - 14} ${x + 35} ${y + 65})"/>` : `<path d="M${x} ${y + 100} l12 -50 l28 30 l28 -30 l12 50z" fill="${ink}" opacity="${op}"/>`;
    }
  }
  if (kind === 'aurora') {
    if (dark) body += stars(rng, 90, 800);
    for (let i = 0; i < 4; i++) { const y = 300 + i * 190, a = 90 + rng() * 80; body += `<path d="M-50 ${y} C 220 ${y - a}, 420 ${y + a}, 620 ${y - a / 2} S 900 ${y + a}, 1050 ${y - 30} L1050 ${y + 130} C 850 ${y + 190}, 600 ${y + 40}, 400 ${y + 200} S 100 ${y + 40}, -50 ${y + 170}Z" fill="url(#rib)" opacity="${dark ? 0.5 - i * 0.07 : 0.55 - i * 0.08}" filter="url(#blur40)"/>`; }
    body += `<path d="${ridge(rng, 1330, 80, 0.5)}" fill="${dark ? mix(p.b, '#000', 0.6) : mix(p.a, p.blob1, 0.5)}"/>`;
  }
  if (kind === 'mountains') {
    if (dark) body += stars(rng, 70, 650);
    body += dark ? glowDisc(740, 300, 54, orb) : glowDisc(740, 300, 70, mix(p.accent, '#fff6c8', 0.6));
    for (let i = 0; i < 5; i++) body += `<path d="${ridge(rng, 650 + i * 150, 230 - i * 22, 0.55)}" fill="${layerColor(i, 5)}"/>` + (i < 4 ? `<rect y="${700 + i * 150}" width="${W}" height="140" fill="url(#sky)" opacity=".12"/>` : '');
  }
  if (kind === 'forest') {
    if (dark) body += stars(rng, 40, 500, 0.5);
    body += dark ? glowDisc(240, 260, 46, orb) : glowDisc(240, 260, 64, mix(p.accent, '#fff6c8', 0.6));
    for (let l = 0; l < 3; l++) {
      const base = 980 + l * 150, col = layerColor(l, 3), hh = 300 - l * 40;
      body += `<rect y="${base}" width="${W}" height="${H - base}" fill="${col}"/>`;
      for (let x = -30; x < W + 60; x += 52 + rng() * 34) { const h2 = hh * (0.7 + rng() * 0.6), w2 = h2 * 0.36; body += `<path d="M${x} ${base + 4} l${-w2} 0 l${w2 * 0.55} ${-h2 * 0.34} l${-w2 * 0.4} 0 l${w2 * 0.5} ${-h2 * 0.33} l${-w2 * 0.35} 0 l${w2 * 0.7} ${-h2 * 0.33}  l${w2 * 0.7} ${h2 * 0.33} l${-w2 * 0.35} 0 l${w2 * 0.5} ${h2 * 0.33} l${-w2 * 0.4} 0 l${w2 * 0.55} ${h2 * 0.34}Z" fill="${col}"/>`; }
      body += `<rect y="${base - 40}" width="${W}" height="120" fill="url(#sky)" opacity=".16"/>`;
    }
    if (dark) for (let i = 0; i < 26; i++) body += `<circle cx="${(rng() * W).toFixed(0)}" cy="${(850 + rng() * 550).toFixed(0)}" r="${(2 + rng() * 3).toFixed(1)}" fill="${p.accent}" opacity=".85" filter="url(#blur8)"/>`;
  }
  if (kind === 'city') {
    if (dark) body += stars(rng, 50, 520, 0.55);
    body += dark ? glowDisc(780, 280, 48, orb) : glowDisc(780, 280, 64, mix(p.accent, '#fff6c8', 0.6));
    for (let l = 0; l < 3; l++) {
      const base = 1250 + l * 40, col = layerColor(l, 3);
      for (let x = -20; x < W; ) { const bw = 50 + rng() * 80, bh = (300 - l * 70) + rng() * 330 - l * 40; body += `<rect x="${x.toFixed(0)}" y="${(base - bh).toFixed(0)}" width="${bw.toFixed(0)}" height="${bh + 300}" fill="${col}"/>`;
        if (dark && l > 0) for (let wy = base - bh + 22; wy < base - 20; wy += 34) for (let wx = x + 10; wx < x + bw - 12; wx += 20) if (rng() < 0.32) body += `<rect x="${wx.toFixed(0)}" y="${wy.toFixed(0)}" width="9" height="14" fill="${rng() < 0.7 ? p.accent : p.blob2}" opacity="${(0.4 + rng() * 0.5).toFixed(2)}"/>`;
        x += bw + 6; }
    }
    if (dark) body += `<rect y="1235" width="${W}" height="3" fill="${p.accent}" opacity=".55" filter="url(#blur8)"/>`;
  }
  if (kind === 'ocean') {
    if (dark) body += stars(rng, 60, 600, 0.5);
    body += dark ? glowDisc(500, 640, 70, orb) : glowDisc(500, 640, 90, mix(p.accent, '#fff6c8', 0.6));
    body += `<rect x="440" y="700" width="120" height="800" fill="${orb}" opacity=".12" filter="url(#blur8)"/>`;
    for (let i = 0; i < 6; i++) body += `<path d="${wave(780 + i * 105, 22 + i * 7, 260 - i * 20, i * 1.7)}" fill="${layerColor(i, 6)}" opacity="${0.55 + i * 0.08}"/>`;
  }
  if (kind === 'dunes') {
    if (dark) body += stars(rng, 80, 700);
    body += dark ? glowDisc(250, 420, 50, orb) : glowDisc(250, 420, 74, mix(p.accent, '#fff6c8', 0.6));
    for (let i = 0; i < 4; i++) { const y = 800 + i * 160; body += `<path d="M0 ${H} L0 ${y} C 250 ${y - 160}, 450 ${y + 60}, 700 ${y - 70} S 950 ${y - 40}, 1000 ${y - 100} L1000 ${H}Z" fill="${layerColor(i, 4)}"/>`; }
  }
  return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${W} ${H}" preserveAspectRatio="xMidYMid slice" width="100%" height="100%">${defs}${sky}${body}</svg>`;
}
