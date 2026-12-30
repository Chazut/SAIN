using System.Reflection;
using EFT;
using HarmonyLib;
using SAIN.Components;
using SAIN.Extensions;
using SAIN.Models.Enums;
using SAIN.SAINComponent.Classes.EnemyClasses;
using UnityEngine;
#if SPT5
using EFT.InventoryLogic;
using SPTushonka.Reflection.Patching;
#else
using SPT.Reflection.Patching;
#endif

namespace SAIN.Patches.Generic.Fixes;

internal class RunToEnemyUpdatePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotMeleeWeaponData), nameof(BotMeleeWeaponData.RunToEnemyUpdate));
    }

    [PatchPrefix]
    public static bool Patch(BotMeleeWeaponData __instance)
    {
        // Bots without SAIN, such as zombies, only swing through the game's own melee
#if SPT5
        if (!SAINEnableClass.GetSAIN(__instance._owner, out BotComponent bot))
#else
        if (!SAINEnableClass.GetSAIN(__instance._owner.ProfileId, out BotComponent bot))
#endif
        {
            return true;
        }

        if (bot.SAINLayersActive)
        {
            Enemy enemy = bot.GoalEnemy;
            if (enemy == null)
            {
                return false;
            }

            __instance.ShallEndRun = false;
            if (!__instance._owner.WeaponManager.IsMelee)
            {
                if (!__instance._owner.WeaponManager.Selector.CanChangeToMeleeWeapons)
                {
                    __instance.ShallEndRun = true;
                    return false;
                }

                __instance._owner.WeaponManager.Selector.ChangeToMelee();
            }

            if (__instance._owner.BotLay.IsLay)
            {
                __instance._owner.BotLay.GetUp(false);
            }

            bot.Mover.SetTargetPose(1f);
            EnemyInfo goalEnemy = enemy.EnemyInfo;
            bool flag;
            if (flag = (goalEnemy.Distance < __instance.DIST_TO_HIT))
            {
                bot.Steering.LookToPoint(goalEnemy.GetBodyPartPosition());
                if (goalEnemy.Person.AIData.Player.MovementContext.IsInPronePose)
                {
                    bot.Mover.SetTargetPose(0f);
                }
            }
            else
            {
                bot.Steering.LookToMovingDirection(true);
            }

            if (__instance.Running && goalEnemy.Distance > __instance.DIST_TO_STOP_SPRINT)
            {
                bot.Mover.ActivePath?.RequestStartSprint(ESprintUrgency.High, "melee");
            }

            if (__instance._nextTryHitTime < Time.time)
            {
                __instance.ResetHitTime((flag && __instance.TryHit(goalEnemy)) ? 10f : __instance.TRY_HIT_PERIOD_FALSE);
            }

            if (bot.Mover.Running)
            {
                if (__instance._runPathCheck < Time.time)
                {
                    float num;
                    if (__instance._useZigZag)
                    {
                        num = (
                            (goalEnemy.Distance > __instance.FAR_DIST)
                                ? __instance.farRecalc
                                : ((goalEnemy.Distance > __instance.MID_DIST) ? __instance.midRecalcZZ : __instance.closeRecalcZZ)
                        );
                    }
                    else
                    {
                        num =
                            (goalEnemy.Distance > __instance.FAR_DIST)
                                ? __instance.farRecalc
                                : ((goalEnemy.Distance > __instance.MID_DIST) ? __instance.midRecalc : __instance.closeRecalc);
                    }

                    __instance._runPathCheck = Time.time + num;
#if SPT5
                    if (!__instance.CanRunToEnemyToHit(goalEnemy, out var way))
#else
                    if (!__instance.CanRunToEnemyToHit(goalEnemy, out Vector3[] way))
#endif
                    {
                        __instance.ShallEndRun = true;
                        return false;
                    }

                    if (goalEnemy.Distance < __instance._owner.Settings.FileSettings.Shoot.MELEE_STOP_MOVE_DISTANCE)
                    {
                        bot.Mover.ActivePath.Cancel(0.1f);
                    }
                    else
                    {
                        bot.Mover.RunToPoint(goalEnemy.CurrPosition, true, -1, ESprintUrgency.High, true);
                    }
                }
            }
            else
            {
#if SPT5
                if (!__instance.CanRunToEnemyToHit(goalEnemy, out var way2))
#else
                if (!__instance.CanRunToEnemyToHit(goalEnemy, out Vector3[] way2))
#endif
                {
                    __instance.ShallEndRun = true;
                    return false;
                }

                if (goalEnemy.Distance < __instance._owner.Settings.FileSettings.Shoot.MELEE_STOP_MOVE_DISTANCE)
                {
                    bot.Mover.ActivePath?.Cancel(0.1f);
                }
                else
                {
                    bot.Mover.RunToPoint(goalEnemy.CurrPosition, true, -1, ESprintUrgency.High, true);
                }
            }

            return false;
        }

        return false;
    }
}

