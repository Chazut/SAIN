# Not official - and no support. Do not ask for support anywhere for this, if it works great use it. If it has issues fork it and fix them and maintain your own version. Wait for official version tyty


# Solarint's AI Modifications

A Bepinex plugin for Single-player Escape From Tarkov that replaces the combat AI of almost all NPCs.

This is the port of SAIN 4.5.1 to SPT 5.0 (EFT 1.3.5, IL2CPP, BepInEx 6). It keeps SAIN's behavior. Everything that goes beyond the port is listed in [SPT5-PORT-CHANGES.md](SPT5-PORT-CHANGES.md).
The README for the SPT 4.1 version is kept in [README-4.1.md](README-4.1.md).

## Major features

- [Behavior and Decision System]: Bot decision trees replaced to immitate players with further depth and unpredictability.
- [Dynamic Cover System]: Bots find and analyze colliders in their proximity to create cover points on any map. 
	- All it needs is a suitable navmesh, a coordinate to take cover from, and colliders. 
	- No pre-placed cover positions are used. 
- [Multi-threaded Bot Vision Raycasting]: Bot vision is replaced with a multi-threaded function to improve performance, update rate, and accuracy. 
	- On 5.0 the raycast batches run on Unity's job system again, through the game's own `RaycastCommand.ScheduleBatch`.
- [Advanced Bot Movement]: Bots can vault, lean around corners while peeking, strafe, stutter-sprint, and jump. 
- [Bot Personality System]: Different personalities of bots are assigned based on the quality/cost of their equipment and random chance. 
	- These personalities dramatically affect their behavior and available actions - such as intentionally ratting and hiding, or rushing as fast as they can.
- [Web Preset Editor with Live Updates]: Open the SPT server's web UI at `/sain/presets` to customize almost any aspect of bot behavior for any bot type or personality.
	- The F6 in-game GUI is gone on 5.0, because IMGUI is mostly missing on this build. The web editor replaces it.
	- Changes to bots are sent and updated immedietly, unless otherwise specificied for certain options that require raid/game restart.
- [User Preset System]: All config options are tied to a "Preset" which can be shared and imported easily.
	- Settings that do nothing on 5.0 are hidden in the editor, but kept in the preset, so presets stay compatible.
- [Squad Coordination and Barks]: Groups of bots will intentionally coordinate to flank/suppress and yell out orders that reflect what they are thinking/doing. 
- [Player Flashlight Detection]: Bots can see human player flashlights, giving them an estimated position when spotted. 
	- Bots are affected by lights being shined in their eyes from close range, affecting their accuracy and vision.
	- Bots can only see IR lights and lasers when using NVGs.
	- When shining a white-light on a bot using NVGs at close range, they are "Dazzled" more intensely.
- [Bot Suppression System]: Bots receive simulated suppression when bullets are flying near them, debuffing them in most of their stats - depending on the intensity and caliber of ammo fired.
- [Bot Equipment Effects]: 
	- Different gear and equipment will positively or negatively affect bot stats where it makes sense. 
		- Such as a heavy helmet making their hearing worse, or a magnified optic improving their accuracy at far distances, but worsening it at close range.
		- Their weapon build also has a dramatic affect on how they fire at an enemy, for example a bot using a meta-build M4A1 will be able to shoot full auto accurately from further away than a stock M4A1.
		- The effects are pulled directly from their weapon's stats so it will automatically change depending on balancing. If you remove all recoil for your guns, bots will also have no recoil.
- [Player Equipment Effects]: Some choices of gear by the player can positively or negatively affect their detection time and distance by AI dramatically.
- [Simulated Recoil for Bots]: Bots will be affected by simulated recoil depending on their weapon build, the type of weapon being fired, and their own skill level.
- [Improved Bot Vision]: More nuance and buffs/debuffs to roughly immitate how a real person spots enemies.
	- Things like movement speed and crouch height have more affect on stealth.
- [Sound Based Responses]: Most sounds that a player makes are now audible to AI, allowing them to make specific decisions if conditions are right.
	- Such as bots rushing an enemy if they hear them healing.
- [Bot Hearing Revamp]: Bots are much more nuanced in how they hear enemies, the distance a bot can hear things like footsteps is affected by their own health condition, movement, walls and obstacles between them, weather conditions.

## SPT 5.0 Port
- [New 1.3.5 Bot Types]: All 18 new bot types are known to SAIN.
	- Sentries on Shoreline get SAIN's combat, squad, flash and avoid-threat layers, but no extract layer, because they hold a post. The `Vanilla Sentries` setting keeps them vanilla.
	- Free Rogues on Lighthouse use the Rogues' preset and personalities.
	- Black Division (operators, raiders, squad leader and guards), RUAF soldiers and snipers, and Wedge (with his Labs guards) run SAIN's combat layers. `Vanilla Black Division`, `Vanilla RUAF` and `Vanilla Wedge` keep them vanilla.
	- Their aim and vision come from the game's own files for each role. Default strength: Black Division 1.0 (like the Goons), Wedge 1.2, RUAF 0.85.
	- Scourge and its guards use the Labs Wedge brain, so they fight with SAIN too.
