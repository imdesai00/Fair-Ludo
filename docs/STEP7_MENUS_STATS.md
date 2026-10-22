# Step 7 - Menus, settings, stats, fairness screen, save/resume

Replaces the throwaway uGUI from steps 4-6 with designed screens. All logic that decides *what* is shown or allowed is pure C#
and unit-tested; the Unity layer is a thin skin over it.

## Screens

| Screen | What it does |
|---|---|
| **Main menu** | Resume match (only if a valid save exists), Play vs Bots, Pass & Play, Stats, Dice fairness, Settings. |
| **Match setup** | 4 seat cards (colour + shape). *Vs Bots*: you are seat 0, add 1-3 bots (Easy/Medium/Hard) or leave seats empty. *Pass & Play*: each seat cycles Empty / Human / Bot (Easy-Hard); needs 2+ humans, so empty seats can be bots. Start is disabled with a reason when invalid. Rules summary ("Classic" or "N changed"). |
| **Settings** - *Sound & feel* | Music slider, sound-effects slider (separate), haptics switch, Reduce motion switch. |
| **Settings** - *Rules* | Six switches: extra roll on 6, three 6s lose the turn, extra roll on capture, safe squares, extra roll on reaching home, auto-move. "Reset to classic". Changes apply to the **next new match**; a match in progress keeps its own rules (they are in the save). |
| **Settings** - *Board* | Classic Wood / Neon Night / Garden. |
| **Stats** | Matches played, total captures, wins per colour, captures per colour (bars). Two-tap "Reset stats". |
| **Dice fairness** | Session and lifetime tabs: total rolls; per-face bars with a white tick at the fair level (16.7%), percentage and count; chi-square verdict; longest run without a six **per player**; the one-line explainer "Every roll is independent. Streaks happen in real randomness." |
| **Pause** | Resume, Settings, Dice fairness, Quit to menu. The match is saved automatically. Match logic holds between actions while any screen is open. |
| **In-match HUD** | Player chips (shape + colour + role + tokens home + finishing rank), pulsing highlight on the active player, a glowing frame around the active corner on the board, Roll, Pause, Emote. |
| **Results** | Over the podium: ranks 1st-4th with role and tokens home, Rematch (same seats and bot levels), Main menu. |

Android **Back**: closes the top screen / emote picker; in a match opens Pause; on results returns to the menu; on the main menu exits.

## Stats and fairness: how they stay honest

* Stats are recorded from the engine's event stream **in the same step as the save** (`GameSession.EventsProduced` fires immediately before `StateChanged`). Resuming never replays events, so nothing is counted twice. Test: 12 full simulated games, recorded totals equal the independently counted captures and winners.
* The fairness verdict is a chi-square test with the exact p-value (checked against published tables to 2%). Below 120 rolls it **refuses to judge**. Above that it says "Consistent with a fair die (p = ...)" or "Unusually uneven ... rare patterns do happen by chance". It never says "cheating" or "proof": a statistical test cannot prove fairness. Over 120 rolls it will flag a perfectly fair die about 1 time in 100 - that is what p < 0.01 means - and the wording says so.
* **There is deliberately no "reset dice stats" button.** Offering one on a screen whose purpose is to prove fairness would be self-defeating.

## Decisions you should challenge

* **No TextMeshPro, against your brief.** TMP needs a one-time *Import TMP Essentials* step; if it is skipped (or the package layout differs in your Unity 6 patch), *all text is invisible and nothing logs a clear reason*. I cannot test that here. The UI uses Unity's built-in `Text` with best-fit sizing and code-generated rounded sprites; it is crisp enough at this size, but it is not TMP quality (no SDF scaling, weaker typography). If you want TMP, it is a contained swap inside `UiKit.Label` once you confirm the app runs - say so.
* **No timer ring.** Your brief marked it optional; there is no turn timer in the rules, and an unrequested countdown changes how Pass & Play feels. The turn indicator is the pulsing chip + the glowing frame around the corner.
* **Rules are global, not per match setup.** Simpler and matches your "toggles in Settings".
* **Setup remembers the last mode's seats only while you stay in that mode** (switching mode resets seats to that mode's defaults; bot levels are kept).
* **Fixed default human seat** in Vs Bots (seat 0, bottom-left).
* **Legacy `Text`/uGUI means no scrolling lists anywhere**; every screen is laid out to fit one portrait screen. On a very short display (16:9 and below with a tall status bar) the Fairness screen is the tightest - report clipping.

