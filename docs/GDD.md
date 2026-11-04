# Fair Ludo: Game Design Document (final requirements)

Scope: the shipped edition (web tech in an Android WebView, `FairLudo.apk`). Rules, dice and bots are identical in the Unity edition; Unity differs only in presentation (see Appendix).

---

## 1. Product summary
- Offline, local-only 4-player Ludo for Android. No ads, IAP, analytics, accounts, or network (only permission: VIBRATE).
- Core promise: **provably fair dice**. One cryptographic dice service, no rubber-banding, nothing can influence a roll.
- Modes: **Vs Bots** and **Pass & Play**. 2-4 players. Portrait first; landscape and tablet supported.
- Data: one local save (localStorage JSON with backup copy). No database server.

## 2. Board layout
1. Classic cross board on a **15 x 15 grid**; flat 2D top-down style.
2. **52-square shared ring** (13 per quarter), travelled by every colour.
3. **4 home columns**, 5 squares each, one per colour, entered from the ring.
4. **Centre**: 4 coloured triangles meeting at the middle (the home).
5. **4 yards** (6 x 6 corners): coloured square, white inner square, 4 solid discs = token slots.
6. **Seat positions and colours** (clockwise on screen):

| Seat | Corner | Colour (Meadow) | Home column enters from |
|---|---|---|---|
| 0 | Bottom-right | Blue `#22b3ee` | right edge |
| 1 | Bottom-left | Red `#e8272d` | bottom edge |
| 2 | Top-left | Green `#1fa84a` | left edge |
| 3 | Top-right | Yellow `#f6c515` | top edge |

7. **Start square** of a colour: ring index `13 x seat`, filled with that colour (white star).
8. **Safe squares**: each start square plus the square 8 steps after it (index mod 13 = 0 or 8): 8 in total. Non-start safe squares are grey with a grey star.
9. **Arrows** in each colour sit on the ring square where tokens turn into their home column, pointing inward.
10. Home-column squares are filled with the owner's colour. Seats not in play are greyed out.
11. 2 players use opposite corners (seats 0 and 2); 3 players use seats 0, 1, 2; 4 players use all.

## 3. Token mechanics
1. 4 tokens per player. All start in the yard (**progress -1**).
2. Position is a **progress value**: -1 yard; 0-50 ring (0 = own start square); 51-55 home column; 56 home.
3. A token travels 56 steps from its start to home. Direction is **clockwise** on screen for every colour.
4. **Release**: a token leaves the yard only on a roll of **6**, landing on its own start square (progress 0).
5. **Move**: roll value `r` moves a token from `p` to `p + r`. A move is legal only if `p + r <= 56`: **exact roll needed to reach home**; overshooting is illegal. Tokens already home never move.
6. A player chooses which legal token to move. If no token can move, the turn passes ("No move").
7. **Auto-move** (toggle): if all legal moves are equivalent (tokens on the same progress count as one choice), the move is made automatically.
8. **Capture**: landing on a ring square holding opponent tokens sends **all** of them back to their yards. Not allowed on a safe square (if Safe squares is on). Own tokens never capture each other and may share a square. There are no blockades.
9. Only ring squares can capture or be captured. Home-column squares and home are always safe.
10. **Home**: a token that reaches 56 is finished for good.
11. **Stacking (visual)**: tokens sharing a square shrink (2 / 3 / 4+ get progressively smaller) and sit inside that square. A moving token is never part of a stack, and stacks resize smoothly, so nothing jumps to another square.
12. A token that can move is highlighted (pulsing ring, bobbing); the player taps it. Tapping picks the nearest legal token; equivalent tokens are interchangeable.

## 4. Turn and rules flow
1. Play order is seat order clockwise: 0 -> 1 -> 2 -> 3, skipping empty seats and finished players.
2. Each turn: roll -> (if a legal move exists) choose token -> move -> events resolve -> next turn or extra roll.
3. **Extra roll** (any one is enough, none stack): rolling a 6, capturing, or bringing a token home. Not granted on the move that finishes the player's last token.
4. **Three sixes**: three 6s in a row in one turn forfeits the turn (the third 6 is not played). The counter resets whenever the turn passes.
5. **Finishing**: the first player with all 4 tokens home is rank 1, then 2, and so on. Finished players are skipped.
6. **Game over** when all but one player has finished; the remaining player takes last place automatically.
7. Ranking is shown on a results screen with podium, plus a record in History.

### Rule toggles (Settings; all on = "Classic")
| Toggle | Default |
|---|---|
| Extra roll on a six | On |
| Three sixes lose the turn | On |
| Extra roll on capture | On |
| Extra roll when a token gets home | On |
| Safe squares (stars) | On |
| Auto-move when only one move | On |

Settings show "Classic" or "N changed". Changes apply to new games; a saved game keeps the rules it started with.

## 5. Dice logic (fairness requirements)
1. **One dice service** produces every roll for humans and bots. Nothing else can create a roll the engine accepts (rolls are issued tokens; forged or wrong-seat rolls are rejected).
2. Randomness: the device cryptographic generator (`crypto.getRandomValues`) with **rejection sampling** (no modulo bias). Uniform 1-6.
3. No seeded or injectable randomness for dice, no weighting by score, turn, difficulty or history, and no catch-up/rubber-banding. Bots roll the same dice as humans.
4. The **value is drawn before the animation**. The tumble is cosmetic: it cycles a fixed face order and lands on the already-drawn value.
5. **Input lock**: dice and tokens ignore taps while a roll or move animation is running.
6. Every roll is independent; a six does not make another six more or less likely.
7. **Dice Fairness screen** (also reachable from Pause and Results):
   - Tabs **This session** and **Lifetime**.
   - Total rolls and per-face count and percentage (fair share 16.7%) with bars.
   - Per-player table: rolls, sixes, **longest gap without a six**.
   - **Chi-square** test (5 degrees of freedom) with p-value. Fewer than 60 rolls: "Need more rolls". p < 0.01: "Unusual". p < 0.001: "Very unusual". Otherwise "Consistent with a fair die".
   - Explainer line: *"Every roll is independent. Streaks happen in real randomness."*
