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
  They're in `WildSpawn.AlwaysVanilla` too (2026-12-28). Before that, tutorial Scavs never fired: their brain is also
  called `Assault`, so SAIN took their vanilla fight layers away without running them. `vsRFFight` had the same problem
  through the Rogue brain, but nothing in SPT 5.0 spawns it. Checked with `Tests/Unit/VanillaRoles` and the built DLL
  against BigBrain. Not checked in a raid yet.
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

## Bug fixes, both versions (2026-12-28)

- Near misses: each frame's whole bullet path is checked against the bot's head, including the last stretch of a
  finished shot, which ends where the bullet hit (the game's own position runs on past the wall); under fire and suppression use the real miss distance (`BulletFlyBy`).
- Arm injuries slow aim instead of speeding it up; crouch/prone aim bonus comes from the bot's own stance.
- Peripheral vision range falls from 1.5x to 0.25x toward the edge of view, not to 0.
- Time of day and weather slow spotting up to X times, not X+1.
- Faster CQB reactions never make a quick bot slower.
- A far enemy that was given up on can be learned again (a fresh 60 s) once the bot has been without it for 60 s. Before, it stayed ignored for the whole raid unless seen, near or shooting (SPT 5.0 only code).
  While it's given up on, new sounds don't mark it as known for one tick any more, also after its last known place was cleared.
- An expired aim knock no longer halves or stacks with the next hit.
- Suppression strength scales the distance from 1 (a penalty can't turn into a bonus); resistance applies to an amount of 1.
- Rushing or low ammo now ends an ongoing dogfight.
- 5.0 only: light-based detection works again. It read baked light probes, which this game build can't (dead Unity calls), so it threw and
  restarted every 30 s. It now uses the sun and the lamps only.
  The sun comes from `TODSkyProvider`, `TOD_Sky.Instance` is always empty on 1.3.5. Shade under the open sky counts as 0.45. Under a roof by
  day it can't tell a daylit room from a cellar, so it leaves spotting alone there.
- Tests: `Unit/BulletFlyBy`, `Unit/ModifierMaths`, `Harnesses/CloseTarget`. Not yet checked in a raid.

## Default values carried over from live (2026-12-28)

These reach the built-in presets. Saved custom presets keep their own numbers, except where noted.

Bug fixes, both versions:

- Some live aim values were never copied, because the server only keeps the game's name (`MAX_AIM_TIME`) as the JSON name. The copier
  now looks at both. Every bot had 0.25 and 2 s for "smallest aim error" and "longest aim time". Now Scavs get 0.85, PMCs 0.25, the
  Goons 0.15, and most bots 1.5 s. If a copied setting has no server value at all, the server log says so once at startup.
- The random roll for Rat and Coward follows their allowed list, so Raiders, Rogues, Black Division, RUAF and Wedge don't get them
  any more. Only those two: Chad, GigaChad and SnappingTurtle list PMCs only, but any bot may still roll them. Also applies to saved presets.

Chosen changes:

- Hit reactions use the live values, both versions: the chance that a hit knocks the aim (was 100% for all; Black Division, Knight and
  Wedge on normal 16%, PMCs, Raiders and RUAF 86%, Scavs 96%), how long the knock lasts, and the aim time a hit adds when it doesn't
  knock. The sliders go up to 2 s and 4 s, since the live Scav values were outside the old ranges.
- 5.0 only: Black Division, Wedge, RUAF and the RUAF Sentry use the normal tier when they spawn as easy (view, sight range, strafe
  speed, close-range reactions, strength), because the game's own values are the same for both. The strength part also applies to saved presets.
- 5.0 only: Wedge and his guards don't go prone.
- Tests: `Unit/LiveBotDefaults`, `Unit/PersonalityRoll`. Not yet checked in a raid.

## Cover fixes, both versions (2026-12-28)

- A cover spot that failed its last check isn't offered again until its next check.
- The wall check before leaning in cover looks beside the bot's head instead of toward the middle of the map, so bots lean again.
- Bots walking to cover lower their pose; before, only crawling bots did.
- Shifting to higher cover works for every bot, not only ones with Combat Tactics on (`TacticalIntegration.HasNativeAuthority`).
- Test: `Harnesses/CoverTransitions`. Not yet checked in a raid.

## Weapon proficiency, looking away, hit reaction, both versions (2026-12-28)

- Weapon proficiency worked backwards: a higher value gave more recoil, slower fire and shorter bursts. Only PMCs in the harder presets
  have a value other than 0.5, so nothing else changes.
- Turning off "not looking" (Death Wish does) now also turns off the slower spotting, not only the aim part.
- With SAIN's own hit reaction on (off by default), a hit no longer also adds the game's aim time.
- Tests: `Harnesses/ContactBindings` (also covers the hearing settings, lean, moving aim and bullet end fixes).

## Preset values, both versions (2026-12-28, our own choice)

- Sight range: 130/150/165/180 m by difficulty instead of 150/225/250/275 (the game has about 140 for most). PMCs 160/180/200/220. Zryachiy, his
  guards, Birdeye, Rogues, Big Pipe, Shturman and Father Christmas keep the game's long ranges.
- Suppression amount 0.45 (was 1), since nearly every near miss counts now.
- Easy PMCs are as strong as normal ones. All PMCs: first contact delay 0.1 s, 60% spotting rate on a first contact (was 40%), no extra aim
  error while moving. Harder PMCs: smallest aim error 0.2/0.2/0.18/0.15, it was looser than Default before.
- Recoil: Baby Bots 1.5 (was 3), Less Difficult 1 (was 1.6).
- 5.0 only: RUAF soldiers and snipers at full weapon handling (was 0.85).
- Each preset is now at least as strong as the one below it: Death Wish raises weapon handling (1.6x), I Like Pain keeps the higher fire rate
  of Killa, Tagilla and Kolontay, both keep the Goons' full strafe speed, field of view only goes one way.
- 5.0 only: Black Division, RUAF and sentries follow each preset's PMC strafe speeds.
- Test: `Unit/LiveBotDefaults` walks all presets for every bot type.

## Hearing, moving aim time, Bloodhounds, both versions (2026-12-28)

- Hearing distance settings (global, type, personality, map) work squared: they are in the game's own hearing value and SAIN multiplies them in
  again. Left as it is, on purpose: 4.5.1 did it too and every preset is tuned around it. (29 Dec: scavs' own 0.5 to 0.75 is gone on Default, they
  heard a quarter as far as the game's scavs. They hear like the other types now, 1 on every difficulty.) Counting them once made scavs hear 1.5x as far and
  the easy presets nearly as well as Default. The two easy presets hear a little further now (0.4 to 0.45 and 0.66 to 0.7).
- 29 Dec: soldiers, raiders, rogues, bosses, guards, Goons, cultists and Bloodhounds wait half as long between single shots on Default
  (`FireratMulti` 3), they lost to the game's own past 50 m. I Like Pain is capped at 3 too. Not yet checked in a raid.
- 29 Dec: Default is a bit harder than the game's own bots for every type now. Scavs, PMCs, soldiers, cultists, Goons and some guards settle their aim further
  (`LiftWeakTypes` in `PresetTunerExtensions.cs`), Harder PMCs goes along. Not yet checked in a raid.
- Aim time while moving uses the game's aim time value instead of its spread value (both 1.5 by default).
- Bloodhounds don't get Rat or Coward either. SAIN's comment said so, but only one of the two arena fighter types was on the list.
- Not yet checked in a raid.

## Cover, search and quest check fixes, both versions (2026-12-28)

- A bot in cover or running to it keeps that cover when it reloads, heals or gets a new target. Every new decision restarted the
  action, and stopping it threw the cover away. A real change of action still restarts, and so do all other actions.
- A new sound or sighting moves a running search to the new place. Before, the search ended.
- `CanBotQuest` said a bot was under fire recently when it wasn't, and the other way round (within 10 s of the last close bullet).
- Tests: `Unit/CoverReset`, `Unit/SearchNewPlace`, `Unit/QuestAfterFire`. Not yet checked in a raid.

## Self care, covering fire, enemies only heard, both versions (2026-12-28)

- "Time since seen" is -1 for an enemy a bot never saw, and many checks took that as "just seen". With an enemy they had only heard, bots
  held back grenades, reloads, first aid and extracting, kicked every door, skipped squad searches and counted as in combat for quest mods.
- Surgery starts with the same safety check that keeps it going. Before, bots picked it every 2 s and dropped it right away.
- Squadmates give covering fire to one who is reloading or healing (within 30 m, if they aren't in trouble themselves).
- A stim gets the time to reach cover first, then 3 s. Before, it was called off before the bot could use it.
- Tests: `Harnesses/SelfActions` and five extended ones. Not yet checked in a raid.

## Fixes from R_F's RC4 notes (2026-12-28)

Both versions:

- The friendly fire check starts at the shooter's body instead of the muzzle, so a squadmate standing at the end of a long barrel holds
  the shot. It's a bit narrower beside the barrel, so bots shoulder to shoulder can both fire (`Helpers/FireLane.cs`).
- Bots without a squad no longer pick a grenade escape point that is closer to the grenade.

5.0 only:

- A gun without a magazine counts as 30 rounds instead of 0. With 0 the game's patrol never reloaded it.
- The dummy shot at raid load gets a caliber name, or the shot handler throws once per raid.
- The shorter grenade bounce time is set in `Grenade.OnCollisionHandler`, which no longer calls the base method.
- Bots on the game's own AI leave door halves alone that are switched off (`SwitchedOffDoorPatch`).
- The aim offset isn't written when the game has just started a new aim, as on 4.1.
- Tests: `Unit/BulletFlyBy` (fire lane), `Unit/BallisticPrewarm`, `Harnesses/SceneLighting`. Not yet checked in a raid.

## From the GitHub issues, both versions (2026-12-28)

- #85: modded bots with more than one brain (Black Division and RUAF on 4.1) kept the game's own PMC layer, so they had SAIN but fought like the
  game. BigBrain skipped the whole request when one of the brains was already covered. SAIN now asks for each brain on its own.
- #79: the Gear Stealth text said it backwards. Higher values make you harder to spot, and it has nothing to do with noise.

## The game's miss rule for bots SAIN doesn't run, both versions (2026-12-28)

- The game cancels some bots' hits on the player: headshots, and shots right after a sprint or a map transition. SAIN switched that off for every
  bot, also for ones it doesn't control. `RemoveSkillIssueController` now leaves the rule alone for those. SAIN bots' hits always count, as before.
- In the 5.0 data that's sniper scavs in practice (and tutorial scavs, civilians, and scavs or PMCs set to vanilla). Zryachiy, his guards and
  the BTR gunner don't have the headshot rule, so nothing changes for them.
- New option **Headshot Protection from Vanilla Bots**, on by default, with the other Vanilla options. 4.1 uses a prefix now instead of a transpiler.
- Test: `Unit/VanillaMissRule`. Not yet checked in a raid: it only acts on real players.

## Recoil on the two hardest presets, both versions (2026-12-28)

- I Like Pain and Death Wish had more recoil (0.55) than Default (0.5), and recoil is most of a firing bot's miss. Now 0.4 and 0.25.
- `Unit/LiveBotDefaults` checks that recoil, scatter, aim speed, sight, spotting and hearing never get easier from one preset to the next.

## Combat Tactics follow the preset, both versions (2026-12-28)

- Baby Bots plays with Easy tactics, Less Difficult with Normal, the rest with Hard. A custom preset goes by the preset it was made from.
- `TacticalLibrary.MatchPreset`, on while there is no saved choice. Picking a profile on the Combat tactics page turns it off, and an earlier
  saved choice stays. Switch on the page: "Match the SAIN preset". `TacticalPresetService.TacticsFor`.
- Tests: `Unit/TacticalProfiles`, `Unit/ActivePreset`.

## Headsets on helmets, both versions (2026-12-28)

- `GearInfo.HasEarPiece` only looked at the headset slot. Headsets that clip onto a helmet (Ops-Core RAC, Team Wendy ComTac) leave that slot empty, so
  those bots heard footsteps and shared enemy positions like a bot without a headset. It now also looks for `Headphones` items on the helmet.
- None of 138 bots in the test raids wore one, so with the default server you'd rarely notice. Mods that gear up bots can put them on.
- Both versions need a look in game: a bot with a clipped headset should have `HasEarPiece` true.

## Gun check right after spawning, both versions (2026-12-28)

- Bots check their magazine and chamber now and then while they have no enemy. The timers started at zero, so every bot did it the moment it spawned
  and couldn't fire until the animation was over. The first check now comes 30 to 180 seconds after spawning.
- Shared code: proven in raids on 5.0, 4.1 needs a quick look in game.

## Trigger presses the game ignores, both versions (2026-12-28)

- The game ignores a trigger press while a bot gets up, leaves a sprint, climbs or checks its gun. SAIN counted it as a shot and waited for its next
  burst, so a bot could aim at you for over a second without firing. Such a press no longer counts and the bot tries again after 0.1 s.
- `RateOfFirePatch`. Shared code: the 5.0 raids with it still have to run, 4.1 needs a quick look in game.

## Updates page shows every release since the last full one (2026-12-28)

- 5.0 only: the page hid RC1 to RC3 and 4.5.1 because they're marked SPT 4.1. It now also lists everything back to the last full release, with its own
  SPT tag. "Update available" still only looks at releases for the running version. The cache file has a new name, the old one only held 5.0 releases.
- Both versions: notes were cut off after 12 blocks (RC4 stopped at "Faction hostility"). They show in full now, with tables and numbered steps.
- Test: `Unit/ReleaseNotes`. Doesn't touch the game, so no raid needed on either version. 4.1 only needs its build.

## PMCs move at long range, both versions (2026-12-28, our own change)

- Past 50 m a PMC stopped dead for as long as it could see its enemy. It now takes a few steps to the side between bursts, unless it's prone or behind something.
- It mostly doesn't fire during a step, and it doesn't swing left and right.
- Two settings under Move: on or off, and the time between steps (4 s on Baby Bots down to 1.3 s on Death Wish).
- Shared code that moves the bot: 5.0 is being tested in raids, 4.1 needs its own test.

## Settings and penalties that did nothing or hit the wrong bots, both versions (2026-12-29)

All of these are in 4.5.1 too. Shared code: 5.0 is being tested in raids, 4.1 needs its own test.

- **Panic aim penalty.** It went to bots that had rolled "aim while walking" at spawn, all raid long, and never to a bot that really panics. It now
  follows the game's own panic state. (`AimTimePatch.Prefix`, test `Unit/AimTime`)
- **Flashlight and laser dazzle.** It was the same at every distance, up to 80 m (100 m for lasers). Now it's full strength up to half of `MaxDazzleRange`,
  fades out at the end of it, and is 1.5x as strong on a bot with night vision. A low setting never helps the bot. (`CombatModifiers.DazzleStrength`,
  test `Unit/ModifierMaths`)
- **Light on, sight range.** A bot with its light on should see at least `VISIBLE_DISNACE_WITH_LIGHT` in the dark. The code only ran in the moment the light
  had to go off. (`VisionPatches`)
- **Limit AI vs AI vision.** Nothing used the setting. Bots far from every player now see other bots only up to `MaxVisionRanges`, unless they're already
  fighting them. (`EnemyVisionDistanceClass`)
- **Bots aim worse while you look away.** The spread half of it was lost in an old rewrite. It's back: once per aim, only for players, and only in the
  first seconds. Turning "not looking" off turns it off too. (`SAINNotLooking`, `AimClass.AimError`)
- **Personality chance.** Gear past the end of the scale pushed the chance over the preset's maximum, up to 100% for GigaChad and Chad. It stops at the maximum now.
  A boss set to Normal is Normal instead of rolling. (`PersonalityDictionary`, test `Unit/PersonalityRoll`)
- **Talk settings.** Taunts, begging and fake deaths used built-in numbers for everybody but PMCs and player scavs. Every bot takes them from the preset now. (`BotComponent`)
- **Footsteps of other bots** follow the listener's hearing settings and the AI vs AI hearing limit, like your own steps. (`HearingAnalysis`)
- **Stuck bots** respect the jump and vault switches. (`BotPathData`)
- `BOT_RECOIL_ADD` below zero can't add recoil any more, a grenade judgment chance of 0 means never, a sway loop of 0 doesn't divide by zero, and the text of
  "Low Elevation Vision Modifier" says what it does.

PMC first contact is back to what RC4 has (0.2 s, 40% rate). The faster values from 28 December never left this branch. The final values come from comparing with 4.5.1 on SPT 4.1.

## Default feels less deadly, bots talk again, both versions (2026-12-29)
Our choice, agreed for RC5. Default should be smarter than the game's bots, not quicker.
- **First shots miss.** The game sends a bot's first shots at an enemy wide (about 1 up close, 2 at 50 m, 3 at 100 m), SAIN's aim offset left that out. `AimOffsetPatch` adds the game's own offset again.
  The game counts trigger pulls, so on full auto whole bursts went wide. Only the first round of a burst does now (`FirstShotMiss`).
  Soldiers, most bosses and boss guards: spread and recoil 0.4 on Default (`NeedsSteadierAim`), they lost far more fights than the game's own.
  Per bot type: Aiming > "First Shots Miss". On for Default and easier, off for I Like Pain, Death Wish and the PMCs of Harder PMCs.
- **Newer bot list.** `bot_presets` in globals.json goes on top of the bot files in the game. The server mod reads it now (`BotPresetValues`): spread, smallest aim error, wait on first contact, aim while moving.
  Not for PMCs, who keep the better aim of the bot files.
- **Default's reaction.** No extra aim speed (`ACCURACY_SPEED_COEF` 0.8 to 1, aiming down sights 0.7 to 1), never under 0.3 s to aim (`MinAimTime`), PMC wait on first contact 0.2 to 0.75 s like the game,
  no faster close range reactions for PMCs, scavs spot at 0.7 of the speed. Less Difficult aims at 1.2. I Like Pain and Death Wish keep the old quick start.
- **Bots shout when they spot you**, alone or in a squad, and again when they find you after losing you for 8 s (half the chance). Scavs 70%, everybody else 45%, PMCs and player scavs 5%, cultists never.
  Three sliders under Talk. The game's own bots call out on every contact, SAIN mutes that.
- **Scavs have a 30% tighter spread, settle their aim and get half the recoil** (Scatter Multiplier 1 -> 0.7, MAX_AIMING_UPGRADE_BY_TIME 0.85 -> 0.4, RecoilMultiplier 1 -> 0.5 for assault, assaultGroup, cursedAssault, crazyAssaultEvent; all presets). In raids they won 5% of the fights, the game's own 21%. With all three they win 35%, the game's own 35% (48 and 78 fights).
- **Sentries** (5.0 only) get the same spread and settling as Scavs, not the recoil. Worked out from their aim values, raid proof pending.
- **Strong bosses are never slower to kill than the game's.** Goons, Killa, Tagilla, Kolontay, cultists, Tagilla's helpers and arena event fighters: RecoilMultiplier 1 -> 0.3, PRECISION_SPEED_COEF 1 -> 1.5.
  Wedge's lab version and guards the same, the normal Wedge recoil 0.7 (5.0 only). Calculated from the files, raid proof pending.
- **Chatter and taunts.** Lone bots mumble at peace too (only squads did), the Goons as well. Talkative types taunt in a fight whatever their personality. PMCs go by personality as before.
- **"Push and Search as a Squad"**, per bot type under Mind. On for everybody, so nothing changes. Meant for making scav groups push less.

## Bots on the game's own AI hear gunshots again, both versions (2026-12-29, issue #88)

- Removed `TryPlayShootSoundPatch`. It stopped the game from announcing any shot, so bots SAIN doesn't run never heard one. SAIN's own bots are kept off the game's sounds by `HearingSensorPatch`, as before.
- Tagilla's melee rush gets the time of your last shot again, as in the game.
- Game code on both versions. 5.0 gets its proof from the looped raids, 4.1 only has its build and the code reading so far.

## Map names SAIN didn't know, both versions (2026-12-29)

- `laboratory_dark` and `laboratory_event` use the Labs settings, `factory_event` Factory's, `sandbox_start` Ground Zero's. A map that's still unknown gives one warning, not an error or two per bot.
- 5.0: a raid on dark Labs or the tutorial would prove it. 4.1 needs none: those maps come with SPT 5.0, and an unknown map played with default values there too.

## Turn speed limit, both versions (2026-12-29)

- `MaxTurnSpeed` of the look modes (120 to 360 degrees a second) was read and never applied, so bots started a big turn at about 1080 a second, and with a finished aim could face anything in one frame. `PredictiveLookSmoothing` caps the turn of each frame now.
- Shared code, no difference between 4.1 and 5.0. 5.0 gets the raid proof, 4.1 needs no test of its own.

## Fewer stray headshots, both versions (2026-12-29)

- Aim Target on every preset: chest 4 -> 3, stomach 2.5 -> 5, arms 1 -> 0.3 (each), Aim Point Spread 1 -> 0.5. Head and legs as before.
- In raids 9 to 11% of SAIN's hits were heads, the game's own bots 1 to 4%, and a player on RC4 asked about it. Bots don't aim at heads, it's strays: 11% of the hits from chest shots, 15% from left arm shots, 4% from stomach shots. Raid proof pending.

## Aim point at range and at a standing target, both versions (2026-12-29)

- `ContactAimPoint` no longer lifts the aim for bullet drop: the game's bot bullets have drag but no gravity. It put chest shots on the head at range, most with slow rounds (9x19 31 cm at 100 m).
- `TargetMotion`: a target that hasn't moved for 0.2 s has no speed. The game can keep reporting the last one, and bots led their shots over somebody standing still.
- Shared code. The 4.1 game's code shows the missing gravity. On 5.0 the next test raid has to show it. 4.1 needs no raid of its own.

## Presets further apart (2026-12-29, own gameplay change, both versions)

- I Like Pain and Death Wish: less recoil, faster and tighter settling, they aim at the chest (Default still aims low). Harder PMCs does the same for PMCs only. Less Difficult has more recoil and spread. Default's recoil is 0.35 instead of 0.5.
- Preset values only, in `PresetTunerExtensions.cs`. Not yet checked in a raid. One version in a raid is enough.
- Default: bosses, Goons, soldiers, cultists and rogues that were level with the game's own go a bit above (`LiftAboveGame`).
- PMCs take longer to their first shot on every preset from Default up and are steadier after it on Default (`LiftWeakTypes`, `ApplyHarderPMCs`, `ApplyQuickFirstShots`). Preset values only.
- Bosses, guards, Goons, soldiers, cultists, raiders and rogues take longer to their first shot on every preset (`SlowFirstShot`), also up close. I Like Pain and Death Wish have a shortest aim time again (0.2 and 0.12 s).

### Preset numbers tidied, wider sliders (30 Dec 2026)

- Every global multiplier on Default is 1. The old global recoil (0.35) and scatter (0.75) are now part of each bot type's own value, and the other presets scale from 1. Same difficulty as before.
- `RecoilMultiplier` defaults to 0.35 and `BOT_RECOIL_COEF` to 1, so Reset in the web panel matches Default.
- Wider sliders: fire rate and burst length up to 6, recoil down to 0, global recoil up to 6, a bot type's difficulty modifier up to 3, weapon proficiency up to 1, first contact delay up to 2 s, close range minimum up to 1.5 s, closest aim down to 0.001.
- Door settings: eight sliders had the step upside down (.1 for 10), so changing one rounded it to nonsense.
- `Unit/LiveBotDefaults` fails when a preset ships a value its slider can't show. The in-game editor clamps and rounds whatever it shows.
- The community presets in `presets/ported-5.0` are gone.

### Hurt bots look around in cover, both versions (30 Dec 2026)

- A hurt bot without anything to heal with waited in cover and stared at the last known spot for up to 40 s. It now looks around for 1 to 2 s every 5 to 9 s, once the enemy has been quiet for 8 s. It stays in cover, and a sound, a shot or the enemy itself still comes first.
- `SAINSteeringClass.HurtAndWaiting` and `RandomLookClass.TryGlance`. Shared code, one raid on 5.0 is enough. In raids: a hurt bot in cover turned 180 degrees while it waited (first version of the rule), and no hurt bot stared for 10 s or more in five raids with the final one.

### Debug zip for reports, both versions (30 Dec 2026)

- New: SAIN notes each fight (who saw, shot and hit whom, and when) and sends a small zip to the server after the raid. The web page has a new Debug report tab (`/sain/debug`) to download the last 5 or turn it off. Guide: `docs/Debug-zip.md`.
- Client: `FightLog.cs` holds the log and makes the zip, `FightRecorder.cs` reads the game. It hangs on moments SAIN handles anyway (`EnemyVisionClass`, `OnMakingShot`, `EnemyEvents`, `RecordTacticalDeath`), no new patches. Off means the recorder isn't there at all. If the server can't be reached the zip goes to `BepInEx/SAIN/Debug`.
- Server: `DebugZipStore.cs` takes `/sain/debug/zip` from known profiles, only SAIN's own three files, 2 MB at most, and keeps 5 zips and 5 MB in the mod's `DebugZips` folder. New setting `SaveDebugZips` in `ServerConfig.json`, on by default.
- The game reports a death before the hit that caused it, so `FightLog.Death` counts the killing hit itself. Shot number and damage tell it from the last hit, which the game hands over again when somebody bleeds out.
- No disk use in the raid. Frame counting reads the clock once a frame and allocates nothing. At most 4000 fights a raid.
- `Unit/FightLog` and `Unit/DebugZipStore` check the counting, that nothing private gets out, that the limits hold and that the server refuses anything else. Needs a raid on both versions, the calls touch game classes.
