// Six themes x light/dark, plus the glass layer (none / frosted / liquid) with adjustable blur, transparency, refraction and
// progressive blur. The board, tokens and dice never get glass; only UI surfaces do.
export const THEMES = [
  { name: 'Sakura', swatch: ['#ffd6e4', '#e0457b'],
    dark: { a: '#5a1f3d', b: '#1d0a16', c: '#431630', solid: '#3a1329', text: '#fff0f6', muted: '#e6b3c8', accent: '#ff7aa8', ink: '#2e0517', blob1: '#ff5c93', blob2: '#ffc2d8' },
    light: { a: '#ffe4ee', b: '#ffc9dc', c: '#fff3f8', solid: '#fffafc', text: '#4a1230', muted: '#9a5a78', accent: '#d6336c', ink: '#ffffff', blob1: '#ffb3cd', blob2: '#ffe0ea' } },
  { name: 'Lagoon', swatch: ['#0b4f5c', '#2de2c8'],
    dark: { a: '#0e6a73', b: '#031d22', c: '#09474f', solid: '#08404a', text: '#e8fffb', muted: '#9fd6d0', accent: '#2de2c8', ink: '#012a26', blob1: '#12b5b0', blob2: '#7cf3ff' },
    light: { a: '#d8f7f2', b: '#aeeae1', c: '#effcfa', solid: '#ffffff', text: '#06353a', muted: '#4a8085', accent: '#0a9c8f', ink: '#ffffff', blob1: '#8ae8dc', blob2: '#bff6ff' } },
  { name: 'Ember', swatch: ['#3a0f08', '#ff8a2b'],
    dark: { a: '#7a2a0c', b: '#1f0803', c: '#5a1c08', solid: '#4a1706', text: '#fff1e6', muted: '#e8b99a', accent: '#ff8a2b', ink: '#2e1100', blob1: '#ff5a1f', blob2: '#ffc15c' },
    light: { a: '#ffe8d4', b: '#ffcfa6', c: '#fff4ea', solid: '#fffaf5', text: '#4a1d08', muted: '#9a6a4a', accent: '#d9560b', ink: '#ffffff', blob1: '#ffb98a', blob2: '#ffe1a6' } },
  { name: 'Cocoa', swatch: ['#3b2a22', '#e0b27a'],
    dark: { a: '#5a4033', b: '#17100c', c: '#45302a', solid: '#3d2b24', text: '#fbf1e6', muted: '#cbb09b', accent: '#e0b27a', ink: '#2a1a0c', blob1: '#a8744f', blob2: '#f0cf9c' },
    light: { a: '#f4e6d8', b: '#e6cfb6', c: '#fbf3ea', solid: '#fffaf4', text: '#3b2518', muted: '#8a6c58', accent: '#8a5530', ink: '#ffffff', blob1: '#e0bf9d', blob2: '#f6e2c6' } },
  { name: 'Graphite', swatch: ['#1c1f26', '#b6f23a'],
    dark: { a: '#2c313c', b: '#0b0d11', c: '#1f232b', solid: '#1a1d24', text: '#f1f4f8', muted: '#9aa3b2', accent: '#b6f23a', ink: '#12200a', blob1: '#4a5366', blob2: '#7d8aa3' },
    light: { a: '#eef0f4', b: '#dde1e8', c: '#f7f8fa', solid: '#ffffff', text: '#161a22', muted: '#667085', accent: '#4f8a00', ink: '#ffffff', blob1: '#cfd5df', blob2: '#e4e8ee' } },
  { name: 'Citrus', swatch: ['#fff2a8', '#7bc618'],
    dark: { a: '#4d5a10', b: '#141a03', c: '#38440b', solid: '#313c09', text: '#fbffe6', muted: '#c3d08a', accent: '#d8f23a', ink: '#1d2403', blob1: '#8fc21a', blob2: '#ffe14d' },
    light: { a: '#fff8c9', b: '#f1f09a', c: '#fffce6', solid: '#fffff5', text: '#2c3306', muted: '#7c8636', accent: '#5f9a0a', ink: '#ffffff', blob1: '#e8f06a', blob2: '#ffe98a' } },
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
    '--line': mode === 'dark' ? 'rgba(255,255,255,.16)' : 'rgba(10,25,60,.14)',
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
