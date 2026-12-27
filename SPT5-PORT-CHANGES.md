> Historical notes for the original SPT 5 port by Fums. For the integrated RC4 build, see [README.md](README.md).

# SAIN on SPT 5.0: changes beyond the port

The SPT 5.0 port (IL2CPP, BepInEx 6, game 1.3.5) starts from upstream SAIN `2d1d9257` (4.5.1). It keeps SAIN's
behaviour. This file lists what goes beyond making it build and run, so the changes can be carried over again when
SAIN is re-ported or updated. Most sites carry an `SPT 5.0 port` comment in the source.

## Official BigBrain 2.0.0 (2026-12-21)

- `BigBrainVersion` is now `">=2.0.0"`. BepInEx 6 reads the dependency version as a semver range, so `"1.5.0"` meant exactly 1.5.0 and SAIN refused to load with the official BigBrain 2.0.0. Built against 2.0.0; raid-proven on Factory (RaidCheck 12/12).

## Behaviour changes and fixes

### New 1.3.5 roles
- 1.3.5 adds 18 `WildSpawnType` values (68–85). `ESainWildSpawnType` gains them with the game's numbers.
- **Free Rogues** (`exUsecFree`, Lighthouse): `EBrain.ExUsecFree` added. They get the Rogue layers, and `ToESain()`
  maps them to `exUsec`, so they use the Rogues' preset and personalities.
- **Sentries** (`sentry`, Shoreline): `EBrain.Sentry` added. Sentries get SAIN's Avoid Threat, Flashed, Squad and
  Combat layers, with no extract layer, because they hold a post. Vanilla `MarksmanEnemy` and the common combat
  layers are removed while SAIN runs them. `MarksmanTarget` (sector watch) and `PatrolAssault` stay for time with no
  enemy. New setting `Vanilla Sentries` keeps them vanilla.
- **Black Division, RUAF and Wedge** (2026-12-06): their brains, read in game from `Brain.BaseBrain.ShortName()`
  (RaidTest brain probe, forced spawns on Customs), are added to `EBrain`: `BlackDiv`, `PmcBotBlackDiv`,
  `BossBullyBlackDiv`, `FollowerBullyBlackDiv`, `VSRF`, `VSRFSnipe`, `Wedge`, `WedgeLab` (bossWedgeLab and
  followerWedgeLab share it). Groups `AIBrains.BlackDivision`, `RUAF`, `Wedge` get SAIN's Avoid Threat, Flashed, Squad
  and Combat layers, with no extract layer (they hold their area).
  - Vanilla fight layers removed while SAIN runs them: Black Division `BDfght`, `BDass`, `BDAtSup`, `BDflnk`, `BDHide`,
    `BDdef`, `Enemy Building`, `Bully Layer`, `Follower bully`; RUAF `VSRFfght`, `VSRFTrg`, `VSdef`, `MarksmanEnemy`;
    Wedge `wedgeFR`, `wedgeAmbush`, `WedgeFar`, `WedgeMid`, `WedgeClose`, `WdgTarget`, `VSRFTrg`, `WedgeGr`; plus the
    common lists. Their patrol, area-defence patrol, stay-at-position, dead-body and avoid-danger layers stay.
  - New settings `Vanilla Black Division`, `Vanilla RUAF`, `Vanilla Wedge` (Wedge includes the Scourge) keep them vanilla.
  - Proven in two forced-spawn Customs raids: every role that met an enemy ran a SAIN layer in 100% of those samples
    (RaidCheck PASS). `pmcBotBlackDivSeason` has no server bot file, so it can't spawn.
- **Scourge (2026-12-06)**: `bossScourgeEventLab` and `followerScourgeEventLab` use the `WedgeLab` brain
  (`BossWedgeLabLayersStrategy`), so the Wedge wiring above already gives them SAIN's layers. Proven in a forced Labs
  raid: with an enemy the boss was on SAIN layers in 100% of samples (Combat 32%, Avoid Threat 67%), the guards also
  100% (Combat 73%, Avoid Threat 20%, Squad 5%); RaidCheck PASS. Stock SPT only spawns the Scourge during its event
  (16-20 October), and SPT 5.0 BE currently fails to generate it (missing `eventBotMapping` entries; reported to
  SPT). That fix is not in SAIN: it is a separate server mod (ScourgeFix), used for the test raid.
  - Rat, Timmy and Coward personalities are not given to free Rogues, sentries, RUAF, Black Division, Wedge or the
    Scourge (same as Raiders and Rogues).
