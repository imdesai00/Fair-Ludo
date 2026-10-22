# [YOUR NAME] - provably fair Ludo (Unity 6, Android, offline)

Status: **Steps 1-3 done** (architecture, rules engine + dice + tests, bot AI + tests). Steps 4-8 need Unity and a phone; see `docs/ARCHITECTURE.md`.

```
dotnet test LogicTests/Tests/Ludo.Logic.Tests.csproj     # 87 tests, ~30 s, includes the 1,000,000-roll chi-square test
```

Copy `Assets/Game` and `Assets/Tests` into a Unity 6 LTS (URP template) project to use them there.
