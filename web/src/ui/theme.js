// Six themes x light/dark, plus the glass layer (none / frosted / liquid) with adjustable blur, transparency, refraction and
// progressive blur. The board, tokens and dice never get glass; only UI surfaces do.
export const THEMES = [
  { name: 'Classic', swatch: ['#0c2f7a', '#ffcf3a'],
    dark: { a: '#0d3a9a', b: '#06194a', c: '#0a2a72', solid: '#13357f', text: '#ffffff', muted: '#b9c8f0', accent: '#ffcf3a', ink: '#2a1d00', blob1: '#2f6bff', blob2: '#ffcf3a' },
    light: { a: '#fbf3df', b: '#efe2c4', c: '#fff9ea', solid: '#fffaf0', text: '#12244a', muted: '#5b6b8e', accent: '#1b4fc4', ink: '#ffffff', blob1: '#ffd978', blob2: '#9bb8ff' } },
  { name: 'Gaming', swatch: ['#04122a', '#38d6ff'],
    dark: { a: '#0a3a78', b: '#030c1f', c: '#062657', solid: '#0b2347', text: '#eaf6ff', muted: '#8fb4d9', accent: '#38d6ff', ink: '#00202e', blob1: '#1d7bff', blob2: '#00e0ff' },
    light: { a: '#e6f2ff', b: '#cfe4ff', c: '#f3f9ff', solid: '#ffffff', text: '#0a2340', muted: '#4d6a8a', accent: '#0a7cff', ink: '#ffffff', blob1: '#8fc4ff', blob2: '#7fe9ff' } },
  { name: 'Winter', swatch: ['#b8d4f0', '#1c6fd1'],
    dark: { a: '#24476b', b: '#0d1f33', c: '#1b3a5a', solid: '#1c3a58', text: '#eef6ff', muted: '#a9c4de', accent: '#8ad0ff', ink: '#06233a', blob1: '#5fa8e8', blob2: '#c8ecff' },
    light: { a: '#dcebfb', b: '#b8d4f0', c: '#eef6ff', solid: '#ffffff', text: '#0f2a45', muted: '#52708f', accent: '#1c6fd1', ink: '#ffffff', blob1: '#ffffff', blob2: '#8ec5ff' } },
  { name: 'Nature', swatch: ['#0f3b22', '#3be07b'],
    dark: { a: '#14522e', b: '#04130b', c: '#0c3a20', solid: '#0f3a22', text: '#eafff1', muted: '#9fcfb0', accent: '#3be07b', ink: '#012012', blob1: '#1fae5a', blob2: '#b6ff6a' },
    light: { a: '#e8f6e8', b: '#cfe8cf', c: '#f3fbf3', solid: '#ffffff', text: '#0f2e1a', muted: '#4f7a5d', accent: '#1f8a47', ink: '#ffffff', blob1: '#a8e6a8', blob2: '#e8f58a' } },
  { name: 'Midnight', swatch: ['#0a0820', '#8b6bff'],
    dark: { a: '#2a1c78', b: '#07051a', c: '#1b1250', solid: '#1b1450', text: '#f0ecff', muted: '#a9a0d8', accent: '#8b6bff', ink: '#ffffff', blob1: '#6b3bff', blob2: '#c05bff' },
    light: { a: '#ece8ff', b: '#d8d0ff', c: '#f6f3ff', solid: '#ffffff', text: '#1c1445', muted: '#6a609c', accent: '#5a3ee0', ink: '#ffffff', blob1: '#c1b2ff', blob2: '#ffb8f0' } },
  { name: 'Aurora', swatch: ['#3a1a6e', '#ff7ad9'],
    dark: { a: '#4a2a9a', b: '#120a35', c: '#0f4a63', solid: '#2a1a62', text: '#fff2fd', muted: '#cdb4ee', accent: '#ff7ad9', ink: '#2a0a22', blob1: '#8a4dff', blob2: '#25d0c0' },
    light: { a: '#e8dcff', b: '#c9e6ff', c: '#ffe6f6', solid: '#ffffff', text: '#2a1450', muted: '#765c9e', accent: '#8a4dff', ink: '#ffffff', blob1: '#ffa6e6', blob2: '#7fe0d6' } },
];