- Server `DefaultBotTypes` presets for the new roles. Their aim, vision, hearing and scatter values are the game's own
  per-role difficulty files (the generator copies them from the server bot database); `DifficultyModifier` adds:
  - RUAF Sentry 0.66 (Raider tier); RUAF Soldier and RUAF Sniper 0.85;
  - Black Division, Black Division Raider, Black Division Squad Leader and Squad Guard 1.0 (Goon level;
    the 4.1 community Black Division mod also registered all its roles at 1.0);
  - Wedge and Wedge Guard 1.2; Scourge 1.2, Scourge Guard 1.15.
  - The modifier only scales recoil control, grenade notice and reaction, and grenade throw skill. The values come from
    a stat score of each role's hard-difficulty game settings and HP against PMCs.
  - Display names: `bossBullyBlackDiv` is a Black Division squad leader on Icebreaker (Black Division callsigns and
    voices), not Reshala, so it is "Black Division Squad Leader" / "Squad Guard". `vsRF`/`vsRFSniper`/`sentry` are
    shown as RUAF Soldier / Sniper / Sentry. Display names only; the enum keeps the game's names.
  - Game values SAIN has no setting for (`MISS_ON_START`, `XZ_COEF`, smoke and flash gain-sight, flash resistance)
    stay as the game file sets them. SAIN still sets enemy forget time from its own search time.
- `infectedScreamer`, `civilian`, `assaultTutorial` and `vsRFFight` are on the strict exclusion list.
- **Voice stand-ins for the new roles (2026-12-06, not yet heard in a raid).** Their voices lack many of the squad
  lines SAIN asks for (game voice banks: Black Division has no Going, Gogogo, GetBack, Regroup, FollowMe, CoverMe,
  NeedHelp, Ready, Silence; Wedge and Scourge lack more; RUAF lacks Regroup, FollowMe, GoForward and others), and the
  game plays nothing for a missing line. `Classes/Bot/Talk/VoiceFallback.cs` plays a close line the voice has instead
  (Gogogo to GoForward, Regroup to HoldPosition, CoverMe to Suppress, and so on). What a voice has is read from
  `BaseSpeaker.PhrasesBanks` at run time, once per bot and line. Only Black Division, RUAF, Wedge, Scourge and sentries
  use it; other roles are unchanged.
- **Talkative Black Division** (new, on): Black Division operators and raiders chat when at peace, like Raiders and
  Rogues. Before, `ShallBeChatty` returned false for them. Their squad leaders and guards follow Talkative Bosses.
- Upstream bug left as is: `SAINBotTalkClass` sets `TimeLastSaid` on a copy of the `PhraseInfo` struct, so the
  per-line repeat delays never start. Fixing it would change how often every bot talks, so the port keeps it.
- **One editor entry per role family (2026-12-06).** `bossWedgeLab` (Wedge on Labs) and `pmcBotBlackDivSeason`
  (seasonal Black Division raiders) are copies of `bossWedge` and `pmcBotBlackDiv`, so they have no preset entry of
  their own. `PresetType()` (`SainEnumMirrorExtensions.cs`) maps them, and `exUsecFree`, to the main role; `ToESain()`
  and `GetSAINSettings` use it, so one entry sets both. The game still loads each role's own difficulty file.
  Display names lost "(Labs)" and "(Labs event)": Wedge, Wedge Guard, Scourge, Scourge Guard. `ComposeCustom`
  rewrites each stored group's name from the current list, so saved presets show the new names.
- Saved custom presets keep their stored per-type values; new defaults reach new and default presets only.

