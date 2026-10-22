# Seeing and testing the game without owning the pipeline

## What I can and cannot do (the honest version)

* This cloud sandbox **blocks every Unity download and licensing server**, so Unity cannot run here. I can **never** build the APK myself and cannot run the real app. The APK has to be built on your machine (`docs/RELEASE.md`, section 3 / the beginner guide in chat).
* What I *can* do: render the game's **real 3D geometry, camera framing and colours** with a small software renderer (`tools/render_preview.py`) and look at the result. That already found and fixed three bugs (see below). It is **not** Unity: no real shader, shadows, particles, UI, audio or performance.
* Everything else (the UI, the shader, tap handling, sound, haptics, speed) can only be judged from **your** screenshots, screen recording and logs.

Previews of the current scenes are in `docs/preview/` (`contact_sheet.png` shows four).

You can regenerate them yourself, no Unity needed (needs .NET 8 and Python with numpy + Pillow):

```bash
mkdir out
LUDO_PREVIEW_DIR=out dotnet test LogicTests/Tests/Ludo.Logic.Tests.csproj --filter PreviewExporter
python3 tools/render_preview.py out/preview.json out/
```

### What the preview found (and what changed because of it)
1. **The focus camera hid a quarter of the board.** Even the overview cropped the board's near corners by up to 3%. Cause: the width fit was computed at the board's centre line, but perspective makes the near edge wider. The camera now fits the *near corners*; tests prove every board square is on screen at 9:16, 9:18, 9:19.5 and 9:21.
2. **"Zoom toward the active player" cannot coexist with "see the whole board" on a portrait phone** - the numbers say even 2% zoom crops squares. Default is now *Gentle* (a small pan, mathematically guaranteed not to hide a square). The old strong zoom is an opt-in (Settings > Advanced > Camera focus > Zoom) and a test documents that it crops.
3. **The winners' podium did not fit the screen** (the camera was too close) and read as a flat strip. Now framed by projection tests for every phone shape, at a low angle so the block heights show.
4. Pawn shade colours were so dark they looked like holes; the theme shade colours are lighter now (and a test guards it).

## Ways to run the APK, best first

Build the **debug APK** with *Ludo > Build > Android debug APK (phone + online emulators)*. It contains ARM64 **and** x86_64, so the same file runs on a phone and on x86 emulators. (The release bundle is ARM64-only; never upload the debug APK.)

### 1. Your own phone (recommended - the only way to judge feel and speed)
USB debugging on, then *Build And Run*, or `adb install -r Builds/Android/Ludo-*-debug.apk`.
Useful while you test:

```bash
adb exec-out screencap -p > shot1.png                 # screenshot
adb shell screenrecord /sdcard/play.mp4               # Ctrl+C to stop, then: adb pull /sdcard/play.mp4
adb logcat -d -s Unity AndroidRuntime > log.txt        # errors and the LUDO_PERF lines
```

### 2. Android Studio emulator (free, local)
Device Manager > Create device > a Pixel, system image **API 34 or newer** (x86_64 image on Windows/Linux/Intel Mac; ARM64 image on Apple Silicon), Graphics = **Hardware GLES 3.0**. Drag the debug APK onto the emulator window. Good for layout, navigation, rules, save/resume. Weak for performance and for haptics (an emulator cannot vibrate).

### 3. Online emulators (no install; judge layout and function, not speed)
* **Appetize.io** - upload the APK in the browser, play in a browser tab. There is a limited free plan, but its minute allowance is shown inconsistently in the sources I found - check the current pricing page. I could **not** confirm that Unity games run there reliably. ([support](https://support.appetize.io/may-i-test-appetize.io-for-free-before-paying-for-an-account))
* **Firebase Test Lab** (Google, needs a free Firebase project) - uploads the APK to virtual and real devices and runs a *Robo* test that taps around automatically; reports crashes, ANRs and startup problems. On the free Spark plan the daily limit is 15 runs (10 virtual + 5 physical). A Robo test cannot *play* a board game with intent, so use it as "does it launch and survive", not as a playtest. ([quotas](https://firebase.google.com/docs/test-lab/usage-quotas-pricing))
* **BrowserStack App Live / LambdaTest** - real devices in a browser, usually trial-limited.

Online emulators often render with a software GPU, so a **black screen, flat colours or low fps there does not prove a bug**. If the app runs on a real phone but not in an online emulator, trust the phone.

## The loop that works
1. Build the debug APK, run it on a phone or emulator.
2. Send me: **screenshots** (main menu, setup, a game in progress, the dice mid-tumble, a capture, pause, settings, fairness screen, results/podium), **any Console/logcat error text**, your **device model**, and **what felt wrong**.
3. I fix it on a branch, the tests keep guarding the logic, you rebuild.

Most useful single thing to send first: the first screen after launch and `adb logcat -d -s Unity AndroidRuntime`.
