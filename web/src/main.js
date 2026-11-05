import { DiceService } from './core/dice.js';
import { load, save, defaultSave } from './core/store.js';
import { resetStats } from './core/stats.js';
import { applyTheme } from './ui/theme.js';
import { tokenPosition, rotate, ringCell } from './core/board.js';
import { toScreen, yardSlot, geom, homeCell } from './ui/render.js';
import { initBackground, enterScreen, refresh as refreshBackground, debug as bgDebug } from './ui/bg.js';
import { configure, lifecycle, audio, debug as audioDebug } from './ui/audio.js';
import { analyse as analyseMusic } from './ui/music.js';
import { library } from './ui/soundlib.js';
import { h } from './ui/dom.js';
import { avatarEl } from './ui/avatars.js';
import { preloadClips } from './ui/audio.js';
import { warmBoard, setPaletteSource } from './ui/render.js';
import { boardPalette } from './ui/theme.js';
setPaletteSource(boardPalette);
import * as S from './ui/screens.js';
import * as ST from './ui/stats.js';
import * as T from './ui/tabs.js';
import * as G from './ui/game.js';

const $app = document.getElementById('app');
const params = new URLSearchParams(location.search);
const storage = (() => { try { const s = globalThis.localStorage; s.getItem('x'); return s; } catch { const m = new Map(); return { getItem: (k) => m.get(k) ?? null, setItem: (k, v) => m.set(k, v) }; } })();

const app = {
  data: load(storage), e2e: params.get('e2e') ? { auto: params.get('e2e') === 'auto', fast: params.get('e2e') !== 'real' } : null,       // test modes only: fast = 1 ms animations
  match: null, ui: null, raf: 0, overlay: null, statsSel: null, nav: {},
};
app.dice = new DiceService(app.data.dice);
app.persist = () => save(storage, app.data);
app.applySettings = () => { applyTheme(app.data.settings); configure(app.data.settings); refreshBackground(); };
// Re-rendering the SAME screen (a toggle, a style button...) keeps its scroll position instead of jumping back to the top.
const scrollOf = (root) => { const b = root.querySelector('.body'); return { name: (root.querySelector('[data-screen]') || {}).dataset ? root.querySelector('[data-screen]').dataset.screen : '', top: b ? b.scrollTop : 0, card: root.scrollTop }; };
app.show = (el) => {
  const host = app.overlay || $app, prev = scrollOf(host), same = prev.name && prev.name === el.dataset.screen;
  if (app.overlay) { app.overlay.replaceChildren(el); } else { cancelAnimationFrame(app.raf); app.raf = 0; $app.replaceChildren(el); enterScreen(el.dataset.screen === 'game'); }
  if (same) { const b = el.querySelector('.body'); if (b) b.scrollTop = prev.top; if (app.overlay) app.overlay.scrollTop = prev.card; }
};
app.stopMatch = () => { if (app.match) { app.match.stop(); app.match = null; } cancelAnimationFrame(app.raf); app.raf = 0; };
app.persistMatch = (m) => G.persistMatch(app, m);
app.finishMatch = (m) => G.finishMatch(app, m);
app.resetAllStats = () => { resetStats(app.data); app.dice.lifetime = app.data.dice; for (const id of Object.keys(app.data.dice)) app.data.dice[id] = { faces: [0, 0, 0, 0, 0, 0], restricted: [0, 0, 0, 0, 0], longestGap: 0, currentGap: 0 }; app.dice.resetSession(); app.persist(); };
app.erase = () => { app.stopMatch(); library.clear(); app.data = defaultSave(); app.dice = new DiceService(app.data.dice); app.persist(); app.applySettings(); T.play(app); };

Object.assign(app.nav, {
  home: () => T.play(app), tab: (name) => T[name](app), profiles: () => T.profiles(app), leaderboard: () => T.leaderboard(app), setup: () => S.setup(app), profileEdit: (p, done, bot) => S.profileEdit(app, p, done, bot),
  stats: () => T.stats(app), fairness: (back, opts) => ST.fairness(app, back, opts), appearance: (back) => S.appearance(app, back), soundFeedback: (back) => S.soundFeedback(app, back),
  settings: (back) => S.settings(app, back), history: () => T.history(app), startMatch: () => G.startMatch(app), resume: () => G.resume(app),
});

initBackground(document.querySelector('#bg .bgart'), document.querySelector('#bg .bglive'), () => app.data.settings);
app.applySettings();
try { globalThis.matchMedia('(prefers-color-scheme: light)').addEventListener('change', app.applySettings); } catch { /* old webview */ }

// Android back button
globalThis.__ludoBack = () => {
  const modal = document.querySelector('.modal');
  if (modal) {
    if (app.overlay) { const back = modal.querySelector('.head .iconbtn'); if (back) { back.click(); return true; } const first = modal.querySelector('.btn'); first && first.click(); return true; }
    modal.remove(); return true;
  }
  const screen = document.querySelector('[data-screen]');
  if (!screen || screen.dataset.screen === 'menu') return false;
  if (screen.dataset.screen === 'game') { app.match && G.pause(app, app.match); return true; }
  const back = screen.querySelector('.head .iconbtn'); if (back) back.click(); else app.nav.home();
  return true;
};
if (app.e2e) { audio.trace = []; app.audioDebug = { ...audioDebug, trace: audio.trace, analyseMusic }; app.geometry = { tokenPosition, rotate, toScreen, ringCell, yardSlot, geom, homeCell };  app.bgDebug = bgDebug; }
globalThis.__ludo = app;       // read-only handle used by the automated UI tests
const flush = () => { if (app.match && !app.match.over) app.persistMatch(app.match); };
document.addEventListener('visibilitychange', () => { if (document.hidden) flush(); lifecycle(document.hidden); });
addEventListener('pagehide', flush);
// ---------------------------------------------------------------- boot: a real preload behind the splash screen
const splash = document.getElementById('splash'), bar = document.getElementById('splashbar'), msg = document.getElementById('splashmsg');
const step = (label, frac) => { if (msg) msg.textContent = label; if (bar) bar.style.width = `${Math.round(frac * 100)}%`; return new Promise((r) => requestAnimationFrame(() => r())); };
async function boot() {
  const t0 = performance.now(), fast = !!app.e2e;
  await step('Loading your sounds', 0.15); try { await library.load(); await preloadClips(); } catch { /* optional */ }
  await step('Drawing the avatars', 0.4); const tray = h('div', { style: 'position:fixed;left:-9999px;top:0' }); document.body.append(tray);
  for (let i = 0; i < 15; i++) tray.append(avatarEl({ t: 'e', i }, 64));
  await step('Warming up the dice', 0.6); tray.append(h('div', { class: 'dpv', style: '--d:60px' }, G.makeCube()));
  await step('Painting the board', 0.8); warmBoard(app.data);
  await step('Almost there', 0.95); try { if (document.fonts && document.fonts.ready) await document.fonts.ready; } catch { /* fine */ }
  app.nav.home(); await step('Ready', 1);
  tray.remove();
  if (!fast) { const wait = 900 - (performance.now() - t0); if (wait > 0) await new Promise((r) => setTimeout(r, wait)); }
  if (splash) { splash.classList.add('out'); setTimeout(() => splash.remove(), fast ? 0 : 500); }
}
boot();
void h;
