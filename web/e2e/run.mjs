// End-to-end UI test in real Chromium at the Xiaomi Pad 7 proportions (3:2) and on a small phone.
// Usage: node e2e/run.mjs [shotsDir]      (DIST=<folder> to test an unpacked APK payload)
import http from 'node:http';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
const require = createRequire(import.meta.url);
const { chromium } = require('playwright');
const dist = process.env.DIST || new URL('../dist/', import.meta.url).pathname;
const shots = process.argv[2] || new URL('../shots/', import.meta.url).pathname;
fs.mkdirSync(shots, { recursive: true });
const types = { '.html': 'text/html', '.js': 'text/javascript', '.css': 'text/css' };
const server = http.createServer((q, r) => { const u = q.url.split('?')[0]; const f = path.join(dist, u === '/' ? 'index.html' : u); if (!fs.existsSync(f)) { r.statusCode = 404; return r.end(); } r.setHeader('content-type', types[path.extname(f)] || 'application/octet-stream'); r.end(fs.readFileSync(f)); });
await new Promise((r) => server.listen(0, r));
const base = `http://127.0.0.1:${server.address().port}/`;
const browser = await chromium.launch({ args: ['--no-sandbox'] });
let failures = 0;
const check = (ok, msg) => { console.log(`${ok ? 'PASS' : 'FAIL'} ${msg}`); if (!ok) failures++; };
const PAD = { width: 800, height: 1200 };            // CSS pixels of a 3:2 portrait tablet; deviceScaleFactor 2.67 = 2136 x 3200 physical pixels

async function session(viewport, tag, fn, query = '', scale = 2.67, colorScheme = 'dark') {
  if (process.env.ONLY && !tag.startsWith(process.env.ONLY)) return;
  const ctx = await browser.newContext({ viewport, deviceScaleFactor: scale, hasTouch: true, isMobile: true, colorScheme });
  const page = await ctx.newPage(); const errors = [], external = [];
  page.on('pageerror', (e) => errors.push(String(e))); page.on('console', (m) => m.type() === 'error' && errors.push(m.text()));
  page.on('request', (r) => { if (!r.url().startsWith(base) && !r.url().startsWith('data:')) external.push(r.url()); });
  page.on('dialog', (d) => d.accept());
  await page.goto(base + query); await page.waitForSelector('[data-screen]');
  await fn(page, tag);
  check(errors.length === 0, `${tag}: no console/page errors ${errors.join(' | ')}`);
  check(external.length === 0, `${tag}: no network requests outside the app ${external.join(',')}`);
  await ctx.close();
}
const sub = async (page, name) => { if (await page.locator('[data-screen=menu]').count()) await click(page, 'Settings'); await click(page, name); };
const shot = (page, name) => page.screenshot({ path: path.join(shots, `${name}.png`) });
const click = async (page, text) => { await page.getByRole('button', { name: text, exact: false }).first().click(); };
const fits = (page) => page.evaluate(() => [...document.querySelectorAll('.gp:not(.empty),.die,canvas.board,.gtop')].every((e) => { const r = e.getBoundingClientRect(); return r.left >= -1 && r.top >= -1 && r.right <= innerWidth + 1 && r.bottom <= innerHeight + 1; }));
const back = async (page) => { if (await page.locator('.head .iconbtn').count()) await page.locator('.head .iconbtn').first().click(); else await page.locator('[data-tab=play]').click(); };

async function makeProfile(page, name, avatar, photo) {
  await page.getByRole('button', { name: 'New player' }).first().click(); await page.waitForSelector('[data-screen=profile-edit]');
  await page.getByLabel('Profile name').fill(name);
  if (photo) {
    await page.setInputFiles('input[type=file]', new URL('./photo.png', import.meta.url).pathname);
    await page.waitForSelector('[data-modal=crop]'); await page.locator('[aria-label=Zoom]').fill('1.6');
    const box = await page.locator('canvas[data-crop]').boundingBox();
    await page.mouse.move(box.x + box.width / 2, box.y + box.height / 2); await page.mouse.down(); await page.mouse.move(box.x + box.width / 2 + 40, box.y + box.height / 2 + 10, { steps: 4 }); await page.mouse.up();
    await shot(page, 'crop'); await click(page, 'Use this photo'); await page.waitForSelector('.avatar.big img');
  } else await page.locator(`[data-avatar="${avatar}"]`).click();
  await click(page, 'Save'); await page.waitForSelector('[data-profile]');
}

// ---------------------------------------------------------------- main flow on the tablet
await session(PAD, 'tablet', async (page, tag) => {
  await shot(page, 'home');
  check((await page.locator('text=OFFLINE').count()) === 0 && (await page.locator('text=Play your way').count()) === 0, `${tag}: no OFFLINE badge / tagline on the home screen`);
  await click(page, 'New Match'); await page.waitForSelector('[data-screen=setup]');
  check((await page.locator('.problem').innerText()).length > 0 && await page.getByRole('button', { name: 'Start game' }).isDisabled(), `${tag}: cannot start without a human profile`);
  const heads = await page.locator('.seatcard').allInnerTexts();
  check(['Seat 1', 'Top-left', 'Red'].every((t) => heads[0].includes(t)) && ['Seat 2', 'Top-right', 'Green'].every((t) => heads[1].includes(t)) && ['Seat 4', 'Bottom-left', 'Blue'].every((t) => heads[2].includes(t)) && ['Seat 3', 'Bottom-right', 'Yellow'].every((t) => heads[3].includes(t)), `${tag}: setup shows Seat 1, Seat 2 on top and Seat 4 (bottom-left) then Seat 3 (bottom-right) below, each with corner and colour`);
  await back(page); await click(page, 'Profiles'); await page.waitForSelector('[data-screen=profiles]');
  check((await page.locator('[data-profile]').count()) === 3, `${tag}: three permanent bot profiles listed`);
  check((await page.locator('.av-btn').count()) === 0, `${tag}: (avatar picker only inside the editor)`);
  await makeProfile(page, 'Asha', 0); await makeProfile(page, 'Ravi', 0, true);
  await page.getByRole('button', { name: 'New player' }).first().click(); check((await page.locator('.av-btn').count()) === 15, `${tag}: 15 built-in avatars`);
  const sq = await page.evaluate(() => { const a = document.querySelector('.avatar.big'); const r = a.getBoundingClientRect(); return [r.width, r.height, getComputedStyle(a).borderRadius]; });
  check(sq[0] === sq[1] && parseFloat(sq[2]) > 0 && parseFloat(sq[2]) < sq[0] / 2, `${tag}: avatars are squircles, not circles (${sq[2]})`);
  await back(page); await page.waitForSelector('[data-screen=profiles]'); await shot(page, 'profiles');
  const dim = await page.evaluate(() => { const i = document.querySelectorAll('[data-profile] .avatar img')[0]; return i ? [i.naturalWidth, i.src.length] : null; });
  check(dim && dim[0] === 256 && dim[1] < 150000, `${tag}: gallery photo stored as a sharp 256px square (${dim && dim[1]} chars)`);
  // bots editable, not deletable
  await page.locator('[data-profile=bot2]').click(); await page.waitForSelector('[data-screen=profile-edit]');
  check((await page.getByRole('button', { name: 'Delete' }).count()) === 0, `${tag}: bot profile has no delete button`);
  await page.getByLabel('Profile name').fill('Rex'); await page.locator('[data-avatar="9"]').click(); await click(page, 'Save'); await page.waitForSelector('[data-screen=profiles]');
  check((await page.locator('[data-profile=bot2]').innerText()).includes('Rex'), `${tag}: bot renamed`);
  await back(page); await page.waitForSelector('[data-screen=menu]');

  // setup: seats, constraints
  await click(page, 'New Match'); await page.waitForSelector('[data-screen=setup]');
  const names = await page.locator('.seatcard .occ-text b').allInnerTexts();
  check(names[0] === 'Asha' && names[1] === 'Bot 1' && names[3] === 'Rex' && names[2] === 'Bot 3', `${tag}: default seating Asha + bots (${names.join(',')})`);
  await page.locator('.seatcard[data-seat="2"] .seg button', { hasText: 'Human' }).click();
  check((await page.locator('.seatcard[data-seat="2"] .occ-text b').innerText()) === 'Ravi', `${tag}: second human auto-filled from profiles`);
  await page.locator('.seatcard[data-seat="1"] .seg button', { hasText: 'Bot' }).click(); await page.locator('.seatcard[data-seat="2"] .seg button', { hasText: 'Bot' }).click();
  check(await page.getByRole('button', { name: 'Start game' }).isDisabled(), `${tag}: zero humans is refused`);
  await page.locator('.seatcard[data-seat="1"] .seg button', { hasText: 'Human' }).click(); await page.locator('.seatcard[data-seat="2"] .seg button', { hasText: 'Human' }).click();
  await page.locator('.seatcard[data-seat="1"] .occupant').click(); await page.waitForSelector('[data-modal=pick]'); await shot(page, 'picker');
  check((await page.locator('[data-modal=pick] [data-profile][disabled]').count()) === 1, `${tag}: a seated profile cannot be picked twice`);
  await click(page, 'Close'); await shot(page, 'setup');
  await click(page, 'Start game'); await page.waitForSelector('canvas.board'); await page.waitForTimeout(900); await shot(page, 'game');

  // game screen
  const lay = await page.evaluate(() => { const q = (n) => document.querySelector(`.gp[data-seat="${n}"]`).getBoundingClientRect(); const b = document.querySelector('.boardwrap').getBoundingClientRect(); return { s1: q(1), s2: q(2), s3: q(3), s4: q(4), b }; });
  check(lay.s1.bottom <= lay.b.top && lay.s2.bottom <= lay.b.top && lay.s3.top >= lay.b.bottom - 1 && lay.s4.top >= lay.b.bottom - 1 && lay.s1.left < lay.s2.left && lay.s4.left < lay.s3.left, `${tag}: Seat 1 TL, Seat 2 TR above the board; Seat 4 BL, Seat 3 BR below`);
  check((await page.locator('.gp:not(.empty) .die').count()) === 4 && (await page.locator('.gp .die').count()) === 4, `${tag}: four dice, one inside each player panel`);
  check((await page.locator('text=Emote').count()) === 0 && (await page.getByLabel('Emotes').count()) === 0, `${tag}: no emotes`);
  check(await fits(page), `${tag}: everything fits the screen`);
  const bb = await page.locator('canvas.board').boundingBox();
  check(Math.abs(bb.width - bb.height) < 2 && bb.width > 600, `${tag}: board is square and large (${Math.round(bb.width)}px)`);
  const dpr = await page.evaluate(() => { const c = document.querySelector('canvas.board'); return [c.width, c.clientWidth, devicePixelRatio]; });
  check(dpr[0] >= dpr[1] * dpr[2] * 0.99, `${tag}: board canvas rendered at full device resolution (${dpr[0]}px for ${dpr[1]} css px @${dpr[2]}x)`);
  const first = await page.evaluate(() => __ludo.match.game.currentSeat);
  check(first === 2, `${tag}: Seat 1 (top-left, red) starts`);
  check((await page.locator('.gp.active').getAttribute('data-seat')) === '1', `${tag}: active panel highlighted`);
  await page.waitForSelector('.die.ready'); await page.locator('.die.ready').click({ force: true });
  await page.waitForFunction(() => document.querySelector('.die[data-last]'), null, { timeout: 5000 });
  const rolled = await page.evaluate(() => +document.querySelector('.die[data-last]').dataset.last);
  const rec = await page.evaluate(() => { const r = __ludo.dice.lifetime; return Object.entries(r).map(([k, v]) => [k, v.faces.reduce((a, b) => a + b, 0) + v.restricted.reduce((a, b) => a + b, 0)]); });
  check(rolled >= 1 && rolled <= 6 && rec.some(([, n]) => n >= 1), `${tag}: die shows ${rolled}; roll recorded per player ${JSON.stringify(rec.filter(([, n]) => n))}`);
  const pips = await page.evaluate(() => { const d = document.querySelector('.die[data-last]'); const v = +d.dataset.last; const f = d.querySelector(`.dface[data-face="${v}"]`); const cube = d.querySelector('.cube'); return { value: v, shown: f.querySelectorAll('i.p').length, sizes: [...f.querySelectorAll('i.p')].map((i) => i.offsetWidth), tf: cube.style.transform }; });
  check(pips.shown === pips.value && pips.sizes.every((w) => w >= 9), `${tag}: the rolled number is on the die's face (${pips.value} -> ${pips.shown} pips, ${pips.sizes[0]}px wide)`);
  const facing = await page.evaluate(() => { const d = document.querySelector('.die[data-last]'), v = +d.dataset.last, m = /rotateX\((-?[\d.]+)deg\) rotateY\((-?[\d.]+)deg\)/.exec(d.querySelector('.cube').style.transform); const want = { 1: [0, 0], 2: [-90, 0], 3: [0, -90], 4: [0, 90], 5: [90, 0], 6: [0, 180] }[v]; const mod = (x) => ((x % 360) + 360) % 360; return { ok: mod(+m[1]) === mod(want[0]) && mod(+m[2]) === mod(want[1]), x: +m[1], y: +m[2] }; });
  check(facing.ok, `${tag}: the 3D cube ends turned so the rolled face points at the player (rotateX ${facing.x}, rotateY ${facing.y})`);
  await shot(page, 'die-rolled');
  await page.waitForTimeout(600);
  const pct = await page.evaluate(() => [...document.querySelectorAll('.gp:not(.empty) .pct')].map((e) => e.textContent));
  check(pct.every((t) => /^\d+%$/.test(t)), `${tag}: route progress shown as % (${pct.join(',')})`);

  // pause, fairness inside the dialog, resume
  await page.getByLabel('Pause').click(); await page.waitForSelector('[data-modal=pause]'); await shot(page, 'pause');
  await click(page, 'Dice Fairness'); await page.waitForSelector('[data-screen=fairness]'); await shot(page, 'fairness');
  const txt = await page.locator('[data-screen=fairness]').innerText();
  check(/after two sixes in a row, the next roll is 1-5/.test(txt) && /Longest/i.test(txt) && /this match/i.test(txt) && !/Lifetime/.test(txt) && /median/.test(txt), `${tag}: pause fairness shows this match only (no Lifetime tab)`);
  await back(page); await page.waitForSelector('[data-modal=pause] h2'); await click(page, 'Sound & Feedback'); await page.waitForSelector('[data-screen=sound]'); await shot(page, 'sound'); await back(page);
  await click(page, 'Resume'); await page.waitForTimeout(300);
  // save & exit -> continue
  const before = await page.evaluate(() => JSON.stringify(__ludo.match.game.snapshot().progress));
  await page.getByLabel('Pause').click(); await click(page, 'Save & exit'); await page.waitForSelector('[data-screen=menu]');
  check((await page.locator('[data-continue]').count()) === 1, `${tag}: Continue Match offered after Save & exit`);
  await page.reload(); await page.waitForSelector('[data-screen=menu]');
  check((await page.locator('[data-continue]').count()) === 1, `${tag}: saved match survives a full restart`);
  await page.locator('[data-continue]').click(); await page.waitForSelector('canvas.board'); await page.waitForTimeout(500);
  const after = await page.evaluate(() => JSON.stringify(__ludo.match.game.snapshot().progress));
  check(before === after, `${tag}: resumed match has identical token positions`);
  await page.getByLabel('Pause').click(); await click(page, 'Abandon'); await page.waitForSelector('[data-screen=menu]');
  check((await page.locator('[data-continue]').count()) === 0 && (await page.evaluate(() => __ludo.data.stats.bot1.played)) === 0, `${tag}: abandoned match is cleared and not counted`);
  check((await page.evaluate(() => globalThis.__ludoBack())) === false, `${tag}: back button on home lets the app exit`);
}, '');

