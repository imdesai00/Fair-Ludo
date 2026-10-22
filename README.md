# [YOUR NAME] - provably fair Ludo (Unity 6, Android, offline)

Status: **Steps 1-5 done in code** (steps 4-5 untested inside Unity - see `docs/STEP4_GREYBOX.md`, `docs/STEP5_3D.md`). Steps 6-8 need Unity and a phone.

```
dotnet test LogicTests/Tests/Ludo.Logic.Tests.csproj     # 121 tests, ~30 s, includes the 1,000,000-roll chi-square test
```

Copy `Assets/Game` and `Assets/Tests` into a Unity 6 LTS (URP template) project to use them there.
