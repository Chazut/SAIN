# SAIN bugs found during the SPT 5.0 port (for the 4.1 maintainers)

These bugs were found while porting SAIN to SPT 5.0. The causing code is the same in the 4.1 source (commit
`2d1d9257`), so 4.1 very likely has them too. Line numbers are for that commit. Nothing here has been changed in 4.1.

Measurements come from the 5.0 build: 12-minute raids on Customs and Reserve, with a decision counter added to
`BotDecisionManager.SetDecisions`. One raid per build, so treat the numbers as rough.

---

## 1. Retreat and SeekCover flip back and forth (bots spin on the spot)

**Severity:** high. This is the most common decision flip. A bot with an empty or reloading gun twitches between two
decisions and never settles. One dry scav flipped 235 times in a minute.

### What you see
A bot that is reloading or out of ammo turns and starts to run for cover. It stops, turns, runs, stops, and so on.
It often stays in the open and spins on the spot.

### Cause
Three pieces of code interact.

1. `EnemyDecisionClass.cs:60-62`: with no bullets or while reloading, the decision is `Retreat`.
   ```csharp
   if (weaponManager == null || !weaponManager.HaveBullets || weaponManager.Reload.Reloading)
   {
       result = ECombatDecision.Retreat;
   ```
2. `SAINDecisionClass.cs:59-61`: `RunningToCover` is always true for `Retreat`. So on the next tick
   `ContinueMoveToCover()` (`BotDecisionManager.cs:353`) returns true while the bot is moving.
3. `BotDecisionManager.cs:241-243` then relabels the decision as `SeekCover`:
   ```csharp
   if (ContinueMoveToCover())
   {
       SetDecisions(ECombatDecision.SeekCover, ESquadDecision.None, Bot.Decision.CurrentSelfDecision, enemy);
   ```

On the first tick where the bot is not moving (a path corner, a door, a short stop), `ContinueMoveToCover()` returns
false. `EnemyDecisions` runs again and returns `Retreat`. Next tick the bot moves, and it becomes `SeekCover` again.

The flip is costly because `CombatSoloLayer.cs:104` ends the action on any decision change:
```csharp
return _currentDecision != _lastDecision;
```
`Retreat` and `SeekCover` both run `SeekCoverAction`, but the action is stopped and restarted on every flip. Each
restart picks cover and a path again, so the bot turns and stops each time.

### Fix
Keep `Retreat` while the gun is still empty or reloading. Change the relabel in `BotDecisionManager.getDecision`:
```csharp
if (ContinueMoveToCover())
{
    ECombatDecision keep = CurrentCombatDecision == ECombatDecision.Retreat && GunDryOrReloading()
        ? ECombatDecision.Retreat
        : ECombatDecision.SeekCover;
    SetDecisions(keep, ESquadDecision.None, Bot.Decision.CurrentSelfDecision, enemy);
    return;
}
```
Add this helper. It is the same test `EnemyDecisionClass` uses for Retreat:
```csharp
private bool GunDryOrReloading()
{
    var weaponManager = BotOwner.WeaponManager;
    return weaponManager == null || !weaponManager.HaveBullets || weaponManager.Reload.Reloading;
}
```
Once the gun is loaded, the decision becomes `SeekCover` as before.

A different fix: make `CombatSoloLayer.IsCurrentActionEnding` compare actions, not decisions. Then a change between
two decisions that share an action would not restart it. That is a larger change. We did not test it.

---

## 2. AvoidGrenade turns on and off at the 18 m edge

**Severity:** medium. With the decision hold (item 4) on, this was the second most common flip: 137 flips in 37
bot-minutes on Customs.

### What you see
A bot moving towards the enemy who threw a grenade turns away, then turns back, again and again, until the grenade
goes off.