internal class EnableVaultPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(Player), nameof(Player.InitVaultingComponent));
    }

    [PatchPrefix]
    public static void Patch(Player __instance, ref bool aiControlled)
    {
        if (__instance.UsedSimplifiedSkeleton)
        {
            return;
        }

        aiControlled = false;
    }
}

internal class FightShallReloadFixPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotReload), nameof(BotReload.FightShallReload));
    }

    [PatchPrefix]
    public static bool Patch(BotReload __instance, ref bool __result)
    {
        if (SAINEnableClass.IsBotInCombat(__instance._owner))
        {
            __result = true;
            return false;
        }

        return true;
    }
}

#if SPT5
// SPT 5.0: vanilla BotReload.MaxBulletCount reads ShootController.Item.GetCurrentMagazine().MaxCount with no null check,
// so it throws a native NRE while the magazine is out (mid-reload, dropped). It has 8 native callers (vanilla layers,
// targeting, FightShallReload), and the NRE unwound through SAIN's world tick. With no magazine, answer a normal
// magazine size: vanilla patrol only reloads when BulletCount / MaxBulletCount is below 0.6, and with 0 it never is.
internal class MaxBulletCountNoMagazinePatch : ModulePatch
{
    private const int USUAL_MAGAZINE_SIZE = 30;

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.PropertyGetter(typeof(BotReload), nameof(BotReload.MaxBulletCount));
    }

    [PatchPrefix]
    public static bool Patch(BotReload __instance, ref int __result)
    {
        var item = __instance.ShootController?.Item;
        if (item != null && item.ReloadMode != Weapon.EReloadMode.OnlyBarrel && item.GetCurrentMagazine() == null)
        {
            __result = USUAL_MAGAZINE_SIZE;
            return false;
        }
        return true;
    }
}

// SPT 5.0: vanilla BotMagazineChecker (run from patrol about every 30 s) starts a check-ammo operation. On a SAIN bot in
// SAIN's patrol stance that check can never complete (see SAINMoverClass.ReadyForWeaponCheck). Hold the check until the
// bot has left patrol stance and the animator has settled; the checker's timer isn't advanced, so it runs once ready.
internal class MagazineCheckPatrolStancePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotMagazineChecker), nameof(BotMagazineChecker.ManualUpdate));
    }

    [PatchPrefix]
    public static bool Patch(BotMagazineChecker __instance)
    {
        BotOwner owner = __instance._owner;
        if (owner == null || __instance._nextPosibleCheckMagazine >= Time.time || !owner.Settings.FileSettings.Patrol.CAN_CHECK_MAGAZINE)
        {
            return true;
        }
        if (!SAINEnableClass.GetSAIN(owner.GetPlayer, out BotComponent bot) || bot?.Mover == null)
        {
            return true;
        }
        return bot.Mover.ReadyForWeaponCheck();
    }
}

#endif
//Todo: Still necessary?
internal class FixItemTakerPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotItemTaker), nameof(BotItemTaker.OnThrowItem));
    }

    [PatchPrefix]
    public static bool PatchPrefix(BotItemTaker __instance)
    {
        return __instance._owner.IsBotNotNullOrDead();
    }
}

//Todo: Still necessary?
internal class FixItemTakerPatch2 : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotItemTaker), nameof(BotItemTaker.RefreshClosestItems));
    }

    [PatchPrefix]
    public static bool PatchPrefix(BotItemTaker __instance)
    {
        return __instance._owner.IsBotNotNullOrDead();
    }
}

internal class RotateClampPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(Player), nameof(Player.Rotate));
    }

    [PatchPrefix]
    public static void PatchPrefix(Player __instance, ref bool ignoreClamp)
    {
        if (__instance?.IsAI == true && __instance.IsSprintEnabled && SAINEnableClass.IsBotInCombat(__instance))
        {
            ignoreClamp = true;
        }
    }
}