### Vanilla layer names and removal
- 1.3.5 renamed vanilla layers with an `Extended` suffix (`AssaultHaveEnemyExtended`, `Simple Target Extended`,
  `LootPatrolExtended`). SAIN's removal lists use the new names.
- BigBrain's layer removal misses layers that 1.3.5 adds after `StandartBotBrain.Activate`. Without a fix, scavs
  stayed in the vanilla fight layer. `Plugin/VanillaLayerPruner.cs` re-applies BigBrain's exclusions to each
  active SAIN bot every 5 s.

### Weapon checks stuck in patrol stance
- A check-ammo or check-chamber started in SAIN's patrol stance (`MovementContext.SetPatrol(true)`) never ends:
  the weapon animator loops with no exit while `Patrol=1`. After the first check, later ones timed out.
- `ReadyForWeaponCheck()` drops the stance, waits 0.6 s, and holds it off while the check runs.
  `MagazineCheckPatrolStancePatch` does the same for vanilla's idle magazine check.

### Crash and error fixes in game code
- `MaxBulletCountNoMagazinePatch`: vanilla `BotReload.MaxBulletCount` throws while the magazine is out. The
  native throw skipped every bot after that one for the frame. The getter now returns 0 with no magazine.
- `BotManagerComponent.ManualUpdate` wraps each bot's update in try/catch. One bot can't stop the others; each
  failure kind is logged once.
- `DespawnedPlayerCleanupPatch` (prefix on `Player.OnDestroy`): a bot despawned mid-raid (extraction) stayed in
  `LocalGame._bots`/`_players`, so `BaseLocalGame.CleanUp` threw at raid end once per such bot. ORBIT carries the
  same patch.
- `DoorSoundPatch` (prefix on `Door.Interact`) read `InteractingPlayer.ProfileId` with no null check. A door opened
  by code (no interacting player) threw, and the throw stopped the door from opening. ExpandedNavmesh's padlock doors
  hit this. It now returns when there is no player.
- Grenades: no throw is started with a grenade inside the secured container. Only Partisan can carry one there,
  and the throw failed with an error. This is logged once per session. Since 2026-12-06 the pick itself is dropped
  (`BotGrenadeController.grenade = null` after `CheckGrenade` and `SetThrowParams`): blocking `DoThrow` and
  `CanThrowGrenade` alone still let two failed throws through in a Customs raid.

### Combat decision hold (new, 2026-12-04)
- Upstream re-decides every 0.1 s. Its movement decisions flip on small changes, so bots went SeekCover, Search,
  Retreat, SeekCover... about once a second and spun on the spot. Seen on Customs on 5.0, and on 4.1 too.
- `BotDecisionManager.ShallHoldDecision` keeps SeekCover, Search, ShiftCover and MoveToEngage for at least
  `Decision Hold Seconds` (BepInEx config, section Combat, default 1.5, 0 = upstream behaviour).
- While a decision is held, `EnemyDecisions.GetDecision` isn't called at all. Its checks have side effects keyed on a
  decision change (search counter, hold-ground and freeze timers).
- Never held, so these still switch at once:
  - reloading or out of ammo (Retreat);
  - a visible enemy that can be shot;
  - a new target;
  - everything decided earlier in the tick: grenades, healing, reloads, squad orders, dogfight, melee, the Tagilla
    hammer, zombies and running to cover.

### Retreat stays Retreat while running to cover (new, 2026-12-04)
- Retreat (no bullets, or reloading) runs to cover. On the next tick `ContinueMoveToCover()`, checked before the enemy
  decisions, relabelled it SeekCover. When the run paused for a tick, the enemy decisions gave Retreat again. Both
  run `SeekCoverAction`, but every decision change restarts the action.
- Customs baseline: Retreat/SeekCover was the commonest flip (178 + 174 in 8 bot-minutes, from 12 reloads). One dry
  scav flipped 235 times a minute.
- `BotDecisionManager`: the continue-to-cover branch keeps Retreat while the gun is still dry or reloading. Once
  it can shoot again, the branch gives SeekCover as upstream does.