## Verified here vs NOT verified here

* **Verified (169 automated tests green, 30 new):** setup rules for both modes (cycling order, locks, validation, repair of damaged saves, every reachable setup builds a playable match); stats recording against real simulated games and the record-then-save ordering; chi-square p-values vs tables; every branch of the fairness report (too few rolls, perfect, loaded die, bars, gaps); UI shapes/rounded-rect art; rule-toggle counting; the new turn-frame mesh.
* **Caught by the existing guards while building it:** I first put `FairnessReport` in `Rules/`; the source-guard test (step 2) failed because the rules folder must never read dice stats. I moved it to `Dice/` instead of weakening the guard.
* **Caught by review, not by any tool:** the Setup title would have renamed the Back button; the results card would have let taps through to Pause.
* **Compile-checked** against real Unity 2021.3 assemblies + a UGUI stub written from memory (including `Slider`, `Image.Type`, `Selectable.interactable`): 0 errors. A name clash (`UiKit.Slider` vs `UnityEngine.UI.Slider`) was found this way.
* **NOT verified:** that any screen looks right. I have never seen this UI rendered. Anchors, margins, text fitting, the slider handle, 9-slice corners, safe-area behaviour, back-button handling and touch sizes are all unproven. Expect cosmetic problems; they are cheap to fix once you send screenshots.

## Test on your phone before step 8

Send screenshots of anything that looks wrong (portrait, and note the device). Paste the first Console error verbatim.

**Navigation**
1. Launch -> main menu. No Resume button on a fresh install. Every button responds and clicks.
2. Back button / swipe: Setup -> Menu; Settings -> Menu; in a match -> Pause; Pause -> back to the match; Menu -> exits the app.
3. Open Settings/Fairness from Pause, go Back: you return to Pause, not the main menu.

**Setup**
4. Vs Bots: seat 0 says "You" and cannot change; other seats cycle Empty -> Easy -> Medium -> Hard -> Empty. Make all bots Empty: Start disables with a reason.
5. Pass & Play: seats cycle Empty -> Human -> Easy/Medium/Hard bots. Two humans + two bots starts a match where bots play and humans tap.
6. Start with only seats 0 and 2 -> board shows two bases lit, two dimmed, correct chips on the HUD.

**Settings**
7. Music and sound sliders move smoothly with your thumb and change loudness independently; relaunch -> values remembered.
8. Rules: turn **Safe squares** OFF, start a new match, land on a star next to a rival: capture happens. Turn **Auto-move** OFF: a forced single move now waits for your tap. Reset to classic restores all six.
9. Resume a match started under *different* rules: it keeps its own rules.
10. Board tab changes the theme live; relaunch -> remembered.

**HUD**
11. Chips: your colour/shape and "You"/"Bot - Hard", tokens-home pips fill when a token gets home, the active chip pulses, a rank ("1st place") replaces the role text when someone finishes. A coloured frame glows around the active corner.
12. Notch/punch-hole: nothing important hidden under it (try a device with a big notch or the Simulator's "Safe area" view).

**Pause**
13. Pause mid-animation: the animation finishes behind the overlay, then nothing advances (including bots) until you resume. Quit to menu -> main menu now shows **Resume match** and it continues exactly (same roll if one was pending).

**Results / rematch**
14. Finish a game: podium + results card with correct ranks and tokens home. **Rematch** = same seats and bot levels. The Pause button underneath the card does *not* react to taps on the card.

**Stats and fairness**
15. After finishing games: Matches played, wins per colour, captures per colour match what you saw (count captures in one short game to check). Kill the app mid-capture sequence and relaunch -> the capture is counted once, not twice.
16. Stats -> Reset stats needs two taps; second tap zeroes everything. Dice stats are unaffected.
17. Dice fairness: after ~150 rolls the verdict appears; before that it says how many more are needed. Session tab resets on relaunch, Lifetime does not. Bars look right, the white tick sits at the fair level, "longest run without a six" shows all four seats.

**Regression**
18. Dice top face == HUD number every roll; mashing Roll = one roll; ~60 fps.

## Known limits
* Legacy font and simple styling; no animations on screen transitions.
* Emote picker shows icons only (no names).
* No "How to play" screen.