// ---------------------------------------------------------------- a whole game, stats, reset, appearance
await session(PAD, 'full-match', async (page, tag) => {
  await page.evaluate(() => { const a = __ludo; a.data.profiles.push({ id: 'ann1', name: 'Asha', avatar: { t: 'e', i: 0 } }, { id: 'raj1', name: 'Ravi', avatar: { t: 'e', i: 3 } }); a.data.stats.ann1 = { played: 0, wins: 0, ranks: [0, 0, 0, 0], captures: 0, timesCaptured: 0, tokensHome: 0, recent: [] }; a.data.stats.raj1 = JSON.parse(JSON.stringify(a.data.stats.ann1)); a.data.setup = [{ kind: 'human', profileId: 'ann1' }, { kind: 'human', profileId: 'raj1' }, { kind: 'bot', profileId: null }, { kind: 'bot', profileId: null }]; });
  await page.evaluate(() => { window.__toasts = 0; new MutationObserver((ms) => ms.forEach((r) => r.addedNodes.forEach((n) => { if (n.classList && (n.classList.contains('toast') || n.classList.contains('hint'))) window.__toasts++; }))).observe(document.body, { childList: true, subtree: true }); });
  await click(page, 'New Match'); await click(page, 'Start game');
  await page.waitForSelector('[data-modal=celebrate]', { timeout: 180000 });
  check((await page.locator('[data-modal=celebrate] .crown-wrap').count()) === 1 && (await page.locator('[data-modal=celebrate] .cel-av').count()) === 1, `${tag}: win celebration with crown and winner avatar`);
  await page.locator('[data-act=continue]').click(); await page.waitForSelector('[data-modal=results]');
  check((await page.evaluate(() => window.__toasts)) === 0, `${tag}: no centre notifications or hint text during a whole match`); await page.waitForTimeout(500); await shot(page, 'results');
  const st = await page.evaluate(() => { const d = __ludo.data; const ids = ['ann1', 'raj1', 'bot1', 'bot2']; return { m: d.match, h: d.history.length, played: ids.map((i) => d.stats[i].played), wins: ids.map((i) => d.stats[i].wins), ranks: ids.map((i) => d.stats[i].ranks.join('')), restricted: Object.values(d.dice).reduce((a, r) => a + r.restricted.reduce((x, y) => x + y, 0), 0), sixes: Object.values(d.dice).reduce((a, r) => a + r.faces[5], 0), rolls: Object.values(d.dice).reduce((a, r) => a + r.faces.reduce((x, y) => x + y, 0), 0) }; });
  check(st.m === null && st.h === 1 && st.played.every((n) => n === 1), `${tag}: one completed match recorded for all four players, humans and bots alike (${st.played})`);
  check(st.wins.reduce((a, b) => a + b, 0) === 1 && new Set(st.ranks).size === 4, `${tag}: exactly one winner and four distinct finishing places (${st.ranks})`);
  check(st.rolls > 200 && st.sixes > 20, `${tag}: ${st.rolls} rolls and ${st.sixes} sixes recorded for the fairness screen (restricted draws: ${st.restricted})`);
  const lbRows = await page.locator('table.lb tbody tr').count(), lbHead = await page.locator('table.lb thead').innerText(); check(lbRows === 4 && /kills/i.test(lbHead) && /killed/i.test(lbHead) && /k\/d/i.test(lbHead), `${tag}: match leaderboard lists 4 players with kills, killed and K/D`);
  await click(page, 'Home'); await page.waitForSelector('[data-screen=menu]');
  await click(page, 'Leaderboard'); await page.waitForSelector('[data-screen=leaderboard]'); await shot(page, 'leaderboard');
  const lb = await page.locator('table.lbtable tbody tr').allInnerTexts(), heads = await page.locator('table.lbtable thead th').allInnerTexts();
  check(lb.length === 5 && lb.some((t) => /Bot/.test(t)), `${tag}: leaderboard lists humans and bots together (${lb.length} rows)`);
  for (const col of ['Matches', 'Wins', 'Win / match', 'Kills', 'Deaths', 'Kills / match', 'Deaths / match', 'Kill / death', '#2', '#3', 'Lose', 'Lose / match']) check(heads.some((t) => t.toLowerCase().includes(col.toLowerCase())), `${tag}: leaderboard has the "${col}" column`);
  check(await page.evaluate(() => { const r = [...document.querySelectorAll('table.lbtable tbody tr')].map((tr) => tr.children[4].innerText); const v = r.map((t) => parseInt(t)); return v.every((x, i) => i === 0 || v[i - 1] >= x) && document.querySelector('th.sortable.on').dataset.sort === 'winPer'; }), `${tag}: default sort is win per match played, highest first`);
  await page.locator('th[data-sort=kills]').click(); check(await page.evaluate(() => { const v = [...document.querySelectorAll('table.lbtable tbody tr')].map((tr) => parseFloat(tr.children[5].innerText)); return v.every((x, i) => i === 0 || v[i - 1] >= x); }), `${tag}: tapping Kills sorts by kills`);
  await click(page, 'Stats'); await page.waitForSelector('[data-screen=stats]'); await shot(page, 'stats');
  await page.locator('[data-player=bot1]').click(); check((await page.locator('.herocard').innerText()).includes('Bot 1') && /Win breakdown/.test(await page.locator('[data-screen=stats]').innerText()) && /Kills and deaths/.test(await page.locator('[data-screen=stats]').innerText()), `${tag}: bot statistics selectable like any player, with win breakdown and kills/deaths`);
  check((await page.evaluate(() => globalThis.__ludoBack())) === true && (await page.locator('[data-screen=menu]').count()) === 1, `${tag}: Android back from statistics returns home`);
  await click(page, 'History'); await page.waitForSelector('[data-screen=history]'); await page.locator('details summary').first().click(); await shot(page, 'history');
  check((await page.locator('.hrow').count()) === 4, `${tag}: history entry expands to 4 participants`);
  check((await page.evaluate(() => globalThis.__ludoBack())) === true && (await page.locator('[data-screen=menu]').count()) === 1, `${tag}: Android back from a sub-screen returns home`);
  // reset keeps identity
  await click(page, 'Settings'); await page.waitForSelector('[data-screen=settings]'); await click(page, 'Reset statistics');
  const ids = await page.evaluate(() => ({ played: __ludo.data.stats.ann1.played, hist: __ludo.data.history.length, names: __ludo.data.profiles.map((p) => p.name).concat(__ludo.data.bots.map((b) => b.name)) }));
  check(ids.played === 0 && ids.hist === 0 && ids.names.join() === 'Asha,Ravi,Bot 1,Bot 2,Bot 3', `${tag}: reset clears numbers, keeps names/profiles/bots (${ids.names})`);
}, '?e2e=auto');

