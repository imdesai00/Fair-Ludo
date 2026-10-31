import { build } from 'esbuild';
import fs from 'node:fs';
const out = new URL('../dist/', import.meta.url).pathname;
fs.rmSync(out, { recursive: true, force: true }); fs.mkdirSync(out, { recursive: true });
await build({ entryPoints: ['src/main.js'], bundle: true, format: 'iife', target: ['chrome80'], minify: true, outfile: out + 'app.js', legalComments: 'none' });
for (const f of ['index.html', 'style.css']) fs.copyFileSync(f, out + f);
for (const f of fs.existsSync('assets') ? fs.readdirSync('assets') : []) fs.copyFileSync('assets/' + f, out + f);
console.log('built', fs.statSync(out + 'app.js').size, 'bytes');