internal class BotGroupAddEnemyPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
#if SPT5
        // SPT 5.0: group enemies moved to BotsGroup.BotGroupHostility; 4.1 BotsGroup.AddEnemy(person, cause) maps to
        // AddEnemyAction(player, info). Unproven that it is the same choke point: 1.3.5 reworked hostility.
        return AccessTools.Method(typeof(BotGroupHostility), nameof(BotGroupHostility.AddEnemyAction));
#else
        return AccessTools.Method(typeof(BotsGroup), nameof(BotsGroup.AddEnemy));
#endif
    }

    [PatchPrefix]
#if SPT5
    public static bool PatchPrefix(IPlayer player)
    {
        if (player == null || player.IsAI && player.AIData?.BotOwner?.GetPlayer == null)
#else
    public static bool PatchPrefix(IPlayer person)
    {
        if (person == null || person.IsAI && person.AIData?.BotOwner?.GetPlayer == null)
#endif
        {
            return false;
        }

        return true;
    }
}

internal class BotMemoryAddEnemyPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
#if SPT5
        // SPT 5.0: 4.1 AddEnemy is now AddEnemyInfo(enemy, groupInfo, onActivation).
        return AccessTools.Method(typeof(BotMemory), nameof(BotMemory.AddEnemyInfo));
#else
        return AccessTools.Method(typeof(BotMemory), nameof(BotMemory.AddEnemy));
#endif
    }

    [PatchPrefix]
    public static bool PatchPrefix(IPlayer enemy)
    {
        if (enemy == null || enemy.IsAI && enemy.AIData?.BotOwner?.GetPlayer == null)
        {
            return false;
        }

        return true;
    }
}

public class StopSetToNavMeshPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotMover), nameof(BotMover.SetPosition));
    }

    [PatchPrefix]
    public static bool PatchPrefix(BotMover __instance)
    {
        if (SAINEnableClass.IsBotInCombat(__instance._owner))
        {
            __instance.PositionOnWayInner = __instance._owner.Position;
            __instance._owner.Mover.LocalAvoidance.DropOffset();
            return false;
        }

        return true;
    }
}

public class StopSetToNavMeshPatch2 : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotMoverImpostor), nameof(BotMoverImpostor.OnMotionApplied));
    }

    [PatchPrefix]
    public static bool PatchPrefix(BotMoverImpostor __instance)
    {
        if (SAINEnableClass.IsBotInCombat(__instance._owner))
        {
            return false;
        }

        return true;
    }
}
#if SPT5

// SPT 5.0 [game, proven 2026-12-06, RaidTest snap probe on Factory]: on 1.3.5, BotMover.SetPlayerToNavMesh also teleports
// the bot (BotMover.Teleport -> Player.Teleport) when the link result is extraConnect. On 4.1 only superFail teleported.
// A SAIN combat bot that steps slightly off the navmesh (stairs) was pulled back about 2 m every few seconds, so it ran
// up the same stairs forever and never fought (95 teleports in 8 minutes on Factory). For SAIN combat bots the teleport
// inside SetPlayerToNavMesh is held back, and only done if the result is superFail, as on 4.1.
public class NavMeshLinkScopePatch : ModulePatch
{
    internal static System.IntPtr Scope;
    internal static Vector3? Pending;

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotMover), nameof(BotMover.SetPlayerToNavMesh));
    }

    [PatchPrefix]
    public static void PatchPrefix(BotMover __instance)
    {
        Pending = null;
        Scope = SAINEnableClass.IsBotInCombat(__instance._owner) ? __instance.Pointer : System.IntPtr.Zero;
    }

    [PatchPostfix]
    public static void PatchPostfix(BotMover __instance, EBotLinkResult __result)
    {
        if (Scope == System.IntPtr.Zero || Scope != __instance.Pointer)
        {
            return;
        }
        Scope = System.IntPtr.Zero;
        Vector3? target = Pending;
        Pending = null;
        if (__result == EBotLinkResult.superFail && target.HasValue)
        {
            __instance.Teleport(target.Value, true);
        }
    }
}

public class NavMeshLinkTeleportPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotMover), nameof(BotMover.Teleport));
    }

    [PatchPrefix]
    public static bool PatchPrefix(BotMover __instance, Vector3 rPosition, ref bool __result)
    {
        if (NavMeshLinkScopePatch.Scope == System.IntPtr.Zero || NavMeshLinkScopePatch.Scope != __instance.Pointer)
        {
            return true;
        }
        NavMeshLinkScopePatch.Pending = rPosition;
        __instance.PositionOnWayInner = __instance._owner.Position;
        __result = true;
        return false;
    }
}