// ---------------------------------------------------------------- themes, appearance and glass
await session(PAD, 'appearance', async (page, tag) => {
  await page.evaluate(() => { const a = __ludo; a.data.profiles.push({ id: 'ann1', name: 'Asha', avatar: { t: 'e', i: 0 } }); a.data.stats.ann1 = { played: 4, wins: 2, ranks: [2, 1, 1, 0], captures: 5, timesCaptured: 2, tokensHome: 9, recent: [2, 1, 3, 1] }; a.persist(); });
  await sub(page, 'Themes'); await page.waitForSelector('[data-screen=appearance]');
  check((await page.locator('.themecard').count()) === 6, `${tag}: six themes`);
  const contrast = () => page.evaluate(() => { const cs = getComputedStyle(document.documentElement); const lum = (hex) => { const n = parseInt(hex.trim().slice(1), 16); const f = (v) => { v /= 255; return v <= .03928 ? v / 12.92 : ((v + .055) / 1.055) ** 2.4; }; return .2126 * f(n >> 16) + .7152 * f((n >> 8) & 255) + .0722 * f(n & 255); }; const a = lum(cs.getPropertyValue('--text')), b = lum(cs.getPropertyValue('--bg-b')), c = lum(cs.getPropertyValue('--bg-a')); const r = (x, y) => (Math.max(x, y) + .05) / (Math.min(x, y) + .05); return Math.min(r(a, b), r(a, c)); });
  const results = [];
  for (const mode of ['Light', 'Dark']) {
    await page.getByRole('button', { name: mode, exact: true }).click();
    for (let i = 0; i < 6; i++) { await page.locator(`[data-theme="${i}"]`).click(); await page.waitForTimeout(80); results.push([i, mode, await contrast()]); if (mode === 'Dark' || i === 0) await shot(page, `theme-${i}-${mode.toLowerCase()}`); }
  }
  check(results.every(([, , r]) => r >= 4.5), `${tag}: text contrast >= 4.5:1 on all 12 theme/appearance backgrounds (min ${Math.min(...results.map((x) => x[2])).toFixed(1)})`);
  await page.getByRole('button', { name: 'No glass' }).click(); check((await page.getByRole('button', { name: 'Frosted' }).count()) === 0 && (await page.getByLabel('Blur intensity').count()) === 0, `${tag}: Frosted/Liquid and the blur slider only appear once "Glass" is chosen`);
  await page.getByRole('button', { name: 'Glass', exact: true }).click(); await page.getByRole('button', { name: 'Liquid' }).click(); await page.waitForTimeout(100); await shot(page, 'glass-liquid');
  check(await page.evaluate(() => document.documentElement.classList.contains('glass-liquid')) && (await page.getByLabel('Liquid refraction').count()) === 0 && (await page.getByLabel('Blur intensity').count()) === 1 && (await page.getByLabel('Transparency').count()) === 1 && (await page.getByText('Progressive blur').count()) === 1, `${tag}: glass has Blur intensity, Transparency and a Progressive blur switch`);
  await page.getByLabel('Blur intensity').fill('32');
  const g = await page.evaluate(() => ({ blur: getComputedStyle(document.documentElement).getPropertyValue('--g-blur'), saved: __ludo.data.settings.glass }));
  check(g.blur === '32px' && g.saved.blur === 32, `${tag}: the blur slider applies live and is saved (${g.blur})`);
  check((await page.getByLabel('Blur intensity').getAttribute('min')) === '4', `${tag}: blur never goes below 4px (so glass never looks like a glitch)`);
  const bf = await page.evaluate(() => getComputedStyle(document.querySelector('.card.surface')).backdropFilter);
  check(/blur\(32px\)/.test(bf), `${tag}: surfaces really get the backdrop blur (${bf})`);
  await page.getByRole('button', { name: 'No glass' }).click(); await page.waitForTimeout(80);
  const bf2 = await page.evaluate(() => getComputedStyle(document.querySelector('.card.surface')).backdropFilter);
  check(bf2 === 'none', `${tag}: "No glass" removes the blur`);
  await page.getByRole('button', { name: 'Glass', exact: true }).click(); await page.getByRole('button', { name: 'Frosted' }).click(); await page.locator('.body').evaluate((b) => { b.style.maxHeight = '300px'; b.scrollTop = 50; }); await page.waitForTimeout(150);
  check(await page.evaluate(() => getComputedStyle(document.querySelector('.pblur')).display) === 'block', `${tag}: progressive blur appears once content scrolls under the header`);
  await page.evaluate(() => __ludo.nav.stats(__ludo.nav.home)); await page.waitForSelector('[data-screen=stats]'); await shot(page, 'stats-liquid-dark');
}, '', 2.67, 'dark');

// ---------------------------------------------------------------- small phone still works
await session({ width: 390, height: 844 }, 'phone', async (page, tag) => {
  await page.evaluate(() => { const a = __ludo; a.data.profiles.push({ id: 'ann1', name: 'Asha', avatar: { t: 'e', i: 0 } }); a.data.stats.ann1 = { played: 0, wins: 0, ranks: [0, 0, 0, 0], captures: 0, timesCaptured: 0, tokensHome: 0, recent: [] }; });
  await click(page, 'New Match'); await click(page, 'Start game'); await page.waitForSelector('canvas.board'); await page.waitForTimeout(800); await shot(page, 'game-phone');
  check(await fits(page), `${tag}: game fits a 390x844 phone`);
}, '', 2.75, 'light');


