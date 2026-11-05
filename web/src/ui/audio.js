// Game audio: every sound goes through play(event).
//  1. If the player added custom sounds for the event (in-app Sound manager), one is picked at random (never the same twice in a
//     row) and ONLY custom sounds play for that event.
//  2. Otherwise a built-in sound plays in the style (Classic / Arcade / Soft / Cartoon) chosen for that event.
// Built-in sounds are synthesised here; nothing is downloaded. Game sound and music have separate on/off + volume.
import { mulberry32, clockSeed } from '../core/prng.js';
import { pickNoRepeat } from '../core/shuffle.js';
import { library } from './soundlib.js';
import { musicBuffer } from './music.js';

export const EVENTS = [
  { id: 'roll', label: 'Dice roll' }, { id: 'six', label: 'Six' }, { id: 'step', label: 'Token step' }, { id: 'release', label: 'Token out of the yard' },
  { id: 'kill', label: 'Kill' }, { id: 'killedLand', label: 'Killed token lands in its yard' }, { id: 'home', label: 'Token home' }, { id: 'finish', label: 'Player finished' },
  { id: 'win', label: 'Victory' }, { id: 'noMove', label: 'No move' }, { id: 'restricted', label: 'Two sixes in a row' }, { id: 'turn', label: 'Turn change' }, { id: 'click', label: 'Button click' },
];
export const VARIANTS = ['Classic', 'Arcade', 'Soft', 'Cartoon'];
const BOOST = 4.5;      // built-in sounds are much louder (was 2.5, originally 1); the Game sound slider sets the final level

export const audio = { game: { on: true, volume: 0.8 }, music: { on: false, volume: 0.4 }, variants: {}, trace: null };       // trace: filled only by the automated tests

let ctx = null, gameBus = null, musicBus = null, musicSrc = null;
const rng = mulberry32(clockSeed());
const lastPicked = new Map();

export function context() {
  if (!ctx) {
    const C = globalThis.AudioContext || globalThis.webkitAudioContext; if (!C) return null;
    try {
      ctx = new C();
      const comp = ctx.createDynamicsCompressor(); comp.threshold.value = -8; comp.knee.value = 14; comp.ratio.value = 6; comp.attack.value = 0.003; comp.release.value = 0.2;
      gameBus = ctx.createGain(); gameBus.connect(comp); comp.connect(ctx.destination);
      musicBus = ctx.createGain(); musicBus.connect(ctx.destination);
      applyLevels();
    } catch { ctx = null; return null; }
  }
  if (ctx.state === 'suspended') ctx.resume().catch(() => {});
  return ctx;
}

export function applyLevels() {
  if (!ctx) return;
  gameBus.gain.value = audio.game.on ? audio.game.volume : 0;
  musicBus.gain.value = audio.music.volume;
}

/** Called after settings change (or at start). */
export function configure(settings) {
  audio.game.on = settings.gameSound; audio.game.volume = settings.gameVolume / 100;
  audio.music.volume = settings.musicVolume / 100; audio.variants = settings.variants || {};
  applyLevels();
  setMusic(settings.music);
}

// ---------------------------------------------------------------- built-in synthesis
// tone: [freq, duration, startOffset, gain, slideHz?, wave?]   noise: [duration, startOffset, gain, highpassHz]
const SPECS = {
  click: { tones: [[660, 0.06, 0, 0.1]] },
  turn: { tones: [[740, 0.05, 0, 0.06]] },
  step: { tones: [[520, 0.05, 0, 0.05, 0, 'square']] },
  roll: { noise: [0, 1, 2, 3, 4, 5].map((i) => [0.05, i * 0.07, 0.08, 900 + i * 300]) },
  six: { tones: [[880, 0.16, 0, 0.14], [1175, 0.2, 0.1, 0.14]] },
  release: { tones: [[440, 0.1, 0, 0.14], [660, 0.14, 0.08, 0.14]] },
  kill: { tones: [[420, 0.28, 0, 0.12, -300, 'sawtooth'], [210, 0.22, 0.06, 0.1, -80, 'square']], noise: [[0.14, 0, 0.1, 1500]] },
  killedLand: { tones: [[300, 0.12, 0, 0.12, -120], [180, 0.2, 0.1, 0.12, -40]], noise: [[0.06, 0.1, 0.06, 400]] },
  home: { tones: [523, 659, 784, 1047].map((f, i) => [f, 0.18, i * 0.08, 0.14]) },
  finish: { tones: [659, 784, 988, 1319].map((f, i) => [f, 0.2, i * 0.09, 0.16]) },
  win: { tones: [523, 659, 784, 1047, 784, 1047, 1319].map((f, i) => [f, 0.22, i * 0.11, 0.16]) },
  noMove: { tones: [[240, 0.18, 0, 0.1, -60, 'sine']] },
  restricted: { tones: [[300, 0.3, 0, 0.08, -200, 'sawtooth']] },
};
// Each style transforms the same melody: wave, pitch multiplier, duration multiplier, gain multiplier, upward bend ("boing").
const STYLE = [
  { wave: null, pitch: 1, dur: 1, gain: 1, bend: 0, noise: 1 },                     // Classic
  { wave: 'square', pitch: 1.5, dur: 0.7, gain: 0.55, bend: 0, noise: 0.5 },        // Arcade
  { wave: 'sine', pitch: 0.85, dur: 1.3, gain: 1.15, bend: 0, noise: 0.5 },         // Soft
  { wave: 'triangle', pitch: 1.2, dur: 0.9, gain: 1.1, bend: 0.45, noise: 0.3 },    // Cartoon
];

