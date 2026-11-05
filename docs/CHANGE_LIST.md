# LUDO: agreed change list (NOT implemented yet; owner will say when to start)

Status key: [ ] to do, [-] decided not to do.

## A. Gameplay feel and animation
- [x] A1. Remove the **Bot speed** and **Reduce motion** settings. **Full animations always.** Fixed, natural bot pacing, short pauses (think ~0.4 s, kill ~0.6 s, quicker when only one move is possible). Owner will tune the numbers after testing.
- [x] A2. **Full 3D dice roll** (real 3D cube tumbling and landing on the drawn face). The value is still drawn before the animation.
- [x] A3. **Token hops** fully animated, with polish (landing bounce, short trail). Further animation details will come with the owner's fix list.
- [x] A4. **Killed-token animation:** a killed token **traces its path in reverse**, square by square, back to its start square, then slides into its yard. Smooth easing. Whole trip capped at ~1.4 s (faster per square on long trips). The killer's extra roll waits until it has landed.
- [x] A5. **Play again** after a match: same players and bots, new match (already exists). No seat rotation (owner: not needed).

## B. Wording
- [x] B1. Replace **capture / captured** with **killed** everywhere: toasts ("Kill! Roll again"), stats ("Kills", "Killed by", "Kill share", "Who killed whom"), history, results, Fairness/other texts, the GDD. Example: "Player 1 killed Bot 2".
- [-] B2. No kill banner during play (owner said no).

## C. Look
- [x] C1. **15 proper vector avatars (not emoji)**, drawn by me as original flat characters; Google Play Games avatars are a style reference only. Bots get default ones. Photo avatars stored at 256 px.
- [x] C2. **Softer colours: option B chosen** (yards, lanes, arrows, start cells and centre triangles at **-15% saturation**; tokens stay fully vivid; yellow handled so it does not turn khaki).
- [x] C3. **Sharper for the Pad 7 (up to 3.2K):** full-density canvas (already), 256 px photos, vector avatars, crisp icons.
- [-] C4. No 3D board. No colour-blind work. No phone-layout work.

## D. Sound (final)
- [x] D1. Rename the sound event **capture -> kill** (file name `kill.mp3`).
- [x] D2. **Events with sound slots** (all kept): Dice roll, Six, Token step, Token out, Kill, Killed token lands in yard, Token home, Player finished, Victory, No move, Two sixes in a row, Turn change, Button click. Sounds play for every player's actions, bots included.
- [x] D3. **Built-in sounds:** every event keeps **3-4 built-in variants** (Classic, Arcade, Soft, Cartoon). The owner **chooses the variant per event in the app**.
- [x] D4. **In-app sound manager** (Sound & Feedback): add sounds from the device to any event; **up to 8 per event, each up to 5 s and 2 MB**; **one is picked at random each time and never the same twice in a row**; preview and delete. **As soon as an event has a custom sound, only custom sounds play for it and the built-in one stops.** If all custom sounds are removed, the chosen built-in variant plays again. Meme clips are added directly in the app (no rebuild). Library stored on the device.
- [x] D5. **Settings (Sound & Feedback):**
  - **Game sound** on/off + **volume slider** (when on). Built-in sounds are made **louder (about 2.5x)**; the slider controls the final level, so the owner can bring it down. Defaults: on, 80%.
  - **Music** on/off + **volume slider** (when on). **Default: off**; it only plays if switched on in settings.
- [x] D6. **Music: ONE built-in calm background music** (generated on the device, seamless loop). No own tracks, no loop choice, **no ducking and no audio-focus handling**: music and game sounds simply play together. Plays on menus and in the game (also while paused); stops when the app goes to the background.

## E. Platform
- [x] E1. Remove the **Vibration** setting and the **VIBRATE permission** (Pad 7 has no vibration motor). The app then needs no permissions.
- [x] E2. Fix the **"made for an older version of Android" install warning** by raising the target SDK (needs a newer Android platform jar; will try Maven Central and report if it is blocked).

## F. Owner's fix list (from testing)
1. [x] capture -> killed everywhere (1.1.0).
2. [x] Progress 100% only with all four coins home (1.2.0).
3. [x] Blur/liquid glass reworked: refraction option removed, new liquid glass (rim light, specular crescent, edge refraction, coloured under-glow).
4. [x] Platform: installs without warning (target API 34).