- [Combat Decision Hold]: Bots no longer flip between cover, search and retreat several times a second and spin on the spot.
	- SeekCover, Search, ShiftCover and MoveToEngage are held for at least `Decision Hold Seconds` (section Combat, default 1.5, 0 = old behavior).
	- A shootable enemy, a new target, reloading or running dry, grenades, healing and squad orders still switch at once.
	- Retreat stays Retreat while a bot with an empty or reloading gun runs to cover.
	- On Customs, decision changes per combat minute dropped from 35 to about 8-9.
- [Grenade Avoidance]: A bot avoiding a grenade keeps avoiding it out to 23 meters, so it no longer steps in and out at the 18 meter edge until the blast.
- [Friendly Sidestep]: A bot whose shot is blocked by a squadmate steps 2-3 meters sideways after 0.75 seconds. Setting `Sidestep When A Friend Blocks` (section Combat, on by default).
- [Bug Fixes in Game Code]: 
	- Weapon checks no longer get stuck in SAIN's patrol stance.
	- One bot's error no longer stops every other bot's update for that frame.
	- Bots despawned mid-raid no longer cause an error at raid end.
	- Doors opened by code no longer throw an error and stay shut.
	- Partisan no longer tries to throw a grenade from his secured container.
- [Built-in Patch Notes]: The web UI's Updates page (`/sain/updates`) shows the port's own notes above upstream's releases.

## Requirements
- [BigBrain](https://hub.sp-tarkov.com/files/file/1219-bigbrain/) by DrakiaXYZ (SPT 5.0 port)
- Waypoints is not needed on 5.0. The SPT 5.0 port of it, ExpandedNavmesh, is recommended: it fills holes in the navmesh on several maps.

## Installation
1. Confirm you have properly chosen the correct version of SAIN for the version of SPT you have installed. SAIN can only load for with the specific EFT version it was built for.
2. Install Dependencies listed above.
3. Extract zip file contents into your SPT 5.0 install directory.
4. Done! If SAIN is installed and working, you can open the preset editor in the SPT server's web UI at `/sain/presets`.

## Contributing
SAIN is an open source project, and I welcome anyone who wants to redesign, tweak, or add any features in the codebase.

## How It Works
Escape from Tarkov's AI system works off a system with "Layers" of different behavior trees set at specific priorities. Using BigBrain, I have disabled and replaced bot "Combat Layers" with my own.
Each Bot receives a "SAINComponent" upon being spawned by the game, this runs in parellel to the default "BotOwner" component.
Similarly, for each of a bot's enemies, called "EnemyInfo"s - a SAIN "Enemy" instance is created that contains properties and data tracked and used by their SAINComponent. 
Bot Decisions are calculated from a class instance within their "BotComponent". The priority of each decision is based on the heirarchy within the function. Currently that priority is hardcoded, and needs a generic system to add or remove decisions, and configure priorities.

## Support SAIN's Development
SAIN is a project of countless unpaid hours over the past years. 
If you love the mod and want to financially support me, if can be done via my [Patreon Page](https://www.patreon.com/c/Solarint)
I'm currently unemployed and seeking work doing Game AI Design and scripting. 
I'm proficient in C# and Unity Scripting, self-taught with the assistance of the SPT community, and - based on SAIN's glowing reviews - I excel at designing scripts that make AI immersive and engaging to fight.

## SAIN's History
SAIN is a first for many things for me. 
I had 0 experience in coding or managing a project of this size when I started SAIN. 
It originally started as a simple patch in Tarkov's code to manually swap the firerate on Bot Weapons to Semi-auto for enemies past 50 meters.
I kept adding nuance and new features one by one until it grew into the slightly convoluted and overdesigned beast it is today!
Because making SAIN was how I learned C# and coding in general, the quality of code can vary wildly, but I've replaced *most* of the ancient code by now.
There are many classes that I created essentially just to see if I could, and I used them as learning experiences. 
SAIN is very jank, in the classic style of some of my favorite games like S.T.A.L.K.E.R. and ARMA.
It's also "Dynamic" in the sense that it is about 95% map/level agnostic, as long as the level has NavMesh to querry. 
It should work perfectly with any future level or location revamp released in the game.

## SAIN Design Principles
SAIN primary focus is to make challenging but fair bots by immitating player tactics in Tactical Shooters. 
It is designed in such a way that all bots are subject to strict limitations, and make decisions based upon what a player might reasonably be able to see/hear. 
With the exception of minor features that prioritize optimization and performance, bot behavior does not cheat nor receive any information on their enemy that couldn't reasonably be communicated between two players. 
With that limitation, bots can perform a large variety of decisions that players tend to do in player vs player fight. Many of these are inspired by my own experience playing tactical shooters for over a decade. 
SAIN is also built with user customization in mind. As an individual with limited resources, there are several features within SAIN that are set up with the intention that power users can tweak and share "Presets" - essentially mods for SAIN.
Most internal configuration for AI can be changed (writing documentation for all these is tedious work), and changes made within the GUI take effect right away to see the differences live.
