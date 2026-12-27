# SAIN repository rules

These notes are for maintainers, contributors and any coding assistants working on SAIN. If you're opening a PR, start with the [contribution guide](contribution-rules.md).

## Where changes go

| Branch | Purpose |
| --- | --- |
| `master` | Stable releases. |
| `dev` | Integration and testing for the next release on both SPT versions. |
| `contributors` | Base for community PRs. Maintainers bring reviewed changes into `dev`. |

[Chazut](https://github.com/Chazut) and [Fums](https://github.com/MrFums) look after the quality and long-term maintenance of SAIN. Either of us can request changes, adapt a contribution or decline it. Keep the author's credit and explain significant changes in the PR.

Before starting a larger change, check open PRs to avoid duplicating work. Coordinate changes to shared behavior, defaults and public APIs. Keep fixes for a single runtime small enough to review separately.

Keep `contributors` current with `dev`. Bring accepted work back into `dev` promptly so the next contributor starts from tested code. Keep unrelated refactors, version bumps and packaging changes out of gameplay PRs.

## One codebase, two builds

- SPT 4.1 uses Mono. SPT 5.0 uses IL2CPP. Share the gameplay logic and isolate engine or API differences behind small helpers or `#if SPT5`. The build sets the symbol.
- For a platform-specific bug, explain why the other version behaves differently. Before release, build both targets and check that the other version still works.
- If you touch a patch on SPT 5, verify the game actually calls it. A successful patch registration alone doesn't show that a bot used it.

## What to check in SAIN

- Keep combat decisions fair. A bot can act on its own senses, memory and information its squad could have shared. Check a case where the bot should hold fire as well as one where it should shoot.
- Keep core SAIN usable with [Combat Tactics](docs/Tactical-presets.md) off. Respect bot exclusions, sleeping bots and the client that controls AI in a Fika raid.
- If a change affects settings, load an existing preset, save it and reopen it in the editor. Check that the client and server agree. Preserve the [active preset API](docs/Active-preset.md).
- For perception or movement changes, compare [raid timings](docs/Raid-timings.md) at a similar bot count and combat load. Keep diagnostic work, including string formatting, behind the logging check.

## Before handing off

Use the [build instructions](README.md#build-and-test) and [test guide](Tests/README.md). Add a regression test for the reported case and record what you actually ran on each target. Separate automated results from live raid observations. If you're using an AI assistant, give it both guides and check its changes and test results yourself.

Keep personal configs, profiles, game files, build output and raw raid logs out of commits. Share a small, anonymized excerpt when it helps reproduce a problem.