### Measured effect (Customs and Reserve, 12 min raids, 2026-12-04)
| Build | Solo decision changes per combat minute | Changes left within 1 s |
|---|---|---|
| Upstream behaviour (hold 0, no fixes) | 35.3 (Customs) | 78% |
| Decision hold only | 18.8 (Customs) | not measured |
| Hold + Retreat keep + grenade ring | 9.4 and 7.9 (Customs), 12.5 (Reserve) | 28–36% |

One raid per row, so the counts are noisy; the upstream row includes one dry scav flipping 235 times a minute.

### Grenade avoid release ring (new, 2026-12-04)
- A grenade within 18 m starts AvoidGrenade; past 18 m it ended. A bot advancing on the thrower crossed the ring,
  turned away, stepped back out and turned in again until the blast. AvoidGrenade/MoveToEngage was the second
  commonest flip with the hold on (71 + 66 in 37 bot-minutes).
- `GrenadeReactionClass`: a grenade being avoided stays the danger out to 23 m (`GRENADE_RELEASE_DISTANCE`).

### Friendly sidestep (new, 2026-12-04)
- A squadmate in the line of fire stops the shot (SAIN's friendly-fire check, or COMET's S08 when COMET runs). But
  nothing moved the bot, so it stood blocked.
- `StandAndShootAction`: after the block lasts 0.75 s, the bot steps 2 m (else 3 m) sideways, away from the squadmate
  nearest the line of fire. If that side has no room, it tries the other side. There is a 2.5 s cooldown and at most
  2 steps per action.
- BepInEx config `Sidestep When A Friend Blocks` (section Combat, default on).

### Bots pulled back down stairs (2026-12-06)
- On 1.3.5, `BotMover.SetPlayerToNavMesh` teleports the bot (`BotMover.Teleport` -> `Player.Teleport`) when its link
  result is `extraConnect`; on 4.1 only `superFail` teleported. A SAIN combat bot that steps slightly off the navmesh
  (stairs) was pulled back about 2 m every few seconds: it ran up the same stairs and never fought (user report;
  RaidTest snap probe on Factory: 95 teleports in 8 minutes, all on SAIN combat bots).
- `NavMeshLinkScopePatch` + `NavMeshLinkTeleportPatch` (`Patches/FixPatches.cs`): for SAIN combat bots the teleport
  inside `SetPlayerToNavMesh` is held back, and done only if the result is `superFail`, as on 4.1. Other bots and other
  teleports are unchanged.
- Proven: the next Factory raid had 0 teleports on SAIN combat bots and no stair loops (more time in combat than the
  first raid). ORBIT got the same fix for the bots it steers.

### Bots flipping between guns (2026-12-06)
- On 1.3.5, `BotReload.CanReload` switches the bot to another gun from inside the call when it finds nothing to load
  during a fight (on 4.1 the switch came after, in `TryReload`). SAIN's `TryReload` asks every few seconds, and with
  rounds still in the first gun the game's peace check switched it back. RaidTest magazine probe on Factory: MP7
  (7 rounds) and pistol, AK (7 rounds) and a 2-round second gun, every 2-5 s for minutes, mostly without firing.
- `ReloadCheckScopePatch` (on `BotReloadMagazine`, `BotReloadOnlyBarrel`, `BotReloadRevolver`) +
  `ReloadCheckSwitchHoldPatch` (`Patches/FixPatches.cs`): while a bot's `CanReload` runs and its gun has rounds, its
  `BotWeaponSelector.TryChangeToSlot` goes through only to a gun with more rounds loaded. A switch back to the main
  gun is refused while the main gun, counting its reachable spare magazines (or loose rounds for guns loaded round by
  round), holds fewer rounds than the gun in hand. Once the gun in hand is empty every switch runs as before.
- COMET carries the same hold (it was found and first fixed there); with both installed they agree.
- The hold only touches SAIN's bots (`SAINEnableClass.GetSAIN`, which includes bots ORBIT steers on top of SAIN);
  bot types SAIN leaves on the vanilla brain keep the game's own switching.
