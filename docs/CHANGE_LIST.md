# LUDO: agreed change list (NOT implemented yet; owner will say when to start)

Status key: [ ] to do, [-] decided not to do.

## A. Gameplay feel and animation
- [ ] A1. Remove the **Bot speed** and **Reduce motion** settings. **Full animations always.** Fixed, natural bot pacing, short pauses (think ~0.4 s, kill ~0.6 s, quicker when only one move is possible). Owner will tune the numbers after testing.
- [ ] A2. **Full 3D dice roll** (real 3D cube tumbling and landing on the drawn face). The value is still drawn before the animation.
- [ ] A3. **Token hops** fully animated, with polish (landing bounce, short trail). Further animation details will come with the owner's fix list.
- [ ] A4. **Killed-token animation:** a killed token **traces its path in reverse**, square by square, back to its start square, then slides into its yard. Smooth easing. Whole trip capped at ~1.4 s (faster per square on long trips). The killer's extra roll waits until it has landed.
- [x] A5. **Play again** after a match: same players and bots, new match (already exists). No seat rotation (owner: not needed).

## B. Wording
- [ ] B1. Replace **capture / captured** with **killed** everywhere: toasts ("Kill! Roll again"), stats ("Kills", "Killed by", "Kill share", "Who killed whom"), history, results, Fairness/other texts, the GDD. Example: "Player 1 killed Bot 2".
- [-] B2. No kill banner during play (owner said no).

## C. Look
- [ ] C1. **15 proper vector avatars (not emoji)**, drawn by me as original flat characters; Google Play Games avatars are a style reference only. Bots get default ones. Photo avatars stored at 256 px.
- [ ] C2. **Softer colours: option B chosen** (yards, lanes, arrows, start cells and centre triangles at **-15% saturation**; tokens stay fully vivid; yellow handled so it does not turn khaki).
- [ ] C3. **Sharper for the Pad 7 (up to 3.2K):** full-density canvas (already), 256 px photos, vector avatars, crisp icons.
- [-] C4. No 3D board. No colour-blind work. No phone-layout work.

## D. Sound (final)
- [ ] D1. Rename the sound event **capture -> kill** (file name `kill.mp3`).
- [ ] D2. **Events with sound slots** (all kept): Dice roll, Six, Token step, Token out, Kill, Killed token lands in yard, Token home, Player finished, Victory, No move, Two sixes in a row, Turn change, Button click. Sounds play for every player's actions, bots included.
- [ ] D3. **Built-in sounds:** every event keeps **3-4 built-in variants** (Classic, Arcade, Soft, Cartoon). The owner **chooses the variant per event in the app**.
- [ ] D4. **In-app sound manager** (Sound & Feedback): add sounds from the device to any event; **up to 8 per event, each up to 5 s and 2 MB**; **one is picked at random each time and never the same twice in a row**; preview and delete. **As soon as an event has a custom sound, only custom sounds play for it and the built-in one stops.** If all custom sounds are removed, the chosen built-in variant plays again. Meme clips are added directly in the app (no rebuild). Library stored on the device.
- [ ] D5. **Settings (Sound & Feedback):**
  - **Game sound** on/off + **volume slider** (when on). Built-in sounds are made **louder (about 2.5x)**; the slider controls the final level, so the owner can bring it down.
  - **Music** on/off + **volume slider** (when on).
- [ ] D6. **Music:** built-in generated ambient loops (3 to choose from) **and** the owner's own tracks added in the app. Details in open questions.

## E. Platform
- [ ] E1. Remove the **Vibration** setting and the **VIBRATE permission** (Pad 7 has no vibration motor). The app then needs no permissions.
- [ ] E2. Fix the **"made for an older version of Android" install warning** by raising the target SDK (needs a newer Android platform jar; will try Maven Central and report if it is blocked).

## F. Owner's fix list (from testing)
1. Replace capture with killed everywhere (same as B1).
*(more items to be added after testing)*

## G. Reminders for later

- [ ] G1. **Remind the owner:** backup/restore was removed. Uninstalling or clearing app data wipes profiles, stats, history, the saved match and (once D2 exists) the custom sound library. Revisit an export/import file.
- [-] G2. Seat rotation: not needed.

## H. Open questions (waiting for the owner)
- H1. Music defaults: should **music** and **game sound** both start ON? (proposal: both on; music at 40%, game sound at 80%).
- H2. Own music tracks: play them in **random order, looping**, plus choose "built-in loop N" or "my tracks"? Plays on menus and in the game? (proposal: yes to both; continues quieter while paused.)
- H3. Music **ducking**: lower the music briefly while a kill / win sound plays. (proposal: yes.)
- H4. Total storage limit for the custom sound/music library (proposal: 60 MB, with a warning before it is full).
