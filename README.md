# [YOUR NAME] - provably fair Ludo (Unity 6, Android, offline)

Status: **All 8 steps written.** Steps 4-8 have never run inside Unity or on a device - see `docs/STEP4_GREYBOX.md` ... `docs/STEP8_RELEASE.md`. Building for a tablet: `docs/BUILD_FROM_A_TABLET.md`. UI redesign: `docs/UI_REDESIGN.md`. Local data (no server): `docs/LOCAL_DATA.md`. Preview images: `docs/preview/`. How to see/test it: `docs/TESTING_ONLINE.md`. Next: build, check, measure (`docs/RELEASE.md`, `docs/PERFORMANCE.md`).

```
dotnet test LogicTests/Tests/Ludo.Logic.Tests.csproj     # 228 tests, ~30 s, includes the 1,000,000-roll chi-square test
```

Copy `Assets/Game` and `Assets/Tests` into a Unity 6 LTS (URP template) project to use them there.


## Install on Android without Unity (free tools)
`releases/FairLudo-debug-signed.apk` is a ready-to-sideload build of the **web edition** (see `docs/WEB_EDITION.md`): same rules, same fair dice, 2D board, 66 KB, VIBRATE permission only. Rebuild it with `android/build.sh`.
