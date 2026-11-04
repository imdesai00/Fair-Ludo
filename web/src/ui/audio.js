// Original sound effects, synthesised with WebAudio (no sample files, nothing downloaded) + haptics through the native bridge.
let ctx = null;
export const audio = { enabled: true, haptics: true };

function ac() {
  if (!ctx) { const C = globalThis.AudioContext || globalThis.webkitAudioContext; if (!C) return null; try { ctx = new C(); } catch { return null; } }
  if (ctx.state === 'suspended') ctx.resume().catch(() => {});
  return ctx;
}

function tone(freq, dur, { type = 'sine', gain = 0.18, at = 0, slide = 0 } = {}) {
  const c = ac(); if (!c || !audio.enabled) return;
  const t = c.currentTime + at, o = c.createOscillator(), g = c.createGain();
  o.type = type; o.frequency.setValueAtTime(freq, t);
  if (slide) o.frequency.exponentialRampToValueAtTime(Math.max(30, freq + slide), t + dur);
  g.gain.setValueAtTime(0.0001, t); g.gain.exponentialRampToValueAtTime(gain, t + 0.012); g.gain.exponentialRampToValueAtTime(0.0001, t + dur);
  o.connect(g).connect(c.destination); o.start(t); o.stop(t + dur + 0.02);
}

function noise(dur, { gain = 0.1, at = 0, hp = 1500 } = {}) {
  const c = ac(); if (!c || !audio.enabled) return;
  const n = Math.floor(c.sampleRate * dur), buf = c.createBuffer(1, n, c.sampleRate), d = buf.getChannelData(0);
  let s = 12345; for (let i = 0; i < n; i++) { s = (s * 1664525 + 1013904223) >>> 0; d[i] = (s / 2147483648 - 1) * (1 - i / n); }
  const src = c.createBufferSource(), f = c.createBiquadFilter(), g = c.createGain();
  f.type = 'highpass'; f.frequency.value = hp; g.gain.value = gain; src.buffer = buf;
  src.connect(f).connect(g).connect(c.destination); src.start(c.currentTime + at);
}

export function buzz(ms) {
  if (!audio.haptics) return;
  try {
    const total = Array.isArray(ms) ? ms.reduce((a, b) => a + b, 0) : ms;
    if (globalThis.AndroidBridge && globalThis.AndroidBridge.vibrate) globalThis.AndroidBridge.vibrate(Math.round(total));
    else if (navigator.vibrate) navigator.vibrate(ms);
  } catch { /* no vibrator */ }
}

// ---- Sound pack: any file dropped into web/assets/sfx/<event>.(mp3|ogg|wav|m4a) replaces the built-in synthesised sound for that
// event (meme sounds etc.). The build embeds the list of available files; nothing is downloaded at run time.
// Events: click, roll, six, step, release, capture, home, finish, win, noMove, restricted, turn
const FILES = typeof __SFX_FILES__ !== 'undefined' ? __SFX_FILES__ : [];
const packed = new Map();
for (const f of FILES) { const m = /^([a-zA-Z]+)\.(mp3|ogg|wav|m4a)$/.exec(f); if (m) packed.set(m[1], f); }

function playFile(event) {
  const f = packed.get(event);
  if (!f || !audio.enabled) return false;
  try { const a = new Audio(`sfx/${f}`); a.volume = 1; const p = a.play(); if (p && p.catch) p.catch(() => {}); return true; } catch { return false; }
}

const synth = {
  click() { tone(660, 0.06, { type: 'triangle', gain: 0.1 }); },
  roll() { for (let i = 0; i < 6; i++) noise(0.05, { at: i * 0.07, gain: 0.08, hp: 900 + i * 300 }); buzz(18); },
  six() { tone(880, 0.16, { type: 'triangle' }); tone(1175, 0.2, { at: 0.1, type: 'triangle' }); buzz(40); },
  land(v) { tone(300 + v * 60, 0.12, { type: 'triangle', gain: 0.14 }); },
  step() { tone(520, 0.05, { type: 'square', gain: 0.045 }); },
  release() { tone(440, 0.1, { type: 'triangle' }); tone(660, 0.14, { at: 0.08, type: 'triangle' }); buzz(25); },
  capture() { tone(420, 0.28, { type: 'sawtooth', gain: 0.12, slide: -300 }); noise(0.12, { gain: 0.1 }); buzz([60, 40, 60]); },
  home() { [523, 659, 784, 1047].forEach((f, i) => tone(f, 0.18, { at: i * 0.08, type: 'triangle' })); buzz(50); },
  finish() { [659, 784, 988, 1319].forEach((f, i) => tone(f, 0.2, { at: i * 0.09, type: 'triangle', gain: 0.16 })); buzz([40, 30, 80]); },
  win() { [523, 659, 784, 1047, 784, 1047, 1319].forEach((f, i) => tone(f, 0.22, { at: i * 0.11, type: 'triangle', gain: 0.16 })); buzz([80, 50, 80, 50, 160]); },
  noMove() { tone(240, 0.18, { type: 'sine', gain: 0.1, slide: -60 }); },
  restricted() { tone(300, 0.3, { type: 'sawtooth', gain: 0.07, slide: -200 }); buzz(60); },
  turn() { tone(740, 0.05, { type: 'sine', gain: 0.06 }); },
};

/** Every game sound goes through here: a dropped-in file wins, otherwise the synthesised default plays. */
export function play(event, arg) { if (!playFile(event)) { const f = synth[event]; if (f) f(arg); } }
export const sfx = new Proxy({}, { get: (_, event) => (arg) => play(String(event), arg) });
export const hasPackedSound = (event) => packed.has(event);
