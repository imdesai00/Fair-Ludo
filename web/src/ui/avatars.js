// 15 built-in avatars: original flat vector characters (drawn here as SVG, so they stay sharp at any size) in squircles,
// plus support for a photo from the gallery.
import { AVATAR_COUNT } from '../core/store.js';

const eye = (x, y, r = 5, c = '#1d1d2b') => `<circle cx="${x}" cy="${y}" r="${r}" fill="${c}"/><circle cx="${x - r * 0.3}" cy="${y - r * 0.35}" r="${r * 0.34}" fill="#fff"/>`;
const wEye = (x, y, r = 7, pr = 3.6) => `<circle cx="${x}" cy="${y}" r="${r}" fill="#fff"/><circle cx="${x + 0.8}" cy="${y + 0.6}" r="${pr}" fill="#1d1d2b"/><circle cx="${x - 0.6}" cy="${y - 1}" r="${pr * 0.35}" fill="#fff"/>`;
const blush = (x, y, c = '#ff8aa0') => `<ellipse cx="${x}" cy="${y}" rx="5" ry="3" fill="${c}" opacity=".55"/>`;

// Every avatar: [name, background gradient (top, bottom), svg markup in a 100 x 100 box]
const ART = [
  ['Fox', ['#ffd29a', '#ff9f5a'], `<polygon points="14,40 22,8 46,30" fill="#e8741f"/><polygon points="86,40 78,8 54,30" fill="#e8741f"/><polygon points="22,32 25,17 37,29" fill="#3a2214"/><polygon points="78,32 75,17 63,29" fill="#3a2214"/>
    <path d="M12 52Q12 28 50 28Q88 28 88 52Q88 80 50 94Q12 80 12 52Z" fill="#f08a24"/><path d="M12 54Q30 52 50 82Q50 94 50 94Q12 80 12 54Z" fill="#fff4e4"/><path d="M88 54Q70 52 50 82Q50 94 50 94Q88 80 88 54Z" fill="#fff4e4"/>
    ${eye(34, 52)}${eye(66, 52)}<ellipse cx="50" cy="73" rx="6.5" ry="4.5" fill="#2b1a10"/><path d="M50 77Q50 84 43 84M50 77Q50 84 57 84" stroke="#2b1a10" stroke-width="2.2" fill="none" stroke-linecap="round"/>${blush(24, 66)}${blush(76, 66)}`],
  ['Panda', ['#c6f1dc', '#7fd3b0'], `<circle cx="22" cy="26" r="14" fill="#23232e"/><circle cx="78" cy="26" r="14" fill="#23232e"/><ellipse cx="50" cy="56" rx="37" ry="34" fill="#fff"/>
    <ellipse cx="34" cy="52" rx="10" ry="13" fill="#23232e" transform="rotate(20 34 52)"/><ellipse cx="66" cy="52" rx="10" ry="13" fill="#23232e" transform="rotate(-20 66 52)"/>${wEye(34, 51, 4.6, 2.6)}${wEye(66, 51, 4.6, 2.6)}
    <ellipse cx="50" cy="68" rx="7" ry="5" fill="#23232e"/><path d="M50 72Q50 79 43 79M50 72Q50 79 57 79" stroke="#23232e" stroke-width="2.2" fill="none" stroke-linecap="round"/>`],
  ['Wolf', ['#c4d4ee', '#8aa6d0'], `<polygon points="12,44 18,6 44,28" fill="#6b7a90"/><polygon points="88,44 82,6 56,28" fill="#6b7a90"/><polygon points="20,32 22,16 36,27" fill="#d9a3b4"/><polygon points="80,32 78,16 64,27" fill="#d9a3b4"/>
    <path d="M12 52Q12 28 50 28Q88 28 88 52Q88 82 50 94Q12 82 12 52Z" fill="#8896ac"/><path d="M30 60Q50 48 70 60Q66 90 50 94Q34 90 30 60Z" fill="#e9eef6"/>
    <path d="M24 46Q34 40 43 47" stroke="#2c3442" stroke-width="3" fill="none" stroke-linecap="round"/><path d="M76 46Q66 40 57 47" stroke="#2c3442" stroke-width="3" fill="none" stroke-linecap="round"/>${eye(34, 52, 4.4, '#f6c445')}${eye(66, 52, 4.4, '#f6c445')}
    <ellipse cx="50" cy="72" rx="7" ry="5" fill="#1f2530"/><path d="M50 77V82" stroke="#1f2530" stroke-width="2.4" stroke-linecap="round"/>`],
  ['Lion', ['#ffe6a8', '#ffc65a'], `<circle cx="50" cy="52" r="42" fill="#b9651f"/><circle cx="50" cy="52" r="36" fill="#d47e2a"/><circle cx="22" cy="26" r="9" fill="#e9a24b"/><circle cx="78" cy="26" r="9" fill="#e9a24b"/>
    <ellipse cx="50" cy="56" rx="26" ry="27" fill="#ffd28a"/><ellipse cx="50" cy="68" rx="14" ry="10" fill="#fff0cf"/>${eye(40, 52, 4.2)}${eye(60, 52, 4.2)}<path d="M44 62L56 62L50 69Z" fill="#7a3b1a"/><path d="M50 69Q50 76 43 76M50 69Q50 76 57 76" stroke="#7a3b1a" stroke-width="2.2" fill="none" stroke-linecap="round"/>`],
  ['Tiger', ['#ffe0b8', '#ffab5e'], `<circle cx="20" cy="30" r="11" fill="#e9791d"/><circle cx="80" cy="30" r="11" fill="#e9791d"/><circle cx="20" cy="31" r="5.5" fill="#fff0d6"/><circle cx="80" cy="31" r="5.5" fill="#fff0d6"/>
    <path d="M12 54Q12 28 50 28Q88 28 88 54Q88 82 50 94Q12 82 12 54Z" fill="#f38a2a"/><path d="M42 30L46 42L50 32L54 42L58 30" stroke="#2a1a12" stroke-width="3.2" fill="none" stroke-linejoin="round"/>
    <path d="M13 52L24 55M14 64L25 62M87 52L76 55M86 64L75 62" stroke="#2a1a12" stroke-width="3.2" stroke-linecap="round"/><ellipse cx="50" cy="72" rx="19" ry="14" fill="#fff4e0"/>${eye(34, 52, 4.4, '#2a1a12')}${eye(66, 52, 4.4, '#2a1a12')}<ellipse cx="50" cy="66" rx="5.5" ry="4" fill="#d4566f"/><path d="M50 70Q50 77 44 77M50 70Q50 77 56 77" stroke="#2a1a12" stroke-width="2.2" fill="none" stroke-linecap="round"/>`],
  ['Bear', ['#e8d3b8', '#c9a27a'], `<circle cx="22" cy="28" r="13" fill="#7a4a2a"/><circle cx="78" cy="28" r="13" fill="#7a4a2a"/><circle cx="22" cy="28" r="6.5" fill="#d9a77c"/><circle cx="78" cy="28" r="6.5" fill="#d9a77c"/>
    <ellipse cx="50" cy="56" rx="37" ry="34" fill="#8e5a34"/><ellipse cx="50" cy="68" rx="17" ry="13" fill="#e2b98c"/>${eye(35, 50, 4.4)}${eye(65, 50, 4.4)}<ellipse cx="50" cy="63" rx="6.5" ry="4.6" fill="#2a1a12"/><path d="M50 67Q50 75 43 75M50 67Q50 75 57 75" stroke="#2a1a12" stroke-width="2.2" fill="none" stroke-linecap="round"/>`],
  ['Frog', ['#d3f5b8', '#8fd36a'], `<circle cx="30" cy="30" r="15" fill="#4fb23a"/><circle cx="70" cy="30" r="15" fill="#4fb23a"/><path d="M8 62Q8 36 50 36Q92 36 92 62Q92 90 50 90Q8 90 8 62Z" fill="#5cc546"/>
    <circle cx="30" cy="30" r="10.5" fill="#fff"/><circle cx="70" cy="30" r="10.5" fill="#fff"/><circle cx="31.5" cy="31" r="5.2" fill="#1d1d2b"/><circle cx="68.5" cy="31" r="5.2" fill="#1d1d2b"/><circle cx="29.5" cy="29" r="1.8" fill="#fff"/><circle cx="66.5" cy="29" r="1.8" fill="#fff"/>
    <path d="M24 66Q50 86 76 66" stroke="#24581c" stroke-width="3.4" fill="none" stroke-linecap="round"/><circle cx="44" cy="52" r="2" fill="#24581c"/><circle cx="56" cy="52" r="2" fill="#24581c"/>${blush(20, 66, '#ff8a8a')}${blush(80, 66, '#ff8a8a')}`],
  ['Monkey', ['#f3dcb0', '#d7ae6a'], `<circle cx="14" cy="52" r="12" fill="#7b4a26"/><circle cx="86" cy="52" r="12" fill="#7b4a26"/><circle cx="14" cy="52" r="6.5" fill="#f2c9a0"/><circle cx="86" cy="52" r="6.5" fill="#f2c9a0"/>
    <path d="M14 48Q14 22 50 22Q86 22 86 48Q86 82 50 94Q14 82 14 48Z" fill="#8a552c"/><path d="M26 52Q26 40 40 44Q50 48 60 44Q74 40 74 52Q74 76 50 88Q26 76 26 52Z" fill="#f2c9a0"/>
    ${eye(38, 54, 4.2)}${eye(62, 54, 4.2)}<ellipse cx="46" cy="68" rx="1.8" ry="2.4" fill="#5a3418"/><ellipse cx="54" cy="68" rx="1.8" ry="2.4" fill="#5a3418"/><path d="M40 76Q50 84 60 76" stroke="#5a3418" stroke-width="2.6" fill="none" stroke-linecap="round"/>`],
  ['Cat', ['#ffd6e6', '#f59cc0'], `<polygon points="14,46 18,8 44,28" fill="#8d8aa6"/><polygon points="86,46 82,8 56,28" fill="#8d8aa6"/><polygon points="21,34 22,17 36,28" fill="#f6a9c4"/><polygon points="79,34 78,17 64,28" fill="#f6a9c4"/>
    <path d="M10 56Q10 30 50 30Q90 30 90 56Q90 84 50 92Q10 84 10 56Z" fill="#a09db8"/><path d="M42 31L45 40M50 30V41M58 31L55 40" stroke="#6f6c8c" stroke-width="3" stroke-linecap="round"/>
    ${eye(33, 54, 5.2, '#2a2a3a')}${eye(67, 54, 5.2, '#2a2a3a')}<path d="M45 66L55 66L50 72Z" fill="#f08aa8"/><path d="M50 72Q50 78 44 78M50 72Q50 78 56 78" stroke="#2a2a3a" stroke-width="2" fill="none" stroke-linecap="round"/><path d="M6 62L26 66M6 72L26 70M94 62L74 66M94 72L74 70" stroke="#fff" stroke-width="2" stroke-linecap="round" opacity=".9"/>${blush(24, 70)}${blush(76, 70)}`],
  ['Dog', ['#cfe6fb', '#8dbbe8'], `<path d="M6 36Q6 70 24 74L28 40Q22 20 6 36Z" fill="#6b4226"/><path d="M94 36Q94 70 76 74L72 40Q78 20 94 36Z" fill="#6b4226"/>
    <path d="M18 52Q18 26 50 26Q82 26 82 52Q82 84 50 92Q18 84 18 52Z" fill="#e0b27e"/><path d="M46 28Q40 44 50 48Q60 44 54 28Z" fill="#b4784a"/><ellipse cx="50" cy="68" rx="19" ry="14" fill="#fff0da"/>
    ${eye(36, 52, 4.6)}${eye(64, 52, 4.6)}<ellipse cx="50" cy="62" rx="7" ry="5" fill="#2a1a12"/><path d="M50 66V72M50 72Q43 74 41 70M50 72Q57 74 59 70" stroke="#2a1a12" stroke-width="2.2" fill="none" stroke-linecap="round"/><path d="M44 74Q50 90 56 74Z" fill="#f06a86"/>`],
  ['Unicorn', ['#eadcff', '#c4a3f5'], `<polygon points="50,2 44,28 56,28" fill="#ffd34d"/><path d="M45 14L55 10M46 21L55 17" stroke="#e0a82b" stroke-width="2"/><polygon points="26,34 24,14 42,28" fill="#fff"/><polygon points="74,34 76,14 58,28" fill="#fff"/><polygon points="29,31 28,20 38,28" fill="#f7a8d0"/>
    <path d="M14 50Q10 70 22 84Q16 60 26 46Z" fill="#ff7fc1"/><path d="M86 50Q90 70 78 84Q84 60 74 46Z" fill="#7fd0ff"/><path d="M16 52Q16 28 50 28Q84 28 84 52Q84 84 50 92Q16 84 16 52Z" fill="#fff"/><path d="M30 28Q40 20 50 30Q60 20 70 28Q58 40 50 36Q42 40 30 28Z" fill="#ff7fc1"/>
    ${eye(36, 54, 4.6, '#4b2f7a')}${eye(64, 54, 4.6, '#4b2f7a')}<ellipse cx="42" cy="74" rx="2.2" ry="2.8" fill="#c9a3e8"/><ellipse cx="58" cy="74" rx="2.2" ry="2.8" fill="#c9a3e8"/><path d="M42 82Q50 87 58 82" stroke="#8b5fc4" stroke-width="2.4" fill="none" stroke-linecap="round"/>${blush(28, 68)}${blush(72, 68)}`],
  ['Dragon', ['#c6f5dc', '#6fd3a2'], `<polygon points="26,34 16,6 42,26" fill="#ffd34d"/><polygon points="74,34 84,6 58,26" fill="#ffd34d"/><polygon points="12,44 4,30 20,36" fill="#2f9e6a"/><polygon points="88,44 96,30 80,36" fill="#2f9e6a"/>
    <path d="M12 50Q12 26 50 26Q88 26 88 50Q88 70 80 80Q66 94 50 94Q34 94 20 80Q12 70 12 50Z" fill="#3fbf82"/><ellipse cx="50" cy="72" rx="26" ry="18" fill="#a8ecc8"/><path d="M38 28Q50 40 62 28" stroke="#2f9e6a" stroke-width="4" fill="none" stroke-linecap="round"/>
    ${eye(33, 50, 5, '#f6a000')}<ellipse cx="33" cy="50" rx="1.6" ry="4.4" fill="#1d1d2b"/>${eye(67, 50, 5, '#f6a000')}<ellipse cx="67" cy="50" rx="1.6" ry="4.4" fill="#1d1d2b"/><ellipse cx="42" cy="70" rx="2.6" ry="3.4" fill="#2a6b4c"/><ellipse cx="58" cy="70" rx="2.6" ry="3.4" fill="#2a6b4c"/><path d="M40 82Q50 88 60 82" stroke="#2a6b4c" stroke-width="2.4" fill="none" stroke-linecap="round"/>`],
  ['Owl', ['#d7e0f6', '#9cb0e4'], `<polygon points="16,38 14,10 40,26" fill="#8a5a36"/><polygon points="84,38 86,10 60,26" fill="#8a5a36"/><path d="M10 54Q10 24 50 24Q90 24 90 54Q90 86 50 94Q10 86 10 54Z" fill="#a8703f"/>
    <path d="M30 78Q38 70 44 78M42 82Q50 74 56 82M54 78Q62 70 70 78" stroke="#8a5a36" stroke-width="3" fill="none" stroke-linecap="round"/><circle cx="33" cy="48" r="16" fill="#fff4dc"/><circle cx="67" cy="48" r="16" fill="#fff4dc"/><circle cx="33" cy="48" r="9" fill="#f6b53a"/><circle cx="67" cy="48" r="9" fill="#f6b53a"/><circle cx="33" cy="48" r="5" fill="#1d1d2b"/><circle cx="67" cy="48" r="5" fill="#1d1d2b"/><circle cx="31" cy="46" r="1.8" fill="#fff"/><circle cx="65" cy="46" r="1.8" fill="#fff"/>
    <polygon points="44,56 56,56 50,68" fill="#f08a1c"/>`],
  ['Penguin', ['#cfeafc', '#86c4ee'], `<path d="M12 56Q12 18 50 18Q88 18 88 56Q88 92 50 94Q12 92 12 56Z" fill="#2b3350"/><path d="M22 54Q22 34 38 34Q50 40 62 34Q78 34 78 54Q78 84 50 90Q22 84 22 54Z" fill="#fff"/>
    ${wEye(38, 52, 7, 3.4)}${wEye(62, 52, 7, 3.4)}<polygon points="42,62 58,62 50,72" fill="#f59a1f"/><path d="M42 62Q50 58 58 62" stroke="#c97510" stroke-width="1.6" fill="none"/>${blush(28, 68, '#ff9ab0')}${blush(72, 68, '#ff9ab0')}<path d="M14 62Q4 70 12 82Z" fill="#2b3350"/><path d="M86 62Q96 70 88 82Z" fill="#2b3350"/>`],
  ['Dino', ['#c8efe4', '#7fd1bd'], `<polygon points="30,26 36,10 44,24" fill="#f5b942"/><polygon points="46,22 52,4 60,20" fill="#f5b942"/><polygon points="62,24 68,10 74,28" fill="#f5b942"/>
    <path d="M10 56Q10 28 46 28Q86 28 90 52Q92 80 70 90Q40 98 20 84Q10 74 10 56Z" fill="#43b8a0"/><path d="M30 74Q56 86 84 70Q86 86 66 90Q40 98 26 82Z" fill="#b7ecde"/>
    ${eye(40, 52, 5)}${eye(66, 50, 4.2)}<ellipse cx="82" cy="58" rx="2.4" ry="3" fill="#1f6b5a"/><path d="M52 78L56 84L60 78L64 84L68 77" stroke="#fff" stroke-width="2.4" fill="none" stroke-linejoin="round"/><circle cx="24" cy="56" r="2.2" fill="#2e9680"/><circle cx="30" cy="44" r="2.2" fill="#2e9680"/><circle cx="20" cy="68" r="2.2" fill="#2e9680"/>${blush(48, 66, '#ff8aa0')}`],
];
if (ART.length !== AVATAR_COUNT) throw new Error('avatar count mismatch');
export const AVATAR_NAMES = ART.map((a) => a[0]);
let gradId = 0;
const svgFor = (i) => { const [, [top, bottom], art] = ART[i], id = `ag${i}_${gradId++}`; return `<svg viewBox="0 0 100 100" width="100%" height="100%" aria-hidden="true"><defs><linearGradient id="${id}" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="${top}"/><stop offset="1" stop-color="${bottom}"/></linearGradient></defs><rect width="100" height="100" fill="url(#${id})"/>${art}</svg>`; };
export const AVATARS = ART.map((a) => a[0]);

/** A squircle (rounded square, never a circle) avatar of `size` px. */
export function avatarEl(av, size = 36, extra = '') {
  const el = document.createElement('span');
  el.className = `avatar ${extra}`.trim();
  el.style.cssText = `width:${size}px;height:${size}px`;
  if (av && av.t === 'i') { const img = document.createElement('img'); img.src = av.d; img.alt = ''; img.draggable = false; el.append(img); }
  else el.innerHTML = svgFor(Math.max(0, Math.min(ART.length - 1, (av && av.i) | 0)));
  return el;
}