/** Fixed stock board colours (never themed). Index = ENGINE seat: 0 Yellow, 1 Blue, 2 Red, 3 Green. */
export const SEAT_COLORS = ['#ffcc00', '#1769e0', '#e0201b', '#0f8f23'];
export const SEAT_DARK = ['#b88f00', '#0b3f96', '#8f0f0c', '#075a14'];
export const SEAT_NAMES = ['Yellow', 'Blue', 'Red', 'Green'];

const BOARD = { board: '#ffffff', line: '#2a2f3a', safeStar: '#111827' };

/** Lowers the saturation of a #rrggbb colour by `1 - k` (HSL). */
export function soften(hex, k) {
  const n = parseInt(hex.slice(1), 16); const r = (n >> 16) / 255, g = ((n >> 8) & 255) / 255, b = (n & 255) / 255;
  const mx = Math.max(r, g, b), mn = Math.min(r, g, b), l = (mx + mn) / 2, d = mx - mn;
  let h = 0, sat = 0;
  if (d) { sat = l > 0.5 ? d / (2 - mx - mn) : d / (mx + mn); h = mx === r ? (g - b) / d + (g < b ? 6 : 0) : mx === g ? (b - r) / d + 2 : (r - g) / d + 4; h /= 6; }
  sat *= k;
  const q = l < 0.5 ? l * (1 + sat) : l + sat - l * sat, p = 2 * l - q;
  const f = (t) => { t = (t + 1) % 1; return t < 1 / 6 ? p + (q - p) * 6 * t : t < 0.5 ? q : t < 2 / 3 ? p + (q - p) * (2 / 3 - t) * 6 : p; };
  const hx = (v) => Math.round(v * 255).toString(16).padStart(2, '0');
  return `#${hx(f(h + 1 / 3))}${hx(f(h))}${hx(f(h - 1 / 3))}`;
}
/** Board fills are 15% less saturated than the stock colours (yellow a touch less, so it does not turn khaki); tokens stay vivid. */
export const SEAT_SOFT = SEAT_COLORS.map((c, i) => soften(c, i === 0 ? 0.92 : 0.85));
export const boardPalette = () => ({ ...BOARD, seats: SEAT_COLORS, soft: SEAT_SOFT, seatDark: SEAT_DARK, accent: '#ffcf3a' });

export function resolveMode(appearance) {
  if (appearance === 'light' || appearance === 'dark') return appearance;
  return globalThis.matchMedia && globalThis.matchMedia('(prefers-color-scheme: light)').matches ? 'light' : 'dark';
}

const rgbOf = (hex) => { const n = parseInt(hex.slice(1), 16); return [n >> 16, (n >> 8) & 255, n & 255]; };

/** Applies theme + appearance + glass settings to the document. Returns the resolved palette. */
export function applyTheme(settings) {
  const t = THEMES[settings.theme] || THEMES[0], mode = resolveMode(settings.appearance), p = t[mode], g = settings.glass;
  const root = document.documentElement, st = root.style;
  const on = g.mode !== 'none';
  const maxAlpha = mode === 'dark' ? 0.34 : 0.82;
  const alpha = on ? Math.max(0.05, maxAlpha * (1 - g.transparency / 100) + 0.04) : 1;
  const surface = on ? (mode === 'dark' ? '255,255,255' : '255,255,255') : rgbOf(p.solid).join(',');
  const vars = {
    '--bg-a': p.a, '--bg-b': p.b, '--bg-c': p.c, '--text': p.text, '--muted': p.muted, '--accent': p.accent, '--ink': p.ink,
    '--blob1': p.blob1, '--blob2': p.blob2, '--surface': surface, '--g-alpha': alpha.toFixed(3), '--g-blur': `${on ? g.blur : 0}px`,
    '--g-refr': (g.refraction / 100).toFixed(2), '--line': mode === 'dark' ? 'rgba(255,255,255,.16)' : 'rgba(10,25,60,.14)',
    '--panel-solid': p.solid, '--shadow': mode === 'dark' ? 'rgba(0,0,0,.45)' : 'rgba(20,35,80,.22)',
    '--field': mode === 'dark' ? 'rgba(0,0,0,.28)' : 'rgba(10,25,60,.07)',
  };
  for (const [k, v] of Object.entries(vars)) st.setProperty(k, v);
  root.dataset.mode = mode;
  root.classList.remove('glass-none', 'glass-frosted', 'glass-liquid', 'prog');
  root.classList.add(`glass-${g.mode}`); if (on && g.progressive) root.classList.add('prog');
  const meta = document.querySelector('meta[name=theme-color]'); if (meta) meta.setAttribute('content', p.b);
  return p;
}
