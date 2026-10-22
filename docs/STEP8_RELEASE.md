# Step 8 - Profiling, performance and the Android release build

Honest status first: **I cannot build an .aab, sign anything, or profile a phone from here.** This step delivers the
instrumentation, the build script, the verification tooling and the procedure; the measurements and the signed bundle
have to come from your machine and your phone.

## What was added

| Piece | Where | Verified here? |
|---|---|---|
| Frame statistics (avg fps, p50/p95/p99/max, jank, hitches, 1% low) | `Logic/Perf/FrameStats.cs` | **Yes**, 19 tests |
| The 60 fps budget as pass/fail with reasons | `PerfBudget` | **Yes** (each criterion tested independently) |
| Graphics tiers (Auto/High/Low) + adaptive downgrade | `GraphicsPolicy`, `AdaptiveQuality` | **Yes** (4-second streak, warm-up ignored, fires once, one hitch never triggers) |
| On-device monitor: overlay, `LUDO_PERF` log lines, report file, report screen | `PerfMonitor`, Settings > Advanced | Compiles against real Unity 2021.3 assemblies; **never run** |
| Startup warm-up (dice, emote, crown, particle systems) | `GameApp.WarmUp`, `*.Warm()`, `Fx.Prewarm` | Compiles; **effect on hitches unmeasured** |
| 3-minute 4-bot benchmark that cannot touch your save/stats/dice history | `GameApp.StartBenchmark`, `MatchController(benchmark)` | Compiles; **never run** |
| Editor build script (settings, signing from env vars, scene creation, CLI) | `Assets/Editor/LudoBuild.cs` | Syntax-checked against **my own memory-based stub** of `UnityEditor`; **real API calls unverified** |
| Release checker (manifest, size, ABI, 16 KB ELF alignment) | `tools/ludo_release_check.py` | **Yes**, 23 tests incl. synthetic ELF files and zips |
| Permissions: VIBRATE added, INTERNET + NETWORK_STATE removed | `Plugins/Android/LudoPermissions.androidlib` | **Unverified** until the checker runs on a real build |
| CI: logic + checker tests on every push | `.github/workflows/logic-tests.yml` | Written, not yet run on GitHub |
| Signing, Play Console, bundletool procedure | `docs/RELEASE.md` | Procedure; current Google rules cited with links |

## Decisions you should challenge

* **Target API 36 is non-negotiable now** (Play deadline 2026-08-31, extension to 2026-11-01). `Automatic (highest installed)` plus a checker that **fails** below 36 is safer than hard-coding an enum my Unity version might not have.
* **No Unity Profiler on shipping-shaped builds.** Stripping INTERNET (to guarantee your offline promise) also stops the Profiler attaching. I replaced it with an in-app monitor + benchmark; if you want the Profiler, `docs/RELEASE.md` says how to do it for a throw-away build.
* **GLES3 first, Vulkan second.** Safest on mid-range drivers; it costs nothing for this scene. Flip the order in `LudoBuild` if you want Vulkan.
* **Adaptive downgrade only in Auto**, once, permanently (until you choose High). I prefer a stable lower quality to a game that keeps changing its mind.
* **Managed stripping = Medium**, not High. The code has no reflection, but High has bitten Unity projects before and the size difference is small.
* **I did not add crash reporting/analytics** (your brief forbids SDKs). For crashes use Play Console's Android vitals and `adb logcat`; enable `symbols.zip` in the Android build profile if you want readable native stack traces.

## Do this, in order

1. Update Unity to the latest 6 patch; set up SDK platform 36; choose your package name (`docs/RELEASE.md` section 1).
2. **Ludo > Build > 1, 2**, fix whatever Validate lists (send me any Editor error verbatim - this script is the least verified code in the repo).
3. **Android debug APK** -> phone. Complete the step 4-7 checklists you have not done yet; they gate everything below.
4. Create the keystore, set the env vars, **Ludo > Build > 3** -> `.aab`.
5. `python3 tools/ludo_release_check.py <the .aab>` -> must say *all checks passed*. Paste me the output if not.
6. Install the exact bundle with bundletool and run the checklist below on it.

## On-device checklist (release build, mid-range phone)

**Performance** - send me the `perf_report.txt` text for each.
1. Settings > Advanced > Performance overlay ON. Play a normal Vs Bots game for 5 minutes. Overlay stays green-ish: avg >= 57 fps, p99 <= 25 ms.
2. **Run 3-minute benchmark.** Report says **PASS**. If FAIL, send the report (it names the failing criterion).
3. Run the benchmark a **second time** right after the first. Similar result = no thermal throttling; clearly worse = throttling (use Graphics: Low).
4. First roll, first capture and first finish after a cold start do **not** visibly hitch (warm-up works). Note any that do.
5. Graphics: set *High* explicitly, then *Low*: Low visibly removes shadows/motes and is smoother. *Auto* on your device picks the tier you expect (the overlay shows it).
6. `tools/adb_snapshot.sh <package>`: total PSS well under ~600 MB, battery temperature not climbing past ~42 C in 10 minutes.
7. GC count in the overlay stays near zero during play (a few at scene changes are fine).

**Release integrity**
8. `ludo_release_check.py` passed on this exact file; its size line is under 150 MB (write the real number down).
9. App works in **airplane mode** and with all radios off (it must; nothing needs the network).
10. Android Settings > Apps > your app > Permissions shows **no permissions requested** (VIBRATE is a normal permission and is not listed).
11. Kill the app mid-roll and relaunch -> resumes on the same roll. (The step 4-7 regression, on the release build.)
12. Rotate the phone / change font size / dark mode: nothing breaks (the app is portrait-locked).
13. Upload to **Internal testing**; install via the Play link; the Pre-launch report shows no crashes and no 16 KB warning.

## Known limits
* The benchmark measures game frame time only (not display presentation or heat over 20+ minutes).
* Release signing and the Play Console flow are described, not exercised.
* Size, frame rate and every other number about a *real device* are unknown until you send me a report.