function tone(c, f, dur, at, gain, slide, wave) {
  const t = c.currentTime + at, o = c.createOscillator(), g = c.createGain();
  o.type = wave; o.frequency.setValueAtTime(f, t);
  const end = slide ? Math.max(40, f + slide) : f;
  if (end !== f) o.frequency.exponentialRampToValueAtTime(end, t + dur);
  g.gain.setValueAtTime(0.0001, t); g.gain.exponentialRampToValueAtTime(Math.max(0.0002, gain), t + 0.012); g.gain.exponentialRampToValueAtTime(0.0001, t + dur);
  o.connect(g).connect(gameBus); o.start(t); o.stop(t + dur + 0.03);
}
let noiseBuf = null;
function noise(c, dur, at, gain, hp) {
  if (!noiseBuf) { const n = c.sampleRate; noiseBuf = c.createBuffer(1, n, c.sampleRate); const d = noiseBuf.getChannelData(0); let s = 12345; for (let i = 0; i < n; i++) { s = (s * 1664525 + 1013904223) >>> 0; d[i] = s / 2147483648 - 1; } }
  const src = c.createBufferSource(), f = c.createBiquadFilter(), g = c.createGain(), t = c.currentTime + at;
  src.buffer = noiseBuf; f.type = 'highpass'; f.frequency.value = hp; g.gain.setValueAtTime(gain, t); g.gain.exponentialRampToValueAtTime(0.0001, t + dur);
  src.connect(f).connect(g).connect(gameBus); src.start(t, 0, dur + 0.02);
}

export function synth(event, variant) {
  const c = context(), spec = SPECS[event], st = STYLE[variant] || STYLE[0];
  if (!c || !spec) return;
  for (const [f, d, at, g, slide = 0, wave = 'triangle'] of spec.tones || []) {
    const bend = st.bend ? f * st.pitch * st.bend : slide;
    tone(c, f * st.pitch, d * st.dur, at * st.dur, g * st.gain * BOOST, bend, st.wave && !(wave === 'sawtooth' && event === 'kill') ? st.wave : wave);
  }
  for (const [d, at, g, hp] of spec.noise || []) noise(c, d * st.dur, at * st.dur, g * st.noise * BOOST, hp);
}

// ---------------------------------------------------------------- custom (player-added) sounds
const bufferCache = new Map();
export async function bufferFor(id) {
  if (bufferCache.has(id)) return bufferCache.get(id);
  const c = context(); if (!c) return null;
  const data = await library.getData(id); if (!data) return null;
  try { const b = await c.decodeAudioData(data.slice(0)); bufferCache.set(id, b); return b; } catch { return null; }
}
export const forgetBuffer = (id) => bufferCache.delete(id);
/** Decode every custom clip up front so the first play of each sound is instant. */
export async function preloadClips() { for (const ev of EVENTS) for (const c of library.clips(typeof ev === 'string' ? ev : ev.id || ev[0])) await bufferFor(c.id); }

export async function playClip(id) {
  const c = context(), b = await bufferFor(id); if (!c || !b) return false;
  const src = c.createBufferSource(); src.buffer = b; src.connect(gameBus); src.start(); return true;
}

/** Every game sound goes through here. */
export function play(event) {
  if (!audio.game.on) return;
  const clips = library.clips(event);
  if (clips.length) {
    const i = pickNoRepeat(clips.length, lastPicked.get(event) ?? -1, rng); lastPicked.set(event, i);
    if (audio.trace) audio.trace.push({ event, kind: 'custom', id: clips[i].id });
    playClip(clips[i].id).then((ok) => { if (!ok) synth(event, audio.variants[event] || 0); });
    return;
  }
  if (audio.trace) audio.trace.push({ event, kind: 'builtin', variant: audio.variants[event] || 0 });
  synth(event, audio.variants[event] || 0);
}
export const sfx = new Proxy({}, { get: (_, event) => () => play(String(event)) });

// ---------------------------------------------------------------- music: one built-in calm loop, only when switched on
let musicWanted = false;
export function setMusic(on) {
  musicWanted = !!on;
  if (!musicWanted) { if (musicSrc) { try { musicSrc.stop(); } catch { /* already stopped */ } musicSrc = null; } return; }
  if (musicSrc) return;
  const c = context(); if (!c) return;
  musicBuffer(c).then((buf) => {
    if (!musicWanted || musicSrc || !buf) return;
    musicSrc = c.createBufferSource(); musicSrc.buffer = buf; musicSrc.loop = true; musicSrc.connect(musicBus); musicSrc.start();
  });
}
/** Pause audio when the app is in the background, resume when it returns. */
export function lifecycle(hidden) { if (!ctx) return; if (hidden) ctx.suspend().catch(() => {}); else ctx.resume().catch(() => {}); }

/** Read-only state for the automated tests. */
export const debug = { levels: () => ({ game: gameBus ? gameBus.gain.value : null, music: musicBus ? musicBus.gain.value : null }), musicPlaying: () => !!musicSrc };
