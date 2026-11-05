// Live (animated) gameplay wallpapers, drawn on a small canvas (about half resolution, ~30 fps) behind the game.
// They take their colours from the theme palette and switch between a night look (dark) and a day look (light).
import { mulberry32 } from '../core/prng.js';
import { mix } from './art.js';

import { LIVE_KINDS } from '../core/bgkinds.js';
export { LIVE_KINDS };
export const LIVE_NAMES = { aurora: 'Aurora', orbs: 'Bokeh', stars: 'Stars', snow: 'Snow', fireflies: 'Fireflies', waves: 'Waves', flow: 'Flow', petals: 'Petals', embers: 'Embers' };

const base = (ctx, w, h, p, dark) => {
  const g = ctx.createLinearGradient(0, 0, 0, h);
  g.addColorStop(0, dark ? mix(p.b, '#000000', 0.25) : mix(p.a, '#ffffff', 0.15)); g.addColorStop(0.55, dark ? mix(p.b, p.a, 0.55) : p.c); g.addColorStop(1, dark ? mix(p.a, p.blob1, 0.3) : mix(p.c, p.blob2, 0.35));
  ctx.fillStyle = g; ctx.fillRect(0, 0, w, h);
};
const rgba = (hex, a) => { const n = parseInt(hex.slice(1), 16); return `rgba(${n >> 16},${(n >> 8) & 255},${n & 255},${a})`; };

