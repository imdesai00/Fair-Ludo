# Step 6 - Animations, emotes, celebrations, audio, haptics

Everything is generated in code: **no audio files, no images, no animation clips, no third-party packages.** That keeps the
APK tiny, the art provably original, and - importantly for me - testable here. Preview of all ten emotes (4 frames each):
`docs/emotes_preview.png`.

## What you get

| Feature | Where | Behaviour |
|---|---|---|
| **Capture** | `CelebrationDirector.Capture` | Attacker winds up and slams (squash on landing) -> "BONK!" popup, gold star burst, camera kick, haptic, comic bonk+boing sound -> victim spins away in a high arc back to base while time drops to 25% for ~0.3 s real-time -> attacker gloats and victim sulks via emote bubbles over their corners. |
| **Token reaches home** | `Fx.Spark` (trail) + `CelebrationDirector.TokenHome` | Glowing spark trail during the last hop, then a seat-coloured + white confetti burst and an ascending bell arpeggio. |
| **Player finishes** | `SeatFinished` | Rank badge popup ("1st!"), crown drops with three bounces onto their corner and stays, three fireworks, jingle, celebrate haptic; bots cheer or applaud with emotes. |
| **Match win** | `StartPodium` | Camera flies to a podium stage; one pawn per player on gold/silver/bronze/wood blocks (heights from `PodiumLayout`), crown on the winner, fanfare, winner jumps and spins, others bob, confetti keeps falling. **Rematch** and **Main menu** buttons. |
| **Emotes** | `EmoteSystem` + `EmoteArt` | 10 emotes (Laugh, Cry, Angry, Thumbs up, Shocked, Taunt, Clap, Heart, Cool, Sleepy) x 4 frames, drawn by an SDF rasteriser in `Ludo.Logic.Art`. Tap **Emote** (bottom right) any time, even mid-animation. 1.6 s per-seat cooldown. |
| **Bot reactions** | `EmoteReactions` | Captures: attacker gloats, victim sulks (both seats, human or bot). Finishes: the finishing bot cheers, other bots applaud. Deterministic by a counter; **no randomness** of any kind. |
| **Audio** | `SoundBank` + `AudioManager` | 10 synthesised effects (roll rattle, land thud, hop blip, pounce whoosh, bonk, home arpeggio, finish jingle, win fanfare, emote pop, click) and a 16 s seamless 120 bpm loop. Separate **music** and **sound** volume (Settings, steps of 10%). |
| **Haptics** | `Haptics` + `HapticPatterns` | Tick on roll, thud on each dice bounce, bonk on capture, celebrate pattern on finish/win. Toggle in Settings. VibrationEffect, API 26+. |
| **Skippable** | all of the above | Tapping anywhere during playback skips the current animation chain (and hides emote bubbles). Time scale is always restored. |
| **Reduce motion** | `MotionSettings.Reduce` | Toggle in Settings. Disables slow-mo, camera shake, particles, pops, bob, dance and spin; hops/dice/camera snap. |

## Decisions you should challenge

* **Procedural everything.** The emotes are friendly vector-style blobs, not hand-animated characters; the sounds are synth
  (bells, thuds, a chiptune-ish loop), not recorded foley or a composed score. It is original and ~0 bytes of assets, but it
  will not sound or look "AAA". If you want that later, swap `SoundBank`/`EmoteArt` for real assets behind the same enums.
* **No Spine / sprite-sheet files.** Your brief said "sprite-sheet or Spine/2D". The sheet is built at startup (130 ms on a desktop;
  expect a few hundred ms on a phone) instead of shipped as a PNG. If that startup cost bothers you, step 8 can bake it to a PNG.
* **Auto emotes fire for humans too on captures** (your spec says a big emote pops over both corners); bots *additionally* react to finishes.
* **Pass & Play emotes** are sent as the seat whose turn it is (or the first human during a bot turn). One shared phone cannot know who tapped.
* **Slow-mo uses `Time.timeScale`.** It is restored on skip, Stop, menu, rematch and `OnDisable`; if you ever see the game stuck slow, tell me.
* **INTERNET permission is actively removed** by `Assets/Plugins/Android/LudoPermissions.androidlib` (and VIBRATE added). I could not verify the manifest merge - step 8 will check the real merged manifest with `aapt`.

