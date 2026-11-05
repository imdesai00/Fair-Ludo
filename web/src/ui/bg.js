// Background manager: static artwork on menu screens, a live wallpaper (or the static one) during a match.
import { artSvg, ART_KINDS } from './art.js';
import { LiveWallpaper, LIVE_KINDS } from './live.js';
import { THEMES, resolveMode } from './theme.js';

export const THEME_ART = ['orbs', 'ocean', 'dunes', 'forest', 'city', 'mountains'];            // each theme's signature picture
export const THEME_LIVE = ['petals', 'waves', 'embers', 'fireflies', 'stars', 'orbs'];              // and its signature live wallpaper

let artEl = null, live = null, settings = null, inGame = false, rotation = 0, currentKind = 'plain';

export function initBackground(el, canvas, getSettings) {
  artEl = el; live = new LiveWallpaper(canvas); settings = getSettings;
}
const palette = () => { const s = settings(), mode = resolveMode(s.appearance); return { p: THEMES[s.theme][mode], mode, s }; };
export const staticKind = () => { const { s } = palette(); return s.bg.rotate ? ART_KINDS[rotation % ART_KINDS.length] : s.bg.kind === 'theme' ? THEME_ART[s.theme] : s.bg.kind; };
export const liveKind = () => { const { s } = palette(); return s.bg.live === 'theme' ? THEME_LIVE[s.theme] : s.bg.live; };

function paintStatic() { const { p, mode } = palette(); currentKind = staticKind(); artEl.innerHTML = artSvg(currentKind, p, mode); }

/** Called whenever a different screen is shown. Menus: static art (optionally a new one each time). Match: live or static. */
export function enterScreen(game) {
  if (!artEl) return;
  const { s, p, mode } = palette();
  if (!game) { if (s.bg.rotate && !inGame) rotation++; inGame = false; document.body.classList.remove('live-game'); live.stop(); paintStatic(); return; }
  inGame = true; paintStatic();
  document.body.classList.toggle('live-game', s.bg.game === 'live');          // no backdrop blur over a moving wallpaper (it costs a lot of heat)
  if (s.bg.game === 'live') live.start(liveKind(), p, mode); else live.stop();
}
/** Theme, light/dark or background settings changed: repaint what is showing. */
export function refresh() {
  if (!artEl) return;
  const { p, mode, s } = palette(); paintStatic();
  if (inGame && s.bg.game === 'live') live.start(liveKind(), p, mode); else live.stop();
}
/** Settings screen: show a live wallpaper right away so it can be judged. */
export function previewLive(kind) { const { p, mode } = palette(); live.start(kind, p, mode); }
export const stopLive = () => live && live.stop();
export const debug = () => ({ kind: currentKind, live: live ? live.running : false, inGame });
export { ART_KINDS, LIVE_KINDS };
