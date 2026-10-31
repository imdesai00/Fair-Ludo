// Three original themes. Colours only; the board/UI read from here so a theme switch is one call.
export const THEMES = [
  { name: 'Meadow', page: '#16351f', panel: '#1f4a2b', ink: '#10281a', text: '#f3f8ee', accent: '#ffd23f', board: '#f6f1df', cell: '#fffdf4', line: '#2a4a32', seats: ['#e5484d', '#35b24a', '#f2b705', '#2f80ed'], seatDark: ['#a3262b', '#1f7a31', '#b78500', '#1c58ad'] },
  { name: 'Candy', page: '#4a1b4f', panel: '#63296a', ink: '#2a0e2e', text: '#fff4fb', accent: '#ffe66d', board: '#fff1f7', cell: '#ffffff', line: '#5b2a63', seats: ['#ff4d6d', '#2ec4b6', '#ffb703', '#7b6cff'], seatDark: ['#b81f3f', '#18867c', '#b57a00', '#4b3fc2'] },
  { name: 'Midnight', page: '#0b1226', panel: '#16213f', ink: '#050912', text: '#e8eefc', accent: '#7cf2d0', board: '#1c2748', cell: '#2a3860', line: '#0b1226', seats: ['#ff5d73', '#4be3a0', '#ffc857', '#5aa9ff'], seatDark: ['#b32a40', '#1f9c68', '#b88a1c', '#2b6fc0'] },
];
export const SEAT_NAMES = ['Red', 'Green', 'Yellow', 'Blue'];
export function applyTheme(i) {
  const t = THEMES[i] || THEMES[0], r = document.documentElement.style;
  r.setProperty('--page', t.page); r.setProperty('--panel', t.panel); r.setProperty('--ink', t.ink); r.setProperty('--text', t.text); r.setProperty('--accent', t.accent);
  for (let s = 0; s < 4; s++) { r.setProperty(`--s${s}`, t.seats[s]); r.setProperty(`--d${s}`, t.seatDark[s]); }
  const m = document.querySelector('meta[name=theme-color]'); if (m) m.setAttribute('content', t.page);
  return t;
}
