# Performance

Target from the brief: **60 fps on a mid-range ~4 GB Android phone, no frame drops during animations, bundle under 150 MB.**

## The budget as numbers (enforced in code: `Ludo.Logic.Perf.PerfBudget`, 19 unit tests)

| Metric | Must be | Why |
|---|---|---|
| Average fps | >= 57 | 60 fps with a little measurement slack |
| Slowest 1% of frames (p99) | <= 25 ms (1% low >= 40 fps) | a stutter you can feel |
| Janky frames (> 25 ms) | <= 2% | |
| Hitches (> 50 ms) | <= 2 per minute | one-off spikes are tolerated, repeated ones are not |
| Needed before a verdict | >= 600 frames (~10 s) | refuses to judge noise |

## What is in the app to hit it

| Measure | Where |
|---|---|
| ~13k triangles in the whole scene; board is **one merged mesh**; 16 pawns share 4 meshes and one material | step 5 |
| Mesh budgets are asserted by tests (board < 30k tris, pawns < 900 each) | `GeometryTests` |
| No assets to load: textures, audio and emotes are generated; audio built one clip per frame so launch never stalls | steps 6-7 |
| **Warm-up**: dice, emote sprite, crown and every particle system are drawn/created off-screen, one step per frame, behind the main menu, so the first roll/capture/finish does not hitch | `GameApp.WarmUp` |
| **Graphics tiers**: *Auto / High / Low*. Auto picks **Low** below 3 GB RAM or <= 4 CPU cores; a "4 GB" phone (reports ~3.7 GB) stays High. Low = no real-time shadows, no ambient motes, half the particles | `GraphicsPolicy` (tested) |
| **Adaptive quality**: in Auto/High, if 4 consecutive seconds average < 45 fps or have p99 > 40 ms (after a 5 s warm-up) the game drops to Low **once** and remembers; it never flips back (flip-flopping would itself stutter) | `AdaptiveQuality` (tested) |
| Per-frame work is allocation-free in the hot path (camera, bob, UI pulses, perf sampling); GC collections are counted so you can see it | `PerfMonitor` |
| Slow-motion, shake, particles, bobbing all disappear under *Reduce motion* | `MotionSettings` |

## How to measure on your phone

1. **Settings > Advanced > Performance overlay** ON: live fps, p99, max, GC count, memory, graphics tier. Log lines `LUDO_PERF ...` every 5 s: `adb logcat -s Unity | grep LUDO_PERF`.
2. **Settings > Advanced > Run 3-minute benchmark**: four Hard bots play each other (captures, finishes, confetti, emotes, dice rolls - the heaviest realistic mix). It never touches your saved match, stats or dice history. At the end a report screen shows the result and it is also written to `perf_report.txt` (`adb shell run-as <package> cat files/perf_report.txt` on a debuggable build, or copy from the log: `adb logcat -d -s Unity | sed -n '/LUDO_PERF_REPORT_BEGIN/,/LUDO_PERF_REPORT_END/p'`).
3. `tools/adb_snapshot.sh <package>`: memory (PSS), battery temperature, thermal status, device facts. Run it 3-5 minutes into play to see throttling.
4. Run the benchmark **on the release build** (the checklist asks for it): a *Development Build* is slower and the report says so.

**Send me the report text** (it contains device model, GPU, graphics API, RAM, refresh rate) and I will tell you what to cut.

## What the numbers cannot tell you
The monitor measures the game's own frame time. It does **not** see missed vsyncs after the frame is submitted, or heat building after 20 minutes. Play for 10+ minutes once and touch the phone: if it is hot and the second 3-minute benchmark is worse than the first, that is thermal throttling and Low graphics is the answer.

## If it fails: the cuts, in order of expected win
1. URP asset: **MSAA 4x -> 2x or off** (largest GPU cost on mid-range tile GPUs).
2. URP asset: **shadow resolution 1024 -> 512**, or *Soft shadows* off (Low graphics already disables shadows entirely).
3. URP asset: **Render Scale 0.85** (UI stays crisp; the board is simple enough to hide it).
4. Force *Graphics: Low* as the default for your device class by raising `GraphicsPolicy.LowRamBelowMb`.
5. Turn off *Reduce motion*-style effects by default.
Each is a one-line change; do them one at a time and re-run the benchmark.

## Size
No art, audio or font files; the shader is a few KB. Expect roughly the bare IL2CPP/URP runtime (tens of MB). The checker prints the real number and fails above 150 MB. **I have not seen a real build**, so any size figure from me is an estimate until you run it.
