// The player's custom sound library: audio clips stored on the device (IndexedDB), several per event.
// Limits: 8 clips per event, each at most 5 seconds and 2 MB. Metadata is kept in memory; the audio bytes load on demand.
export const MAX_PER_EVENT = 8, MAX_SECONDS = 5, MAX_BYTES = 2 * 1024 * 1024;

const DB = 'ludo-sounds', STORE = 'clips';
let db = null;
const meta = new Map();        // event -> [{id, name, size, dur}]

function open() {
  return new Promise((resolve) => {
    if (db) return resolve(db);
    if (!globalThis.indexedDB) return resolve(null);
    const req = indexedDB.open(DB, 1);
    req.onupgradeneeded = () => { const s = req.result.createObjectStore(STORE, { keyPath: 'id' }); s.createIndex('event', 'event'); };
    req.onsuccess = () => { db = req.result; resolve(db); };
    req.onerror = () => resolve(null);
  });
}
const tx = (mode) => db.transaction(STORE, mode).objectStore(STORE);
const wrap = (req) => new Promise((res, rej) => { req.onsuccess = () => res(req.result); req.onerror = () => rej(req.error); });
let counter = 0;
const newId = () => `c${Date.now().toString(36)}${(counter++).toString(36)}`;

export const library = {
  clips: (event) => meta.get(event) || [],
  count: () => [...meta.values()].reduce((a, l) => a + l.length, 0),
  async load() {
    meta.clear();
    if (!(await open())) return;
    try { for (const r of await wrap(tx('readonly').getAll())) (meta.get(r.event) || meta.set(r.event, []).get(r.event)).push({ id: r.id, name: r.name, size: r.size, dur: r.dur }); } catch { /* unreadable library: start empty */ }
  },
  async getData(id) { if (!(await open())) return null; try { const r = await wrap(tx('readonly').get(id)); return r ? r.data : null; } catch { return null; } },
  /** Validates and stores each file. decode(arrayBuffer) -> duration in seconds (throws if it is not decodable audio). */
  async add(event, files, decode) {
    const added = [], errors = [];
    if (!(await open())) return { added, errors: ['Storage is not available on this device.'] };
    for (const f of files) {
      const list = meta.get(event) || [];
      if (list.length >= MAX_PER_EVENT) { errors.push(`${f.name}: at most ${MAX_PER_EVENT} sounds per event.`); continue; }
      if (f.size > MAX_BYTES) { errors.push(`${f.name}: larger than 2 MB.`); continue; }
      let data, dur;
      try { data = await f.arrayBuffer(); dur = await decode(data.slice(0)); } catch { errors.push(`${f.name}: not a playable audio file.`); continue; }
      if (!(dur > 0) || dur > MAX_SECONDS) { errors.push(`${f.name}: longer than ${MAX_SECONDS} seconds.`); continue; }
      const rec = { id: newId(), event, name: String(f.name).slice(0, 60), size: f.size, dur, data };
      try { await wrap(tx('readwrite').put(rec)); } catch { errors.push(`${f.name}: could not be saved.`); continue; }
      const entry = { id: rec.id, name: rec.name, size: rec.size, dur }; (meta.get(event) || meta.set(event, []).get(event)).push(entry); added.push(entry);
    }
    return { added, errors };
  },
  async remove(id) {
    for (const [e, list] of meta) { const i = list.findIndex((c) => c.id === id); if (i >= 0) { list.splice(i, 1); if (!list.length) meta.delete(e); } }
    if (await open()) try { await wrap(tx('readwrite').delete(id)); } catch { /* ignore */ }
  },
  async clear() { meta.clear(); if (await open()) try { await wrap(tx('readwrite').clear()); } catch { /* ignore */ } },
};
