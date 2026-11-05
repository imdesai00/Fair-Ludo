import test from 'node:test';
import assert from 'node:assert/strict';
import { defaultSave, load, save, normalizeSave, KEY, BACKUP, cleanName, cleanAvatar, cleanProfile, newProfileId, checksum, PROFILE_MAX, AVATAR_COUNT, BOT_IDS } from '../src/core/store.js';

const mem = () => { const m = new Map(); return { getItem: (k) => (m.has(k) ? m.get(k) : null), setItem: (k, v) => m.set(k, v), m }; };

test('round trip keeps settings, profiles, bots, stats, setup', () => {
  const s = mem(), d = defaultSave();
  const id = newProfileId(); d.profiles.push({ id, name: 'Asha', avatar: { t: 'e', i: 4 } });
  d.stats[id] = { played: 3, wins: 2, ranks: [2, 1, 0, 0], captures: 5, timesCaptured: 1, tokensHome: 7, recent: [1, 2, 1] };
  d.bots[0].name = 'Rex'; d.settings.theme = 3; d.settings.gameVolume = 55; d.settings.music = true; d.settings.bg = { kind: 'forest', rotate: true, game: 'static', live: 'snow' }; d.settings.variants.kill = 2; d.settings.appearance = 'dark'; d.settings.glass.mode = 'liquid'; d.setup[0] = { kind: 'human', profileId: id };
  assert.ok(save(s, d));
  const b = load(s);
  assert.equal(b.profiles[0].name, 'Asha'); assert.equal(b.stats[id].wins, 2); assert.equal(b.bots[0].name, 'Rex'); assert.equal(b.settings.theme, 3);
  assert.equal(b.settings.glass.mode, 'liquid'); assert.equal(b.settings.gameVolume, 55); assert.deepEqual(b.settings.bg, { kind: 'forest', rotate: true, game: 'static', live: 'snow' }); assert.equal(b.settings.music, true); assert.equal(b.settings.variants.kill, 2); assert.equal(b.settings.variants.roll, 0); assert.equal(b.setup[0].profileId, id); assert.deepEqual(b.stats[id].recent, [1, 2, 1]);
});

test('checksum: a tampered or torn primary falls back to the backup, then to defaults', () => {
  const s = mem(); const d = defaultSave(); d.bots[1].name = 'Zed';
  save(s, d); save(s, d);
  s.setItem(KEY, s.getItem(KEY).replace('Zed', 'Zad'));                    // silent corruption: valid JSON, wrong checksum
  assert.equal(load(s).bots[1].name, 'Zed');
  s.setItem(KEY, 'garbage'); assert.equal(load(s).bots[1].name, 'Zed');
  s.setItem(BACKUP, 'also garbage'); assert.deepEqual(load(s), defaultSave());
  assert.notEqual(checksum('a'), checksum('b'));
});

test('a corrupt primary is never copied over a good backup', () => {
  const s = mem(); const d = defaultSave(); d.bots[2].name = 'Keep';
  save(s, d); save(s, d); s.setItem(KEY, 'broken');
  d.bots[2].name = 'New'; save(s, d);                                       // backup must still hold a valid earlier save
  assert.equal(load(s).bots[2].name, 'New'); s.setItem(KEY, 'broken again'); assert.equal(load(s).bots[2].name, 'Keep');
});

test('hostile values are clamped; the three bots always exist', () => {
  const n = normalizeSave({ version: 2, settings: { theme: 99, appearance: 'neon', gameVolume: 900, musicVolume: -4, variants: { kill: 9, roll: 'x' }, glass: { mode: 'x', blur: 9999, transparency: -5, refraction: 'a' }, bg: { kind: 'nope', rotate: 1, game: 'x', live: 'zzz' } }, bots: [{ id: 'bot1', name: '<b>x</b>'.repeat(9) }], stats: { bot1: { played: -3, ranks: [1, 'x'], recent: [9, 1] } } });
  assert.equal(n.settings.theme, 0); assert.equal(n.settings.appearance, 'system'); assert.equal(n.settings.gameVolume, 100); assert.equal(n.settings.musicVolume, 0); assert.equal(n.settings.variants.kill, 0); assert.equal(n.settings.music, false); assert.ok(!('haptics' in n.settings) && !('reduceMotion' in n.settings) && !('botSpeed' in n.settings));
  assert.equal(n.settings.glass.mode, 'frosted'); assert.deepEqual(n.settings.bg, { kind: 'theme', rotate: true, game: 'live', live: 'theme' }); assert.ok(!('refraction' in n.settings.glass)); assert.equal(n.settings.glass.blur, 40); assert.equal(n.settings.glass.transparency, 10);
  assert.ok(n.bots.length === 3 && !/[<>]/.test(n.bots[0].name) && n.bots[0].name.length <= 12);
  assert.equal(n.stats.bot1.played, 0); assert.deepEqual(n.stats.bot1.ranks, [1, 0, 0, 0]); assert.deepEqual(n.stats.bot1.recent, [1]);
  assert.deepEqual(n.bots.map((b) => b.id), BOT_IDS);
});

test('storage that throws never crashes the game', () => {
  const bad = { getItem() { throw new Error('denied'); }, setItem() { throw new Error('quota'); } };
  assert.deepEqual(load(bad), defaultSave()); assert.equal(save(bad, defaultSave()), false);
});

test('names, avatars and profiles are validated', () => {
  assert.equal(cleanName('   ', 'P'), 'P'); assert.equal(cleanName('A  B', 'P'), 'A B');
  assert.deepEqual(cleanAvatar({ t: 'i', d: 'javascript:alert(1)' }), { t: 'e', i: 0 });
  assert.deepEqual(cleanAvatar({ t: 'i', d: 'data:image/svg+xml;base64,AAAA' }), { t: 'e', i: 0 });
  assert.deepEqual(cleanAvatar({ t: 'i', d: 'data:image/png;base64,' + 'A'.repeat(160000) }), { t: 'e', i: 0 });
  assert.deepEqual(cleanAvatar({ t: 'e', i: AVATAR_COUNT }), { t: 'e', i: 0 });
  assert.equal(cleanProfile({ id: '<x>', name: 'a' }), null); assert.equal(cleanProfile({ id: 'bot1', name: 'a' }), null);   // a human cannot steal a bot id
  const many = Array.from({ length: 40 }, (_, i) => ({ id: 'id' + i + 'abc', name: 'n' + i, avatar: { t: 'e', i: i % 15 } }));
  assert.equal(normalizeSave({ version: 2, profiles: many }).profiles.length, PROFILE_MAX);
  assert.equal(normalizeSave({ version: 2, profiles: [many[0], many[0]] }).profiles.length, 1);
  assert.notEqual(newProfileId(), newProfileId());
});

test('setup slots drop unknown profiles', () => {
  const n = normalizeSave({ version: 2, setup: [{ kind: 'human', profileId: 'ghost' }, { kind: 'x' }] });
  assert.equal(n.setup[0].profileId, null); assert.equal(n.setup[1].kind, 'bot');
});
