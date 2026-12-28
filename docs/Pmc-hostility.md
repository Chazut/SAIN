# Bot hostility in SPT 5

SAIN sets bot relationships when EFT creates a group. All five options are on by default for every preset. They work with Combat Tactics turned off and do not require a separate server mod.

## Change the rules

1. In the server WebUI, open **SAIN > Presets** and select your preset.
2. Go to **Global Settings > Combat > Hostility**. Turn off any matchup you want the game and your spawner to handle.
3. Save your changes. Saving a built-in preset creates a custom copy. Make sure the edited preset is active.

The active preset applies to everyone on the server, including Fika hosts. Edits made during a raid sync when you return to the menu. They take effect in your next raid.

## What each switch does

- **Hostile PMC Groups** makes separate PMC groups enemies, including BEAR against BEAR and USEC against USEC. Squadmates remain teammates.
- **PMC and Scav Hostility** makes PMC bots and regular Scavs enemies in both directions. It includes grouped Scavs and sniper Scavs.
- **PMC and Cultist Hostility** makes PMC bots and ordinary Cultist priests and warriors enemies in both directions. Event priests and named Cultists keep their existing rules.
- **Black Division Hostility** makes Black Division enemies of both PMC factions and regular, grouped and sniper Scavs in both directions. This includes the seasonal variant on Streets. Terminal, Icebreaker, the tutorial and the special Labs variants keep their native Black Division rules. Bully and his event followers are excluded.
- **Labs Scourge Hostility** makes Scourge and his guards enemies of both Raiders and the Labs Black Division. Both sides can initiate combat. This applies only to the standard Laboratory map, including when a spawner adds Scourge there.

These options do not spawn bots, start events or change how bots treat human players. Bots still need to detect a target and decide whether to engage. SAIN does not force a target or continuously reset relationships during a raid.

## Upgrading from RC4

When the server upgrades a custom preset, it fills missing hostility settings from the old `[Combat]` section of `BepInEx/config/me.sol.sain.cfg` in the same SPT installation. Existing preset values take priority. Missing keys default to on. Once saved, edit these settings in the WebUI.

Built-in presets always start with all five rules enabled. If you previously disabled a rule while playing with a built-in preset or kept your config on a separate Fika host, set that preference on the server using the steps above.
