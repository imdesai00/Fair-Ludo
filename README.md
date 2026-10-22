# [YOUR NAME] - provably fair Ludo (Unity 6, Android, offline)

Status: **Steps 1-6 done in code** (steps 4-6 untested inside Unity - see `docs/STEP4_GREYBOX.md`, `docs/STEP5_3D.md`, `docs/STEP6_FUN_LAYER.md`). Steps 7-8 remain.

```
dotnet test LogicTests/Tests/Ludo.Logic.Tests.csproj     # 139 tests, ~30 s, includes the 1,000,000-roll chi-square test
```

Copy `Assets/Game` and `Assets/Tests` into a Unity 6 LTS (URP template) project to use them there.
