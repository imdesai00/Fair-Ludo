import { ICONS } from './icons.js';
import { sfx } from './audio.js';

export function h(tag, attrs, ...kids) {
  const el = document.createElement(tag);
  for (const [k, v] of Object.entries(attrs || {})) {
    if (k === 'class') el.className = v; else if (k.startsWith('on')) el.addEventListener(k.slice(2), v);
    else if (k === 'style') el.style.cssText = v; else if (k === 'html') el.innerHTML = v; else if (v !== false && v != null) el.setAttribute(k, v === true ? '' : v);
  }
  for (const kid of kids.flat()) if (kid != null && kid !== false) el.append(kid.nodeType ? kid : document.createTextNode(String(kid)));
  return el;
}
export const icon = (name, cls = '') => h('span', { class: `ico ${cls}`, html: ICONS[name] || '' });
export const btn = (label, fn, cls = '', ic) => h('button', { class: `btn ${cls}`, onclick: () => { sfx.click(); fn(); } }, ic ? icon(ic) : null, label);
export const iconBtn = (name, label, fn, cls = '') => h('button', { class: `iconbtn ${cls}`, 'aria-label': label, onclick: () => { sfx.click(); fn(); } }, icon(name));
export const seg = (items, cur, set) => h('div', { class: 'seg' }, items.map(([label, v]) => h('button', { class: cur === v ? 'on' : '', onclick: () => { sfx.click(); set(v); } }, label)));
export const toggle = (label, sub, on, set) => h('button', { class: 'toggle', role: 'switch', 'aria-checked': on, onclick: () => { sfx.click(); set(!on); } }, h('span', {}, label, sub && h('small', {}, sub)), h('span', { class: `sw ${on ? 'on' : ''}` }));
export const slider = (label, min, max, step, value, fmt, set) => {
  const out = h('b', {}, fmt(value));
  const input = h('input', { type: 'range', min, max, step, value, 'aria-label': label, oninput: (e) => { out.textContent = fmt(+e.target.value); set(+e.target.value); } });
  return h('label', { class: 'slide' }, h('span', {}, label), input, out);
};
export const progressBlur = () => h('div', { class: 'pblur', 'aria-hidden': 'true' }, h('i'), h('i'), h('i'), h('i'), h('i'));
