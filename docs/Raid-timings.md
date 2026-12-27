# Raid timings

Select Debug and turn Quiet logging off in the active preset. SAIN writes a separate `BepInEx/SAIN/Performance/<raid>-<capture>.frames.csv` for each uninterrupted recording. Turning Debug off closes the current file at the next world update. Switching it back on starts a new one. There is no timer, per-frame string formatting or file output for these measurements while disabled. Existing opt-in CPU captures remain independent.

Use `frame` to join to ORBIT logs from the same client and raid. The debug log reports the mean and worst frame about every 30 seconds. The CSV contains each measured frame, including those below the hitch threshold.

- `realtimeMs` is Unity real time at first measurement. `frameUs` comes from the next frame's unscaled delta. A gap or the last frame has -1.
- `gc0` counts process-wide generation-zero collections since the first sample of that frame. It cannot attribute a collection to a particular mod.
- `botTicks` and `combatTicks` count calls, not distinct actors. Check their distribution before comparing two runs.
- `totalUs` is wall time in the measured sections on Unity's main thread. The remaining columns split it into exclusive microseconds, rounded separately. Do not add a child's time to the total again.
- World, Players, Sound, Controller and Bots cover the regular update path. Combat and Decisions isolate work nested inside bot updates. Vision, Look, Places, Directions and Raycasts measure individual coroutine steps, including synchronous waits for job completion.

These timings exclude work outside the instrumented paths, worker CPU and time between coroutine resumes. A scheduling stall can inflate a single measurement. Use repeated samples and a profiler to determine the cause of an outlier. Timing files use buffered I/O and may lose the last partial buffer if the game crashes.
