// 15 built-in gaming avatars (character emoji on coloured badges) + support for a gallery photo.
import { AVATAR_COUNT } from '../core/store.js';

export const AVATARS = [
  ['🤖', '#5b8def'], ['👽', '#3fbf6f'], ['🐲', '#e8553d'], ['🐼', '#8d99ae'], ['🦊', '#f08a24'],
  ['🐱', '#e7a0c8'], ['💀', '#6c5ce7'], ['👻', '#74b9ff'], ['🦁', '#e0a526'], ['🐯', '#e17f2e'],
  ['🐸', '#58b947'], ['🦄', '#c77dff'], ['🧙', '#4a6fd8'], ['🦖', '#2f9e8f'], ['🎃', '#e8791d'],
];
if (AVATARS.length !== AVATAR_COUNT) throw new Error('avatar count mismatch');

/** A square avatar element of `size` px. */
export function avatarEl(av, size = 36, extra = '') {
  const el = document.createElement('span');
  el.className = `avatar ${extra}`.trim();
  el.style.cssText = `width:${size}px;height:${size}px;font-size:${Math.round(size * 0.58)}px`;
  if (av && av.t === 'i') { const img = document.createElement('img'); img.src = av.d; img.alt = ''; img.draggable = false; el.append(img); }
  else { const [e, bg] = AVATARS[(av && av.i) | 0] || AVATARS[0]; el.style.background = bg; el.textContent = e; }
  return el;
}

/** Bots get distinct built-in avatars. */
export const botAvatar = (n) => ({ t: 'e', i: [0, 6, 13, 2][n % 4] });
