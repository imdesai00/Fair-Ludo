// Photo avatar editor: pick, drag to position, zoom slider, live squircle preview, save as a 128x128 WebP/JPEG data URL.
import { h, btn, slider } from './dom.js';
import { cleanAvatar } from '../core/store.js';

export function cropPhoto(file, onDone, onError) {
  const reader = new FileReader();
  reader.onerror = () => onError && onError();
  reader.onload = () => {
    const img = new Image();
    img.onerror = () => onError && onError();
    img.onload = () => {
      const st = { zoom: 1, cx: 0.5, cy: 0.5 };          // cx, cy = centre of the crop in image fractions
      const SIZE = 280;
      const cv = h('canvas', { width: SIZE * 2, height: SIZE * 2, class: 'cropcv', 'data-crop': '1', style: `width:${SIZE}px;height:${SIZE}px` });
      const preview = h('canvas', { width: 96, height: 96, class: 'croppv' });
      const side = () => Math.min(img.naturalWidth, img.naturalHeight) / st.zoom;
      const clampC = () => {
        const s = side(); st.cx = Math.min(1 - s / img.naturalWidth / 2, Math.max(s / img.naturalWidth / 2, st.cx));
        st.cy = Math.min(1 - s / img.naturalHeight / 2, Math.max(s / img.naturalHeight / 2, st.cy));
      };
      const paint = (c, px) => {
        clampC(); const ctx = c.getContext('2d'), s = side();
        ctx.fillStyle = '#fff'; ctx.fillRect(0, 0, px, px);
        ctx.drawImage(img, st.cx * img.naturalWidth - s / 2, st.cy * img.naturalHeight - s / 2, s, s, 0, 0, px, px);
      };
      const redraw = () => { paint(cv, SIZE * 2); paint(preview, 96); };
      let drag = null;
      cv.addEventListener('pointerdown', (e) => { cv.setPointerCapture(e.pointerId); drag = { x: e.clientX, y: e.clientY, cx: st.cx, cy: st.cy }; });
      cv.addEventListener('pointermove', (e) => { if (!drag) return; const s = side(); st.cx = drag.cx - ((e.clientX - drag.x) / SIZE) * (s / img.naturalWidth); st.cy = drag.cy - ((e.clientY - drag.y) / SIZE) * (s / img.naturalHeight); redraw(); });
      cv.addEventListener('pointerup', () => { drag = null; });
      cv.addEventListener('pointercancel', () => { drag = null; });
      const card = h('div', { class: 'card surface' }, h('h2', {}, 'Crop photo'), h('div', { class: 'row', style: 'justify-content:center;gap:18px' }, cv, preview),
        h('div', { class: 'hintline' }, 'Drag the photo to position it. Use the slider to zoom.'),
        slider('Zoom', 1, 4, 0.02, 1, (v) => `${v.toFixed(1)}×`, (v) => { st.zoom = v; redraw(); }),
        btn('Use this photo', () => {
          const out = document.createElement('canvas'); out.width = out.height = 256; paint(out, 256);
          let url = out.toDataURL('image/webp', 0.85); if (!url.startsWith('data:image/webp')) url = out.toDataURL('image/jpeg', 0.85);
          if (url.length > 140000) url = out.toDataURL("image/jpeg", 0.6);
          modal.remove(); onDone(cleanAvatar({ t: 'i', d: url }));
        }, 'primary'), btn('Cancel', () => modal.remove(), 'alt'));
      const modal = h('div', { class: 'modal', 'data-modal': 'crop' }, card); document.body.append(modal); redraw();
    };
    img.src = reader.result;
  };
  reader.readAsDataURL(file);
}