### Round 3 (1.2.0), 24 items
1 [x] die viewed straight on after the roll and smaller (stays inside its panel) | 2 [x] no install warning | 3 [x] liquid glass redone, refraction slider removed | 4 [x] richer themes: each theme has its own picture (city, mountains, forest, orbs, aurora, crowns) | 5 [x] killed-coin trip slower (up to 2.1 s) | 6 [x] centre notifications removed (the finished-player celebration banner stays) | 7 [x] home corner of the player on turn pulses | 8 [x] step animation slower (190 ms) | 9 [x] new comet-style glowing trail | 10 [x] coins slightly bigger | 11 [x] circles around coins in the yard removed | 12 [x] movable coins glow and bob (no ring) | 13 [x] pattern removed from the board | 14 [x] hint text under the board removed | 15 [x] panels: short progress bar, name centred above it, avatar beside it, gap to the die | 16 [x] stacked coins overlap slightly | 17 [x] curved corners fixed (outline follows the frame) | 18 [x] only 4 visible stars (start squares are safe, no star) | 19 [x] arrows redrawn inside their own square | 20 [x] LUDO title removed in game | 21 [x] pause button removed; invisible tap area on the centre of the board | 22 [x] game sound louder (about 4.5x the original) | 23 [x] 9 menu pictures + theme default, light/dark aware, optional new picture on every screen | 24 [x] 7 live wallpapers during a match (light/dark aware) or a static picture

### Round 4 (1.2.1), 14 items
1 [x] pages keep their scroll position when a control on them is used | 2 [x] home corner: only the coloured band brightens, very slightly (no white border) | 3 [x] thicker coloured yard band, bigger yard coins | 4 [x] empty coin spots stay visible as coloured discs | 5 [x] coin shadow removed | 6 [x] glossy button-style coins | 7 [x] coins keep clear of square borders | 8 [x] equal spacing around the die in every panel | 9 [x] bar + name next to the die, avatar beside them, box hugs its content | 10 [x] flag sits inside the progress bar | 11 [x] arrows centred (measured from pixels) | 12 [x] liquid glass rebuilt (no overlays or filters) | 13 [x] glass = No glass / Glass, then Frosted or Liquid with only Blur intensity (min 4 px) | 14 [x] dark gap between menu cards removed (no dark shadows on glass)

## G. Reminders for later

- [ ] G1. **Remind the owner:** backup/restore was removed. Uninstalling or clearing app data wipes profiles, stats, history, the saved match and (once D4 exists) the custom sound library. Revisit an export/import file.
- [-] G2. Seat rotation: not needed.

## H. Open questions
- None right now. (Custom sound clips keep the per-clip limits of 8 per event, 5 s and 2 MB each; there is **no total storage cap**.)

## Round 5 - Build 1 (v1.3.0): gameplay, board, animation, performance
- Kill rule: landing on a pile kills ONLY the single most advanced opponent coin (mixed piles too). C# reference engine changed the same way; differential fixture regenerated; new unit tests (web/test/killone.test.js, RulesTests.cs).
- RNG audit: dice path takes no board input; statistical test (web/test/rng-bias.test.js) simulates full games and compares kill-enabling rolls with chance: 881,019 rolls, 211,345 with a possible kill, hits 44,831 vs 44,777 expected (z = 0.29). No bias.
- Setup: seats Seat 1, 2 / Seat 4 (bottom-left), Seat 3 (bottom-right); "Coins & dice" panel (5 coin shapes, 6 dice themes, live board preview, saved per profile); typed names become profiles.
- Board: grid inset inside the outline so all squares are equal; yard coins pulled toward yard centre; rounded white yard squares; stronger yard pulse; symmetric final-home layouts; visible trail on white; slower release and kill return.
- Dice: pointer triangle, shadow and glow filter removed; cube gets an inner core (no edge slivers).
- Celebration (fireworks, confetti, crown, winner avatar) then a detailed match leaderboard; pause Dice Fairness = this match only; Themes and Sound moved under Settings.
- Performance: static board layer painted once, coin sprite cache, 30 fps idle / 60 fps animating, no panel blur over live wallpaper, loading screen that preloads sounds, avatars, dice and board art; native splash colour.
- NOT implemented by decision: forced six after 7-10 stuck turns (pure RNG). REMINDER: backup/restore was removed earlier; uninstall or clear data wipes everything.

## Round 5 - Build 2 (v1.4.0): complete UI revamp (includes everything in Build 1)
- New shell: floating glass tab bar (Play/Resume, Profiles, Leaderboard, Stats, History) plus a separate round Settings button; new 3D LUDO logo with a coin O.
- Leaderboard: sortable table (default wins per match), 12 columns: matches, wins, win/match, kills, deaths, kills/match, deaths/match, kill/death, #2, #3, lose, lose/match; avatars incl. bots.
- Stats per player: matches/wins/kills, win breakdown (#1/#2/#3/lose), kills/deaths with K/D, overall dice fairness, who killed whom.
- History = Matches + Dice fairness. Profiles = pastel cards, big avatars, achievement badges.
- Themes: six brand-new themes (Sakura, Lagoon, Ember, Cocoa, Graphite, Citrus) x light/dark x none/frosted/liquid; blur, transparency and progressive-blur switch; two new live wallpapers (petals, embers).