- Raid 15 (Factory, SAIN + COMET + ORBIT): 0 flips, 0 switches to an empty gun; a fuller pistol was kept, a fuller
  AK was taken, and a 3-round main gun with a full spare magazine was drawn and reloaded. The scope patches declare
  their prefix/postfix on each class: SPTushonka's `ModulePatch` ignores patch methods inherited from a base class.

### Ammo ratio with the magazine out
- `MaxBulletCountNoMagazinePatch` returns 0 with no magazine, where vanilla threw and SAIN's catch kept the old ratio.
- `SelfActionDecisionClass.getAmmoRatio` now keeps the old ratio when the max is 0. The division gave NaN, and NaN
  read as "reload now".

### Bot weight
- Upstream installs its own `Deferred<float>` weight function on the inventory. On IL2CPP that crashed the game.
- Bots keep vanilla weight. `BotWeightManagement` polls `Inventory.TotalWeight` once a second per active bot and
  calls `Physical.MarkWeightAsDirty()`, so `BOT_INERTIA_TOGGLE` still works.

### Presets
- `GlobalSettingsClass`'s constructor set `Instance = this`, so every preset bundle read from JSON replaced the live
  settings. Fixed in `SAIN.Preset.Shared` (`GlobalSettingsClass.cs`, `SAINPresetClass.cs`). COMET depends on this.
- Settings that do nothing on 5.0 are `[Hidden]` in the web preset editor. They are kept in the JSON, so presets stay
  compatible: the whole `Debug.Gizmos` section, `Steering.PathVisionMinCommandsPerJob` and
  `Debug.TestGrenadeThrow`.
- The web editor hides categories with nothing to show at the current Advanced/Developer level (Patrol, Lay,
  Hearing, Change, Boss in bot settings; Scattering until Advanced is on), as 4.1's F6 editor did
  (`SainReflection.HasVisibleContent`). These categories are empty in 4.1 too; no setting is missing.

## Patches moved to new targets

1.3.5 inlines or empties many methods SAIN patched. These hooks moved to live targets with the same effect:

| Patch | 4.1 target | 5.0 target |
|---|---|---|
| `VisionDistancePatch` | `EnemyInfo.GetAdditionalSensorDistance` | `EnemyPartVision.CalculatePartVisibility` (`ref addSensorDistance`) |
| `BotMoverManualFixedUpdatePatch` | `BotMover.ManualFixedUpdate` | `BotMover.MovePlayer` |
| `GlobalShootSettingsPatch`, `GlobalLookSettingsPatch` | settings getters | `BotSettingsComponents.Create` |
| `DisableLookUpdatePatch` | `LookSensor` update | `AITaskManager.RegisterRegularTask` |
| `BotTalkManualUpdatePatch` | `BotTalk.ManualUpdate` | `BotTalk.SayFromQuery` |
| `AimOffsetPatch` | aim offset | `BotAimingData.CheckDistAndRecalc` |
| `DisableGrenadesPatch` | grenade update | `DoThrow`, plus `DisableGrenadesPatch2` on `CanThrowGrenade` |
| `RegisterShotPatch` | `FirearmController.RegisterShot` (empty on 1.3.5) | `BallisticsCalculator.CreateShot` |
| `SetEnvironmentPatch` | empty method | `EnvironmentManager.SetTriggerForPlayer` |
| knife, grenade, quick-use | `SetInHands` overloads | `Player.Proceed` overloads |
| `DoorBreachSoundPatch` | breach sound | `MovementContext.OnBreach` |
| `RemoveSkillIssueController` | miss controller | `BotEnemiesMissController.ShouldApplyDamage` |
| `AimSoundPatch` | `FirearmController.PlayAimingSound` (inlined) | `IsAiming` setter |

Removed: `HaveSeenEnemyPatch`, `CanBeSnappedPatch` (folded constant getter) and
`SetInHands_Weapon_Stationary_Patch` (covered by `Proceed_Weapon_Patch`).

## How some features work differently on 5.0

