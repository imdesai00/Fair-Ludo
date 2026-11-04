import { build } from 'esbuild';
import fs from 'node:fs';
import path from 'node:path';
const out = new URL('../dist/', import.meta.url).pathname;
fs.rmSync(out, { recursive: true, force: true }); fs.mkdirSync(out, { recursive: true });
const sfxDir = 'assets/sfx';
const sfxFiles = fs.existsSync(sfxDir) ? fs.readdirSync(sfxDir).filter((f) => /\.(mp3|ogg|wav|m4a)$/i.test(f)) : [];
await build({ entryPoints: ['src/main.js'], bundle: true, format: 'iife', target: ['chrome100'], minify: true, outfile: out + 'app.js', legalComments: 'none', define: { __SFX_FILES__: JSON.stringify(sfxFiles) } });
for (const f of ['index.html', 'style.css']) fs.copyFileSync(f, out + f);
if (sfxFiles.length) { fs.mkdirSync(out + 'sfx', { recursive: true }); for (const f of sfxFiles) fs.copyFileSync(path.join(sfxDir, f), out + 'sfx/' + f); }
console.log('built', fs.statSync(out + 'app.js').size, 'bytes', sfxFiles.length ? `+ ${sfxFiles.length} custom sounds` : '');
