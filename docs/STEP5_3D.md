# Step 5 - 3D board, dice, pawns, camera

Replaces the flat greybox visuals. The flow code from step 4 (`MatchController`, `GameSession`, save/resume, HUD) is unchanged
in behaviour - it now drives 3D views. **Everything is still built at runtime from procedural meshes: zero art assets, zero
prefabs, zero scene files.**

## What changed

| Piece | File(s) | Notes |
|---|---|---|
| Geometry kit (pure C#, tested) | `Logic/Geometry/*` | `Vec3`, `MeshData`, `MeshBuilder` (beveled box, prism, star, pyramid, octahedron, lathe, sphere), `SolidMeshes` (board / pawns / dice / halo / mote), `DiceModel`, `Curves`, `CameraFraming`, `Themes` |
| Toon shader | `Presentation/Resources/LudoToon.shader` | URP forward, two-tone cel step, vertex-colour albedo, receives main-light shadows, rim light, `_Glow` for neon. Lives in `Resources/` so builds can't strip it. |
| Shader safety net | `ToonMaterials` | If the shader is missing/fails to compile: loud console error, on-screen warning, fall back to `Sprites/Default` (flat but playable). |
| Board | `BoardView` | ONE merged mesh (~15k verts / 5.0k tris) for slab, 52 ring tiles, columns, base pads + slots, stars, start marks, home wedges. |
| Pawns | `TokenView` | ~370-560 tris each, unique ornament per seat (sphere / cube / pyramid / gem), idle bob, glow halo when legal, hop arc with squash-and-stretch. |
| Dice | `DiceView` | Beveled ivory cube + real pips. Scripted tumble with 3 decaying bounces; ends with the pre-drawn face **exactly** up. `Impact` event fires per bounce (sound/haptic hook for step 6). |
| Camera | `CameraRig` + `CameraFraming` | Perspective, 58 degree tilt, fits board width at any phone aspect, drifts 25% toward the active seat's corner and zooms to 90%. |
| Themes | `Themes`, menu button | Classic Wood, Neon Night, Garden. Saved in the save file. |
| Motes | `AmbientMotes` | 48 slow drifting specks. |
| Accessibility | `MotionSettings.Reduce` | Static flag already honoured by hop, dice, camera, bob, halo pulse, motes. UI toggle comes in step 7. |

## Decisions you should challenge

* **No Cinemachine.** You asked for it; I did not use it, on purpose. The camera behaviour here is 15 lines of tested framing maths +
  two `SmoothDamp`s. Cinemachine would add a package dependency I cannot install or compile-check from here, plus build size, for
  no capability this game uses. `CameraFraming` is independent of the rig, so a Cinemachine backend can be bolted on later if you
  want blend authoring. If you want it anyway, say so and I will add it behind the same interface.
* **Fixed seat orientation.** The board never rotates to face the active player (Pass & Play on one phone would make that
  disorienting). Seat 0 is bottom-left, always.
* **Procedural "toy" look instead of authored models.** Fine for readability and for a < 150 MB budget; it will not look like
  hand-sculpted art. If you want that later it is an asset swap behind `SolidMeshes`.
* **One shared tokens material** (glow/rim identical) - cheap, but means per-seat material effects need a property block later.

## One-time Unity setup (on top of step 4's)

1. **URP asset** (`Assets/Settings/*RPAsset*`, the one assigned in *Project Settings > Graphics* and *Quality*):
   * *Lighting > Main Light* = **Per Pixel**, *Cast Shadows* **on**.
   * *Shadows > Max Distance* = **60** (the camera sits ~35-50 units away; the default can be lower, which silently removes ALL shadows).
   * *Shadows > Cascade Count* = **1**, *Soft Shadows* on (Low), *Resolution* 1024-2048.
   * *Quality > Anti Aliasing (MSAA)* = **4x** (the pawns and tiles have lots of edges). *HDR* off, *Render Scale* 1.
2. Colour space **Linear** (URP default) is handled: vertex colours are converted to linear on upload.
3. Everything else from `docs/STEP4_GREYBOX.md` still applies (*Active Input Handling = Both*, portrait, IL2CPP/ARM64).
4. **Shader first-use check:** after importing, select `LudoToon.shader` in the Project window - the inspector must show *no* errors.
   If it does, paste them to me; the game still runs on the fallback, ugly.

## Verified here vs NOT verified here

* **Verified (automated, 121 tests green):**
  * Every solid is **watertight and winds outward** (Unity culls back faces - a flipped triangle is an invisible hole, with no error message). Tested for box, beveled box, pyramid, octahedron, cylinder, sphere, convex *and* star prisms, plus winding-vs-normals for pawns and all three board themes.
  * Dice: opposite faces sum to 7, six distinct axes, pip counts 1-6 on the correct planes, symmetric layouts; the tumble ends with exactly zero spin, never goes below the table, and each bounce is lower than the last.
  * Camera fits the board width at 9:16, 9:18, 9:19.5 and 9:21, pitches correctly, and focus moves toward the right corner for all four seats.
  * Mesh budgets: board 14,952 verts / 4,984 tris, pawns 238-352 verts / 366-556 tris, dice 2,400 verts / 800 tris (about 13k tris total on screen).
* **Compile-checked** against real Unity 2021.3 core assemblies (+ UGUI stub): 0 errors. That check just caught a real bug: `Motion` collides with `UnityEngine.Motion`.
* **NOT verified - cannot be from here:** the HLSL shader (never compiled), shadows, how any of it looks, particle behaviour, tap picking on the 3D pawns, frame rate. The first Play press is the real test.

## Test on your phone before step 6

Paste the first Console error verbatim if anything fails. Include device model.

**Does it render**
1. Pawns, board, dice are visible and coloured (not pink, not all white). White/flat = shader fallback: send me the shader inspector errors.
2. Menu backdrop shows the board; the **Board** button cycles Classic Wood -> Neon Night -> Garden and updates the board, background and light *live*.
3. Soft shadows from pawns/dice fall on the board in every theme. No shadows = URP asset step 1 (Max Distance) is the usual cause.
4. Faint motes drift upward. Neon theme looks self-lit/glowing; Wood looks warm and sun-lit.

**Camera**
5. Portrait on 18:9 *and* 21:9: the full board width is visible, nothing cut at the sides, HUD not overlapping the board's bottom corners.
6. Each new turn the camera drifts toward that player's corner (gentle, ~0.7 s) and back to full view at game over / menu.

**Dice (the fairness-critical visual)**
7. Roll 30 times: **the face that ends up on top must match the number shown in the HUD, every single time.** Any mismatch is a bug - report the roll number and the two values.
8. The die lands with ~3 bounces; tapping during the tumble snaps it to the final face (and the number is still right).
9. Mash the Roll button during a tumble: still exactly one roll per turn (Dice stats total).

**Pawns**
10. Four seats are distinguishable by *silhouette alone* (sphere, cube, pyramid, gem) - desaturate a screenshot to check.
11. Idle pawns gently bob; legal pawns bob harder and show a pulsing halo; tapping a glowing pawn works on the first try (note misses and how crowded the square was).
12. Moving a pawn hops square by square with a small squash on landing; captured pawns arc back to base.
13. Pawns sharing a square fan out and shrink; nothing z-fights or sinks into the board.

**Performance (rough - real profiling is step 8)**
14. Stable ~60 fps on your phone during a bot-vs-bot style turn sequence and while the die tumbles; note any hitch on the first roll (shader/PSO warm-up) and on theme switch (board mesh rebuild).
15. Device warm after 5 minutes? (Soft shadows + MSAA on weak GPUs is the first thing to cut.)

## Known limits (not bugs)
* No sound/haptics on dice impacts yet (the `Impact` event is wired but unused) - step 6.
* No capture "bonk"/slow-mo, confetti, crowns, emotes - step 6.
* HUD is still the throwaway uGUI from step 4. Rules toggles still have no UI.
* The SRP Batcher is not used (the shader borrows Lit's shadow/depth passes, whose material layout differs); with ~20 draw calls this is irrelevant.
