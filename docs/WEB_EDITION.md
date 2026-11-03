# Web edition + Android APK (free / open-source build path)

The Unity project in `Assets/` needs the Unity Editor, which cannot be installed in every environment, and its licence and
download hosts are not always reachable. So the repository also contains a second, independent implementation built
**only with free/open-source tools**: a web-tech game wrapped in a tiny native Android shell.

| | Unity edition (`Assets/`) | Web edition (`web/` + `android/`) |
|---|---|---|
| Rendering | 3D toon board (URP) | 2D toon-shaded top-down canvas |
| Tools | Unity 6 (free Personal tier, proprietary) | Node, esbuild, JDK, Android build-tools from apt (all open source) |
| Output | AAB / APK via the editor | `android/build.sh` -> `FairLudo.apk` (66 KB) |
| Rules / dice / bots | C# (`Ludo.Logic`) | JS port, **verified identical to the C# engine** |

## What is shared, and how it is proven
* **Rules engine and bots are a port**, and `web/test/differential.test.js` replays 128 complete games over all 64 rule
  combinations (>10,000 steps) exported from the C# engine and demands identical events and state at every step, identical
  bot move scores, and identical board geometry. Regenerate the fixture with
  `LUDO_DIFF_DIR=out dotnet test LogicTests/Tests --filter DifferentialExporter` and gzip `diff.json`.
* **Dice**: `web/src/core/dice.js` is the only module that touches `crypto.getRandomValues` (rejection sampling, no modulo
  bias) and the only one that can mint a roll the engine accepts. Tests: 1,000,000 rolls pass chi-square, P(6|6)=1/6,
  forged rolls rejected, `Math.random` banned in all sources, bots/rules cannot import the dice, no network APIs.
* The roll is drawn **before** the cosmetic tumble; the tumble cycles a fixed face order and then lands on the drawn value.

## Build
```
sudo apt install openjdk-17-jdk-headless aapt apksigner zipalign dalvik-exchange android-sdk-platform-23 nodejs npm
cd web && npm ci && npm test            # 18 unit/differential/source-guard tests
node e2e/run.mjs                         # Chromium end-to-end test + screenshots (needs playwright)
android/build.sh                         # -> android/build/FairLudo.apk, signed v1/v2/v3
adb install -r android/build/FairLudo.apk
```
`android/build.sh` signs with a throw-away debug key unless you pass `KEYSTORE` / `KS_PASS`. A debug-signed APK is fine to
sideload; it is **not** suitable for the Play Store, and each rebuild with a new debug key cannot update an older install
(uninstall first, or reuse your own keystore).

## Layout, profiles (v1.1)
* Board matches the classic reference layout: green top-left, yellow top-right, blue bottom-right, red bottom-left; tokens
  travel **clockwise**. The engine geometry is untouched: the screen mapping mirrors the board left-right
  (`src/ui/render.js`), and `test/orientation.test.js` proves clockwise travel for every seat.
* Every player card has its own die. Stacked tokens shrink and sit inside their square (`src/ui/stack.js`, tested to stay
  inside the square); a travelling token is never part of a stack, so nothing jumps.
* Profiles: name + avatar (15 built-in character avatars or a photo from the gallery, cropped square with zoom/pan to
  128x128 and stored locally). Setup quick-fills seats from saved profiles; wins/games follow the profile.

## Offline / privacy
Only permission: `VIBRATE`. No `INTERNET` permission, a CSP of `connect-src 'none'`, and the WebView serves the bundled
assets from a fake origin and answers every other request with 404. Saves live in the WebView's private `localStorage`
(one versioned JSON document with a backup copy). No ads, accounts, analytics or IAP.

## Known limits (be honest)
* It was built and tested here with Chromium (Playwright) in phone/tablet/landscape viewports and by checking that the APK
  payload equals the tested bundle. It has **not** been run on a physical Android device or emulator from this environment.
* WebView needs a reasonably current Android System WebView (Chrome 80+), normally auto-updated.
* No 3D and no background music; sound effects are synthesised with WebAudio.