8. Acceptance tests: 1,000,000 rolls pass chi-square; P(6 after a 6) is about 1/6; each face within 0.5% of 1/6; `Math.random` banned in the source; only the dice module touches the generator.

## 6. Game modes and match setup
- **Vs Bots**: you are seat 0 (blue). Choose 2, 3 or 4 players and one bot level for all bots.
- **Pass & Play**: 2-4 humans on one device.
- Setup screen shows player count, bot level (Vs Bots only), a row per human player (avatar, name, **Profile** button), a rules summary with **Edit**, and **Start game**.
- **Resume game** appears on the main menu when a match is saved.

## 7. Bots
1. A bot only **chooses which token to move**. It sees the board, not the dice service or roll history, and cannot roll.
2. **Easy**: random legal token; takes a visible capture only 1 time in 6.
3. **Medium**: picks the highest-scoring move, ignoring danger; plays a random legal move 1 time in 4.
4. **Hard**: scores every move on capture, progress, safety and threat; random only for exact ties.
5. Move score: progress gained; capture +60 plus victim progress and 8 per token captured; reaching home +70; release +40; entering the home column +35; landing on a safe square +20. Hard also subtracts 1.3 x the chance of being captured next turn on the landing square (and adds the same for leaving danger), and adds +4 per opponent it would threaten.
6. Bot names "Bot 1-3" with fixed avatars. Bot pace is set by Bot speed (Relaxed / Normal / Fast).

## 8. Profiles
1. **Profiles** entry on the main menu. Up to **12** profiles.
2. A profile has: **name** (max 12 characters) and **avatar**.
3. Avatar: **15 built-in character avatars** (robot, alien, dragon, panda, fox, cat, skull, ghost, lion, tiger, frog, unicorn, wizard, dinosaur, pumpkin on coloured badges), or **a photo from the gallery**.
4. Gallery photo: opens the system picker, then a **square crop** screen with Zoom, Left/right, Up/down; saved as a 128 x 128 JPEG on the device.
5. Edit and delete profiles; deleting one frees its seat.
6. **Setup quick-fill**: seats not chosen by hand are filled from saved profiles; each seat has a **Profile ▾** picker (profiles, **Guest** with typed name, **New profile**). A profile cannot sit in two seats at once.
7. Each profile tracks **games played** and **games won**.

## 9. Screens and UI features
1. **Main menu**: Resume game (if saved), Play vs Bots, Pass & Play, Profiles, Dice Fairness, Stats, History, Settings. Tagline: no ads, no accounts, no internet.
2. **Game screen** (portrait): top bar (Pause menu button, mode title, Emotes button); two player cards above the board (seats 2 and 3), the board, two cards below (seats 1 and 0), and a status line (for example "Asha: tap the die").
3. **Player card**: avatar, name, "n/4 home" and rank, **its own die**, and an emote bubble. The card of the player on turn is highlighted. Only the current human player's die is tappable; others show their last roll (or "?").
4. **Landscape**: board on the left, cards and status on the right. **Tablet**: board scales to the width. Safe areas respected; no horizontal scroll.
5. **Toasts**: "No move", "Six! Roll again", "Capture! Roll again", "Home! Roll again", "Three sixes - turn lost", "<name> finished #n".
6. **Pause menu** (halts the game): Resume, Dice Fairness, Settings, Save & quit to menu. The Android back button opens Pause in a game, closes dialogs, or goes up one screen.
7. **Emotes**: 6 emoji reactions shown as a bubble on the player's card.
8. **Celebrations**: particle bursts on capture and home, screen shake on capture, confetti when a player finishes, winner fanfare.
9. **Results**: winner banner, podium with avatars, full ranking, Play again / Dice Fairness / Main menu.
10. **Stats**: games played and won, captures, times captured, tokens home, sixes rolled, wins by colour.
11. **History**: last 30 finished games with date, mode and ranking.
12. **Settings**: Sound effects, Vibration, Reduce motion, Theme (Meadow / Candy / Midnight), Bot speed, six rule toggles with Reset to classic, Erase all local data.
13. **Audio**: original sound effects synthesised on-device (roll, land, step, release, capture, home, win, forfeit, click, emote). **Haptics** on roll, capture, home and win via the native bridge.

## 10. Saving and data
1. Everything is local: one versioned JSON document (settings, profiles, stats, dice counters, history, in-progress match) in app-private storage, plus a backup copy written before each save.
2. The match is saved after every completed turn and when the app is hidden. A corrupt save falls back to the backup, then to defaults; invalid matches are discarded rather than loaded.
3. Stored values are validated and clamped on load (names, avatar images, counts, theme index).

## 11. Technical and non-functional requirements
1. Android, minSdk 23, portrait + landscape + tablet, safe-area aware.
2. Fully offline: no INTERNET permission, content security policy blocks all connections, only the app's own files load.
3. Rules, bots and layout geometry verified identical to the reference C# engine over 128 full games covering all 64 rule combinations.
4. Built with free/open-source tools only; APK signed (v1/v2/v3). The delivered APK uses a debug key (sideload only; a Play Store release needs your own keystore).
5. Original art and audio only; no assets or branding copied from any existing Ludo app.

## Appendix: Unity edition differences
3D toon board with 4 themes, background music, emote artwork sheets, and Unity-specific build steps (`docs/STEP4`-`STEP8`). Rules, dice, bots and fairness screen are the same as above.
