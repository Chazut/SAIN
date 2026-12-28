# Bot hostility in SPT 5

SAIN sets bot relationships when EFT creates a group. All five options are on by default for every preset. They work with Combat Tactics turned off and do not require a separate server mod.

To change them, edit the existing [Combat] section of BepInEx/config/me.sol.sain.cfg on the machine that runs the AI and restart the game. With Fika, use the host or headless host.

~~~ini
[Combat]
Hostile PMC Groups = true
PMC and Scav Hostility = true
PMC and Cultist Hostility = true
Black Division Hostility = true
Labs Scourge Hostility = true
~~~

- **Hostile PMC Groups** makes separate PMC groups enemies, including BEAR against BEAR and USEC against USEC. Squadmates remain teammates.
- **PMC and Scav Hostility** makes PMC bots and regular Scavs enemies in both directions. It includes grouped Scavs and sniper Scavs.
- **PMC and Cultist Hostility** makes PMC bots and ordinary Cultist priests and warriors enemies in both directions. Event priests and named Cultists keep their existing rules.
- **Black Division Hostility** makes Black Division enemies of both PMC factions and regular, grouped and sniper Scavs in both directions. This includes the seasonal variant on Streets. Terminal, Icebreaker, the tutorial and the special Labs variants keep their native Black Division rules. Bully and his event followers are excluded.
- **Labs Scourge Hostility** makes Scourge and his guards enemies of both Raiders and the Labs Black Division. Both sides can initiate combat. This applies only to the standard Laboratory map, including when a spawner adds Scourge there.

Set any option to false to leave those relationships to the game and your spawner. SAIN does not undo changes made by another mod.

These options do not spawn bots, start events or change how bots treat human players. Bots still need to detect a target and decide whether to engage. SAIN does not force a target or continuously reset relationships during a raid.
