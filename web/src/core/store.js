// Local persistence: ONE versioned JSON document in localStorage (inside the app's private WebView storage, no network,
// no database server). Written to a primary key and a backup key so a torn write can never lose the whole save.
import { defaultRules, normalizeRules } from './rules.js';
import { newDiceStatsData, normalizeDiceStats } from './dice.js';

export const KEY = 'fairludo.save.v1';
export const BACKUP = 'fairludo.save.v1.bak';
export const THEMES = ['Meadow', 'Candy', 'Midnight'];
export const NAME_MAX = 12;
export const HISTORY_MAX = 30;

export const cleanName = (s, fallback) => {
  const t = String(s == null ? '' : s).replace(/[\u0000-\u001f<>]/g, '').replace(/\s+/g, ' ').trim().slice(0, NAME_MAX);
  return t || fallback;
};

export function defaultSave() {
  return {
    version: 1,
    settings: { sound: true, haptics: true, theme: 0, rules: defaultRules(), botSpeed: 1, reduceMotion: false },
    names: ['Player 1', 'Player 2', 'Player 3', 'Player 4'],
    stats: { gamesPlayed: 0, gamesWon: 0, captures: 0, timesCaptured: 0, tokensHome: 0, sixes: 0, wins: [0, 0, 0, 0] },
    dice: newDiceStatsData(),
    history: [],
    match: null,
  };
}

const int = (v, d = 0) => (Number.isFinite(v) && v >= 0 ? Math.floor(v) : d);

export function normalizeSave(raw) {
  const d = defaultSave();
  if (!raw || typeof raw !== 'object' || raw.version !== 1) return d;
  const s = raw.settings || {};
  d.settings = {
    sound: s.sound !== false, haptics: s.haptics !== false,
    theme: Number.isInteger(s.theme) && s.theme >= 0 && s.theme < THEMES.length ? s.theme : 0,
    rules: normalizeRules(s.rules), botSpeed: [0, 1, 2].includes(s.botSpeed) ? s.botSpeed : 1, reduceMotion: s.reduceMotion === true,
  };
  d.names = d.names.map((n, i) => cleanName(raw.names && raw.names[i], n));
  const st = raw.stats || {};
  d.stats = { gamesPlayed: int(st.gamesPlayed), gamesWon: int(st.gamesWon), captures: int(st.captures), timesCaptured: int(st.timesCaptured), tokensHome: int(st.tokensHome), sixes: int(st.sixes), wins: [0, 1, 2, 3].map((i) => int(st.wins && st.wins[i])) };
  d.dice = normalizeDiceStats(raw.dice);
  d.history = Array.isArray(raw.history) ? raw.history.filter((h) => h && Array.isArray(h.ranking)).slice(0, HISTORY_MAX).map((h) => ({
    at: Number.isFinite(h.at) ? h.at : 0, mode: h.mode === 'bots' ? 'bots' : 'pass', ranking: h.ranking.slice(0, 4).map((r) => ({ name: cleanName(r && r.name, '?'), seat: int(r && r.seat), bot: !!(r && r.bot) })),
  })) : [];
  d.match = raw.match && typeof raw.match === 'object' ? raw.match : null;   // validated by LudoGame.restore at resume time
  return d;
}

export function load(storage) {
  for (const k of [KEY, BACKUP]) {
    try { const t = storage.getItem(k); if (t) { const p = JSON.parse(t); if (p && p.version === 1) return normalizeSave(p); } } catch { /* try the backup */ }
  }
  return defaultSave();
}

export function save(storage, data) {
  try {
    const text = JSON.stringify(data);
    const prev = storage.getItem(KEY);
    if (prev) storage.setItem(BACKUP, prev);
    storage.setItem(KEY, text);
    return true;
  } catch { return false; }       // quota / private mode: the game keeps working, it just cannot resume
}