// SPT 5.0 [game, proven 2026-12-03]: a bot despawned mid-raid (BotLeaveData.RemoveFromMap -> BaseLocalGame.BotDespawn,
// used by bot extraction) has its Player destroyed, but the game keeps it in LocalGame._bots and BaseLocalGame._players.
// At raid end BaseLocalGame.CleanUp walks those dictionaries and throws NullReferenceException (Component.get_gameObject)
// once per despawned bot. Drop a Player destroyed while the raid is still running from both dictionaries.
internal class DespawnedPlayerCleanupPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(Player), nameof(Player.OnDestroy));
    }

    [PatchPrefix]
    public static void Patch(Player __instance)
    {
        try
        {
            LocalGame game = Comfort.Common.Singleton<AbstractGame>.Instance?.TryCast<LocalGame>();
            if (game == null || game.Status is GameStatus.Stopping or GameStatus.Stopped)
            {
                return;
            }
            Remove(game._bots, __instance);
            Remove(game._players, __instance);
        }
        catch (System.Exception ex)
        {
            Logger.LogWarning($"DespawnedPlayerCleanupPatch: {ex.Message}");
        }
    }

    private static void Remove(Il2CppSystem.Collections.Generic.Dictionary<string, Player> players, Player player)
    {
        if (players == null)
        {
            return;
        }
        string key = null;
        foreach (var kv in players)
        {
            if (kv.Value != null && kv.Value.Pointer == player.Pointer)
            {
                key = kv.Key;
                break;
            }
        }
        if (key != null)
        {
            players.Remove(key);
        }
    }
}

// SPT 5.0 [game, proven 2026-12-06, RaidTest magazine probe on Factory]: on 1.3.5, BotReload.CanReload switches the bot
// to another gun from inside the call when it finds nothing to load during a fight (on 4.1 the switch came after, in
// TryReload). SAIN's TryReload asks every few seconds, so a bot with rounds still in its gun was switched away, then the
// game's peace check switched it back: MP7 (7 rounds) and pistol, or AK (7 rounds) and a 2-round second gun, every 2-5 s
// for minutes, mostly without firing. While a bot's CanReload runs and its gun in hand still has rounds, its
// BotWeaponSelector.TryChangeToSlot goes through only to a gun with more rounds loaded. A switch back to the main gun is
// refused while the main gun, counting its reachable spare rounds, holds fewer rounds than the gun in hand, so the game
// can't undo that switch. COMET has the same hold; with both installed they agree and overlap harmlessly.
public abstract class ReloadCheckScopePatch : ModulePatch
{
    internal static System.IntPtr Owner;

    protected abstract System.Type ReloadType { get; }

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(
            ReloadType,
            nameof(BotReload.CanReload),
            new[] { typeof(bool), typeof(Magazine).MakeByRefType(), typeof(Il2CppSystem.Collections.Generic.List<Ammo>).MakeByRefType() }
        );
    }

    // SPTushonka only reads patch methods declared on the patch class itself, so each subclass declares its own pair.
    internal static void Enter(BotReload instance, out System.IntPtr state)
    {
        state = Owner;
        try
        {
            var owner = instance._owner;
            var weapon = owner?.WeaponManager?.CurrentWeapon;
            if (owner != null && weapon != null && ReloadCheckSwitchHoldPatch.Loaded(weapon) > 0)
            {
                Owner = owner.Pointer;
            }
        }
        catch
        {
            // Without the scope the game's own switch runs, as before.
        }
    }

    internal static void Leave(System.IntPtr state)
    {
        Owner = state;
    }
}

public class ReloadCheckScopeMagazinePatch : ReloadCheckScopePatch
{
    protected override System.Type ReloadType => typeof(BotReloadMagazine);

    [PatchPrefix]
    public static void PatchPrefix(BotReload __instance, out System.IntPtr __state) => Enter(__instance, out __state);

    [PatchPostfix]
    public static void PatchPostfix(System.IntPtr __state) => Leave(__state);
}

public class ReloadCheckScopeOnlyBarrelPatch : ReloadCheckScopePatch
{
    protected override System.Type ReloadType => typeof(BotReloadOnlyBarrel);

    [PatchPrefix]
    public static void PatchPrefix(BotReload __instance, out System.IntPtr __state) => Enter(__instance, out __state);

    [PatchPostfix]
    public static void PatchPostfix(System.IntPtr __state) => Leave(__state);
}

public class ReloadCheckScopeRevolverPatch : ReloadCheckScopePatch
{
    protected override System.Type ReloadType => typeof(BotReloadRevolver);

