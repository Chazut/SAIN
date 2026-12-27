# Bot hostility in SPT 5

SAIN sets two bot relationship rules when EFT creates a group. Both are on by default for all presets. They work with Combat Tactics turned off and do not require a separate server mod.

To change them, edit the existing [Combat] section of BepInEx/config/me.sol.sain.cfg on the machine that runs the AI and restart the game. With Fika, use the host or headless host.

~~~ini
[Combat]
Hostile PMC Groups = true
PMC and Scav Hostility = true
~~~

- **Hostile PMC Groups** makes separate PMC groups enemies, including BEAR against BEAR and USEC against USEC. Squadmates remain teammates.
- **PMC and Scav Hostility** makes PMC bots and regular Scavs enemies in both directions. It includes grouped Scavs and sniper Scavs.

Set either option to false to leave those relationships to the game and your spawner. Set both to false to disable both overrides. Remove any older server override you no longer want, since SAIN does not undo changes made by another mod.

These options leave human player rules, special factions and bosses alone. Bots still need to detect a target and decide whether to engage. SAIN does not force a target or continuously reset relationships during a raid.
