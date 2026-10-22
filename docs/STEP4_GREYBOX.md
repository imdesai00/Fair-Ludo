# Step 4 - Greybox board

Flat, top-down, procedural-sprite board you can play on a phone. **No scene or prefab files**: a
`[RuntimeInitializeOnLoadMethod]` bootstrap builds camera, input, UI and board in whatever scene is open.
It exists to prove the *flow* (roll -> choose -> animate -> next turn -> save/resume) before any art is spent.

## One-time Unity setup

1. Unity 6 LTS, **3D (URP)** template. Copy `Assets/Game` and `Assets/Tests` into it. Wait for compile - expect **0 errors**.
2. **Edit > Project Settings > Player**
   * *Other Settings > Active Input Handling* = **Both** (the greybox uses the classic `StandaloneInputModule`; with "Input System Package (New)" only, taps silently do nothing - the app logs an error telling you this).
   * *Resolution and Presentation > Default Orientation* = **Portrait**.
   * Android: *Minimum API* 26, *Scripting Backend* **IL2CPP**, *Target Architectures* **ARM64** only.
3. **File > Build Profiles**: add the open scene (e.g. `SampleScene`), platform Android, **Development Build ON** for now (so `adb logcat` shows exceptions), *Build And Run* with the phone on USB debugging.
4. Editor smoke test: open the scene, press Play, use a portrait Game-view aspect (e.g. 1080x2400).

## What is in it

| File | Job |
|---|---|
| `Logic/Layout/BoardLayout.cs` | **Pure C#, unit-tested.** (seat, token, progress) -> grid point. Ring = 13 hand-written cells rotated 3x, so symmetry is guaranteed. |
| `GreyboxStyle`, `SpriteFactory` | Okabe-Ito colours **plus a unique shape per seat** (circle / square / triangle / diamond); anti-aliased procedural sprites. |
| `BoardView`, `TokenView` | Draws cells/safe stars/start marks/home columns; tokens with big (1.05-radius) touch colliders, glow ring on legal tokens, fan-out when tokens share a square. |
| `MatchController` | The only place that sequences a match: waits for human/bot input -> `GameSession.TryRoll/TryMove` -> plays the returned events -> `EndPlayback()`. |
| `GreyboxUI` | Code-built uGUI: HUD, menu, dice-stats panel, results, tap-anywhere-to-skip layer, safe-area fitter. Throwaway - replaced by TextMeshPro screens in step 7. |
| `SaveStore` | JSON in `persistentDataPath`, write-temp-then-swap. Saves on every state change, **before** animations. Also persists lifetime dice stats. |

Greybox simplifications (deliberate): default `RuleSettings` only (no settings screen until step 7); the dice is a big
number with a fixed 8-frame cycle (no `UnityEngine.Random` anywhere near dice - the result is already drawn
before the cycle starts); legacy `Text` instead of TextMeshPro.

## Verified here vs NOT verified here

* **Verified (automated):** all logic including `BoardLayout` (52 distinct ring cells, only 4 corner-cut diagonals, rotational symmetry, every home column entered orthogonally from its seat's last ring square, base slots in the right corners).
* **Compile-checked** against real Unity 2021.3 core-module reference assemblies + a stub for UGUI: `Presentation/*.cs` compile with 0 errors/warnings. A deliberately injected typo was caught, so the check works. The UGUI calls were checked only against my memory of that API.
* **NOT verified:** anything that runs in Unity - no frame was ever rendered, no tap ever delivered. Treat the first Play press as the real test and report the first console error verbatim.

## Test on your phone before step 5

Report pass/fail per line; include the console / `adb logcat` error text for any failure.

**Display**
1. Portrait only; board fills the width; nothing under the notch/punch-hole/gesture bar (try an 18:9 *and* a 21:9 device or emulator profile).
2. Board is symmetric; 4 coloured bases in the corners; stars (dark diamonds) and start squares (tinted + seat shape) visible; coloured home columns lead to the centre.
3. **Colour-blind check:** screenshot, desaturate (or Settings > colour correction > greyscale). You must still tell all four seats apart by shape alone.

**Flow**
4. Menu -> *Vs Bots*, 4 players, Hard -> START. You are Red Circle; the other three move on their own.
5. Roll button works; **mash it 20 times** - only one roll must happen. Dice stats total must go up by exactly 1.
6. Roll a 6 with all tokens home: token auto-leaves base, "rolls again".
7. With 2+ legal choices: legal tokens glow; tap a glowing token (can you hit it with a thumb first try? note misses); tapping a non-glowing token does nothing.
8. Tap during any animation: it fast-forwards, board ends in the correct state; the *next* bot pause is still normal length (regression from a bug I fixed).
9. Capture someone: victim flies to its base; attacker rolls again. Land on a star / start square: no capture.
10. Three sixes in a row: "turn lost" message, nothing moves (rare - play on).
11. Pass & Play, 4 humans: each seat is prompted by name in turn.
12. 2-player mode uses opposite corners; the empty corners are dimmed and have no tokens.
13. Finish a whole game: results list shows ranks 1-3 then the last seat; "Main menu" works; Resume is gone.

**Save / resume (the fairness-critical one)**
14. Roll, then **swipe the app away while the dice number is still cycling**. Relaunch -> Resume. You must be back at the *same roll* (status: "rolled N. Tap a glowing token") or the turn after it - never a fresh roll for the same turn.
15. Kill the app on a bot's turn; Resume continues the match.

**Fairness screen**
16. Play ~100 rolls, open *Dice stats*: session and lifetime counts add up to the same number of rolls you made; kill/relaunch - lifetime kept, session reset.

**Hardware**
17. Roughly 60 fps and no hitches in the Unity Profiler / `adb shell dumpsys gfxinfo <package>` while tokens hop (note the device model; real profiling is step 8).
18. Release-style manifest check later (step 8): the greybox must not need the INTERNET permission.

## Known limits (do not report as bugs)
* Greybox visuals, legacy font, no sound/haptics, no emotes, no rules toggles UI.
* Tokens sharing a square are shrunk and fanned out; very crowded squares (4+) get cramped.
* No "Reduce motion" setting yet (step 6), though every animation is already tap-skippable.
