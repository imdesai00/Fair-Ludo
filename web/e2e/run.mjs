// End-to-end UI test in real Chromium (phone viewport). Usage: node e2e/run.mjs [shotsDir]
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
const server = http.createServer((q, r) => { const f = path.join(dist, q.url.split('?')[0] === '/' ? 'index.html' : q.url.split('?')[0]); if (!fs.existsSync(f)) { r.statusCode = 404; return r.end(); } r.setHeader('content-type', types[path.extname(f)] || 'application/octet-stream'); r.end(fs.readFileSync(f)); });
await new Promise((r) => server.listen(0, r));
const base = `http://127.0.0.1:${server.address().port}/`;
const browser = await chromium.launch({ args: ['--no-sandbox'] });
let failures = 0;
const check = (ok, msg) => { console.log(`${ok ? 'PASS' : 'FAIL'} ${msg}`); if (!ok) failures++; };

async function session(viewport, tag, fn, query = '') {
  const ctx = await browser.newContext({ viewport, deviceScaleFactor: 2, hasTouch: true, isMobile: true });
  const page = await ctx.newPage(); const errors = [], external = [];
  page.on('pageerror', (e) => errors.push(String(e))); page.on('console', (m) => m.type() === 'error' && errors.push(m.text()));
  page.on('request', (r) => { if (!r.url().startsWith(base) && !r.url().startsWith('data:')) external.push(r.url()); });
  await page.goto(base + query); await page.waitForSelector('[data-screen]');
  await fn(page, tag);
  check(errors.length === 0, `${tag}: no console/page errors ${errors.join(' | ')}`);
  check(external.length === 0, `${tag}: no network requests outside the app ${external.join(',')}`);
  await ctx.close();
}
const shot = (page, name) => page.screenshot({ path: path.join(shots, `${name}.png`) });
const click = async (page, text) => { await page.getByRole('button', { name: text, exact: false }).first().click(); };

await session({ width: 390, height: 844 }, 'phone-portrait', async (page, tag) => {
  await shot(page, 'menu');
  await click(page, 'Play vs Bots'); await page.waitForSelector('[data-screen=setup]'); await shot(page, 'setup');
  await click(page, 'Start game'); await page.waitForSelector('canvas.board'); await page.waitForTimeout(500); await shot(page, 'game-start');
  const box = await page.locator('canvas.board').boundingBox();
  check(box.width > 330 && Math.abs(box.width - box.height) < 2, `${tag}: board is square and large (${Math.round(box.width)}px)`);
  const vp = page.viewportSize();
  const all = await page.evaluate(() => [...document.querySelectorAll('.pcard,.die,canvas.board,.topbar')].map((e) => { const r = e.getBoundingClientRect(); return [r.left, r.top, r.right, r.bottom, e.className]; }));
  check(all.every(([l, t, r, b]) => l >= -1 && t >= -1 && r <= vp.width + 1 && b <= vp.height + 1), `${tag}: everything fits inside the viewport`);
  // human turn: tap the die
  await page.waitForSelector('.die.ready'); await page.locator('.die').click({ force: true });
  await page.waitForFunction(() => document.querySelector('.die').dataset.last, null, { timeout: 5000 });
  const rolled = await page.evaluate(() => +document.querySelector('.die').dataset.last);
  const lt = await page.evaluate(() => { const d = __ludo.dice.lifetime.seatFaceCounts; return d.reduce((a, b) => a + b, 0); });
  check(rolled >= 1 && rolled <= 6 && lt >= 1, `${tag}: die shows ${rolled}; fairness counter recorded ${lt}`);
  await page.waitForTimeout(400); await shot(page, 'game-rolled');
  // pause menu works, game halts, fairness opens inside the dialog
  await page.getByLabel('Pause').click(); await page.waitForSelector('[data-modal=pause]'); await shot(page, 'pause');
  await click(page, 'Dice Fairness'); await page.waitForSelector('[data-screen=fairness]'); await shot(page, 'fairness-in-game');
  const txt = await page.locator('[data-screen=fairness]').innerText();
  check(txt.includes('Every roll is independent. Streaks happen in real randomness.'), `${tag}: fairness explainer line present`);
  check(/Longest gap/i.test(txt) && /This session/.test(txt) && /Lifetime/.test(txt), `${tag}: fairness shows session/lifetime/longest gap`);
  await page.locator('[data-screen=fairness] .iconbtn').click(); await page.waitForSelector('[data-modal=pause] h2');
  await click(page, 'Resume'); await page.waitForTimeout(200);
  // quit to menu keeps a resumable game
  await page.getByLabel('Pause').click(); await click(page, 'Save & quit'); await page.waitForSelector('[data-screen=menu]');
  check((await page.getByRole('button', { name: /Resume game/ }).count()) === 1, `${tag}: Resume game offered after quitting mid-match`);
  await click(page, 'Resume game'); await page.waitForSelector('canvas.board'); await page.waitForTimeout(300);
  check(true, `${tag}: resumed`);
  await page.reload(); await page.waitForSelector('[data-screen=menu]');
  check((await page.getByRole('button', { name: /Resume game/ }).count()) === 1, `${tag}: save survives a full reload (local storage)`);
  for (const [name, label] of [['settings', '⚙ Settings'], ['stats', '📊 Stats'], ['history', '🕘 History']]) { await click(page, label); await page.waitForSelector(`[data-screen=${name}]`); await shot(page, name); await page.locator('.iconbtn').first().click(); await page.waitForSelector('[data-screen=menu]'); }
});