// ---------------------------------------------------------------- settings + sound manager + music
const SND = (n) => new URL(`./sounds/${n}`, import.meta.url).pathname;
await session(PAD, 'sound', async (page, tag) => {
  await page.evaluate(() => { __ludo.data.settings.glass.mode = 'none'; __ludo.applySettings(); });
  await click(page, 'Settings'); await page.waitForSelector('[data-screen=settings]');
  const st = await page.locator('[data-screen=settings]').innerText();
  check(!/Bot speed|Reduce motion|Vibration/i.test(st), `${tag}: no bot-speed / reduce-motion / vibration options in Settings`);
  await back(page); await sub(page, 'Sound & Feedback'); await page.waitForSelector('[data-screen=sound]');
  const t0 = await page.locator('[data-screen=sound]').innerText();
  check(!/Vibration/i.test(t0) && /Game sound/.test(t0) && /Music/.test(t0), `${tag}: Sound & Feedback has Game sound and Music, no vibration`);
  check((await page.locator('details.evcard').count()) === 13, `${tag}: 13 sound slots (every action)`);
  check((await page.getByLabel('Game volume').count()) === 1 && (await page.getByLabel('Music volume').count()) === 0, `${tag}: game volume slider shown, music volume hidden while music is off`);
  const defaults = await page.evaluate(() => ({ s: __ludo.data.settings, lv: __ludo.audioDebug.levels() }));
  check(defaults.s.gameSound === true && defaults.s.gameVolume === 80 && defaults.s.music === false && defaults.s.musicVolume === 40, `${tag}: defaults: game sound on 80%, music off 40%`);
  // volume + on/off really change the audio level
  await page.evaluate(() => window.__ludo.audioDebug && 0); await page.getByLabel('Game volume').fill('30');
  check(Math.abs((await page.evaluate(() => __ludo.audioDebug.levels().game)) - 0.3) < 0.01, `${tag}: game volume slider sets the level (0.3)`);
  await page.getByRole('switch', { name: /Game sound/ }).click();
  check((await page.evaluate(() => __ludo.audioDebug.levels().game)) === 0 && (await page.getByLabel('Game volume').count()) === 0, `${tag}: game sound off mutes and hides the slider`);
  await page.getByRole('switch', { name: /Game sound/ }).click(); await page.getByLabel('Game volume').fill('80');
  // music
  await page.getByRole('switch', { name: /Music/ }).click(); await page.getByLabel('Music volume').waitFor();
  await page.waitForFunction(() => __ludo.audioDebug.musicPlaying(), null, { timeout: 15000 });
  check(true, `${tag}: music starts when switched on`);
  await page.getByLabel('Music volume').fill('60'); check(Math.abs((await page.evaluate(() => __ludo.audioDebug.levels().music)) - 0.6) < 0.01, `${tag}: music volume slider sets the level`);
  await page.getByRole('switch', { name: /Music/ }).click(); check(!(await page.evaluate(() => __ludo.audioDebug.musicPlaying())), `${tag}: music stops when switched off`);
  const an = await page.evaluate(() => __ludo.audioDebug.analyseMusic());
  check(an.seconds === 24 && an.peak > 0.2 && an.peak <= 0.95 && an.rms > 0.02 && an.seam < an.maxStep * 4 + 0.01, `${tag}: built-in music is a 24 s loop, audible, not clipping, seamless (peak ${an.peak.toFixed(2)}, rms ${an.rms.toFixed(3)}, seam ${an.seam.toExponential(1)} vs max step ${an.maxStep.toExponential(1)})`);

  // built-in variants: four styles per event, chosen in the app
  const killCard = page.locator('details.evcard[data-event=kill]'); await killCard.locator('summary').click();
  check((await killCard.locator('[data-variant]').count()) === 4, `${tag}: four built-in sound styles for each event`);
  await page.locator('.body').evaluate((b) => { b.scrollTop = 420; }); const before = await page.locator('.body').evaluate((b) => b.scrollTop);
  await killCard.locator('[data-variant="3"]').click(); const after = await page.locator('.body').evaluate((b) => b.scrollTop);
  check(before > 200 && Math.abs(after - before) < 24, `${tag}: choosing a sound style keeps the page where it was (${before} -> ${after})`);
  await page.evaluate(() => { __ludo.audioDebug.trace.length = 0; }); await killCard.getByRole('button', { name: 'Play', exact: true }).click();
  const tr1 = (await page.evaluate(() => __ludo.audioDebug.trace.slice())).filter((t) => t.event === 'kill');
  check(tr1.length === 1 && tr1[0].kind === 'builtin' && tr1[0].variant === 3 && (await page.evaluate(() => __ludo.data.settings.variants.kill)) === 3, `${tag}: the chosen built-in style plays for Kill and is remembered`);
  // custom sounds: add several, random without repeats, built-in stops
  await killCard.locator('input[type=file]').setInputFiles([SND('beep1.wav'), SND('beep2.wav'), SND('beep3.wav')]);
  await page.waitForFunction(() => /3 of your sounds/.test(document.querySelector('details.evcard[data-event=kill]').innerText), null, { timeout: 15000 });
  check((await killCard.locator('[data-clip]').count()) === 3 && (await killCard.locator('[data-variant]').count()) === 0, `${tag}: 3 custom sounds added; the built-in style picker is replaced by the custom list`);
  await page.evaluate(() => { __ludo.audioDebug.trace.length = 0; });
  for (let i = 0; i < 60; i++) await killCard.getByRole('button', { name: 'Play', exact: true }).click();
  const tr2 = (await page.evaluate(() => __ludo.audioDebug.trace.slice())).filter((t) => t.event === 'kill');
  const ids = tr2.map((t) => t.id);
  check(tr2.length === 60 && tr2.every((t) => t.kind === 'custom') && new Set(ids).size === 3 && ids.every((x, i) => i === 0 || x !== ids[i - 1]), `${tag}: only custom sounds play, picked at random (all 3 used), never the same twice in a row`);
  // limits / bad files
  await killCard.locator('input[type=file]').setInputFiles([SND('long.wav'), SND('notaudio.txt')]);
  await page.waitForSelector('.problem'); const prob = await page.locator('.problem').innerText();
  check(/longer than 5 seconds/.test(prob) && /not a playable audio file/.test(prob), `${tag}: a 6 s clip and a non-audio file are refused with a clear message`);
  await page.locator('details.evcard[data-event=kill]').locator('input[type=file]').setInputFiles([SND('beep1.wav'), SND('beep2.wav'), SND('beep3.wav'), SND('beep1.wav'), SND('beep2.wav'), SND('beep3.wav')]);
  await page.waitForFunction(() => document.querySelectorAll('details.evcard[data-event=kill] [data-clip]').length === 8, null, { timeout: 15000 });
  await page.locator('details.evcard[data-event=kill]').locator('input[type=file]').count().then(() => {});
  check((await page.locator('details.evcard[data-event=kill]').innerText()).includes('Limit of 8'), `${tag}: limit of 8 sounds per event enforced`);
  // persists across a restart; delete restores the built-in sound
  await page.reload(); await page.waitForSelector('[data-screen=menu]'); await sub(page, 'Sound & Feedback'); await page.waitForSelector('[data-screen=sound]');
  await page.locator('details.evcard[data-event=kill] summary').click();
  check((await page.locator('details.evcard[data-event=kill] [data-clip]').count()) === 8, `${tag}: custom sounds survive an app restart`);
  for (let n = await page.locator('details.evcard[data-event=kill] [data-clip]').count(); n > 0; n--) { await page.locator('details.evcard[data-event=kill] [data-clip]').first().getByRole('button', { name: /Delete/ }).click(); await page.waitForFunction((k) => document.querySelectorAll('details.evcard[data-event=kill] [data-clip]').length === k, n - 1, { timeout: 10000 }); }
  await page.evaluate(() => { __ludo.audioDebug.trace.length = 0; }); await page.locator('details.evcard[data-event=kill]').getByRole('button', { name: 'Play', exact: true }).click();
  const tr3 = (await page.evaluate(() => __ludo.audioDebug.trace.slice())).filter((t) => t.event === 'kill');
  check(tr3.length === 1 && tr3[0].kind === 'builtin' && tr3[0].variant === 3, `${tag}: with all custom sounds removed the chosen built-in style plays again`);
  // events used by the game (including bots' moves) go through the sound system
  await page.evaluate(() => { __ludo.data.setup = [{ kind: 'human', profileId: null }, { kind: 'bot', profileId: null }, { kind: 'bot', profileId: null }, { kind: 'bot', profileId: null }]; });
  check(await page.getByLabel('Add sounds for Killed token lands in its yard').count() === 1 && await page.getByLabel('Add sounds for Turn change').count() === 1, `${tag}: every action has its own slot`);
}, '?e2e=1');


// ---------------------------------------------------------------- the killed-token animation: reverse path, then the yard
await session(PAD, 'kill-animation', async (page, tag) => {
  await page.evaluate(() => { const a = __ludo; a.data.profiles.push({ id: 'ann1', name: 'Manthan', avatar: { t: 'e', i: 0 } }); a.data.stats.ann1 = { played: 0, wins: 0, ranks: [0, 0, 0, 0], captures: 0, timesCaptured: 0, tokensHome: 0, recent: [] }; a.data.setup[0].profileId = 'ann1'; a.nav.startMatch(); });
  await page.waitForSelector('canvas.board');
  const res = await page.evaluate(() => new Promise((resolve) => {
    const m = __ludo.match, G = __ludo.geometry, seat = 3, token = 1, from = 24, slot = seat * 4 + token;
    const start = G.tokenPosition(seat, token, from); m.pos[slot].x = start.x; m.pos[slot].y = start.y;
    const samples = []; const t0 = performance.now(); let seen = false;
    const tick = () => { const p = m.pos[slot]; samples.push([p.x, p.y, p.lift, p.moving]); if (p.moving) seen = true; if ((!seen && performance.now() - t0 < 4000) || p.moving) requestAnimationFrame(tick); else finish(); };
    const finish = () => {
      const path = []; for (let s = from; s >= 0; s--) path.push(G.tokenPosition(seat, token, s)); const yard = G.yardSlot(seat, token);
      const nearest = (x, y) => { let best = 0, bd = 1e9; path.forEach((q, i) => { const d = Math.hypot(q.x - x, q.y - y); if (d < bd) { bd = d; best = i; } }); return [best, bd]; };
      const idx = samples.filter((s) => s[3]).map((s) => nearest(s[0], s[1])).filter(([, d]) => d < 0.4).map(([i]) => i);       // on-path samples (the slide into the yard is checked separately)
      const last = samples[samples.length - 1];
      resolve({ dur: performance.now() - t0, n: idx.length, first: idx[0], last: idx[idx.length - 1], monotonic: idx.every((v, i) => i === 0 || v >= idx[i - 1] - 1), visited: new Set(idx).size, steps: path.length, endsInYard: Math.hypot(last[0] - yard.x, last[1] - yard.y) < 0.05, notMoving: !last[3], maxLift: Math.max(...samples.map((s) => s[2])), trace: __ludo.audioDebug.trace.map((t) => t.event) });
    };
    __ludo.audioDebug.trace.length = 0; requestAnimationFrame(tick);
    m.killBatch([{ kind: 'TokenCaptured', seat: 2, token: 0, from, to: -1, otherSeat: seat, otherToken: token, value: 0 }]);
  }));
  check(res.monotonic && res.first <= 3 && res.last >= res.steps - 6 && res.visited >= 8, `${tag}: the killed token walks back along its own path (visited ${res.visited} of ${res.steps} squares, always moving backwards)`);
  check(res.endsInYard && res.notMoving, `${tag}: and finishes in its yard`);
  check(res.dur < 3700 && res.dur > 900, `${tag}: the whole trip takes ${Math.round(res.dur)} ms (slower than before: cap 2.9 s + kill pause)`);
  check(res.maxLift > 3, `${tag}: it hops smoothly (lift ${res.maxLift.toFixed(1)})`);
  check(['kill', 'killedLand'].every((e) => res.trace.includes(e)) && res.trace.indexOf('kill') < res.trace.indexOf('killedLand'), `${tag}: kill sound first, then the landing sound (${res.trace})`);
  await shot(page, 'kill-done');
}, '?e2e=real');

