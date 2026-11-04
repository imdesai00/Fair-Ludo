# LUDO: Game Design Document (v3.0, owner decisions applied)

Merges "GDD A" (this project's shipped edition) and "GDD B" (OFFLINE LUDO, Kotlin/Compose, Xiaomi Pad 7). Where they conflicted, the choice is in section 0.

## 0. Final decisions (owner)
| Topic | Decision |
|---|---|
| Third six | After two sixes in a row the next roll is drawn from 1-5 (a third six cannot happen). It is the only dice rule. |
| Six with no legal move | The turn passes. |
| Dice | Plain secure RNG: Android `SecureRandom.nextInt(6)+1` via the native bridge (browser fallback: `crypto.getRandomValues`). Nothing on the board can influence a roll. |
| Seats | Strictly 4 seats. 1-4 humans; bots fill the rest (max 3). Seats numbered B-style: Seat 1 top-left, then clockwise. |
| Colours | Fixed stock colours by corner: Seat 1 Red (TL), Seat 2 Green (TR), Seat 3 Yellow (BR), Seat 4 Blue (BL). Setup shows corner + colour for every seat. |
| Board | Flat classic board, tokens move clockwise; route 56 steps (51 ring + 5 lane + finish). |
| Match end | Completes when 3 players have finished; the 4th is ranked last. |
| Bots | One built-in hardest bot, no difficulty setting. It only chooses which token to move; permanent Bot 1-3 profiles with editable name/avatar and normal statistics. |
| House rules | No toggles. Rules are fixed (B's rules). |
| Dice placement | One die per player panel (4 dice), on the inner edge; only the active player's die is lit. |
| Avatars | Squircles; 15 built-in + gallery photo (drag + zoom crop). Progress bar = % of route travelled. |
| Emotes | Removed. Celebrations kept (confetti, victory banner, capture ring). |
| Themes | 6 themes x Light/Dark/System; glass: none / frosted / liquid with blur, transparency, refraction and progressive blur. |
| Statistics | Dashboard with leaderboard (humans + bots together), matchups, dice analytics. No export. Reset keeps identity. |
| Backup / restore | Removed for now. Local auto-save only (checksum + backup copy); Continue Match resumes the exact turn. |
| Sound / animation | Synthesised effects + haptics + reduce motion; per-event hook for custom (meme) sounds. |
| Screen | Xiaomi Pad 7 first (3:2, 344 PPI, canvas at full pixel density). Portrait locked; bottom bar hidden, status bar visible. |
| Name | LUDO (`com.offlineludo`). |

## 1. Product summary and principles
1. Fully offline, local-only 4-player Ludo for Android, tablet-first, portrait primary (landscape supported).
2. No ads, tracking, accounts, cloud, online multiplayer, or INTERNET permission.
3. Traditional rules, accurately implemented and tested.
4. **Provably fair dice**: one secure dice service, no rubber-banding, nothing can influence a roll.
5. Permanent profiles, rich statistics, match history, reliable recovery, external backup.
6. Premium, restrained UI; original art and audio only (nothing copied from any existing Ludo app).

## 2. Match configuration
1. Four seats, clockwise from top-left: Seat 1 TL (green), 2 TR (yellow), 3 BR (blue), 4 BL (red).
2. Each seat is **Human** or **Bot**. At least one human; at most three bots; no unassigned active seat.
3. Valid mixes (humans/bots): 4/0, 3/1, 2/2, 1/3. 2- and 3-player games use opposite/adjacent seats and remove empty seats from the board and rotation.
4. Modes are just seat setups: all humans = Pass & Play; humans + bots = Vs Bots.
5. Each seat picks a profile (human or bot). Bot seats also pick a level: Easy / Medium / Hard.
6. Setup quick-fills seats from saved profiles; a profile cannot occupy two seats.
7. **Bot profiles**: Bot 1-3 are permanent. They have custom names, built-in or photo avatars and statistics, cannot be deleted, and resetting their stats keeps their identity. Bots appear in the same combined leaderboard as humans.

## 3. Board layout and geometry
1. Classic cross board on a **15 x 15 grid**, perfect 1:1 square, centred, the main visual element.
2. **52-cell shared ring** (13 per quarter), 4 yards (6 x 6, coloured square + white inner square + 4 token slots), 4 home lanes, central finishing area with 4 triangles.
3. Thin cell borders, classic white ring cells, clearly distinct yards and lanes, restrained depth, simple raised 3D-style tokens. Seats not in play are greyed.
4. **Start cells** (global ring index, clockwise): TL 0, TR 13, BR 26, BL 39, each in its colour.
5. **Safe cells**: the four start cells plus the cell 8 after each: `{0, 8, 13, 21, 26, 34, 39, 47}`. Stars mark the non-start ones.
6. An arrow in each colour marks where tokens leave the ring into their lane.
7. Route: yard -> own start cell (step 0) -> 51 ring cells (steps 0-50) -> 5 lane cells (51-55) -> finish (56).
8. Seat mapping is identical across board, panels, starting positions and indicators.

## 4. Token mechanics
1. 4 tokens per player, in the player's colour; all start in the yard.
2. **Release** only on a 6, onto the player's start cell.
3. Tokens move **clockwise** along the ring, never skip ordinary cells, then enter their own lane.
4. **Exact finish**: a move that overshoots the finish is illegal; the player must choose another legal token if one exists.
5. **Stacks**: any tokens (same or different players) may share a cell. A stack is not safe by itself; only safe cells protect.
6. **Capture**: landing on opponent tokens on an ordinary ring cell captures the **whole stack**; each captured token returns to its own yard. Safe cells cannot be captured on. Own tokens never capture each other. Capture is attributed to the capturing player (and recorded who-captured-whom).
7. Star cells are safe, not jumps. Lane cells and the finish are never capturable.
8. Finished tokens never move again. A player with 4 tokens finished is marked finished, skipped in rotation.
9. **Stack display**: tokens on one cell shrink and sit inside that cell (2, 3, 4+ progressively smaller); a travelling token is never part of a stack; sizes ease smoothly.

## 5. Turn logic
1. Turn order is clockwise by seat; finished players are skipped.
2. Turn: roll -> compute legal moves -> choose token -> move -> resolve captures/finish -> extra roll or next player.
3. **Legal moves** respect: release rule, track bounds, lane progression, exact finish, capture and safe-cell rules.
4. **Auto-move**: if exactly one distinct legal outcome exists (tokens on the same cell count as one), it is played automatically; with several, humans choose and bots decide.
5. **Extra roll** for: a six, a capture, a token reaching the finish. At most **one extra roll per move** even if several conditions apply. None after the move that finishes the player's last token.
6. **No legal move**: the turn passes, **except** after a six, which still grants another roll (D2).
7. **Third consecutive six** (setting, D1): Forfeit = the third six is rolled normally then the turn is lost (default); Restricted = the third roll is drawn directly from 1-5, the player moves, and it is recorded as a "restricted roll"; Off = no limit. The counter resets when the turn passes.
8. **Rule toggles** (defaults are the traditional set, all on): extra roll on six, on capture, on finishing a token, three-sixes rule, safe cells, auto-move. Settings show "Classic" or "N changed". Changes apply to new games; a saved game keeps its rules.

## 6. Dice system and fairness
1. **One dice service** for humans and bots. Rolls are issued tokens; forged or wrong-seat rolls are rejected by the rules engine.
2. Generator: platform secure RNG (`SecureRandom` on Android, `crypto.getRandomValues` on the web build) with rejection sampling (no modulo bias): uniform 1-6.
3. Dice randomness and bot-decision randomness are **separate processes**; a bot can never read, predict or influence a roll.
4. No weighting by score, turn, difficulty or history; no catch-up; every roll independent (except the optional Restricted variant, which is labelled).
5. **The value is drawn before the animation.** The tumble is cosmetic and lands on the drawn value.
6. **Input lock** while a roll or move animates.
7. **Dice Fairness screen** (menu, Pause, Results): This session / Lifetime; per-face count, % and bars; per-player rolls, sixes, **longest no-six streak**; average and median result; **expected vs observed** distribution; chi-square (5 d.f.) with p-value and verdict (under 60 rolls: "Need more rolls"; p < 0.01 "Unusual"; p < 0.001 "Very unusual"; else "Consistent with a fair die"); normal sixes and restricted third-six rolls counted separately. Line: *"Every roll is independent. Streaks happen in real randomness."*
8. Acceptance: 1,000,000 rolls pass chi-square; P(6 after 6) is about 1/6; every face within 0.5% of 1/6; no non-secure RNG in dice code; only the dice module can issue rolls.

## 7. Bots
1. Bots play automatically with a **one-ply tactical heuristic** (no deep search) and only choose which legal token to move. They see the board, never the dice service or roll history.
2. Priorities (Hard): finish a token; capture; escape danger; reach or hold a safe cell; release a token; advance toward the lane; avoid weak moves.
3. Scoring: progress gained; capture +60 plus victim progress and 8 per token; finish +70; release +40; enter lane +35; safe cell +20; minus 1.3 x capture-risk at the landing cell (and plus the same for leaving danger); +4 per opponent threatened.
4. **Easy**: random legal token, takes a visible capture 1 time in 6. **Medium**: best score ignoring danger, random 1 time in 4. **Hard**: full scoring.
5. Bot moves always obey the same legal-move rules as humans. Pace follows the animation-speed setting.

## 8. Match completion and ranking
1. Ranking follows the order in which players finish all four tokens: 1st-4th.
2. The match completes when three players have finished; the remaining player is 4th (D5).
3. Only completed matches count in statistics and history. Abandoned or interrupted matches never count.
4. Results screen: winner banner, podium with avatars, full ranking, Play again / Dice Fairness / Main menu.

## 9. Gameplay screen
1. Portrait, full screen. Two player panels above the board, two below, each aligned with its board corner; central square board; dice control; active-player indicator; status line.
2. Panel: avatar toward the outer screen edge; name and progress toward the board; active highlight; "n/4 home" and rank.
3. **Avatars are square or squircle, never circular.**
4. **Progress %** = route distance travelled by the player's tokens, never win probability.
5. **Dice** per setting D4. Per-player: a die inside each panel, only the current human's die is tappable, others show their last roll. Shared: one square die between the two players on each side, only the active side's die visible. Either way the UI shows clearly whose turn it is.
6. Movable tokens pulse and bob; tapping selects the nearest legal token.
7. Toasts: no move, extra roll (six/capture/home), three-sixes, player finished.
8. **Pause** halts the game: Resume, Dice Fairness, Settings, Save & quit. Android back opens Pause, closes dialogs, or goes up one screen.
9. **Emotes**: 6 quick reactions shown as a bubble on the player's panel.
10. Landscape: board left, panels right. Tablet: board scales to the largest square that fits; safe areas, system bars and touch targets respected.

## 10. Home screen and navigation
1. Clean premium look: cream/ivory light surfaces, navy type, subtle cards, tablet-optimised.
2. Destinations: **New Match**, **Continue Match** (when resumable), **Profiles** (with the player's own profile), **Statistics**, **Match History**, **Dice Fairness**, **Themes**, **Settings**, **Sound & Feedback**, **Backup & Recovery**.
3. **Not allowed on the home screen**: the "LUDO / Play your way" tagline, an OFFLINE badge, a promotional footer.

## 11. Themes and appearance
1. Six themes: Classic, Gaming, Winter, Midnight, Nature, Aurora. (Existing Meadow -> Nature, Candy -> Gaming, Midnight -> Midnight.)
2. Appearance: Light / Dark / System (default System). Every theme works in every appearance.
3. **Glass**: No Glass / Frosted / Liquid, independent of theme, with controls for master enable, blur intensity, transparency, liquid refraction, progressive blur. Applied only to readable UI surfaces; the board, tokens and dice always stay clear; text stays readable.
4. Board colours follow the classic layout: green TL, yellow TR, blue BR, red BL.

## 12. Profiles and avatars
1. Human profile: stable ID, display name (max 12), built-in or photo avatar, match and lifetime statistics. Renaming, changing avatar or resetting stats never changes identity. Up to 12 human profiles plus the 3 permanent bots.
2. **15 built-in static avatars** (squircle).
3. **Photo avatars**: JPG, PNG, WebP via the system picker; crop editor with drag positioning, zoom slider and live preview; save and apply. EXIF orientation, bounded decoding, out-of-memory protection, stored as compressed WebP (square, 128-256 px). Included in backups.
4. Setup quick-fill and a per-seat picker (profile / Guest / New profile).

## 13. Statistics and analytics
1. Per-match and lifetime statistics, one **combined leaderboard** (humans and bots together), match history, human-versus-bot analytics.
2. Metrics: matches played, wins, finishing positions, average rank, captures, tokens captured, tokens home, dice counts and distribution, normal sixes, restricted third-six rolls, expected vs observed distribution, average and median roll, longest no-six streak.
3. **Matchups**: who captured whom, how many tokens, direction; exportable.
4. **History**: completed matches with participants, identities, final ranking, details and statistics; expandable participant cards; last 30 kept in the app (all in export).
5. Export: JSON and CSV (statistics, full history, analytics, matchups).
6. **Reset statistics** requires confirmation, offers export first, and keeps identity, profile ID, name, avatar and bot identity.

## 14. Persistence and recovery
1. Auto-save after every gameplay action: current player, token positions, dice state and pending roll, legal moves, consecutive-six state, finished players, rules in force.
2. After a crash or restart the exact turn is restored, including a pending roll awaiting a token choice.
3. Pending matches do not count as completed. Explicitly abandoning clears the pending match.
4. Integrity: checksum, corruption detection, quarantine of corrupt data, backup copy, safe temp-file writes, validation and clamping on load; invalid matches are discarded, never loaded.

## 15. External backup and restore
1. User picks a backup folder with Android's Storage Access Framework; no broad storage permission.
2. Snapshot every **1 minute** during play, forced at match completion, **5 rotating backups**.
3. UI shows last successful backup, destination, errors and current status.
4. After reinstall: reselect the folder, detect backups, offer restore, validate before applying.
5. Limits: 20 MB per backup, 8 MB total avatar data; checksums, WebP validation, atomic rename, allow-listed theme preferences.

## 16. Audio, music and haptics
1. Locally generated sound effects (dice roll, token move, capture, victory, plus UI/emote sounds); no sample downloads.
2. Locally generated ambient music; no streaming; own toggle and volume.
3. Settings: sound on/off and volume, music on/off and volume, haptics on/off.
4. Lifecycle-safe: pause/resume music, release resources, no overlapping old/new playback, respect preferences.

## 17. Animation
1. Dice rotation and bounce, token movement along the real track path, capture ring effect, victory banner, plus particles/confetti/shake for capture, home and finish.
2. **Global animation on/off** and speed **0.5x-1.5x** applied to every animation. Turning animation off never changes rules or outcomes.

## 18. Technical and offline requirements
1. Android, portrait primary, landscape supported; primary tablet target Xiaomi Pad 7 (2136 x 3200, 3:2), also phones.
2. Installed app uses no INTERNET permission, ads, analytics, login, cloud or online multiplayer. Everything is stored locally.
3. Rules, bots and geometry are covered by automated tests, including a differential test against the reference engine.
4. Free/open-source build chain; APK signed (debug key for sideloading, own keystore for Play).

## 19. Acceptance criteria
- Gameplay: 4 seats; 1+ human; 3 bots max; 52-cell ring; 6-position lane; safe-cell map `{0,8,13,21,26,34,39,47}`; release, capture, stack capture, exact finish, extra rolls (one per move), unplayable-six extra roll, three-sixes setting; finished players skipped; 4 rankings.
- Fairness: all tests in section 6.8; fairness screen complete.
- Profiles and data: stable IDs, permanent bots, avatar import/crop, stats survive edits, reset keeps identity, accurate history, JSON/CSV export, backup/restore verified.
- Interface: square centred board, correct seat mapping, squircle avatars, dice layout setting works, 6 themes x 3 appearances x 3 glass modes readable.
- Audio and animation: all toggles, volumes and speed range work; lifecycle safe.
- Offline: no network, ads, accounts or tracking.

## 20. Explicit restrictions
No online multiplayer, ads, login or cloud account; no separate bot leaderboard; no deleting bot profiles; no jumping on star cells; no capture on safe cells; no overshooting the finish; no undo; no replay timeline; no circular avatars; no glass over board/tokens/dice; no OFFLINE badge, promotional footer or "LUDO / Play your way" line.

## 21. Device validation (tasks, not rule changes)
All theme/appearance/glass combinations; avatar crop and restore; animations and audio on a real tablet; recovery after forced close; external backup and restore after reinstall; rankings and statistics over a full 4-player match; touch accuracy; final APK offline behaviour. Exact cell pixel sizes and animation durations are set during device testing.
