// The one built-in background music: a calm, slow pad progression rendered once on the device into a seamless loop buffer.
// Seamless looping: the render is 6 s longer than the loop, and the tail is added onto the head (overlap-add), so the notes that
// ring out past the end continue exactly into the start of the next pass.
const LOOP = 24, TAIL = 6, RATE = 22050;
// Cmaj7 - Am7 - Fmaj7 - Gsus: 4 chords of 6 s
const CHORDS = [[130.81, 164.81, 196.0, 246.94], [110.0, 164.81, 196.0, 261.63], [87.31, 174.61, 220.0, 261.63], [98.0, 146.83, 196.0, 261.63]];
const ARP = [0, 2, 1, 3, 2, 1, 3, 0];

let cached = null;
export function musicBuffer(ctx) {
  if (cached) return Promise.resolve(cached);
  return render().then((raw) => { const b = ctx.createBuffer(2, LOOP * RATE, RATE); for (let ch = 0; ch < 2; ch++) b.copyToChannel(raw[ch], ch); cached = b; return b; }).catch(() => null);
}

/** Returns two Float32Arrays of exactly LOOP seconds, ready to loop. */
export async function render() {
  const Off = globalThis.OfflineAudioContext || globalThis.webkitOfflineAudioContext;
  const off = new Off(2, (LOOP + TAIL) * RATE, RATE);
  const master = off.createGain(); master.gain.value = 1.3;
  const lp = off.createBiquadFilter(); lp.type = 'lowpass'; lp.frequency.value = 1800; lp.Q.value = 0.4;
  master.connect(lp); lp.connect(off.destination);
  const note = (f, t, dur, peak, attack, pan, wave = 'sine') => {
    for (const det of [-3, 3]) {
      const o = off.createOscillator(), g = off.createGain(), p = off.createStereoPanner();
      o.type = wave; o.frequency.value = f; o.detune.value = det; p.pan.value = pan * (det < 0 ? -1 : 1);
      g.gain.setValueAtTime(0, t); g.gain.linearRampToValueAtTime(peak, t + attack); g.gain.setTargetAtTime(0, t + attack, dur / 4);
      o.connect(g).connect(p).connect(master); o.start(t); o.stop(t + dur * 1.6);
    }
  };
  CHORDS.forEach((ch, i) => {
    const t0 = i * 6;
    ch.forEach((f, k) => note(f * (k === 0 ? 1 : 1), t0, 8, k === 0 ? 0.16 : 0.1, 1.6, 0.35 + k * 0.1));       // slow pad
    ARP.forEach((idx, n) => note(ch[idx] * 2, t0 + 0.4 + n * 0.72, 2.2, 0.06, 0.02, 0.5, 'triangle'));          // soft plucks
  });
  const out = await off.startRendering();
  const res = [];
  for (let ch = 0; ch < 2; ch++) {
    const src = out.getChannelData(ch), dst = new Float32Array(LOOP * RATE);
    dst.set(src.subarray(0, LOOP * RATE));
    for (let i = 0; i < TAIL * RATE; i++) dst[i] += src[LOOP * RATE + i];       // overlap-add the tail onto the head
    let peak = 0; for (let i = 0; i < dst.length; i++) peak = Math.max(peak, Math.abs(dst[i]));
    const k = peak > 0.9 ? 0.9 / peak : 1; if (k !== 1) for (let i = 0; i < dst.length; i++) dst[i] *= k;
    res.push(dst);
  }
  return res;
}
export const LOOP_SECONDS = LOOP;

/** Test helper: loudness and loop-seam statistics of the rendered music. */
export async function analyse() {
  const [l] = await render(); let peak = 0, sq = 0, maxStep = 0;
  for (let i = 0; i < l.length; i++) { const v = Math.abs(l[i]); peak = Math.max(peak, v); sq += l[i] * l[i]; if (i) maxStep = Math.max(maxStep, Math.abs(l[i] - l[i - 1])); }
  return { seconds: l.length / RATE, peak, rms: Math.sqrt(sq / l.length), seam: Math.abs(l[0] - l[l.length - 1]), maxStep };
}