// ---------------------------------------------------------------- this round: panels, pause zone, timings, trail, yard pulse, progress
await session(PAD, 'round3', async (page, tag) => {
  await page.evaluate(() => { const a = __ludo; a.data.profiles.push({ id: 'ann1', name: 'Manthan', avatar: { t: 'e', i: 0 } }, { id: 'raj1', name: 'Aditya Kumar', avatar: { t: 'e', i: 3 } }); a.data.stats.ann1 = { played: 0, wins: 0, ranks: [0, 0, 0, 0], captures: 0, timesCaptured: 0, tokensHome: 0, recent: [] }; a.data.stats.raj1 = JSON.parse(JSON.stringify(a.data.stats.ann1)); a.data.setup = [{ kind: 'human', profileId: 'ann1' }, { kind: 'human', profileId: 'raj1' }, { kind: 'bot', profileId: null }, { kind: 'bot', profileId: null }]; a.nav.startMatch(); });
  await page.waitForSelector('.die.ready'); await page.waitForTimeout(500);
  check(await page.evaluate(() => !document.querySelector('.gtop') && !document.querySelector('.gtitle') && !document.querySelector('.hint') && !document.querySelector('.toast') && !document.querySelector('.iconbtn[aria-label=Pause]')), `${tag}: no LUDO title, no visible pause button, no hint text, no toast during a match`);
  const pz = await page.evaluate(() => { const z = document.querySelector('.pausezone').getBoundingClientRect(), b = document.querySelector('canvas.board').getBoundingClientRect(); return { dx: Math.abs(z.x + z.width / 2 - (b.x + b.width / 2)), dy: Math.abs(z.y + z.height / 2 - (b.y + b.height / 2)), frac: z.width / b.width, bg: getComputedStyle(document.querySelector('.pausezone')).backgroundColor, border: getComputedStyle(document.querySelector('.pausezone')).borderTopWidth }; });
  check(pz.dx < 3 && pz.dy < 3 && pz.frac < 0.25 && pz.frac > 0.08 && pz.bg === 'rgba(0, 0, 0, 0)' && pz.border === '0px', `${tag}: an invisible pause tap-area sits on the centre of the board (${(pz.frac * 100).toFixed(0)}% of its width)`);
  await page.locator('.pausezone').click(); await page.waitForSelector('[data-modal=pause]'); await click(page, 'Resume'); await page.waitForTimeout(150);
  // panel layout: die on the outer edge; name centred above a bar; avatar beside the bar; the box hugs its content; equal spacing around the die
  const pl = await page.evaluate(() => [1, 2, 3, 4].map((no) => { const p = document.querySelector(`.gp[data-seat="${no}"]`), r = (e) => e.getBoundingClientRect(), P = r(p), d = r(p.querySelector('.die')), av = r(p.querySelector('.avatar')), nm = r(p.querySelector('.gname')), bar = r(p.querySelector('.pbar')), flag = r(p.querySelector('.flag')), left = no === 1 || no === 4; const outer = left ? d.left - P.left : P.right - d.right; return { no, dieOuter: left ? d.left < av.left : d.left > av.left, nameCentre: Math.abs(nm.x + nm.width / 2 - (bar.x + bar.width / 2)), nameAbove: nm.bottom <= bar.top + 1, dieToBar: left ? bar.left - d.right : d.left - bar.right, avToBar: left ? av.left - bar.right : bar.left - av.right, panelFrac: P.width / document.querySelector('canvas.board').getBoundingClientRect().width, gaps: [d.top - P.top, P.bottom - d.bottom, outer], flagInside: flag.left >= bar.left && flag.right <= bar.right && flag.top >= bar.top && flag.bottom <= bar.bottom }; }));
  check(pl.every((q) => q.dieOuter && q.nameCentre < 3 && q.nameAbove && q.dieToBar >= 8 && q.dieToBar <= 22 && q.avToBar >= 8 && q.avToBar <= 22 && q.panelFrac < 0.5), `${tag}: panels hug their content: die on the outer edge, bar + name next to it, avatar beside them ${JSON.stringify(pl.map((q) => [Math.round(q.dieToBar), Math.round(q.avToBar), Math.round(q.panelFrac * 100)]))}`);
  check(pl.every((q) => Math.max(...q.gaps) - Math.min(...q.gaps) <= 3.5 && q.gaps[0] >= 10), `${tag}: equal space above, below and beside the die inside every panel ${JSON.stringify(pl.map((q) => q.gaps.map(Math.round)))}`);
  check(pl.every((q) => q.flagInside), `${tag}: the flag sits inside the progress bar without overlapping its edge`);
  // dice: viewed straight on after the roll, and inside the panel
  await page.locator('.die.ready').click({ force: true }); await page.waitForFunction(() => document.querySelector('.die[data-last]'), null, { timeout: 8000 }); await page.waitForTimeout(500);
  const dice = await page.evaluate(() => { const d = document.querySelector('.die[data-last]'), p = d.closest('.gp'), r = d.getBoundingClientRect(), P = p.getBoundingClientRect(), sc = getComputedStyle(d.querySelector('.scene')).transform; return { inside: r.left >= P.left + 2 && r.right <= P.right - 2 && r.top >= P.top + 2 && r.bottom <= P.bottom - 2, tilt: sc, w: r.width, panelH: P.height }; });
  check(dice.tilt === 'none' && dice.inside, `${tag}: after the roll the die faces the player straight on and stays inside its panel (${Math.round(dice.w)}px in a ${Math.round(dice.panelH)}px panel)`);
  // progress: 100% only when all four coins are home
  const prog = await page.evaluate(() => { const m = __ludo.match, g = m.game, seat = 0; const save = g.progress.slice(); const read = () => document.querySelector('.gp[data-seat="3"] .pct').textContent; const out = []; for (let t = 0; t < 3; t++) g.progress[seat * 4 + t] = 56; g.progress[seat * 4 + 3] = 55; out.push(read()); g.progress[seat * 4 + 3] = 56; out.push(read()); g.progress = save; return { out }; });
  await page.waitForTimeout(300);
  const pr2 = await page.evaluate(() => { const m = __ludo.match, g = m.game; const save = g.progress.slice(); for (let t = 0; t < 3; t++) g.progress[t] = 56; g.progress[3] = 55; return new Promise((res) => setTimeout(() => { const a = document.querySelector('.gp[data-seat="3"] .pct').textContent; g.progress[3] = 56; setTimeout(() => { const b = document.querySelector('.gp[data-seat="3"] .pct').textContent; g.progress = save; res([a, b]); }, 150); }, 150)); });
  check(pr2[0] === '99%' && pr2[1] === '100%', `${tag}: progress shows 99% with three coins home and the fourth one square short, 100% only with all four home (${pr2})`);
  void prog;
  // yard pulse: the current player's yard changes brightness over time
  const pulse = await page.evaluate(async () => { const cv = document.querySelector('canvas.boardfx'), ctx = cv.getContext('2d'), S = cv.width, vals = [], at = { 2: [0.035, 0.2], 3: [0.965, 0.2], 0: [0.965, 0.8], 1: [0.035, 0.8] }[__ludo.match.game.currentSeat]; for (let i = 0; i < 8; i++) { const d = ctx.getImageData(Math.round(S * at[0]), Math.round(S * at[1]), 1, 1).data; vals.push(d[3]); await new Promise((r) => setTimeout(r, 250)); } return { vals, range: Math.max(...vals) - Math.min(...vals) }; });
  check(pulse.range > 20, `${tag}: the home corner of the player on turn pulses (brightness range ${pulse.range})`);
  // step animation is slower (about 190 ms a square) and leaves a trail
  const walk = await page.evaluate(async () => { const m = __ludo.match, seat = 0, token = 0, G = __ludo.geometry; const st = G.tokenPosition(seat, token, 4); m.pos[seat * 4 + token].x = st.x; m.pos[seat * 4 + token].y = st.y; const t0 = performance.now(); let maxTrail = 0; const iv = setInterval(() => { maxTrail = Math.max(maxTrail, m.trails.length); }, 16); await m.walk(seat, token, 4, 8); clearInterval(iv); return { ms: performance.now() - t0, maxTrail }; });
  check(walk.ms >= 4 * 170 && walk.ms < 4 * 330, `${tag}: a coin takes ~190 ms per square (4 squares in ${Math.round(walk.ms)} ms)`);
  check(walk.maxTrail >= 6, `${tag}: a moving coin leaves a trail (${walk.maxTrail} points)`);
  await shot(page, 'round3-game');
}, '?e2e=real');

