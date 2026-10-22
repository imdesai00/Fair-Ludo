# Architecture

Working title: **[YOUR NAME]** - offline 4-player Ludo with provably fair dice. Unity 6 LTS, URP, Android.

## Folder structure

```
ludo/
├── Assets/
│   ├── Game/
│   │   ├── Logic/                    Ludo.Logic.asmdef  (noEngineReferences = true  -> cannot touch UnityEngine)
│   │   │   ├── AssemblyInfo.cs         InternalsVisibleTo("Ludo.Logic.Tests")
│   │   │   ├── Dice/                   DiceService, DiceStats(+Data), RollResult      <- the ONLY place a roll is made
│   │   │   ├── Rules/                  Board, RuleSettings, MatchConfig, Move, GameEvent, GameSnapshot, LudoGame
│   │   │   ├── Bots/                   IBot, BotDifficulty, MoveEvaluator, Bots (Easy/Medium/Hard), BotFactory
│   │   │   ├── Session/                GameSession  (dice <-> engine glue + input lock + save hook)
│   │   │   ├── Layout/                 BoardLayout  (seat, token, progress -> grid point)
│   │   │   └── Geometry/               Vec3, MeshData, MeshBuilder, SolidMeshes, DiceModel, Curves, CameraFraming, Themes (pure, tested)
│   │   │   ├── Art/ Emotes/            PixelCanvas (SDF rasteriser), EmoteArt (10 emotes x 4 frames), EmoteReactions
│   │   │   └── Audio/                  Synth, SoundBank (10 SFX + music loop), HapticPatterns
│   │   │   (Dice/FairnessReport, Rules/MatchSetup + LocalStats: what the menus show and allow - pure and tested)
│   │   └── Presentation/             (steps 4-7)  Ludo.Presentation.asmdef -> references Ludo.Logic
│   │       ├── Board/ Tokens/ Dice3D/ Camera/ UI/ Emotes/ Audio/ Haptics/ Save/ Settings/ Stats/
│   └── Tests/Logic/                  Ludo.Logic.Tests.asmdef (EditMode, NUnit)
├── LogicTests/                       Standalone `dotnet test` runner over the SAME source files (CI, no Unity needed)
│   ├── Logic/Ludo.Logic.csproj         netstandard2.1 = the API surface Unity 6 exposes
│   └── Tests/Ludo.Logic.Tests.csproj   net8.0 + NUnit 3
└── docs/
```

## Logic vs presentation

```
 ┌───────────────────────────── PRESENTATION (MonoBehaviours, Unity) ─────────────────────────────┐
 │  Input (tap dice / tap token)        Event player (tweens, camera, particles, audio, haptics)  │
 │          │                                          ▲                                           │
 └──────────┼──────────────────────────────────────────┼───────────────────────────────────────────┘
            │ TryRoll() / TryMove(token)               │ List<GameEvent>   (a replay script, in order)
            ▼                                          │
 ┌───────────────────────────── LOGIC (pure C#, unit-tested, no Unity) ──────────────────────────────┐
 │                         ┌────────────── GameSession ───────────────┐                              │
 │                         │ Busy lock - refuses input BEFORE dice    │── StateChanged ─► SaveSystem │
 │                         └───────┬──────────────────────┬───────────┘   (fires BEFORE animations)  │
 │                                 │ Roll(seat)           │ ApplyRoll(RollResult) / ApplyMove(token) │
 │   ┌──────────────────┐          ▼                      ▼                                          │
 │   │   DiceService    │─► RollResult ─────────►  ┌────────────────┐   IGameView (read-only)         │
 │   │ crypto RNG, only │   (internal ctor:        │   LudoGame     │──────────────────────┐          │
 │   │ producer of rolls│    nobody else can       │ rules engine   │                      ▼          │
 │   └────────┬─────────┘    forge one)            │ no RNG, no     │              ┌──────────────┐   │
 │            ▼                                     │ clock, no dice │              │  Bots        │   │
 │     DiceStats (write-only                        │ stats          │              │ pick a TOKEN │   │
 │     from the game's view)                        └────────────────┘              │ never a roll │   │
 │                                                                                  └──────────────┘   │
 └──────────────────────────────────────────────────────────────────────────────────────────────────────┘
```

Data flow for one human turn: tap -> `TryRoll` (refused if `Busy`) -> `DiceService.Roll` draws the face ->
`LudoGame.ApplyRoll` mutates state and returns events -> `StateChanged` (autosave) -> presentation tumbles the
dice to the already-known face and plays the events -> `EndPlayback()` unlocks input.

## Design decisions

| Decision | Why |
|---|---|
| `RollResult` has an **internal** constructor | "No other code path may produce a roll" becomes a compile error, not a code-review hope. Only `DiceService` (and the test assembly, via `InternalsVisibleTo`) can create one. |
| `DiceService` takes **no** random source and has no seed | A constructor parameter for an RNG is a backdoor. Engine tests script rolls via `RollResult` instead. |
| `SourceGuardTests` read the source | Fails the build if anyone adds `System.Random`, `UnityEngine`, a clock, or a roll constructor outside the allowed files, or lets a bot reference the dice. |
| Engine consumes rolls, returns **events** | Presentation never inspects state diffs; it replays an ordered script (hop, bonk, confetti). Skipping an animation = fast-forwarding the script. |
| Roll is saved **before** the dice animation | `GameSession.StateChanged` fires immediately. Killing the app after a bad roll resumes at "rolled 2, choose a token" - no save-scum rerolls. |
| `GameSession.Busy` lock | Rule 4. A spammed button is refused before the dice is touched, so there is nothing to "ignore" afterwards. Tested: 200 taps -> exactly 1 roll recorded. |
| Progress-based token positions (-1 base, 0-50 ring, 51-55 column, 56 home) | One integer per token; ring index derived. Trivial to serialise, trivial to validate. |
| Equivalent tokens collapse into one choice | Two tokens on the same square (or four in base) are one decision, so "auto-move when only one legal move" actually fires. |
| `Move` carries capture info | The bot reads the engine's own resolution of the rules instead of re-implementing them (two implementations of capture rules drift). |
| Bots get `IGameView` | Read-only: no `ApplyRoll`, no dice, no stats. Enforced by interface and by the source guard. |
| Snapshot validation, `TryRestore` never throws | A corrupt save must show "start new game", not crash on launch. |

## Rule interpretations (written down so nobody argues later)

* Captured: **all** rival tokens on the landing square are sent to base (there are no blockades in v1).
* Safe squares = 4 start squares + 4 star squares (start + 8). Releasing onto an occupied start square is safe (coexist). With the toggle **off**, releasing captures.
* A token travels 51 ring squares, then 5 home-column squares, then home (56 steps from its start square). Exact roll to finish.
* The **third** six in a row is not played at all; earlier moves in the chain stand.
* A six with **no legal move** (overshoot near home) does not grant an extra roll - an extra roll is for a six that was played.
* Finishing with a six (or a capture/home bonus) grants no extra roll - you have no tokens left to move.
* 2 players sit on opposite seats (0 and 2); 3 players use seats 0-2.
* Game ends when all but one active seat have finished; the remaining seat takes last place.

## Running the logic tests (no Unity required)

```
dotnet test LogicTests/Tests/Ludo.Logic.Tests.csproj
```

In Unity: Window > General > Test Runner > EditMode > Run All.
