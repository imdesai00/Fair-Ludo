// Three original themes. Colours only; the board/UI read from here so a theme switch is one call.
export const THEMES = [
  { name: 'Meadow', page: '#16351f', panel: '#1f4a2b', ink: '#10281a', text: '#f3f8ee', accent: '#ffd23f', board: '#ffffff', cell: '#ffffff', safe: '#dcdcdc', safeStar: '#8a8a8a', line: '#3b3b3b', seats: ['#22b3ee', '#e8272d', '#1fa84a', '#f6c515'], seatDark: ['#0f78a8', '#a3151a', '#12702f', '#b08800'] },
  { name: 'Candy', page: '#4a1b4f', panel: '#63296a', ink: '#2a0e2e', text: '#fff4fb', accent: '#ffe66d', board: '#fff7fb', cell: '#ffffff', safe: '#ead7e6', safeStar: '#9a7a97', line: '#5b2a63', seats: ['#7b6cff', '#ff4d6d', '#2ec4b6', '#ffb703'], seatDark: ['#4b3fc2', '#b81f3f', '#18867c', '#b57a00'] },
  { name: 'Midnight', page: '#0b1226', panel: '#16213f', ink: '#050912', text: '#e8eefc', accent: '#7cf2d0', board: '#1c2748', cell: '#2a3860', safe: '#3a4a7a', safeStar: '#9db0e8', line: '#0b1226', seats: ['#5aa9ff', '#ff5d73', '#4be3a0', '#ffc857'], seatDark: ['#2b6fc0', '#b32a40', '#1f9c68', '#b88a1c'] },
];
export const SEAT_NAMES = ['Blue', 'Red', 'Green', 'Yellow'];
export function applyTheme(i) {
  const t = THEMES[i] || THEMES[0], r = document.documentElement.style;
  r.setProperty('--page', t.page); r.setProperty('--panel', t.panel); r.setProperty('--ink', t.ink); r.setProperty('--text', t.text); r.setProperty('--accent', t.accent);
  for (let s = 0; s < 4; s++) { r.setProperty(`--s${s}`, t.seats[s]); r.setProperty(`--d${s}`, t.seatDark[s]); }
  const m = document.querySelector('meta[name=theme-color]'); if (m) m.setAttribute('content', t.page);
  return t;
}