// ---------------------------------------------------------------- backgrounds: menu pictures, rotation, live wallpapers, light/dark
await session(PAD, 'backgrounds', async (page, tag) => {
  await page.evaluate(() => { const a = __ludo; a.data.profiles.push({ id: 'ann1', name: 'Manthan', avatar: { t: 'e', i: 0 } }); a.data.stats.ann1 = { played: 0, wins: 0, ranks: [0, 0, 0, 0], captures: 0, timesCaptured: 0, tokensHome: 0, recent: [] }; a.data.setup[0].profileId = 'ann1'; });
  await sub(page, 'Themes'); await page.waitForSelector('[data-screen=appearance]');
  check((await page.locator('.bgtile').count()) === 10 && (await page.locator('[data-live]').count()) === 10, `${tag}: 9 menu pictures + theme default, 9 live wallpapers + theme default`);
  const kind = () => page.evaluate(() => __ludo.bgDebug().kind);
  const themeKinds = []; for (let i = 0; i < 6; i++) { await page.locator(`[data-theme="${i}"]`).click(); themeKinds.push(await kind()); }
  check(new Set(themeKinds).size === 6, `${tag}: each of the six themes has its own picture (${themeKinds})`);
  await page.locator('[data-bg="mountains"]').click(); check((await kind()) === 'mountains' && (await page.evaluate(() => __ludo.data.settings.bg.kind)) === 'mountains', `${tag}: choosing a menu picture applies and saves it`);
  const svgs = {}; for (const mode of ['Light', 'Dark']) { await page.getByRole('button', { name: mode, exact: true }).click(); svgs[mode] = await page.evaluate(() => document.querySelector('#bg .bgart svg').outerHTML); }
  check(svgs.Light !== svgs.Dark && svgs.Light.length > 800, `${tag}: the picture is redrawn for light and dark mode`);
  // every picture renders in both modes
  const bad = await page.evaluate(async () => { const out = []; const s = __ludo.data.settings; for (const mode of ['light', 'dark']) for (const k of ['crowns', 'city', 'mountains', 'forest', 'aurora', 'ocean', 'dunes', 'orbs', 'plain']) { s.appearance = mode; s.bg.kind = k; __ludo.applySettings(); await new Promise((r) => setTimeout(r, 30)); const el = document.querySelector('#bg .bgart svg'); if (!el || el.querySelectorAll('rect,path,circle').length < 3 || __ludo.bgDebug().kind !== k) out.push(`${mode}/${k}`); } return out; });
  check(bad.length === 0, `${tag}: all 9 pictures render in light and dark ${bad.join(',')}`);
  // rotation on every screen, not in a match
  await page.evaluate(() => { const s = __ludo.data.settings; s.appearance = 'dark'; s.bg.kind = 'theme'; s.bg.rotate = false; __ludo.applySettings(); __ludo.nav.appearance(__ludo.nav.home); });
  await page.getByRole('switch', { name: /Change on every screen/ }).click();
  const seen = []; for (const f of ['profiles', 'stats', 'history', 'settings', 'fairness']) { await page.evaluate((fn) => __ludo.nav[fn](__ludo.nav.home), f); seen.push(await kind()); }
  check(new Set(seen).size >= 4 && seen.every((k, i) => i === 0 || k !== seen[i - 1]), `${tag}: with "change on every screen" each new screen gets a different picture (${seen})`);
  // live wallpapers
  await page.evaluate(() => { const s = __ludo.data.settings; s.bg.rotate = false; s.bg.game = 'live'; s.bg.live = 'theme'; __ludo.applySettings(); __ludo.nav.startMatch(); });
  await page.waitForSelector('canvas.board'); await page.waitForTimeout(700);
  const lv = await page.evaluate(() => { const c = document.querySelector('#bg canvas.bglive'), ctx = c.getContext('2d'), d = ctx.getImageData(0, 0, c.width, c.height).data; let sum = 0, sq = 0, n = 0; for (let i = 0; i < d.length; i += 40) { const v = d[i] + d[i + 1] + d[i + 2]; sum += v; sq += v * v; n++; } return { shown: getComputedStyle(c).display, running: __ludo.bgDebug().live, mean: sum / n, sd: Math.sqrt(sq / n - (sum / n) ** 2) }; });
  check(lv.shown === 'block' && lv.running && lv.sd > 8, `${tag}: a live wallpaper runs behind the match (variation ${lv.sd.toFixed(0)})`);
  const frames = await page.evaluate(async () => { const c = document.querySelector('#bg canvas.bglive'), ctx = c.getContext('2d'); const a = ctx.getImageData(0, 0, c.width, c.height).data.slice(0, 40000); await new Promise((r) => setTimeout(r, 900)); const b = ctx.getImageData(0, 0, c.width, c.height).data.slice(0, 40000); let diff = 0; for (let i = 0; i < a.length; i++) diff += Math.abs(a[i] - b[i]); return diff; });
  check(frames > 2000, `${tag}: the live wallpaper actually moves (frame difference ${frames})`);
  // every live wallpaper, light and dark, brightness follows the mode
  const live = await page.evaluate(async () => { const out = {}; const s = __ludo.data.settings; for (const mode of ['light', 'dark']) for (const k of ['aurora', 'orbs', 'stars', 'snow', 'fireflies', 'waves', 'flow']) { s.appearance = mode; s.bg.live = k; __ludo.applySettings(); await new Promise((r) => setTimeout(r, 160)); const c = document.querySelector('#bg canvas.bglive'), d = c.getContext('2d').getImageData(0, 0, c.width, c.height).data; let sum = 0, n = 0, sq = 0; for (let i = 0; i < d.length; i += 40) { const v = d[i] + d[i + 1] + d[i + 2]; sum += v; sq += v * v; n++; } out[`${mode}/${k}`] = [sum / n, Math.sqrt(sq / n - (sum / n) ** 2), __ludo.bgDebug().live]; } return out; });
  const ks = Object.keys(live), allRun = ks.every((k) => live[k][2] && live[k][1] > 3);
  const lightBrighter = ['aurora', 'orbs', 'stars', 'snow', 'fireflies', 'waves', 'flow'].every((k) => live[`light/${k}`][0] > live[`dark/${k}`][0]);
  check(allRun && lightBrighter, `${tag}: all 7 live wallpapers render, and each is brighter in light mode than in dark mode`);
  // static option during a match, and leaving the match stops the live wallpaper
  await page.evaluate(() => { const s = __ludo.data.settings; s.bg.game = 'static'; __ludo.applySettings(); });
  check(!(await page.evaluate(() => __ludo.bgDebug().live)) && (await page.evaluate(() => getComputedStyle(document.querySelector('#bg canvas.bglive')).display)) === 'none', `${tag}: "Static picture" turns the live wallpaper off during a match`);
  await page.evaluate(() => { const s = __ludo.data.settings; s.bg.game = 'live'; __ludo.applySettings(); });
  await page.evaluate(() => __ludo.nav.home()); await page.waitForSelector('[data-screen=menu]');
  check(!(await page.evaluate(() => __ludo.bgDebug().live)), `${tag}: leaving the match stops the live wallpaper`);
  await shot(page, 'backgrounds-themes');
}, '?e2e=1');

// ---------------------------------------------------------------- board drawing details, measured from the real canvas pixels
await session(PAD, 'board-pixels', async (page, tag) => {
  await page.evaluate(() => { const a = __ludo; a.data.profiles.push({ id: 'ann1', name: 'Manthan', avatar: { t: 'e', i: 0 } }); a.data.stats.ann1 = { played: 0, wins: 0, ranks: [0, 0, 0, 0], captures: 0, timesCaptured: 0, tokensHome: 0, recent: [] }; a.data.setup[0].profileId = 'ann1'; a.nav.startMatch(); });
  await page.waitForSelector('canvas.board'); await page.waitForTimeout(500);
  const r = await page.evaluate(async () => {
    const G = __ludo.geometry, m = __ludo.match, cv = document.querySelector('canvas.board'), ctx = cv.getContext('2d'), S = cv.width, c = __ludo.geometry.geom(S).c, pad = __ludo.geometry.geom(S).pad, out = {};
    const px = (x, y) => { const d = ctx.getImageData(Math.round(x), Math.round(y), 1, 1).data; return [d[0], d[1], d[2]]; };
    const isWhite = (p) => p[0] > 235 && p[1] > 235 && p[2] > 235;
    m.stop(); await new Promise((r) => setTimeout(r, 50)); m.alive = true; m.paused = false;
    // only four stars on the board: the start squares carry none
    out.noStarOnStart = [0, 13, 26, 39].every((i) => { const cc = G.ringCell(i), q = G.toScreen(S, cc.x, cc.y); const im2 = ctx.getImageData(Math.round(q.x - c * 0.3), Math.round(q.y - c * 0.3), Math.round(c * 0.6), Math.round(c * 0.6)).data; let lightPx = 0; for (let k = 0; k < im2.length; k += 4) if (im2[k] > 240 && im2[k + 1] > 240 && im2[k + 2] > 240) lightPx++; return lightPx < 20; });
    // yard of seat 1 (engine 2, top-left): band thickness 1.15 cells, white inside; empty spot shows a coloured disc
    out.band = [isWhite(px(pad + c * 1.0, pad + c * 2.5)), isWhite(px(pad + c * 1.3, pad + c * 2.5))];                                    // colour band | white square
    const g = m.game; g.progress[8] = 0; m.syncPositions();                                                       // coin 0 of engine seat 2 leaves its yard
    const sp = G.toScreen(S, ...Object.values(G.yardSlot(2, 0)));
    await new Promise((r) => setTimeout(r, 400));
    out.emptySpot = px(sp.x, sp.y + c * 0.0); out.emptyWhite = isWhite(out.emptySpot);
    const sp1 = G.toScreen(S, ...Object.values(G.yardSlot(2, 1))); out.coinSpot = px(sp1.x + c * 0.43, sp1.y);      // the edge of a yard coin lies inside its disc, not on white
    // arrows: bounding box of the arrow colour is centred in its own square and has a margin
    out.arrows = [0, 1, 2, 3].map((s) => { const q = G.rotate(0, 7, s), P = G.toScreen(S, q.x, q.y), x0 = Math.round(P.x - c / 2), y0 = Math.round(P.y - c / 2), W = Math.round(c), im = ctx.getImageData(x0, y0, W, W).data; let minx = 1e9, maxx = -1, miny = 1e9, maxy = -1; for (let y = 0; y < W; y++) for (let x = 0; x < W; x++) { const i = (y * W + x) * 4, r0 = im[i], g0 = im[i + 1], b0 = im[i + 2]; if (Math.max(r0, g0, b0) - Math.min(r0, g0, b0) > 70 && x > c * 0.08 && x < c * 0.92 && y > c * 0.08 && y < c * 0.92) { minx = Math.min(minx, x); maxx = Math.max(maxx, x); miny = Math.min(miny, y); maxy = Math.max(maxy, y); } } return { cx: ((minx + maxx) / 2) / c, cy: ((miny + maxy) / 2) / c, w: (maxx - minx) / c, h: (maxy - miny) / c, margin: Math.min(minx, miny, W - maxx, W - maxy) / c }; });
    // a coin on a plain ring square keeps clear of the square's borders
    const cell = G.tokenPosition(2, 2, 3), P = G.toScreen(S, cell.x, cell.y); g.progress[10] = 3; m.syncPositions(); await new Promise((r) => setTimeout(r, 500));
    const comp = document.createElement('canvas'); comp.width = comp.height = S; const cc2 = comp.getContext('2d'); cc2.fillStyle = '#fff'; cc2.fillRect(0, 0, S, S); cc2.drawImage(cv, 0, 0); cc2.drawImage(document.querySelector('canvas.boardfx'), 0, 0);
    const x0 = Math.round(P.x - c / 2), y0 = Math.round(P.y - c / 2), W = Math.round(c), im = cc2.getImageData(x0, y0, W, W).data; let minx = 1e9, maxx = -1, miny = 1e9, maxy = -1;
    for (let y = Math.round(c * 0.06); y < W - c * 0.06; y++) for (let x = Math.round(c * 0.06); x < W - c * 0.06; x++) { const i = (y * W + x) * 4; if (!(im[i] > 225 && im[i + 1] > 225 && im[i + 2] > 225)) { minx = Math.min(minx, x); maxx = Math.max(maxx, x); miny = Math.min(miny, y); maxy = Math.max(maxy, y); } }
    out.coin = { w: (maxx - minx) / c, h: (maxy - miny) / c, margin: Math.min(minx, miny, W - maxx, W - maxy) / c };
    return out;
  });
  check(!r.band[0] && r.band[1], `${tag}: the yard's coloured band is about 1.15 cells thick, white inside`);
  check(!r.emptyWhite && r.coinSpot && !(r.coinSpot[0] > 235 && r.coinSpot[1] > 235 && r.coinSpot[2] > 235), `${tag}: a coin spot left empty stays visible as a coloured disc`);
  check(r.arrows.every((a) => Math.abs(a.cx - 0.5) < 0.04 && Math.abs(a.cy - 0.5) < 0.04 && a.margin >= 0.1 && a.w < 0.8 && a.h < 0.8), `${tag}: every arrow is centred in its own square with a margin ${JSON.stringify(r.arrows.map((a) => [a.cx.toFixed(2), a.cy.toFixed(2), a.margin.toFixed(2)]))}`);
  check(r.coin.margin >= 0.06 && r.coin.w < 0.85 && r.coin.w > 0.6, `${tag}: a coin on a square keeps clear of the borders (margin ${r.coin.margin.toFixed(2)} cell, ${r.coin.w.toFixed(2)} wide)`);
  check(r.noStarOnStart, `${tag}: start squares show no star`);
  await shot(page, 'board-pixels');
}, '?e2e=real');

