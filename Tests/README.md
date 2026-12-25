# SAIN tests

Keep test projects and their supporting files under this directory. When adding a test, use the location that fits what it exercises.

Run the matching command from the checkout with PowerShell, .NET and Python. Both commands exercise the unit projects, scenario harnesses and offline raid evidence readers. Live raids are launched separately with the DEV test installation.

```powershell
./Tests/Verify.ps1 -SPTVersion 4.1
./Tests/Verify.ps1 -SPTVersion 5.0 -SPTPath 'D:\Games\SPT5'
```

The default is SPT 4.1. Supply `-SPTPath` for the optional installed gas provider check on either version. SPT 5.0 also needs the game references used for the client and server builds. To run one harness directly, set `$env:SPTVersion` and `$env:SPTPath` in the same shell.

| Location | Contents |
| --- | --- |
| `Unit/<project>/` | Tests for individual rules, decisions and regressions. |
| `Harnesses/<scenario>/` | Executable harnesses that exercise a scenario outside a live raid. |
| `Raid/<scenario>/` | In-game scenario setup, observations and assertions. |
| `Fixtures/` | Small, reproducible inputs shared by multiple tests. A fixture used by only one suite can live next to that suite. |

Add the command to run each suite in its project directory. For a raid scenario, also record the setup conditions and what the observer must see for a pass.
Use `Artifacts/` for generated results, clips and full journals.

For ported features, define the intended outcome before comparing implementations. For a live tactic, record both the opportunity and the action the bot actually completed. Use COMET and the zzap fork as historical comparisons when behavior differs, and document any intentional divergence alongside the raid evidence.
