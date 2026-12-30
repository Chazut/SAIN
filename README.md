<h1 align="center" id="sain-for-spt-41-and-50">SAIN</h1>

<p align="center">
  <strong>Solarint's AI Modifications</strong><br>
  Combat AI for SPT 4.1 and 5.0
</p>

<p align="center">
  <a href="https://github.com/Chazut/SAIN/releases">All releases</a> ·
  <a href="https://discord.com/channels/875684761291599922/1121357894068224031">Discord</a> ·
  <a href="https://github.com/Chazut/SAIN/issues">Report a bug</a>
</p>

You duck into a room in Dorms to reload. A PMC kicks the door and backs off. You peek the hallway to catch him retreating and walk straight into his squadmate's line of fire.

SAIN replaces the combat AI of most bots in SPT. How a fight plays out depends on who you're facing, what they're carrying and what they've seen or heard.

[Install](#install) · [Features](#features) · [Combat Tactics](#combat-tactics-in-sain-50) · [Presets](#presets-and-settings) · [SPT 5](#whats-new-on-spt-5) · [Contributing](#contributing) · [History](#sains-history)

## Install

**SAIN 5.0.0 RC5.1** is a prerelease for both versions of SPT. Pick **one ZIP** for your game. You can install it from scratch or update an existing installation without resetting your presets.

| Your SPT version | Download | Required mods |
| --- | --- | --- |
| **SPT 5.0.x** | [RC5.1 for SPT 5.0](https://github.com/Chazut/SAIN/releases/download/v5.0.0-rc5.1/SAIN.5.0.0-rc5.1-SPT-5.0.zip) | [BigBrain 2.0.0+](https://sp-mod.com/mod/902/bigbrain) |
| **SPT 4.1.x** from 4.1.3 | [RC5.1 for SPT 4.1](https://github.com/Chazut/SAIN/releases/download/v5.0.0-rc5.1/SAIN.5.0.0-rc5.1-SPT-4.1.zip) | [BigBrain 1.5.0+](https://sp-mod.com/mod/902/bigbrain) and [Waypoints](https://sp-mod.com/mod/827/waypoints-expanded-navmesh) |

1. Close the game and server. If you're updating, back up `SPT_Runtime/user/mods/Solarint-SAIN-ServerMod`.
2. Install the dependencies for your SPT version. **Waypoints is only required on SPT 4.1.**
3. If you have standalone **COMET**, remove `BepInEx/plugins/COMET` and `SPT_Runtime/user/mods/COMET`. SAIN now includes Combat Tactics and will block server startup if it detects the old mod.
4. Extract both `BepInEx` and `SPT_Runtime` from the ZIP into the folder containing `EscapeFromTarkov.exe`. Allow files to be overwritten.
5. Start the server and game. Press **F6** at the main menu to open SAIN's preset editor in your browser.

**Playing with Fika?** Install the server component on the SPT server. Keep the host, joining players and any headless client on the same SAIN build.

## Features

| What changes | What you might notice in a raid |
| --- | --- |
| **Personalities** | A Rat may wait for you to come around a corner. A Chad might hear you healing and push. Gear, personality and the situation all influence that choice. |
| **Vision and lighting** | Movement, stance, distance and lighting affect how quickly bots spot you. A flashlight can give away your position or dazzle someone at close range. |
| **Hearing** | Bots can pick up footsteps, gunfire and other sounds. Walls, weather, headgear and the bot's own movement affect what it hears. |
| **Cover and movement** | Bots look for cover in the geometry around them. They can lean out, strafe, vault obstacles and move to another position when a flank exposes them. |
| **Gunplay** | Weapon builds, optics, recoil and skill affect how bots shoot. Incoming rounds can suppress a bot even when you miss. |
| **Squads** | Bots call out contacts, share information, cover a teammate's advance and search together after losing sight of an enemy. |
| **Injuries and ammunition** | A wounded PMC can keep facing you while limping to cover. A bot loading an SKS one round at a time can interrupt the reload to shoot back. |

## Combat Tactics in SAIN 5.0

**COMET is now part of SAIN** on both SPT 4.1 and 5.0. Combat Tactics gives PMC bots and AI player Scavs more ways to handle a fight. Regular Scavs still use core SAIN unless you switch them to vanilla.

### What to watch for

- **Flanks and crossfires.** A squad can send a nearby teammate with recent information to a second angle. A pinned squadmate may stay put and cover the move.
- **Sieges and room entries.** If you hole up inside a building, one bot can watch another exit while a teammate approaches your door. Depending on personality, the bot at the door may peek, kick it or pull out a grenade as a bluff.
- **A chance to push.** A bot that hears you start surgery, reload or pull the trigger on an empty chamber may decide it's worth closing the distance.
- **Corner prefire.** A bot that just saw you disappear around a corner can fire a short burst at the last spot it saw you. Moving behind cover can leave it shooting at an empty corner.
- **Suppressive fire into bushes.** If a bot loses sight of you and hears rustling or a shot near your last known position, it may fire at an approximate spot. The burst stays there even if you move. Tune the chances, range, cooldown and aim radius under **Combat tactics > Combat decisions > Suppressive fire into bushes**.

### Choose how often bots use tactics

Open **F6 > Combat tactics**. **Easy**, **Normal** and **Hard** change how often bots attempt a tactic and how soon they can try again. Fresh installs start on **Hard**.

**Prefer classic SAIN?** Select **Off**. You keep your SAIN preset, the performance improvements and the bug fixes. You can also disable individual tactics or change which bots use them under **Bot roles**.

Bots can use tactics against each other. With the default AI limits, distant bot fights use regular SAIN combat. Enable **Use combat tactics against human players only** to keep the extra decisions out of all bot-vs-bot fights.

## Presets and settings

Your **SAIN preset** controls bot difficulty, personalities and equipment settings. Your **Combat Tactics profile** controls the extra decisions described above. You can change either one independently.

Press **F6** or open **SAIN > Presets** in the SPT server's web interface. Both selections apply to every profile on the server. If you're already in a raid, you'll get the changes when you return to the menu.

| If you want to... | Change this |
| --- | --- |
| Make bots react more slowly or shoot less accurately | Start with **Less Difficult** or **Baby Bots** under **Presets**. |
| Make PMCs tougher without making every Scav tougher | Try **Default with Harder PMCs**. |
| Give the whole raid a tougher baseline | Try **I Like Pain** or **Death Wish**. |
| Keep your preferred aim settings but see fewer tactical pushes | Keep your SAIN preset and lower the difficulty under **Combat tactics**. |
| Keep vanilla behavior for a particular group | Search for **Vanilla** in the preset editor, choose the group and restart the game. |
| Make every headshot count, even from bots SAIN doesn't control | Turn off **Headshot Protection from Vanilla Bots**. The game cancels headshots on you from Sniper Scavs, and SAIN leaves that alone by default. Hits from SAIN bots always count. |

For a first raid, try **Default** and change one setting at a time. Editing a built-in tactical profile creates a personal copy. Save it and select it under **Custom profiles**. You can also import your old COMET profile as a draft.

Does a bot feel wrong? SAIN saves a small debug zip after each raid, [here's how to send it](docs/Debug-zip.md).

[Preset and Combat Tactics guide](docs/Tactical-presets.md) · [Changes to older settings](docs/Legacy-settings.md)

## What's new on SPT 5?

The SPT 5 build supports the game's **Black Division**, **RUAF**, Shoreline sentries, Wedge, Scourge and their guards. The **Vanilla Wedge** switch also covers Scourge. Older presets pick up missing entries for Terminal and Icebreaker.

### Bot hostility

Five rules are on by default on **SPT 5 only**, even with Combat Tactics off. They work in both directions.

| Setting | Who treats whom as hostile |
| --- | --- |
| Hostile PMC Groups | Separate PMC groups, including BEAR vs BEAR and USEC vs USEC. Squadmates stay friendly. |
| PMC and Scav Hostility | PMC bots and regular or sniper Scavs. |
| PMC and Cultist Hostility | PMC bots and ordinary Cultist priests and warriors. |
| Black Division Hostility | Black Division against PMC bots and regular or sniper Scavs outside scripted locations. |
| Labs Scourge Hostility | Scourge and his guards against Raiders and Black Division on Labs. |

Open **SAIN > Presets** in the server WebUI, select your preset and go to **Global Settings > Combat > Hostility**. Switch off any [hostility rule](docs/Pmc-hostility.md) to leave that matchup to the game and your spawner. Save the preset and make sure it's active for your next raid.

These rules affect bots only. They don't spawn anyone or change how bots treat human players.

## SAIN's history

Solarint started SAIN with a single patch that made bots switch to semi-auto beyond 50 meters. The first commits date back to April 2023. He learned C# as he went.

> I kept adding nuance and new features one by one until it grew into the slightly convoluted and overdesigned beast it is today!
>
> — Solarint, [SAIN's original history](README-4.1.md#sains-history)

That small patch grew into a combat AI built around the kinds of decisions Solarint made in tactical shooters. He wanted players to be able to tune almost every part of it and share their own take on SAIN through presets.

Lacyway worked on hearing and the move to SPT 4. Archangel took over maintenance, brought SAIN to SPT 4.1 and moved the preset editor into the server's web interface. He later asked Chazut to bring COMET into SAIN. That work became **Combat Tactics**.

Fums ported SAIN to SPT 5 and tested the new IL2CPP client. When Arch stepped away, Chazut took over maintenance and brought the two builds together for RC4. Chazut and Fums now maintain SAIN together.

[Original project description](README-4.1.md) · [SPT 5 port notes](SPT5-PORT-CHANGES.md) · [Support Solarint on Patreon](https://www.patreon.com/c/Solarint)

### SAIN design principles

A bot should be able to outplay you with information it could reasonably have. A teammate can call out the window you fired from. A sound can give away the room you're in. If you slip out the back unseen, that old callout should leave the squad searching the wrong room.

That's the idea behind [Solarint's original design principles](README-4.1.md#sain-design-principles). When we test a change, we look for both the moment a bot should act and the moment it should hold fire.

## Contributing

SAIN has changed hands a few times. We'd love to keep it a project people can build together. A reliable way to reproduce a bug, a better explanation of a setting or a test for a tricky fight can help as much as a code change.

1. For a larger change, [open an issue](https://github.com/Chazut/SAIN/issues) so we can talk it through first.
2. Fork the repo, start from [`contributors`](https://github.com/Chazut/SAIN/tree/contributors) and target **`contributors`** with your PR. Reviewed changes go to `dev`. Stable releases live on `master`.
3. We can review changes faster with **both SPT builds**, a focused test and ideally a short clip, log or before-and-after example from a raid. Only have one version installed? Tell us what you checked and where you need a hand.

AI-assisted contributions are welcome. Please check the result and explain how you tested it. Chazut and Fums may ask for changes, adapt a contribution or decline it. We'll explain why and keep your credit.

[Contribution guide and PR template](contribution-rules.md) · [Repository rules](repo-rules.md) · [Tests](Tests/README.md)

### How it works

SAIN uses BigBrain to replace combat behavior layers for supported bots. Each bot tracks what it knows about individual enemies. Its decisions depend on that information, its own condition, its personality and what its squad is doing. Cover points come from the geometry and navigation mesh around the bot, so the system can work across maps.

If you're writing a server mod, the [active preset API](docs/Active-preset.md) gives you an independent copy of the active preset, including the selected Combat Tactics settings.

## Build and test

<details>
<summary><strong>Local builds and tests for SPT 4.1 and 5.0</strong></summary>

Use the .NET 10 SDK, PowerShell 7 and Python 3. Replace the sample paths with your installations. The 4.1 build uses NuGet and the libraries in `References/`. For SPT 5, start the game once to generate the BepInEx interop assemblies. The server uses the matching DLLs from `SPT_Runtime`.

```powershell
dotnet build SAIN.slnx -c Release -p:SPTVersion=4.1
dotnet build SAIN.slnx -c Release -p:SPTVersion=5.0 -p:SPTPath='D:\Games\SPT5'
./Tests/Verify.ps1 -SPTVersion 4.1 -SPTPath 'D:\Games\SPT-4.1'
./Tests/Verify.ps1 -SPTVersion 5.0 -SPTPath 'D:\Games\SPT5'
./Tests/Integration/PackagedEditor/Verify.ps1 -SPTVersion 4.1
./Tests/Integration/PackagedEditor/Verify.ps1 -SPTVersion 5.0 -SPTPath 'D:\Games\SPT5'
```

The default target is 4.1. Release builds stage their packages in `Build/4.1/` and `Build/5.0/` and leave the game untouched. Debug builds use `Build/Debug/<version>/`.

Keep gameplay rules in shared code. Use `#if SPT5` for differences in the engine, native types and server contracts. MSBuild defines the symbol for 5.0. Run the [test suites](Tests/README.md) and check a DEV raid on each platform before distributing gameplay changes. The packaged editor test accepts `-FikaCore` for an optional local fixture.

</details>

## Credits

- **[Solarint](https://github.com/Solarint)** created SAIN and gave the community a way to make Tarkov's bots their own.
- **Lacyway**, **[Archangel](https://github.com/ArchangelWTF)** and **[DrakiaXYZ](https://github.com/DrakiaXYZ)** helped carry SAIN across SPT versions. DrakiaXYZ also created BigBrain and Waypoints.
- **[Chazut](https://github.com/Chazut)** created COMET and integrated its tactics into SAIN. **[Fums](https://github.com/MrFums)** brought SAIN to SPT 5.
- **R_F** contributed tactics and testing ideas through the zzap fork. **[liquidwarp](https://github.com/liquidwarp/SPT-SAIN)** contributed fixes that COMET adapted. See the [original attributions](THIRD_PARTY_NOTICES.md).

Thanks to [everyone who has contributed](https://github.com/Chazut/SAIN/graphs/contributors), shared a preset, tested a build or taken the time to explain what happened in a raid.

[MIT license](LICENSE) · [Third-party notices](THIRD_PARTY_NOTICES.md)
