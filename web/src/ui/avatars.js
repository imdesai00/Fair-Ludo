// 15 built-in static avatars (animal characters in squircles) + support for a gallery photo.
import { AVATAR_COUNT } from '../core/store.js';

export const AVATARS = [
  ['🦊', '#ff9f43'], ['🐼', '#34495e'], ['🐺', '#576574'], ['🦁', '#f6b93b'], ['🐯', '#e58e26'],
  ['🐻', '#a0674b'], ['🐸', '#58b947'], ['🐵', '#c8963e'], ['🐱', '#f8a5c2'], ['🐶', '#d2b48c'],
  ['🦄', '#c77dff'], ['🐲', '#2ecc71'], ['🦉', '#8d6e63'], ['🐧', '#4a90d9'], ['🦖', '#2f9e8f'],
];
if (AVATARS.length !== AVATAR_COUNT) throw new Error('avatar count mismatch');

/** A squircle (rounded square, never a circle) avatar of `size` px. */
export function avatarEl(av, size = 36, extra = '') {
  const el = document.createElement('span');
  el.className = `avatar ${extra}`.trim();
  el.style.cssText = `width:${size}px;height:${size}px;font-size:${Math.round(size * 0.58)}px`;
  if (av && av.t === 'i') { const img = document.createElement('img'); img.src = av.d; img.alt = ''; img.draggable = false; el.append(img); }
  else { const [e, bg] = AVATARS[(av && av.i) | 0] || AVATARS[0]; el.style.background = `linear-gradient(145deg, ${bg}, ${bg}cc)`; el.textContent = e; }
  return el;
}
