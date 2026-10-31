# UI redesign: the familiar Ludo look

The first versions worked but did not look like a Ludo game: a dark scene, a tiny board, pale pawns, grey panels and one
big button. The redesign follows the **conventions every Ludo game shares** - bright board, white yards with a coloured
ring per pawn, saturated corners, a player card in each screen corner with the dice inside it, colourful rounded menus -
without copying any particular app's art, layout, sounds or branding (your brief forbids that). Colours are the
colour-blind-safe set and every seat still has its own shape.

Previews: `docs/preview/` (`contact_sheet.png`; `mid_focus_seat1_hud.png` shows the HUD layout). They are software renders of
the real geometry with an **approximate** HUD overlay - not Unity screenshots.

## What changed

**Board and scene (verified visually in the preview renders)**
* White track on a pale field, a white yard set into each saturated corner with a coloured ring for each pawn, saturated home wedges and lanes, white shape on each start square, stars.
* A lit gradient "table" under the board (violet for the default theme) instead of empty background; four themes: Classic, Neon Night, Garden, Classic Wood.
* Pawns 18% bigger and more saturated (the light was over-bright and washed them out).
* Camera 74 degrees (was 58): the board is taller and less skewed, like a normal Ludo board.

**In-match HUD (layout verified by tests, look unverified)**
* A player card in each corner of the screen, hugging the matching corner of the board: avatar (shape in colour), name, "You"/"Easy bot", tokens-home pips, and a **dice button** you tap to roll. The active card glows and its dice pulses with an orange "tap me" ring; other cards show their last roll.
* Top bar: Pause, a one-line banner ("Pixel's turn", "Ace captured Nova!"), Emote.
* The big ROLL button and the big dice number are gone (the 3D dice still tumbles in the middle of the board).
* Card placement is computed from the camera so the cards never overlap the board, the top bar or the screen edge; tested on 8 phone sizes from 720x1600 to 1440x3200.

**Menus (look unverified)**
* Violet gradient background on every screen; chunky buttons with a drop edge; outlined bold titles.
* Main menu: your profile pill (tap to edit), the four-shape logo, big green *Play vs Bots* / orange *Pass & Play* / blue *Resume* buttons, then Stats, History, Fair dice, Settings.
* **Profile** screen: pick a name and avatar. Stored locally only.
* **Match history** screen: the last matches ("You won! - 5 min ago", "Player 2 won - 3 players - 2 days ago").
* Real names on the board: your profile name; bots are Bolt, Pixel, Nova, Mochi; extra humans are Player 2, 3, 4.
* The working title is now "Fair Ludo" (one constant: `GameInfo.Title`) instead of the "[YOUR NAME]" placeholder.

**Local storage** - see `docs/LOCAL_DATA.md`.

## Verified vs not
* **Verified (226 logic tests):** card layout on 8 phone shapes; board/ground/theme geometry; history and profile logic; atomic save + backup fallback; save repair; gradient and dice-face art; every earlier guarantee (fair dice, rules, bots).
* **Compile-checked** against Unity 2021.3 assemblies (UI package and UnityEditor stubbed from my memory).
* **NOT verified:** that any uGUI screen looks right. Anchors, text fit (best-fit text is on), drop shadows, the sliced rounded sprites, the dice-button states, touch sizes and safe areas are all unproven. The HUD mock is hand-drawn to the same measurements, not rendered by Unity.

## Check on your phone
1. Main menu: colourful, readable, nothing cut off; the profile pill opens the Profile screen; name and avatar changes stick after a restart.
2. Start Vs Bots: four cards in the corners, **tap your dice to roll** (the orange ring pulses on your card); other cards show their last roll; names are Ace(or yours)/Pixel/Nova/Mochi.
3. Pawns are easy to see and tap; the board fills the width; no card overlaps the board or the top bar.
4. A 2-player game shows only two cards; Pass & Play shows "Player 2" etc.
5. Finish a game; open Main menu > History: it is listed with the right winner and "just now".
6. Kill the app mid-game, relaunch: Resume works; History and profile survive.
7. Anything ugly: send a screenshot and the device model.
