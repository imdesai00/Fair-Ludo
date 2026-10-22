# [YOUR NAME] - provably fair Ludo (Unity 6, Android, offline)

Status: **Steps 1-7 done in code** (steps 4-7 untested inside Unity - see `docs/STEP4_GREYBOX.md` ... `docs/STEP7_MENUS_STATS.md`). Step 8 (profiling + signed AAB) remains.

```
dotnet test LogicTests/Tests/Ludo.Logic.Tests.csproj     # 169 tests, ~30 s, includes the 1,000,000-roll chi-square test
```

Copy `Assets/Game` and `Assets/Tests` into a Unity 6 LTS (URP template) project to use them there.
