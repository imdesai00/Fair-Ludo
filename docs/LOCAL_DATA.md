# Local data: there is no server and no database server

The whole app runs offline. Everything it remembers lives in **one JSON file on the phone**, in the app's private storage
(`Application.persistentDataPath/ludo_save.json`). No other app can read it, nothing is ever uploaded, the app has no
INTERNET permission, and there are no accounts.

## What is stored (`SaveData`, schema v2)

| Part | Contents |
|---|---|
| Profile | name (preset list), avatar (one of the four seat shapes) |
| Match history | the last 50 finished matches: when, mode, seats, finishing order |
| Stats | matches played, wins per colour, captures per colour |
| Dice stats | lifetime face counts per seat, longest run without a six per seat (the fairness screen) |
| Settings | volumes, haptics, reduce motion, theme, graphics, camera focus, rule toggles, last match setup |
| Match in progress | the full game state **including the last roll**, so killing the app cannot re-roll it |

Typical size: a few KB (a few dozen KB at most with a full history).

## How it is protected (`AtomicFile`, tested)
1. The new file is written to `ludo_save.json.tmp`.
2. The previous good file is copied to `ludo_save.json.bak`.
3. The new file is swapped in.
4. On load, if the main file is missing or fails to parse, the `.bak` is used. A stray `.tmp` from an interrupted write is never read.
5. `SaveData.Normalize` repairs anything missing or out of range (older saves, hand-edited files), and drops a "match in progress" that cannot be restored so Resume is never offered for a broken game.

Tests cover: round trip, backup creation, corrupt main file, both files bad, stale temp file, missing folders, large/unicode text, and every repair path in `Normalize`.

## Why not SQLite?
* Unity ships no SQLite. It means a **native library** (`.so` per CPU) from a third party. Google Play now requires every native library to support **16 KB memory pages**; a plugin that does not is a rejected upload, and I cannot verify any plugin's binary from here.
* The data is a few KB with no queries beyond "the last 50 matches". A relational database adds nothing here and costs app size and release risk.
* If the app ever needs real queries (thousands of records, filtering, sync), switching is contained: `SaveStore` is the only class that touches storage, and `SaveData` is a plain document.

## Reset / clear
* In app: Stats > *Reset stats* (stats only; dice history is deliberately not resettable, see `docs/STEP7_MENUS_STATS.md`).
* Everything: Android Settings > Apps > this app > Storage > *Clear data*, or uninstall.
* Backup/transfer: Android's app backup may copy the file to the user's Google account if the user has backup enabled (a platform setting, not something the app does). Say so if you want it disabled (`android:allowBackup="false"`).