// ---------------------------------------------------------------- layout sweep: every screen, plain and inside the pause dialog, tablet + phone
const SEED = () => {
  const a = __ludo, e = () => ({ played: 5, wins: 2, ranks: [2, 1, 1, 1], captures: 6, timesCaptured: 3, tokensHome: 12, recent: [1, 3, 2, 4, 1] });
  a.data.profiles.push({ id: 'ann1', name: 'Manthan', avatar: { t: 'e', i: 0 } }, { id: 'raj1', name: 'Aditya Kumar', avatar: { t: 'e', i: 3 } }, { id: 'sam1', name: 'Samantha', avatar: { t: 'e', i: 5 } }, { id: 'lee1', name: 'Leelavathi', avatar: { t: 'e', i: 8 } });
  for (const id of ['ann1', 'raj1', 'sam1', 'lee1', 'bot1', 'bot2', 'bot3']) { a.data.stats[id] = e(); a.data.dice[id] = { faces: [20, 22, 18, 19, 21, 17], restricted: [1, 0, 1, 0, 1], longestGap: 13, currentGap: 2 }; }
  a.data.matchups['ann1>bot1'] = 3; a.data.matchups['bot1>ann1'] = 2;
  a.data.history.push({ at: Date.now(), ranking: [{ id: 'ann1', name: 'Manthan', bot: false, seat: 1, captures: 4 }, { id: 'bot1', name: 'Bot 1', bot: true, seat: 2, captures: 2 }, { id: 'raj1', name: 'Aditya Kumar', bot: false, seat: 3, captures: 1 }, { id: 'bot2', name: 'Bot 2', bot: true, seat: 4, captures: 0 }] });
  a.dice.session.ann1 = JSON.parse(JSON.stringify(a.data.dice.ann1)); a.data.setup = [{ kind: 'human', profileId: 'ann1' }, { kind: 'human', profileId: 'raj1' }, { kind: 'bot', profileId: null }, { kind: 'bot', profileId: null }];
};
const overflow = (page) => page.evaluate(() => {
  const bad = [], vw = innerWidth;
  if (document.documentElement.scrollWidth > vw + 1) bad.push('page scrolls sideways');
  const skip = (el) => el.closest('.chips.scroll, .thumb, svg');
  for (const el of document.querySelectorAll('.screen,.body,.card,.surface,.modal .card,.seatcard,.gp,.tile,.hero')) { if (el.scrollWidth > el.clientWidth + 1 && getComputedStyle(el).overflowX !== 'auto' && !skip(el)) bad.push(`${el.className.slice(0, 30)} overflows (${el.scrollWidth}>${el.clientWidth})`); }
  for (const el of document.querySelectorAll('.screen *,.modal *,.game *')) { if (skip(el)) continue; const r = el.getBoundingClientRect(); if (r.width > 0 && (r.right > vw + 1 || r.left < -1) && getComputedStyle(el).position !== 'fixed') { bad.push(`${el.tagName}.${String(el.className).slice(0, 24)} outside screen (${Math.round(r.left)}..${Math.round(r.right)})`); break; } }
  const card = document.querySelector('.modal .card'); if (card) { const cr = card.getBoundingClientRect(); for (const el of card.querySelectorAll('*')) { if (el.closest('.chips.scroll, .thumb, svg')) continue; const r = el.getBoundingClientRect(); if (r.width > 0 && (r.right > cr.right + 1 || r.left < cr.left - 1)) { bad.push(`${el.tagName}.${String(el.className).slice(0, 24)} sticks out of the dialog`); break; } } }
  for (const [sel, what] of [['.avatar', 'avatar'], ['.pbar', 'progress bar'], ['.swatch', 'theme swatch'], ['.ring svg,.ringcard svg', 'ring chart']]) for (const el of document.querySelectorAll(sel)) { const r = el.getBoundingClientRect(); if (r.width < 4 || r.height < 4) { bad.push(`${what} has no size`); break; } }
  for (const d of document.querySelectorAll('.die')) { const v = +d.dataset.value; if (!v) continue; const f = d.querySelector(`.dface[data-face="${v}"]`); if (f.querySelectorAll('i.p').length !== v) bad.push('die pips missing'); for (const i of f.querySelectorAll('i.p')) if (i.offsetWidth < 6) { bad.push('die pip invisible'); break; } }
  return bad;
});
for (const [vp, label, scale] of [[PAD, 'tablet', 2.67], [{ width: 390, height: 844 }, 'phone', 2.75], [{ width: 360, height: 640 }, 'small-phone', 2]]) {
  await session(vp, `sweep-${label}`, async (page, tag) => {
    await page.evaluate(SEED); await page.evaluate(() => __ludo.nav.home());
    const screens = [['home', () => __ludo.nav.home()], ['setup', () => __ludo.nav.setup()], ['profiles', () => __ludo.nav.profiles(__ludo.nav.home)], ['profile-edit', () => __ludo.nav.profileEdit(__ludo.data.profiles[0], __ludo.nav.home)], ['bot-edit', () => __ludo.nav.profileEdit(__ludo.data.bots[0], __ludo.nav.home, true)],
      ['stats', () => __ludo.nav.stats(__ludo.nav.home)], ['fairness', () => __ludo.nav.fairness(__ludo.nav.home)], ['appearance', () => __ludo.nav.appearance(__ludo.nav.home)], ['sound', () => __ludo.nav.soundFeedback(__ludo.nav.home)], ['settings', () => __ludo.nav.settings(__ludo.nav.home)], ['history', () => __ludo.nav.history()]];
    for (const [name, fn] of screens) { await page.evaluate(fn); await page.waitForTimeout(120); const bad = await overflow(page); check(bad.length === 0, `${tag}: ${name} lays out cleanly ${bad.join('; ')}`); if (label === 'tablet') await shot(page, `sweep-${name}`); }
    for (const t of ['light', 'dark']) for (let th = 0; th < 6; th += 5) { await page.evaluate(([t2, th2]) => { const s = __ludo.data.settings; s.appearance = t2; s.theme = th2; s.glass.mode = 'liquid'; __ludo.applySettings(); __ludo.nav.stats(__ludo.nav.home); }, [t, th]); await page.waitForTimeout(100); const bad = await overflow(page); check(bad.length === 0, `${tag}: stats in ${t}/theme ${th}/liquid glass lays out cleanly ${bad.join('; ')}`); }
    await page.evaluate(() => { __ludo.nav.setup(); }); await page.getByRole('button', { name: 'Start game' }).click(); await page.waitForSelector('canvas.board'); await page.waitForSelector('.die.ready'); await page.locator('.die.ready').click({ force: true });
    await page.waitForFunction(() => document.querySelector('.die[data-last]'), null, { timeout: 5000 }); await page.waitForTimeout(500);
    let bad = await overflow(page); check(bad.length === 0, `${tag}: game screen after a roll lays out cleanly ${bad.join('; ')}`);
    for (const [name, open] of [['fairness', 'Dice Fairness'], ['sound', 'Sound & Feedback'], ['appearance', 'Themes']]) {
      await page.getByLabel('Pause').click(); await page.waitForSelector('[data-modal=pause]'); await page.getByRole('button', { name: open }).click(); await page.waitForTimeout(200);
      bad = await overflow(page); check(bad.length === 0, `${tag}: ${name} inside the pause dialog lays out cleanly ${bad.join('; ')}`); if (label === 'tablet') await shot(page, `pause-${name}`);
      await page.locator('.modal .head .iconbtn').first().click(); await page.waitForSelector('[data-modal=pause] h2'); await page.getByRole('button', { name: 'Resume' }).click(); await page.waitForTimeout(150);
    }
  }, '', scale, 'dark');
}

