# SAIN performance: findings from the SPT 5.0 port (for chazut, 4.1)

This note covers what we measured while making SAIN cheaper on SPT 5.0, and what it means for 4.1. The bug fixes
(decision churn, grenade ring, door sound) are in `BUGS-FOR-4.1-SAIN.md`.

## Short version

- **The decision-churn fix is not an FPS fix.** Action `Start`/`Stop` calls cost under 0.01 ms per frame in total,
  even when one bot flips decisions 235 times a minute. The fix stops bots spinning on the spot; it doesn't buy frames.
- **The big 5.0 cost was 5.0-only.** The first 5.0 port ran every raycast batch one `Physics.Raycast` at a time on
  the main thread. Putting them back on Unity's job system, as 4.1 already does, saved 2 ms a frame. 4.1 has nothing
  to change here.
- **SAIN's remaining cost is spread thin.** No single method takes more than about 0.25 ms per frame with 40 bots.
  The list below shows where to look on 4.1, in order.

## How it was measured

- **Profiler.** A Harmony prefix and finalizer on each SAIN method that runs every tick. It records self time
  (children subtracted) and call counts per raid. Covered:
  - every `ManualUpdate`/`Update`;
  - BigBrain layer and action methods;
  - coroutine `MoveNext`s;
  - every SAIN Harmony handler.

  It is a dev-only plugin and changes no behaviour. The same idea works on 4.1: patch SAIN's own managed methods,
  then run `Stopwatch.GetTimestamp` in the prefix and finalizer.
- **Raids.** Interchange, 10–15 minutes, about 40 bots, ORBIT and COMET also installed. Frame times come from
  `Time.unscaledDeltaTime`.
- **Caution for 4.1.** Absolute numbers are higher on 5.0, because every game property read crosses the
  IL2CPP interop. The order of the list should be close on 4.1 (Mono), but profile there before acting.

## Results (5.0, after the raycast fix)

| Frame time | Before | After |
|---|---|---|
| SAIN main-thread time | 5.17 ms/frame | 3.18 ms/frame |
| Frame p50 | 15.4 ms | 13.5 ms |
| Frame p99 | 39.4 ms | 35.2 ms |

Top SAIN costs after the fix, all of them also in 4.1:

| Method | ms/frame | Per call | Calls/frame |
|---|---|---|---|
| `CoverFinderComponent.FindCoverLoop` (coroutine step) | 0.23–0.33 | 69–80 µs | 3–4 |
| `SAINEnemyController.ManualUpdate` (per bot, incl. `Enemy.TickEnemy`) | 0.24 self, 0.67 total | 22 µs | 11–15 |
| `SAINMoverClass.ManualUpdate` (`CheckTickPath` 20 µs, `PathSteeringTicked` 35 µs) | 0.23 | 22 µs | 11–15 |
| `DirectionDataJob` loop | 0.19 | 189 µs | 1 |
| `EnemyGainSightClass.CalcModifier` (from `VisionSpeedPatch`) | 0.14 | 16 µs | 9 |
| `BotLightController.ManualUpdate` | 0.09–0.11 | 9 µs | 11–15 |
| `LeanClass.ManualUpdate` | 0.08–0.09 | 7 µs | 11–15 |
| `Enemy.IsEnemyActive` | about 0.19 (partly profiler overhead) | 0.4 µs | 450 |

## Suggestions for 4.1 (not done on 5.0; each needs its own test)

1. **`EnemyGainSightClass.CalcModifier`.** It runs from `VisionSpeedPatch` on every
   `EnemyInfo.GetVisibilityChangeSpeedK` call and computes about 12 modifiers each time. Several change slowly:
   - weather, time of day, flare;
   - the enemy's gear and stealth;
   - pose.

   Caching those per enemy for a few hundred ms would cut most of the cost. **Trade-off:** a gear, flare or weather
   change reaches vision a few hundred ms later.
2. **`CoverFinderComponent.FindCoverLoop`.** At about 70 µs per step, it is the most expensive single routine.
   Check how many candidate colliders each step tests, and whether the step budget could be lower when the bot
   isn't in combat.
3. **`Enemy.IsEnemyActive` / `IsEnemyValid` / `CheckValid`.** These run 200–450 times a frame. On 4.1 each call is
   cheap, but caching the result once per tick per enemy would remove most calls. No behaviour change if the cache
   lives for one tick.
4. **`DirectionDataJob`.** Check that the 4.1 build actually runs it on a worker thread (Burst/IJobFor). On 5.0 it
   runs on the main thread, because plugin jobs can't be scheduled under IL2CPP.

The raycast batch change itself (`Types/Jobs/NativeRaycastBatch.cs` in the 5.0 port) is 5.0-only. 4.1 already calls
`RaycastCommand.ScheduleBatch` directly.
