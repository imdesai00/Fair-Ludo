// Local persistence: ONE versioned JSON document in localStorage (private to the app; no network, no database server).
// Written with a checksum to a primary key and a backup key, so a torn or damaged write can never lose the whole save.
import { normalizeDiceRecord, newDiceRecord } from './dice.js';
import { emptyStats, normalizeStats } from './stats.js';
import { ART_KINDS, LIVE_KINDS } from './bgkinds.js';

export const KEY = 'ludo.save.v2';
export const BACKUP = 'ludo.save.v2.bak';
export const NAME_MAX = 12;
export const HISTORY_MAX = 30;
export const PROFILE_MAX = 12;
export const AVATAR_COUNT = 15;
export const THEME_COUNT = 6;
const IMG_MAX = 150000;     // chars of data URL kept per custom photo (the UI downsizes to 256x256 first)

export const cleanName = (s, fallback) => {
  const t = String(s == null ? '' : s).replace(/[\u0000-\u001f<>]/g, '').replace(/\s+/g, ' ').trim().slice(0, NAME_MAX);
  return t || fallback;
};

/** {t:'e', i} = built-in avatar, {t:'i', d} = a photo from the gallery. Anything else becomes a built-in avatar. */
export function cleanAvatar(a, fallbackIndex = 0) {
  if (a && a.t === 'i' && typeof a.d === 'string' && /^data:image\/(jpeg|png|webp);base64,[A-Za-z0-9+/=]+$/.test(a.d) && a.d.length <= IMG_MAX) return { t: 'i', d: a.d };
  const i = a && a.t === 'e' && Number.isInteger(a.i) && a.i >= 0 && a.i < AVATAR_COUNT ? a.i : fallbackIndex;
  return { t: 'e', i };
}

export const BOT_IDS = ['bot1', 'bot2', 'bot3'];
const DEFAULT_BOT_AVATARS = [2, 1, 13];

export const COIN_SHAPES = 5, DICE_THEMES = 6;
/** Per-player cosmetics: coin shape 0-4 (round, hex, shield, diamond, scallop) and dice theme 0-5. */
export function cleanStyle(s, fallback = { coin: 0, dice: 0 }) {
  const n = (v, max, d) => (Number.isInteger(v) && v >= 0 && v < max ? v : d);
  return { coin: n(s && s.coin, COIN_SHAPES, fallback.coin), dice: n(s && s.dice, DICE_THEMES, fallback.dice) };
}

export function cleanProfile(p, idx = 0) {
  if (!p || typeof p !== 'object') return null;
  const id = typeof p.id === 'string' && /^[a-z0-9]{3,16}$/.test(p.id) && !BOT_IDS.includes(p.id) ? p.id : null;
  if (!id) return null;
  return { id, name: cleanName(p.name, `Player ${idx + 1}`), avatar: cleanAvatar(p.avatar, idx % AVATAR_COUNT), style: cleanStyle(p.style) };
}

export const defaultGlass = () => ({ mode: 'frosted', blur: 18, transparency: 55, progressive: true });
/** bg.kind: 'theme' (the theme's own picture) or one of ART_KINDS; bg.rotate: a different picture on every menu screen; bg.game: 'live' wallpaper or 'static' picture during a match; bg.live: 'theme' or one of LIVE_KINDS. */
export const defaultBg = () => ({ kind: 'theme', rotate: false, game: 'live', live: 'theme' });
export const APPEARANCES = ['system', 'light', 'dark'];
export const GLASS_MODES = ['none', 'frosted', 'liquid'];

export const SOUND_EVENTS = ['click', 'roll', 'six', 'step', 'release', 'kill', 'killedLand', 'home', 'finish', 'win', 'noMove', 'restricted', 'turn'];
export const VARIANT_COUNT = 4;

export const defaultSettings = () => ({
  gameSound: true, gameVolume: 80, music: false, musicVolume: 40, variants: {},        // variants[event] = 0..3 (built-in sound style)
  theme: 0, appearance: 'system', glass: defaultGlass(), bg: defaultBg(),
});

export function defaultSave() {
  return {
    version: 2,
    settings: defaultSettings(),
    profiles: [],
    bots: BOT_IDS.map((id, i) => ({ id, name: `Bot ${i + 1}`, avatar: { t: 'e', i: DEFAULT_BOT_AVATARS[i] }, style: { coin: 0, dice: 0 } })),
    stats: Object.fromEntries(BOT_IDS.map((id) => [id, emptyStats()])),
    dice: Object.fromEntries(BOT_IDS.map((id) => [id, newDiceRecord()])),
    matchups: {},
    setup: [{ kind: 'human', profileId: null }, { kind: 'bot', profileId: null }, { kind: 'bot', profileId: null }, { kind: 'bot', profileId: null }],
    history: [],
    match: null,
  };
}

const clampInt = (v, lo, hi, d) => (Number.isFinite(v) ? Math.min(hi, Math.max(lo, Math.round(v))) : d);