## One-time Unity setup (on top of steps 4-5)

Nothing new to configure. The `.androidlib` folder is picked up automatically. If the Android build errors about it, delete the
folder and add `VIBRATE` in *Player Settings > Other Settings* instead (and tell me).

## Verified here vs NOT verified here

* **Verified (139 automated tests green):**
  * Emotes: every frame is drawn, transparent at the cell edges, not empty or full; all 40 frames are pairwise distinct (so every emote really animates); sheet packing matches single renders. I also rendered the sheet and looked at it (`docs/emotes_preview.png`); that found and fixed a muddy Cry face and unreadable Clap hands.
  * Audio (numerically, **not by ear**): no NaN/clipping, correct durations, no clicks at start/end, music is exactly 16.000 s with a silent loop seam and energy in every section, hop chirps up and the bonk falls in pitch, generation is deterministic, all audio generates in ~0.3 s on a desktop.
  * Crown/podium/FX meshes well-formed with outward winding; podium heights strictly decrease with rank; haptic patterns valid and escalating; reaction picker wraps and varies; ordinals.
  * `SourceGuardTests` still pass: no Unity, no clock, no stray randomness in the logic assembly (the sound noise uses its own `Xorshift`, never anything near dice).
* **Compile-checked** against real Unity 2021.3 assemblies (+ UGUI stub): 0 errors, and a deliberately injected typo in the new code was caught.
* **NOT verified:** how any of it **sounds, looks, or feels**; the shader; particle behaviour; slow-mo; haptic strength; the manifest merge; frame rate with effects. I have never heard a single sample of this audio.

## Test on your phone before step 7

Paste the first Console error verbatim if anything fails. Say which device.

**Audio (needs headphones once)**
1. Music starts a second or two after launch; it loops with no click at the seam. Is it annoying after 2 minutes? (Honest answer needed - it is synthesised and may grate.)
2. Roll: rattle, then a thud on each bounce. Hop: a small rising blip per square. Capture: pounce whoosh then a comic bonk/boing. Home: bright arpeggio. Finish: jingle. Win: fanfare.
3. Settings: Music -/+ and Sound -/+ change loudness independently. Music 0% silences music only.
4. Nothing is painfully loud or clipping on phone speakers vs headphones.

**Haptics**
5. Tick when you roll, thuds as the die bounces, a stronger bonk on capture, a pattern on finish/win. Haptics OFF stops them all. (Device with no vibration motor: must not crash.)

**Capture**
6. Capture a token: pounce -> BONK! -> stars -> victim spins home -> two emote bubbles over the right corners (attacker gloats, victim cries/angry/shocked). Time slows briefly then returns to normal.
7. Tap during the capture: it fast-forwards, the board ends correct, and **speed is back to normal** afterwards.

**Home / finish / win**
8. Token reaching home: sparkle trail on the last hop, confetti burst, chime.
9. All four tokens home: "1st!" popup in your colour, crown drops with bounces and **stays** on your corner, fireworks, bots emote.
10. Game over: camera flies to the podium; winner on the tallest block with a crown, jumping and spinning; **Rematch** starts a fresh game with the same players/level; **Main menu** works. Podium blocks sorted by actual finishing order.

**Emotes**
11. Open **Emote**, tap each of the ten: bubble appears over *your* corner, animates, floats up, fades; spamming within 1.6 s is ignored.
12. Emote button works *during* an animation, and tapping the screen to skip hides the bubbles.

**Reduce motion**
13. Turn it ON: no slow-mo, shake, particles, dance, bobbing or pops; the game is still fully playable and information (BONK!, rank popup, emotes) still shows.

**Regression (from earlier steps)**
14. Dice top face still equals the HUD number on every roll; mashing Roll still produces exactly one roll; kill/relaunch mid-roll still resumes on the same roll.
15. ~60 fps while confetti + fireworks + emotes are on screen (note the device); no hitch on the first capture (particle systems are created lazily).

## Known limits (not bugs)
* Settings screen is a throwaway row of buttons; real menus/settings/stats are step 7.
* Emote bubbles are billboards high above the corner; on a very tall tilted view the far corners' bubbles are smaller.
* The podium reuses seat pawns (token 0); there is no per-player avatar.