// ---------------------------------------------------------------- round 5: equal cells, coin shapes, dice themes, setup extras
await session(PAD, 'round5', async (page, tag) => {
  // setup: typed name becomes a saved profile; coins & dice panel
  await page.evaluate(() => { const a = __ludo; a.data.profiles.push({ id: 'ann1', name: 'Asha', avatar: { t: 'e', i: 0 }, style: { coin: 0, dice: 0 } }); a.data.stats.ann1 = { played: 0, wins: 0, ranks: [0, 0, 0, 0], captures: 0, timesCaptured: 0, tokensHome: 0, recent: [] }; a.data.setup = [{ kind: 'human', profileId: 'ann1' }, { kind: 'bot', profileId: null }, { kind: 'bot', profileId: null }, { kind: 'bot', profileId: null }]; a.persist(); });
  await click(page, 'New Match'); await page.waitForSelector('[data-screen=setup]');
  check((await page.locator('[data-panel=style] [data-coin]').count()) === 5 && (await page.locator('[data-panel=style] [data-dice]').count()) === 6, `${tag}: setup offers 5 coin shapes and 6 dice themes`);
  await page.locator('[data-panel=style] [data-coin="3"]').click(); await page.locator('[data-panel=style] [data-dice="4"]').click();
  check(await page.evaluate(() => { const st = __ludo.data.profiles[0].style; return st.coin === 3 && st.dice === 4; }), `${tag}: coin and dice choice are saved on the player's profile`);
  await shot(page, 'setup-style');
  await page.locator('.seatcard[data-seat="2"] .seg button', { hasText: 'Human' }).click(); await page.locator('.seatcard[data-seat="2"] .occupant').click(); await page.waitForSelector('[data-modal=pick]');
  await page.locator('[data-field=typed-name]').fill('Zed'); await page.locator('.typed button').click(); await page.waitForTimeout(150);
  check(await page.evaluate(() => __ludo.data.profiles.some((p) => p.name === 'Zed') && !!__ludo.data.stats[__ludo.data.profiles.find((p) => p.name === 'Zed').id]), `${tag}: a name typed at setup is added to the profiles automatically`);
  await click(page, 'Start game'); await page.waitForSelector('canvas.board'); await page.waitForTimeout(700);
  check(await page.evaluate(() => document.querySelector('.gp[data-seat="1"] .die').dataset.dt === '4' && document.querySelector('.gp[data-seat="2"] .die').dataset.dt === '0'), `${tag}: the chosen dice theme is used in the match`);
  // dice: no pointer triangle, no ground shadow, no glow filter
  const dice = await page.evaluate(() => { const d = document.querySelector('.gp.active .die'), b = getComputedStyle(d, '::before').content, a = getComputedStyle(d, '::after').content, f = getComputedStyle(d).filter; return { b, a, f }; });
  check((dice.b === 'none' || dice.b === 'normal') && (dice.a === 'none' || dice.a === 'normal') && dice.f === 'none', `${tag}: active die has no yellow pointer, no shadow and no glow filter (${JSON.stringify(dice)})`);
  // equal cells: every grid line sits exactly where pad + k * cell says
  const cells = await page.evaluate(() => {
    const cv = document.querySelector('canvas.board'), ctx = cv.getContext('2d'), S = cv.width, G = __ludo.geometry, { c, pad } = G.geom(S);
    const q = G.toScreen(S, 0, 6), y = Math.round(q.y - c * 0.3), bad = [];
    const dark = (x) => { const d = ctx.getImageData(Math.round(x), y, 1, 1).data; return d[0] < 120 && d[1] < 120 && d[2] < 130; };
    const near = (x) => [-2, -1, 0, 1, 2].some((o) => dark(x + o));
    for (const k of [1, 2, 3, 4, 5, 9, 10, 11, 12, 13, 14]) if (!near(pad + k * c)) bad.push(k);
    return { bad, c, pad, S };
  });
  check(cells.bad.length === 0, `${tag}: all 15 columns are equal (grid lines at pad + k * cell; pad ${cells.pad.toFixed(1)}px, cell ${cells.c.toFixed(1)}px) ${cells.bad.join(',')}`);
  // yard coins sit nearer their yard centre than the engine slot; coin shapes render
  const geo = await page.evaluate(() => { const G = __ludo.geometry, b = G.tokenPosition(2, 0, -1), y = G.yardSlot(2, 0), c0 = G.rotate(2.5, 2.5, 2); return [Math.hypot(b.x - c0.x, b.y - c0.y), Math.hypot(y.x - c0.x, y.y - c0.y)]; });
  check(geo[1] < geo[0] && geo[1] > geo[0] * 0.7, `${tag}: yard coins pulled slightly toward the yard centre (${geo[0].toFixed(2)} -> ${geo[1].toFixed(2)} cells)`);
  // final home layouts
  const home = await page.evaluate(async () => {
    const G = __ludo.geometry, m = __ludo.match, S = 1000, out = {}, seat = 2, g = m.game;
    const centre = G.rotate(6, 7, seat), mid = G.rotate(7, 7, seat);
    const ax = [mid.x - centre.x, mid.y - centre.y], al = Math.hypot(...ax), u = [ax[0] / al, ax[1] / al];
    const reflect = (p) => { const d = [p.x - centre.x, p.y - centre.y], along = d[0] * u[0] + d[1] * u[1], perp = [d[0] - along * u[0], d[1] - along * u[1]]; return { x: centre.x + along * u[0] - perp[0], y: centre.y + along * u[1] - perp[1] }; };
    for (let n = 1; n <= 4; n++) {
      const pts = Array.from({ length: n }, (_, i) => G.homeCell(seat, i, n));
      out[n] = pts.every((p) => pts.some((q) => Math.hypot(q.x - reflect(p).x, q.y - reflect(p).y) < 1e-6));
      if (n === 1) out.one = Math.hypot(pts[0].x - centre.x, pts[0].y - centre.y) < 1e-6;
      if (n === 2) out.twoLine = Math.abs((pts[0].x - pts[1].x) * u[0] + (pts[0].y - pts[1].y) * u[1]) < 1e-6;
    }
    for (let t = 0; t < 4; t++) g.progress[8 + t] = 56; m.syncPositions(); await new Promise((r) => setTimeout(r, 900));
    const c = G.geom(S).c; out.rendered = m.pos.slice(8, 12).every((p, i) => { const h = G.homeCell(seat, i, 4), a = G.toScreen(S, centre.x, centre.y), b = G.toScreen(S, h.x, h.y); return Math.abs(p.dx - (b.x - a.x) / c) < 0.03 && Math.abs(p.dy - (b.y - a.y) / c) < 0.03; });
    return out;
  });
  check(home.one && home[1] && home[2] && home.twoLine && home[3] && home[4], `${tag}: home layouts are symmetric (1 centred, 2 side by side, 3 and 4 mirrored) ${JSON.stringify(home)}`);
  check(home.rendered, `${tag}: four finished coins render exactly on the symmetric slots`);
}, '?e2e=1');

// ---------------------------------------------------------------- build 2: shell, tab bar, themes
await session(PAD, 'shell', async (page, tag) => {
  const tabs = await page.locator('.tabpill .tabbtn').allInnerTexts();
  check(tabs.join('|') === 'Play|Profiles|Leaderboard|Stats|History' && (await page.locator('.roundbtn[aria-label=Settings]').count()) === 1, `${tag}: floating tab bar Play | Profiles | Leaderboard | Stats | History plus a separate round Settings button (${tabs.join('|')})`);
  check((await page.locator('.hero-logo .wordmark3d').count()) === 1, `${tag}: home shows the new LUDO logo`);
  const geo = await page.evaluate(() => { const b = document.querySelector('.tabpill').getBoundingClientRect(), r = document.querySelector('.roundbtn').getBoundingClientRect(); return { floating: b.bottom < innerHeight - 2 && b.bottom > innerHeight - 40, round: Math.abs(r.width - r.height) < 1, sep: r.left > b.right }; });
  check(geo.floating && geo.round && geo.sep, `${tag}: bar floats above the bottom edge, Settings is a separate round button ${JSON.stringify(geo)}`);
  for (const t of ['Profiles', 'Leaderboard', 'Stats', 'History']) { await click(page, t); await page.waitForTimeout(150); check((await page.locator('.tabbtn.on').innerText()).includes(t) && (await page.locator('.tabbar').count()) === 1, `${tag}: ${t} tab opens with the bar still visible`); await shot(page, `tab-${t.toLowerCase()}`); }
  await click(page, 'History'); await page.getByRole('button', { name: 'Dice fairness' }).click(); await page.waitForTimeout(150);
  check(/Lifetime/.test(await page.locator('[data-screen=history]').innerText()) && /median/.test(await page.locator('[data-screen=history]').innerText()), `${tag}: History contains Dice fairness (this session + lifetime)`);
  await page.locator('.roundbtn').click(); await page.waitForSelector('[data-screen=settings]');
  await page.locator('[data-go=themes]').click(); await page.waitForSelector('[data-screen=appearance]');
  check((await page.locator('.themecard').count()) === 6, `${tag}: six themes`);
  const names = await page.locator('.themecard b').allInnerTexts(); check(names.join() === 'Sakura,Lagoon,Ember,Cocoa,Graphite,Citrus', `${tag}: six brand-new themes (${names.join()})`);
  await page.getByRole('button', { name: 'Glass', exact: true }).click(); await page.waitForTimeout(100);
  const txt = await page.locator('[data-screen=appearance]').innerText();
  check(/Blur intensity/.test(txt) && /Transparency/.test(txt) && /Progressive blur/.test(txt) && /Frosted/.test(txt) && /Liquid/.test(txt), `${tag}: glass has Frosted/Liquid, blur, transparency and progressive blur`);
  const combos = await page.evaluate(async () => { const s = __ludo.data.settings, out = []; for (let t = 0; t < 6; t++) for (const mode of ['light', 'dark']) for (const gm of ['none', 'frosted', 'liquid']) { s.theme = t; s.appearance = mode; s.glass.mode = gm; __ludo.applySettings(); const cs = getComputedStyle(document.documentElement), tx = cs.getPropertyValue('--text').trim(), bg = cs.getPropertyValue('--panel-solid').trim(); const lum = (h) => { const n = parseInt(h.slice(1), 16); return 0.2126 * (n >> 16) + 0.7152 * ((n >> 8) & 255) + 0.0722 * (n & 255); }; out.push([t, mode, gm, Math.abs(lum(tx) - lum(bg))]); } return out; });
  check(combos.length === 36 && combos.every((c) => c[3] > 90), `${tag}: all 6 themes x light/dark x none/frosted/liquid keep readable text (min contrast ${Math.min(...combos.map((c) => c[3])).toFixed(0)})`);
  await page.getByRole('button', { name: 'Static picture' }).waitFor();
});

await browser.close(); server.close();
console.log(failures ? `${failures} FAILED` : 'ALL E2E PASSED'); process.exit(failures ? 1 : 0);
