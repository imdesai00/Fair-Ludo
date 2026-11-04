# LUDO: agreed change list (NOT implemented yet; owner will say when to start)

Status key: [ ] to do, [-] decided not to do.

## A. Gameplay feel and animation
- [ ] A1. Remove the **Bot speed** and **Reduce motion** settings. **Full animations always.** Fixed, natural bot pacing, short pauses (think ~0.4 s, kill ~0.6 s, quicker when only one move is possible). Owner will tune the numbers after testing.
- [ ] A2. **Full 3D dice roll** (real 3D cube tumbling and landing on the drawn face). The value is still drawn before the animation.
- [ ] A3. **Token hops** fully animated, with polish (landing bounce, short trail). Further animation details will come with the owner's fix list.
- [ ] A4. **Killed-token animation:** a killed token **traces its path in reverse**, square by square, back to its start square, then slides into its yard. Smooth easing. Whole trip capped at ~1.4 s (faster per square on long trips). The killer's extra roll waits until it has landed.
- [ ] A5. **Play again** after a match: same players and bots, new match (already exists; refinements such as seat rotation come later with the fix list).

## B. Wording
- [ ] B1. Replace **capture / captured** with **killed** everywhere: toasts ("Kill! Roll again"), stats ("Kills", "Killed by", "Kill share", "Who killed whom"), history, results, Fairness/other texts, the GDD. Example: "Player 1 killed Bot 2".
- [-] B2. No kill banner during play (owner said no).

## C. Look
- [ ] C1. **15 proper vector avatars (not emoji)**, drawn by me as original flat characters; Google Play Games avatars are a style reference only. Bots get default ones. Photo avatars stored at 256 px.
- [ ] C2. **Softer colours:** first a before/after **comparison image** (yards, lanes, centre softened; tokens stay vivid); the owner picks.
- [ ] C3. **Sharper for the Pad 7 (up to 3.2K):** full-density canvas (already), 256 px photos, vector avatars, crisp icons.
- [-] C4. No 3D board. No colour-blind work. No phone-layout work.

## D. Sound
- [ ] D1. Rename the sound event **capture -> kill** (file name `kill.mp3`).
- [ ] D2. **In-app sound manager** (Sound & Feedback): add sounds from the device for any event, **several sounds per event, one chosen at random each time**, preview, delete. Built-in synthesised sound plays when an event has none. Details to confirm (see questions).
- [ ] D3. Owner will supply the meme sound clips later.

## E. Platform
- [ ] E1. Remove the **Vibration** setting and the **VIBRATE permission** (Pad 7 has no vibration motor). The app then needs no permissions.
- [ ] E2. Fix the **"made for an older version of Android" install warning** by raising the target SDK (needs a newer Android platform jar; will try Maven Central and report if it is blocked).

## F. Owner's fix list (from testing)
1. Replace capture with killed everywhere (same as B1).
*(more items to be added after testing)*

## G. Reminders for later
- [ ] G1. **Remind the owner:** backup/restore was removed. Uninstalling or clearing app data wipes profiles, stats, history, the saved match and (once D2 exists) the custom sound library. Revisit an export/import file.
- [ ] G2. Seat rotation / extra play-again options (owner will specify).