    [PatchPrefix]
    public static void PatchPrefix(BotReload __instance, out System.IntPtr __state) => Enter(__instance, out __state);

    [PatchPostfix]
    public static void PatchPostfix(System.IntPtr __state) => Leave(__state);
}

public class ReloadCheckSwitchHoldPatch : ModulePatch
{
    private static readonly Il2CppSystem.Collections.Generic.List<Magazine> _mags = new();
    private static readonly Il2CppSystem.Collections.Generic.List<Ammo> _ammo = new();

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotWeaponSelector), nameof(BotWeaponSelector.TryChangeToSlot));
    }

    [PatchPrefix]
    public static bool PatchPrefix(BotWeaponSelector __instance, EquipmentSlot slot, ref bool __result)
    {
        try
        {
            var owner = __instance._owner;
            var inHand = owner?.WeaponManager?.CurrentWeapon;
            var target = owner?.GetPlayer?.Inventory?.Equipment?.GetSlot(slot)?.ContainedItem?.TryCast<Weapon>();
            if (owner == null || inHand == null || target == null || target.Pointer == inHand.Pointer)
            {
                return true;
            }
            // Only SAIN's bots: bots SAIN leaves on the vanilla brain keep the game's own weapon switching.
            if (!SAINEnableClass.GetSAIN(owner, out _))
            {
                return true;
            }
            int handRounds = Loaded(inHand);
            if (ReloadCheckScopePatch.Owner != System.IntPtr.Zero && owner.Pointer == ReloadCheckScopePatch.Owner)
            {
                // The game's no-ammo switch: only to a gun with more rounds loaded than the one in hand.
                if (Loaded(target) > handRounds)
                {
                    return true;
                }
                __result = false;
                return false;
            }
            // Any switch back to the main gun is refused while the main gun, with its reachable spare rounds, holds fewer
            // rounds than the gun in hand; otherwise the bot is sent back to a gun the check above would leave again.
            if (slot == __instance._mainWeapon && handRounds > 0
                && Loaded(target) + SpareRounds(owner.GetPlayer.InventoryController, target) < handRounds)
            {
                __result = false;
                return false;
            }
        }
        catch
        {
            // A lookup error never blocks the game's own switch.
        }
        return true;
    }

    internal static int Loaded(Weapon weapon)
    {
        return (weapon.GetCurrentMagazine()?.Count ?? 0) + weapon.ChamberAmmoCount;
    }

    // Rounds a bot could load into this gun: reachable spare magazines that fit it (not inside a gun), or for guns loaded
    // round by round, reachable loose rounds of its caliber.
    private static int SpareRounds(InventoryController controller, Weapon weapon)
    {
        int rounds = 0;
        if (weapon.ReloadMode == Weapon.EReloadMode.ExternalMagazine || weapon.ReloadMode == Weapon.EReloadMode.ExternalMagazineWithInternalReloadSupport)
        {
            var slot = weapon.GetMagazineSlot();
            if (slot == null)
            {
                return 0;
            }
            _mags.Clear();
            controller.GetReachableItemsOfTypeNonAlloc<Magazine>(_mags.Cast<Il2CppSystem.Collections.Generic.IList<Magazine>>(), null);
            for (int i = 0; i < _mags.Count; i++)
            {
                var m = _mags[i];
                if (m.Count <= 0 || m.Parent?.Container?.ParentItem?.TryCast<Weapon>() != null)
                {
                    continue;
                }
                try
                {
                    if (slot.CheckCompatibility(m))
                    {
                        rounds += m.Count;
                    }
                }
                catch
                {
                    // Some modded filters throw on a compatibility probe: no fit.
                }
            }
            _mags.Clear();
            return rounds;
        }
        _ammo.Clear();
        controller.GetReachableItemsOfTypeNonAlloc<Ammo>(_ammo.Cast<Il2CppSystem.Collections.Generic.IList<Ammo>>(), null);
        for (int i = 0; i < _ammo.Count; i++)
        {
            var a = _ammo[i];
            var holder = a.Parent?.Container?.ParentItem;
            if (string.Equals(a.Caliber, weapon.AmmoCaliber, System.StringComparison.OrdinalIgnoreCase) && holder?.TryCast<Magazine>() == null && holder?.TryCast<Weapon>() == null)
            {
                rounds += a.StackObjectsCount;
            }
        }
        _ammo.Clear();
        return rounds;
    }
}
#endif
