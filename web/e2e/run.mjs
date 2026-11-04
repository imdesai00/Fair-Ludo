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
const shot = (page, name) => page.screenshot({ path: path.join(shots, `${name}.png`) });
const click = async (page, text) => { await page.getByRole('button', { name: text, exact: false }).first().click(); };
const fits = (page) => page.evaluate(() => [...document.querySelectorAll('.gp:not(.empty),.die,canvas.board,.gtop')].every((e) => { const r = e.getBoundingClientRect(); return r.left >= -1 && r.top >= -1 && r.right <= innerWidth + 1 && r.bottom <= innerHeight + 1; }));
const back = (page) => page.locator('.head .iconbtn').first().click();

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
  check(['Seat 1', 'Top-left', 'Red'].every((t) => heads[0].includes(t)) && ['Seat 2', 'Top-right', 'Green'].every((t) => heads[1].includes(t)) && ['Seat 3', 'Bottom-right', 'Yellow'].every((t) => heads[2].includes(t)) && ['Seat 4', 'Bottom-left', 'Blue'].every((t) => heads[3].includes(t)), `${tag}: setup labels each seat with its corner and colour`);
  await back(page); await click(page, 'Profiles'); await page.waitForSelector('[data-screen=profiles]');
  check((await page.locator('[data-profile]').count()) === 3, `${tag}: three permanent bot profiles listed`);
  check((await page.locator('.av-btn').count()) === 0, `${tag}: (avatar picker only inside the editor)`);
  await makeProfile(page, 'Asha', 0); await makeProfile(page, 'Ravi', 0, true);
  await page.getByRole('button', { name: 'New player' }).first().click(); check((await page.locator('.av-btn').count()) === 15, `${tag}: 15 built-in avatars`);
  const sq = await page.evaluate(() => { const a = document.querySelector('.avatar.big'); const r = a.getBoundingClientRect(); return [r.width, r.height, getComputedStyle(a).borderRadius]; });
  check(sq[0] === sq[1] && parseFloat(sq[2]) > 0 && parseFloat(sq[2]) < sq[0] / 2, `${tag}: avatars are squircles, not circles (${sq[2]})`);
  await back(page); await page.waitForSelector('[data-screen=profiles]'); await shot(page, 'profiles');
  const dim = await page.evaluate(() => { const i = document.querySelectorAll('[data-profile] .avatar img')[0]; return i ? [i.naturalWidth, i.src.length] : null; });
  check(dim && dim[0] === 128 && dim[1] < 60000, `${tag}: gallery photo stored as a 128px square (${dim && dim[1]} chars)`);
  // bots editable, not deletable
  await page.locator('[data-profile=bot2]').click(); await page.waitForSelector('[data-screen=profile-edit]');
  check((await page.getByRole('button', { name: 'Delete' }).count()) === 0, `${tag}: bot profile has no delete button`);
  await page.getByLabel('Profile name').fill('Rex'); await page.locator('[data-avatar="9"]').click(); await click(page, 'Save'); await page.waitForSelector('[data-screen=profiles]');
  check((await page.locator('[data-profile=bot2]').innerText()).includes('Rex'), `${tag}: bot renamed`);
  await back(page); await page.waitForSelector('[data-screen=menu]');

  // setup: seats, constraints
  await click(page, 'New Match'); await page.waitForSelector('[data-screen=setup]');
  const names = await page.locator('.seatcard .occ-text b').allInnerTexts();
  check(names[0] === 'Asha' && names[1] === 'Bot 1' && names[2] === 'Rex' && names[3] === 'Bot 3', `${tag}: default seating Asha + bots (${names.join(',')})`);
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
  await page.waitForTimeout(600);
  const pct = await page.evaluate(() => [...document.querySelectorAll('.gp:not(.empty) .pct')].map((e) => e.textContent));
  check(pct.every((t) => /^\d+%$/.test(t)), `${tag}: route progress shown as % (${pct.join(',')})`);

  // pause, fairness inside the dialog, resume
  await page.getByLabel('Pause').click(); await page.waitForSelector('[data-modal=pause]'); await shot(page, 'pause');
  await click(page, 'Dice Fairness'); await page.waitForSelector('[data-screen=fairness]'); await shot(page, 'fairness');
  const txt = await page.locator('[data-screen=fairness]').innerText();
  check(/after two sixes in a row, the next roll is 1-5/.test(txt) && /Longest/i.test(txt) && /This session/.test(txt) && /Lifetime/.test(txt) && /median/.test(txt), `${tag}: fairness screen content`);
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
  await click(page, 'New Match'); await click(page, 'Start game');
  await page.waitForSelector('[data-modal=results]', { timeout: 180000 }); await page.waitForTimeout(500); await shot(page, 'results');
  const st = await page.evaluate(() => { const d = __ludo.data; const ids = ['ann1', 'raj1', 'bot1', 'bot2']; return { m: d.match, h: d.history.length, played: ids.map((i) => d.stats[i].played), wins: ids.map((i) => d.stats[i].wins), ranks: ids.map((i) => d.stats[i].ranks.join('')), restricted: Object.values(d.dice).reduce((a, r) => a + r.restricted.reduce((x, y) => x + y, 0), 0), sixes: Object.values(d.dice).reduce((a, r) => a + r.faces[5], 0), rolls: Object.values(d.dice).reduce((a, r) => a + r.faces.reduce((x, y) => x + y, 0), 0) }; });
  check(st.m === null && st.h === 1 && st.played.every((n) => n === 1), `${tag}: one completed match recorded for all four players, humans and bots alike (${st.played})`);
  check(st.wins.reduce((a, b) => a + b, 0) === 1 && new Set(st.ranks).size === 4, `${tag}: exactly one winner and four distinct finishing places (${st.ranks})`);
  check(st.rolls > 200 && st.sixes > 20, `${tag}: ${st.rolls} rolls and ${st.sixes} sixes recorded for the fairness screen (restricted draws: ${st.restricted})`);
  const podium = await page.locator('.pod').count(); check(podium === 4, `${tag}: results podium shows 4 places`);
  await click(page, 'Home'); await page.waitForSelector('[data-screen=menu]');
  await click(page, 'Statistics'); await page.waitForSelector('[data-screen=stats]'); await shot(page, 'stats');
  const lb = await page.locator('.lbrow').allInnerTexts();
  check(lb.length === 5 && lb.some((t) => /BOT/.test(t)), `${tag}: combined leaderboard lists humans and bots together (${lb.length} rows)`);
  await page.locator('[data-player=bot1]').click(); check((await page.locator('.profilecard').innerText()).includes('Bot 1'), `${tag}: bot statistics selectable like any player`);
  check((await page.evaluate(() => globalThis.__ludoBack())) === true && (await page.locator('[data-screen=menu]').count()) === 1, `${tag}: Android back from statistics returns home`);
  await click(page, 'Match History'); await page.waitForSelector('[data-screen=history]'); await page.locator('details summary').first().click(); await shot(page, 'history');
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
  await click(page, 'Themes'); await page.waitForSelector('[data-screen=appearance]');
  check((await page.locator('.themecard').count()) === 6, `${tag}: six themes`);
  const contrast = () => page.evaluate(() => { const cs = getComputedStyle(document.documentElement); const lum = (hex) => { const n = parseInt(hex.trim().slice(1), 16); const f = (v) => { v /= 255; return v <= .03928 ? v / 12.92 : ((v + .055) / 1.055) ** 2.4; }; return .2126 * f(n >> 16) + .7152 * f((n >> 8) & 255) + .0722 * f(n & 255); }; const a = lum(cs.getPropertyValue('--text')), b = lum(cs.getPropertyValue('--bg-b')), c = lum(cs.getPropertyValue('--bg-a')); const r = (x, y) => (Math.max(x, y) + .05) / (Math.min(x, y) + .05); return Math.min(r(a, b), r(a, c)); });
  const results = [];
  for (const mode of ['Light', 'Dark']) {
    await page.getByRole('button', { name: mode, exact: true }).click();
    for (let i = 0; i < 6; i++) { await page.locator(`[data-theme="${i}"]`).click(); await page.waitForTimeout(80); results.push([i, mode, await contrast()]); if (mode === 'Dark' || i === 0) await shot(page, `theme-${i}-${mode.toLowerCase()}`); }
  }
  check(results.every(([, , r]) => r >= 4.5), `${tag}: text contrast >= 4.5:1 on all 12 theme/appearance backgrounds (min ${Math.min(...results.map((x) => x[2])).toFixed(1)})`);
  await page.getByRole('button', { name: 'Liquid' }).click(); await page.waitForTimeout(100); await shot(page, 'glass-liquid');
  check(await page.evaluate(() => document.documentElement.classList.contains('glass-liquid')) && (await page.getByLabel('Liquid refraction').count()) === 1 && (await page.getByLabel('Blur intensity').count()) === 1 && (await page.getByLabel('Transparency').count()) === 1, `${tag}: liquid mode shows blur, transparency and refraction controls`);
  await page.getByLabel('Blur intensity').fill('32'); await page.getByLabel('Transparency').fill('30');
  const g = await page.evaluate(() => ({ blur: getComputedStyle(document.documentElement).getPropertyValue('--g-blur'), saved: __ludo.data.settings.glass }));
  check(g.blur === '32px' && g.saved.blur === 32 && g.saved.transparency === 30, `${tag}: glass sliders apply live and are saved (${g.blur})`);
  const bf = await page.evaluate(() => getComputedStyle(document.querySelector('.card.surface')).backdropFilter);
  check(/blur\(32px\)/.test(bf), `${tag}: surfaces really get the backdrop blur (${bf})`);
  await page.getByRole('button', { name: 'No glass' }).click(); await page.waitForTimeout(80);
  const bf2 = await page.evaluate(() => getComputedStyle(document.querySelector('.card.surface')).backdropFilter);
  check(bf2 === 'none', `${tag}: "No glass" removes the blur`);
  await page.getByRole('button', { name: 'Frosted' }).click(); await page.locator('.body').evaluate((b) => { b.style.maxHeight = '300px'; b.scrollTop = 50; }); await page.waitForTimeout(150);
  check(await page.evaluate(() => getComputedStyle(document.querySelector('.pblur')).display) === 'block', `${tag}: progressive blur appears once content scrolls under the header`);
  await page.evaluate(() => __ludo.nav.stats(__ludo.nav.home)); await page.waitForSelector('[data-screen=stats]'); await shot(page, 'stats-liquid-dark');
}, '', 2.67, 'dark');

// ---------------------------------------------------------------- small phone still works
await session({ width: 390, height: 844 }, 'phone', async (page, tag) => {
  await page.evaluate(() => { const a = __ludo; a.data.profiles.push({ id: 'ann1', name: 'Asha', avatar: { t: 'e', i: 0 } }); a.data.stats.ann1 = { played: 0, wins: 0, ranks: [0, 0, 0, 0], captures: 0, timesCaptured: 0, tokensHome: 0, recent: [] }; });
  await click(page, 'New Match'); await click(page, 'Start game'); await page.waitForSelector('canvas.board'); await page.waitForTimeout(800); await shot(page, 'game-phone');
  check(await fits(page), `${tag}: game fits a 390x844 phone`);
}, '', 2.75, 'light');

await browser.close(); server.close();
console.log(failures ? `${failures} FAILED` : 'ALL E2E PASSED'); process.exit(failures ? 1 : 0);