// full automatic game to the end (bots + auto-human), fast, verifying the results screen and persisted stats
await session({ width: 390, height: 844 }, 'autoplay', async (page, tag) => {
  await click(page, 'Play vs Bots'); await click(page, 'Start game');
  await page.waitForSelector('[data-modal=results]', { timeout: 120000 });
  await shot(page, 'results');
  const st = await page.evaluate(() => ({ s: __ludo.data.stats, h: __ludo.data.history.length, m: __ludo.data.match, rolls: __ludo.dice.lifetime.seatFaceCounts.reduce((a, b) => a + b, 0) }));
  check(st.s.gamesPlayed === 1 && st.h === 1 && st.m === null && st.rolls > 100, `${tag}: finished game recorded (rolls ${st.rolls})`);
}, '?e2e=auto');

await session({ width: 844, height: 390 }, 'phone-landscape', async (page, tag) => {
  await click(page, 'Pass & Play'); await click(page, 'Start game'); await page.waitForSelector('canvas.board'); await page.waitForTimeout(500); await shot(page, 'game-landscape');
  const vp = page.viewportSize();
  const ok = await page.evaluate(() => [...document.querySelectorAll('.pcard,.die,canvas.board')].every((e) => { const r = e.getBoundingClientRect(); return r.left >= -1 && r.top >= -1 && r.right <= innerWidth + 1 && r.bottom <= innerHeight + 1; }));
  check(ok, `${tag}: landscape layout fits ${vp.width}x${vp.height}`);
});
await session({ width: 800, height: 1280 }, 'tablet', async (page, tag) => {
  await click(page, 'Play vs Bots'); await click(page, 'Start game'); await page.waitForSelector('canvas.board'); await page.waitForTimeout(500); await shot(page, 'game-tablet');
  const ok = await page.evaluate(() => [...document.querySelectorAll('.pcard,.die,canvas.board')].every((e) => { const r = e.getBoundingClientRect(); return r.left >= -1 && r.top >= -1 && r.right <= innerWidth + 1 && r.bottom <= innerHeight + 1; }));
  check(ok, `${tag}: tablet layout fits`);
});
await session({ width: 360, height: 640 }, 'small-phone', async (page, tag) => {
  await click(page, 'Pass & Play'); await click(page, 'Start game'); await page.waitForSelector('canvas.board'); await page.waitForTimeout(400); await shot(page, 'game-small');
  const ok = await page.evaluate(() => [...document.querySelectorAll('.pcard,.die,canvas.board')].every((e) => { const r = e.getBoundingClientRect(); return r.left >= -1 && r.top >= -1 && r.right <= innerWidth + 1 && r.bottom <= innerHeight + 1; }));
  check(ok, `${tag}: 360x640 layout fits`);
});
await browser.close(); server.close();
console.log(failures ? `${failures} FAILED` : 'ALL E2E PASSED'); process.exit(failures ? 1 : 0);
