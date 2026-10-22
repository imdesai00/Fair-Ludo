# [YOUR NAME] - provably fair Ludo (Unity 6, Android, offline)

Status: **Steps 1-4 done in code** (step 4 untested inside Unity - see `docs/STEP4_GREYBOX.md`). Steps 5-8 need Unity and a phone.

```
dotnet test LogicTests/Tests/Ludo.Logic.Tests.csproj     # 96 tests, ~30 s, includes the 1,000,000-roll chi-square test
```

Copy `Assets/Game` and `Assets/Tests` into a Unity 6 LTS (URP template) project to use them there.