const SCENES = {
  aurora(w, h, p, dark, rng) {
    const stars = Array.from({ length: dark ? 70 : 0 }, () => [rng() * w, rng() * h * 0.6, 0.5 + rng() * 1.3, rng() * 6]);
    return (ctx, t) => {
      base(ctx, w, h, p, dark);
      for (const [x, y, r, ph] of stars) { ctx.fillStyle = `rgba(255,255,255,${0.35 + 0.35 * Math.sin(t * 1.3 + ph)})`; ctx.beginPath(); ctx.arc(x, y, r, 0, 7); ctx.fill(); }
      ctx.save(); ctx.globalCompositeOperation = dark ? 'lighter' : 'source-over'; ctx.filter = `blur(${Math.round(w / 24)}px)`;
      for (let i = 0; i < 4; i++) {
        const y0 = h * (0.2 + i * 0.13), g = ctx.createLinearGradient(0, y0 - h * 0.1, 0, y0 + h * 0.18);
        g.addColorStop(0, rgba(i % 2 ? p.blob2 : p.blob1, 0)); g.addColorStop(0.5, rgba(i % 2 ? p.blob2 : p.blob1, dark ? 0.55 : 0.45)); g.addColorStop(1, rgba(p.blob1, 0));
        ctx.fillStyle = g; ctx.beginPath(); ctx.moveTo(0, h);
        for (let x = 0; x <= w; x += 16) ctx.lineTo(x, y0 + Math.sin(x / w * 5 + t * (0.35 + i * 0.12) + i) * h * 0.06 + Math.sin(x / w * 11 - t * 0.5) * h * 0.02);
        ctx.lineTo(w, h); ctx.closePath(); ctx.fill();
      }
      ctx.restore();
    };
  },
  orbs(w, h, p, dark, rng) {
    const orbs = Array.from({ length: 16 }, (_, i) => ({ x: rng() * w, y: rng() * h, r: w * (0.05 + rng() * 0.16), vx: (rng() - 0.5) * 7, vy: -3 - rng() * 9, c: [p.blob1, p.blob2, p.accent][i % 3], a: 0.12 + rng() * 0.25 }));
    let last = 0;
    return (ctx, t) => {
      const dt = Math.min(0.1, t - last); last = t; base(ctx, w, h, p, dark);
      ctx.save(); ctx.globalCompositeOperation = dark ? 'lighter' : 'source-over';
      for (const o of orbs) { o.x += o.vx * dt; o.y += o.vy * dt; if (o.y < -o.r) { o.y = h + o.r; o.x = rng() * w; } if (o.x < -o.r) o.x = w + o.r; if (o.x > w + o.r) o.x = -o.r;
        const g = ctx.createRadialGradient(o.x, o.y, 0, o.x, o.y, o.r); g.addColorStop(0, rgba(o.c, o.a)); g.addColorStop(1, rgba(o.c, 0)); ctx.fillStyle = g; ctx.beginPath(); ctx.arc(o.x, o.y, o.r, 0, 7); ctx.fill(); }
      ctx.restore();
    };
  },
  stars(w, h, p, dark, rng) {
    const st = Array.from({ length: dark ? 120 : 14 }, () => ({ x: rng() * w, y: rng() * h, r: dark ? 0.5 + rng() * 1.6 : w * (0.08 + rng() * 0.14), s: 2 + rng() * 10, ph: rng() * 6 }));
    let shoot = null, nextShoot = 3, last = 0;
    return (ctx, t) => {
      const dt = Math.min(0.1, t - last); last = t; base(ctx, w, h, p, dark);
      for (const s of st) { s.x += (dark ? 1 : s.s) * dt * (dark ? s.s / 4 : 1); if (s.x > w + s.r) s.x = -s.r;
        if (dark) { ctx.fillStyle = `rgba(255,255,255,${0.3 + 0.55 * Math.abs(Math.sin(t * 0.9 + s.ph))})`; ctx.beginPath(); ctx.arc(s.x, s.y, s.r, 0, 7); ctx.fill(); }
        else { ctx.fillStyle = 'rgba(255,255,255,.4)'; ctx.beginPath(); ctx.ellipse(s.x, s.y, s.r * 1.8, s.r * 0.7, 0, 0, 7); ctx.fill(); } }
      if (dark) { if (!shoot && t > nextShoot) { shoot = { x: w * (0.3 + rng() * 0.6), y: h * rng() * 0.4, t0: t }; nextShoot = t + 5 + rng() * 6; }
        if (shoot) { const k = (t - shoot.t0) / 0.9; if (k > 1) shoot = null; else { const x = shoot.x - k * w * 0.35, y = shoot.y + k * h * 0.2; const g = ctx.createLinearGradient(x, y, x + w * 0.08, y - h * 0.045); g.addColorStop(0, `rgba(255,255,255,${1 - k})`); g.addColorStop(1, 'rgba(255,255,255,0)'); ctx.strokeStyle = g; ctx.lineWidth = 2; ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(x + w * 0.08, y - h * 0.045); ctx.stroke(); } } }
    };
  },
  snow(w, h, p, dark, rng) {
    const fl = Array.from({ length: 90 }, () => ({ x: rng() * w, y: rng() * h, r: 1 + rng() * 3.2, v: 10 + rng() * 26, sw: rng() * 6, a: 0.4 + rng() * 0.55 }));
    let last = 0;
    return (ctx, t) => {
      const dt = Math.min(0.1, t - last); last = t; base(ctx, w, h, p, dark);
      ctx.fillStyle = dark ? '#ffffff' : mix(p.accent, '#ffffff', 0.4);
      for (const f of fl) { f.y += f.v * dt; f.x += Math.sin(t * 0.8 + f.sw) * 10 * dt; if (f.y > h + 6) { f.y = -6; f.x = rng() * w; } ctx.globalAlpha = f.a * (dark ? 0.9 : 0.8); ctx.beginPath(); ctx.arc(f.x, f.y, f.r, 0, 7); ctx.fill(); }
      ctx.globalAlpha = 1;
    };
  },
  petals(w, h, p, dark, rng) {
    const ps = Array.from({ length: 46 }, () => ({ x: rng() * w, y: rng() * h, s: 5 + rng() * 9, v: 16 + rng() * 26, sw: rng() * 6, rot: rng() * 6, vr: (rng() - 0.5) * 2.2, a: 0.55 + rng() * 0.4, c: rng() }));
    let last = 0;
    return (ctx, t) => {
      const dt = Math.min(0.1, t - last); last = t; base(ctx, w, h, p, dark);
      for (const f of ps) {
        f.y += f.v * dt; f.x += Math.sin(t * 0.7 + f.sw) * 22 * dt + 6 * dt; f.rot += f.vr * dt; if (f.y > h + 12) { f.y = -12; f.x = rng() * w; } if (f.x > w + 12) f.x = -12;
        ctx.save(); ctx.translate(f.x, f.y); ctx.rotate(f.rot); ctx.scale(1, 0.55 + 0.45 * Math.sin(t * 1.6 + f.sw)); ctx.globalAlpha = f.a; ctx.fillStyle = f.c < 0.5 ? mix(p.accent, '#ffffff', dark ? 0.2 : 0.35) : mix(p.blob2, '#ffffff', 0.45);
        ctx.beginPath(); ctx.moveTo(0, -f.s); ctx.bezierCurveTo(f.s * 0.9, -f.s * 0.6, f.s * 0.8, f.s * 0.7, 0, f.s); ctx.bezierCurveTo(-f.s * 0.8, f.s * 0.7, -f.s * 0.9, -f.s * 0.6, 0, -f.s); ctx.fill(); ctx.restore();
      }
      ctx.globalAlpha = 1;
    };
  },
  embers(w, h, p, dark, rng) {
    const es = Array.from({ length: 64 }, () => ({ x: rng() * w, y: rng() * h, r: 1 + rng() * 2.6, v: 14 + rng() * 38, sw: rng() * 6, life: rng(), c: rng() }));
    let last = 0;
    return (ctx, t) => {
      const dt = Math.min(0.1, t - last); last = t; base(ctx, w, h, p, dark);
      const glow = ctx.createLinearGradient(0, h, 0, h * 0.4); glow.addColorStop(0, rgba(p.blob1, dark ? 0.35 : 0.22)); glow.addColorStop(1, rgba(p.blob1, 0)); ctx.fillStyle = glow; ctx.fillRect(0, h * 0.4, w, h * 0.6);
      ctx.save(); ctx.globalCompositeOperation = dark ? 'lighter' : 'source-over';
      for (const e of es) {
        e.y -= e.v * dt; e.x += Math.sin(t * 1.1 + e.sw) * 14 * dt; e.life -= dt * 0.1; if (e.y < -8 || e.life <= 0) { e.y = h + 6; e.x = rng() * w; e.life = 0.6 + rng() * 0.4; }
        const a = Math.min(1, e.life * 1.6), col = e.c < 0.5 ? p.accent : p.blob2, g = ctx.createRadialGradient(e.x, e.y, 0, e.x, e.y, e.r * 4);
        g.addColorStop(0, rgba(col, a * (dark ? 0.95 : 0.8))); g.addColorStop(1, rgba(col, 0)); ctx.fillStyle = g; ctx.beginPath(); ctx.arc(e.x, e.y, e.r * 4, 0, 7); ctx.fill();
      }
      ctx.restore();
    };
  },
  fireflies(w, h, p, dark, rng) {
    const ff = Array.from({ length: dark ? 34 : 22 }, () => ({ x: rng() * w, y: rng() * h, a: rng() * 6, s: 6 + rng() * 14, ph: rng() * 6, r: dark ? 2 + rng() * 3 : 4 + rng() * 7, rot: rng() * 6 }));
    let last = 0;
    return (ctx, t) => {
      const dt = Math.min(0.1, t - last); last = t; base(ctx, w, h, p, dark);
      ctx.save(); ctx.globalCompositeOperation = dark ? 'lighter' : 'source-over';
      for (const f of ff) { f.a += (Math.sin(t * 0.5 + f.ph) * 0.8) * dt; f.x += Math.cos(f.a) * f.s * dt; f.y += Math.sin(f.a) * f.s * dt - (dark ? 0 : 4 * dt); f.rot += dt; if (f.x < -20) f.x = w + 20; if (f.x > w + 20) f.x = -20; if (f.y < -20) f.y = h + 20; if (f.y > h + 20) f.y = -20;
        if (dark) { const pulse = 0.35 + 0.65 * Math.abs(Math.sin(t * 1.1 + f.ph)), g = ctx.createRadialGradient(f.x, f.y, 0, f.x, f.y, f.r * 6); g.addColorStop(0, rgba(p.accent, 0.9 * pulse)); g.addColorStop(1, rgba(p.accent, 0)); ctx.fillStyle = g; ctx.beginPath(); ctx.arc(f.x, f.y, f.r * 6, 0, 7); ctx.fill(); }
        else { ctx.save(); ctx.translate(f.x, f.y); ctx.rotate(f.rot); ctx.fillStyle = rgba(p.blob1, 0.5); ctx.beginPath(); ctx.ellipse(0, 0, f.r, f.r * 0.45, 0, 0, 7); ctx.fill(); ctx.restore(); } }
      ctx.restore();
    };
  },
  waves(w, h, p, dark) {
    return (ctx, t) => {
      base(ctx, w, h, p, dark);
      for (let i = 0; i < 6; i++) {
        const y = h * (0.5 + i * 0.09), amp = h * (0.012 + i * 0.004);
        ctx.fillStyle = rgba(i % 2 ? p.blob2 : p.blob1, dark ? 0.2 + i * 0.05 : 0.22 + i * 0.05); ctx.beginPath(); ctx.moveTo(0, h);
        for (let x = 0; x <= w; x += 12) ctx.lineTo(x, y + Math.sin(x / w * (5 + i) + t * (0.5 + i * 0.12) + i * 1.3) * amp);
        ctx.lineTo(w, h); ctx.closePath(); ctx.fill();
      }
    };
  },
  flow(w, h, p, dark) {
    const blobs = [p.blob1, p.blob2, p.accent, p.blob1];
    return (ctx, t) => {
      base(ctx, w, h, p, dark);
      ctx.save(); ctx.globalCompositeOperation = dark ? 'lighter' : 'source-over';
      blobs.forEach((c, i) => { const x = w * (0.5 + 0.38 * Math.sin(t * (0.11 + i * 0.05) + i * 2)), y = h * (0.5 + 0.38 * Math.cos(t * (0.09 + i * 0.04) + i * 1.3)), r = w * (0.5 + 0.1 * i % 3);
        const g = ctx.createRadialGradient(x, y, 0, x, y, r); g.addColorStop(0, rgba(c, dark ? 0.4 : 0.45)); g.addColorStop(1, rgba(c, 0)); ctx.fillStyle = g; ctx.fillRect(0, 0, w, h); });
      ctx.restore();
    };
  },
};

export class LiveWallpaper {
  constructor(canvas) { this.canvas = canvas; this.raf = 0; this.running = false; }
  start(kind, palette, mode) {
    this.stop();
    const c = this.canvas, scale = 0.5, w = Math.max(240, Math.round(innerWidth * scale)), h = Math.max(320, Math.round(innerHeight * scale));
    c.width = w; c.height = h; c.style.display = 'block';
    const ctx = c.getContext('2d'), rnd = mulberry32(2025 + kind.length), rng = () => rnd.float(), draw = (SCENES[kind] || SCENES.flow)(w, h, palette, mode === 'dark', rng);
    this.running = true; let last = 0; const t0 = performance.now();
    const frame = (now) => { if (!this.running) return; this.raf = requestAnimationFrame(frame); if (now - last < 33) return; last = now; draw(ctx, (now - t0) / 1000); };
    this.raf = requestAnimationFrame(frame);
  }
  stop() { this.running = false; cancelAnimationFrame(this.raf); this.canvas.style.display = 'none'; }
}