- **Shared native code.** IL2CPP folds identical methods into one body; patching one patches all of them.
  `SAINPlugin.EnablePatches` skips any target whose code is shared. `[SharedCodeSafe(n)]` with `NativeClass.Is<T>`
  allows a few lightly folded targets (`StopRequestExecutePatch`, `BotAimSteerPatch`, `SoundClipNameCheckerPatch`).
  Config: `Skip Shared-Code Targets` (on), `Disabled Patches`.
- **NavMesh.Raycast** is a missing icall. `Helpers/NavMeshCompat.Raycast` stands in for it with a
  `SamplePosition` walk; it's an approximation. `GetCornersNonAlloc` uses the real `path.corners`.
- **Unity Jobs** (vision, enemy places, flashlights, player ticks) run through a managed shim
  (`Types/Jobs/ManagedJobs.cs`) that casts all commands at once.
- **Physics NonAlloc buffers** are IL2CPP arrays: a managed array is copied in and the hits are lost. Fixed in
  the cover finder and the friendly-fire check.
- **The F6 in-game editor is back (2026-12-06); debug drawing is still gone.** The IMGUI calls the editor uses all
  resolve on this build. F6 opens it in the menu and in raid, F6 or Esc closes it, and Save All Changes sends the
  preset to the server (`/sain/presets/custom/save`). The web editor stays the main editing path. 5.0 changes in
  `Preset/Editor`:
  - keys come from Windows (`Helpers/WinKeys.cs`, `GetAsyncKeyState`, only while the game is in front), because
    Unity's legacy Input is dead. Shift and Ctrl work as on 4.1. The 4.1 `saineditor` console command is gone;
  - `GUI.Window` callbacks are converted with `DelegateSupport.ConvertDelegate<GUI.WindowFunction>` and kept in a
    static field;
  - tooltips are tracked by SAIN (`Util/Tooltips.cs`): the engine's `GUI.tooltip` is never cleared on this build, so
    the 4.1 code left the last tooltip stuck to the cursor;
  - UI sounds go through `GUISounds.PlayUISound` (the 4.1 private fields don't exist); any error turns sounds off;
  - the cursor is unlocked with `Cursor.lockState`/`Cursor.visible` directly;
  - an editor error is logged once and closes the editor, instead of breaking every frame.
- **Client preset JSON matches the server's.** `Helpers/SAINJson.cs` writes only `[DataMember]` members of
  `[DataContract]` types, as the server does. Without it, an F6 save added about 5,900 internal keys (2.4 MB).
- **Bot lookups in patches go by native pointer** (`SAINEnableClass.GetSAIN`, `RegisterBot`/`UnregisterBot`), not by
  `ProfileId` string, so hot patches don't marshal strings. `VisionDistancePatch` caches per frame.

## Diagnostics added (off for normal play)

- `Log Patch Hits` (`Plugin/PatchHitLogger.cs`): logs the first real call of each patched method.
- `Write Native Map`: writes `BepInEx/SAIN-native-map.txt` (RVA to method) to name native crash callers.
- `Plugin/DecisionStats.cs`, on while `BepInEx/config/SAIN.decisionstats.txt` exists. Every 60 s it logs a
  `[SAIN stats]` line:
  - solo decision changes per combat minute, and the commonest changes;
  - decisions left within 1 s (flips), and how many of those were AvoidGrenade;
  - reloads: started, by SAIN, refilled or not, cancelled (once per reload), and their length. A reload swaps the
    magazine in the tick it starts, so the start count is the previous tick's. Before that change, most "gained
    none" reloads were this artifact (start and end both a full magazine). The first 15 are logged in detail;
  - seconds with a friend in the line of fire, and sidesteps;
  - the bots with the most churn.

## Raycast batches back on Unity's job system (performance, 2026-12-04)

- The first port ran every SAIN raycast batch (vision line of sight, enemy path visibility, enemy places, flashlight,
  random visible points) as one `Physics.Raycast` interop call per command on the main thread (`ManagedJobs.cs`).
  4.1 SAIN schedules them with `RaycastCommand.ScheduleBatch` on worker threads.
- `Types/Jobs/NativeRaycastBatch.cs` does that again: it copies the commands into unmanaged memory, wraps it with the
  interop's `NativeArray<T>(void* buffer, int length, Allocator)` field constructor (no IL2CPP allocation), and calls
  the game's own `RaycastCommand.ScheduleBatch`. `JobHandle.Complete()` (or a poll of `IsCompleted`) completes the
  job and copies the hits back. Callers are unchanged; results arrive when the caller completes, as on 4.1.
- Safeguards: it turns itself off for the session (back to the main-thread path, with a warning) if the IL2CPP and
  managed struct sizes differ, if its first batch disagrees with `Physics.Raycast` on any unit ray, or on any
  exception. A batch nobody completes is finished after 120 frames so its memory is freed.
- Measured (Interchange, 15 min, about 40 bots, SAIN profiler on): SAIN main-thread time 5.17 → 3.18 ms/frame;
  `EnemyVisionJob` 2.6 ms → 0.36 ms per run; frame time p50 15.4 → 13.5 ms, p99 39.4 → 35.2 ms; 0 errors.
- No behaviour change: same commands, same hits, same timing as 4.1 SAIN.

## Built-in patch notes (2026-12-05)

- The version stays 5.0.0 until the user decides otherwise (nothing is released yet).
- The web UI's Updates page (`/sain/updates`) lists upstream's GitHub releases, which stop at 4.x. The port's own
  notes are in `SAINServerMod/Web/Updates/LocalReleaseNotes.cs`. They ship in the DLL and always show above the feed,
  online or not. Add an entry there for each new port version. The "update available" banner still compares against
  upstream's newest stable release (4.x), so it stays off.

## Maps SAIN has no settings for (2026-12-14)

- On Icebreaker and the tutorial (`Sandbox_start`), maps SAIN has no `ELocation` for, `LocationClass.parseLocation` logged
  the map id as an error every frame for the whole raid: 11,079 SAIN error lines in a 3-minute Icebreaker raid.
- It now logs one warning and stops looking (the map id doesn't change mid-raid). Bots there use SAIN's defaults, as
  before: `Location.Current()` is null, so the per-map modifiers are skipped (one "No settings for None" line per bot).

## Our own gameplay changes (made separately: not in upstream SAIN, not part of the port)

Changes to how SAIN plays that we chose ourselves. They are neither 5.0 port work nor a fix of a broken feature, so
they are kept apart here. Each says what changed, why, and how to undo it.

### Far enemies that never close in are let go (2026-12-17, user's call)

- **Seen:** Reserve test raid (Satellite history `20261217-020006-6fbf39`, 09:10 to 14:30): three scavs on the
  south hill held cover (SeekCover, standing still) for 4-6 minutes against a BEAR PMC 140-160 m away who never came
  closer. Every brief glimpse of him (10:06, 10:08, 13:17, 13:19) renewed his last known place, so the forget time
  (search delay + 20-60 s) never ran out and they never went back to patrol.
- **Change:** `EnemyKnownChecker.FarAndNotClosing`. An enemy is no longer known once it has been, for 60 s in a row,
  more than 100 m away, out of sight and not shooting at the bot (`ShotAtMeRecently`). Seeing it again, it coming within
  100 m, or it shooting at the bot restarts the 60 s. A bot searching for that enemy is not affected. With no known
  enemy, SAIN's combat layer lets go and the bot's patrol (ORBIT) takes over again.
- **Effect:** after a glimpse of a far, idle enemy a bot holds cover for about a minute instead of indefinitely.
  Close fights, enemies shooting at the bot and searches are unchanged.
- **Undo:** delete the `FarAndNotClosing` call in `ShallKnowEnemy` (constants `FAR_ENEMY_DISTANCE`,
  `FAR_ENEMY_GIVE_UP_SEC`).
- **Tested:** built, IcallReach clean; deployed to the test install only (main install unchanged until the user says).
- **Deployed:** main install too, 2026-12-17 11:xx (user OK). Old main DLL kept at raidlogs/tmp/SAIN.main-2f01cb5f.dll.
  Raid proof pending: overnight runs of 2026-12-17, measured by BotTrace SAIN combat-layer hold times.