export function normalizeSave(raw) {
  const d = defaultSave();
  if (!raw || typeof raw !== 'object' || raw.version !== 2) return d;
  const s = raw.settings || {}, g = s.glass || {}, dg = defaultGlass();
  d.settings = {
    gameSound: s.gameSound !== false, gameVolume: clampInt(s.gameVolume, 0, 100, 80), music: s.music === true, musicVolume: clampInt(s.musicVolume, 0, 100, 40),
    variants: Object.fromEntries(SOUND_EVENTS.map((e) => [e, Number.isInteger(s.variants && s.variants[e]) && s.variants[e] >= 0 && s.variants[e] < VARIANT_COUNT ? s.variants[e] : 0])),
    theme: Number.isInteger(s.theme) && s.theme >= 0 && s.theme < THEME_COUNT ? s.theme : 0,
    appearance: APPEARANCES.includes(s.appearance) ? s.appearance : 'system',
    glass: { mode: GLASS_MODES.includes(g.mode) ? g.mode : dg.mode, blur: clampInt(g.blur, 4, 40, dg.blur), transparency: dg.transparency,
      progressive: true },
    bg: { kind: s.bg && (s.bg.kind === 'theme' || ART_KINDS.includes(s.bg.kind)) ? s.bg.kind : 'theme', rotate: !!(s.bg && s.bg.rotate), game: s.bg && s.bg.game === 'static' ? 'static' : 'live', live: s.bg && (s.bg.live === 'theme' || LIVE_KINDS.includes(s.bg.live)) ? s.bg.live : 'theme' },
  };
  const seen = new Set();
  d.profiles = (Array.isArray(raw.profiles) ? raw.profiles : []).map(cleanProfile).filter((p) => p && !seen.has(p.id) && seen.add(p.id)).slice(0, PROFILE_MAX);
  d.bots = d.bots.map((b, i) => { const r = Array.isArray(raw.bots) ? raw.bots.find((x) => x && x.id === b.id) : null; return r ? { id: b.id, name: cleanName(r.name, b.name), avatar: cleanAvatar(r.avatar, DEFAULT_BOT_AVATARS[i]), style: cleanStyle(r.style) } : b; });
  const ids = new Set([...d.profiles.map((p) => p.id), ...BOT_IDS]);
  d.stats = {}; d.dice = {};
  for (const id of ids) { d.stats[id] = normalizeStats(raw.stats && raw.stats[id]); d.dice[id] = normalizeDiceRecord(raw.dice && raw.dice[id]); }
  d.matchups = {};
  if (raw.matchups && typeof raw.matchups === 'object') for (const [k, v] of Object.entries(raw.matchups)) {
    const [a, b] = k.split('>'); if (ids.has(a) && ids.has(b) && Number.isFinite(v) && v > 0) d.matchups[k] = Math.floor(v);
  }
  d.setup = d.setup.map((def, i) => {
    const r = Array.isArray(raw.setup) ? raw.setup[i] : null;
    if (!r) return def;
    return { kind: r.kind === 'human' ? 'human' : 'bot', profileId: d.profiles.some((p) => p.id === r.profileId) ? r.profileId : null };
  });
  d.history = (Array.isArray(raw.history) ? raw.history : []).filter((h) => h && Array.isArray(h.ranking)).slice(0, HISTORY_MAX).map((h) => ({
    at: Number.isFinite(h.at) ? h.at : 0,
    ranking: h.ranking.slice(0, 4).map((r) => ({ id: typeof r.id === 'string' ? r.id.slice(0, 16) : '', name: cleanName(r && r.name, '?'), bot: !!(r && r.bot), seat: clampInt(r && r.seat, 1, 4, 1), captures: clampInt(r && r.captures, 0, 999, 0) })),
  }));
  d.match = raw.match && typeof raw.match === 'object' ? raw.match : null;      // validated by LudoGame.restore at resume time
  return d;
}

// ---------------------------------------------------------------- integrity: a small checksum over the JSON text
export function checksum(text) {
  let h = 0x811c9dc5;
  for (let i = 0; i < text.length; i++) { h ^= text.charCodeAt(i); h = Math.imul(h, 0x01000193) >>> 0; }
  return h.toString(16).padStart(8, '0');
}

const wrap = (text) => `${checksum(text)}|${text}`;
function unwrap(raw) {
  if (typeof raw !== 'string') return null;
  const i = raw.indexOf('|');
  if (i !== 8) return null;
  const text = raw.slice(9);
  return checksum(text) === raw.slice(0, 8) ? text : null;
}

export function load(storage) {
  for (const k of [KEY, BACKUP]) {
    try { const text = unwrap(storage.getItem(k)); if (text) { const p = JSON.parse(text); if (p && p.version === 2) return normalizeSave(p); } } catch { /* try the backup */ }
  }
  return defaultSave();
}

export function save(storage, data) {
  try {
    const text = wrap(JSON.stringify(data));
    const prev = storage.getItem(KEY);
    if (prev && unwrap(prev)) storage.setItem(BACKUP, prev);      // only a VALID previous save becomes the backup
    storage.setItem(KEY, text);
    return true;
  } catch { return false; }       // quota / private mode: the game keeps working, it just cannot resume
}

let counter = 0;
/** Local id for a new profile (not security sensitive, and never used for dice). */
export const newProfileId = () => (Date.now().toString(36) + (counter++).toString(36)).slice(-14).padStart(4, 'p');

export const allPlayers = (d) => [...d.profiles.map((p) => ({ ...p, bot: false })), ...d.bots.map((b) => ({ ...b, bot: true }))];
export const playerById = (d, id) => allPlayers(d).find((p) => p.id === id) || null;
export { emptyStats };