### Cause
`GrenadeReactionClass.UpdateDangerGrenade` (`GrenadeReactionClass.cs:138-150`) uses one 18 m ring
(`GRENADE_REACT_DISTANCE`) both to start and to stop avoiding:
```csharp
float closestSqrDist = GRENADE_REACT_DISTANCE * GRENADE_REACT_DISTANCE;
...
if (sqrDist < closestSqrDist)
```
The bot steps inside 18 m and gets `AvoidGrenade`. It moves away, steps outside 18 m, and the danger clears, so it
gets `MoveToEngage`. It walks back in and gets `AvoidGrenade` again. Each change also restarts the action (see bug 1).

### Fix
Add hysteresis. A grenade being avoided stays the danger out to a larger radius:
```csharp
private const float GRENADE_RELEASE_DISTANCE = 23f;

private void UpdateDangerGrenade()
{
    GrenadeTrackerClass closest = null;
    float closestSqrDist = float.MaxValue;
    ...
        float sqrDist = (tracker.DangerPoint - botPosition).sqrMagnitude;
        float range = tracker == DangerGrenade && Reaction != EGrenadeReaction.None
            ? GRENADE_RELEASE_DISTANCE
            : GRENADE_REACT_DISTANCE;
        if (sqrDist < range * range && sqrDist < closestSqrDist)
        {
            closestSqrDist = sqrDist;
            closest = tracker;
        }
    ...
}
```
New grenades still start at 18 m. Only the grenade already being avoided uses 23 m.

---

## 3. DoorSoundPatch throws when code opens a door

**Severity:** high on 5.0. Not tested on 4.1; the same failure is expected.

### Cause
`BotHearingPatches.cs:57-70`, `DoorSoundPatch.PatchPrefix`, reads `__instance.InteractingPlayer.ProfileId` with no
null check. When a door is opened by code rather than by a player, `InteractingPlayer` is null and the prefix throws a
`NullReferenceException`. Examples of code that opens doors: another mod, or a scripted door.

On SPT 5.0 (IL2CPP) the exception stops the native method, so the door does not open at all. On 4.1 a Harmony
prefix that throws also skips the original method (Harmony does not catch it without a finalizer). So any door opened
by code is expected to stay shut on 4.1 too. We did not test this on 4.1.

### Fix
```csharp
var player = __instance.InteractingPlayer;
if (interactionResult == null || player == null)
{
    return;
}
// then use player.ProfileId and player.Position
```

---

## 4. Optional: re-deciding every 0.1 s causes general churn

This is an improvement, not a bug fix.

`BotDecisionManager` decides again every 0.1 s, and the movement decisions (`SeekCover`, `Search`, `ShiftCover`,
`MoveToEngage`) change on small changes in input. Each change restarts the action (see bug 1). On Customs with no
fixes, 78% of decision changes were changed again within 1 s.

The 5.0 port keeps a movement decision for at least 1.5 s (a config value; 0 turns it off). The hold does not apply,
and the bot switches at once, when:
- the gun is empty or reloading;
- the enemy is visible and can be shot;
- the target is a new enemy;
- a grenade, heal, reload, squad order, dogfight or melee decision comes first.

While the hold is on, `EnemyDecisions` is not called. Its checks change state when the decision changes (search
counters, hold-ground and freeze timers).

```csharp
if (ShallHoldDecision(enemy))
{
    SetDecisions(CurrentCombatDecision, ESquadDecision.None, ESelfActionType.None, enemy);
    return;
}
// placed just before BaseClass.EnemyDecisions.GetDecision(...)
```

---

## Measured effect (SPT 5.0, one raid per row)

| Build | Solo decision changes per combat minute | Decisions changed again within 1 s |
|---|---|---|
| No fixes (as 4.1) | 35.3 (Customs) | 78% |
| Hold only (item 4) | 18.8 (Customs) | not measured |
| Hold + fixes 1 and 2 | 9.4 and 7.9 (Customs), 12.5 (Reserve) | 28–36% |

The remaining changes are mostly real ones: an enemy is seen or lost, a reload finishes, a squad order arrives.
