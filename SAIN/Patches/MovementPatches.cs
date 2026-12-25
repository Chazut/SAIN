using System.Reflection;
using Comfort.Common;
using EFT;
using HarmonyLib;
using SAIN.Components;
using SAIN.Plugin;
using UnityEngine;
#if SPT5
using SAIN.Patches.Shoot.Aim;
using SPTushonka.Reflection.Patching;
#else
using SPT.Reflection.Patching;
#endif

namespace SAIN.Patches.Movement;

/// <summary>
/// stops sideways sprinting
/// </summary>
public class SprintLookDirPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotMover), nameof(BotMover.Sprint));
    }

    [PatchPrefix]
    public static bool Patch(BotMover __instance, bool val)
    {
        BotOwner botOwner = __instance._owner;
#if SPT5
        if (!SAINEnableClass.GetSAIN(botOwner, out BotComponent bot))
#else
        if (!SAINEnableClass.GetSAIN(botOwner.ProfileId, out BotComponent bot))
#endif
        {
            return true;
        }

        if (__instance.Sprinting == val || bot.SAINLayersActive)
        {
            return false;
        }

        if (__instance.NoSprint)
        {
            __instance._player.EnableSprint(false);
            return false;
        }

        if (val && botOwner.Mover.HasPathAndNoComplete)
        {
            Vector3 destinationDirection = botOwner.Mover.RealDestPoint - botOwner.Position;
            destinationDirection.y = 0;
            destinationDirection.Normalize();
            Vector3 lookDirection = botOwner.LookDirection;
            lookDirection.y = 0;
            lookDirection.Normalize();
            if (Vector3.Angle(lookDirection, destinationDirection) > 20f)
            {
                val = false;
            }
        }

        __instance.Sprinting = val;
        if (val)
        {
            botOwner.SetTargetMoveSpeed(1f);
        }

        __instance._player.EnableSprint(val);
        return false;
    }
}

/// <summary>
/// Blocks pose changes when a player is sprinting for ai
/// </summary>
public class PlayerSetPosePatch : ModulePatch
{
#if !SPT5
    private static readonly AccessTools.FieldRef<MovementContext, Player> _playerField = AccessTools.FieldRefAccess<
        MovementContext,
        Player
    >("_player");

#endif
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(MovePlayerState), nameof(MovePlayerState.ChangePose));
    }

    [PatchPrefix]
    public static bool Patch(MovePlayerState __instance)
    {
#if SPT5
        // SPT 5.0: interop fields are properties, so read _player directly (FieldRefAccess finds no field).
        if (__instance.MovementContext?._player is Player player)
        {
            if (player.IsAI && __instance.MovementContext.IsSprintEnabled && SAINEnableClass.GetSAIN(player, out _))
#else
        if (_playerField(__instance.MovementContext) is Player player)
        {
            if (player.IsAI && __instance.MovementContext.IsSprintEnabled && SAINEnableClass.GetSAIN(player.ProfileId, out _))
#endif
            {
                __instance.MovementContext.SetPoseLevel(1f, true);
                return false;
            }

            return true;
        }
        else
        {
#if DEBUG
            Logger.LogError("nope");
#endif
        }

        return true;
    }
}

/// <summary>
/// Disables the check for is ai in movement context. could break things in the future
/// </summary>
public class MovementContextIsAIPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.PropertyGetter(typeof(MovementContext), nameof(MovementContext.IsAI));
    }

    [PatchPrefix]
#if SPT5
    public static bool Patch(MovementContext __instance, ref bool __result)
    {
        if (!SAINEnableClass.GetSAIN(__instance._player, out _))
#else
    public static bool Patch(Player ____player, ref bool __result)
    {
        if (____player == null || !SAINEnableClass.GetSAIN(____player.ProfileId, out _))
#endif
        {
            return true;
        }

        __result = false;
        return false;
    }
}

/// <summary>
/// Disables can be snapped for all players, its only used for door opening and ai
/// </summary>
#if SPT5
// SPT 5.0: CanBeSnappedPatch removed. Player.get_CanBeSnapped (return true) shares its native code with ~700 other
// constant getters on 1.3.5, so patching it would change all of them. Its one reader (MovementContext's door
// interaction: approached = !Snap || !CanBeSnapped) computes inline, so there is no other hook.
#else
public class CanBeSnappedPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.PropertyGetter(typeof(Player), nameof(Player.CanBeSnapped));
    }

    [PatchPrefix]
    public static bool Patch(Player __instance, ref bool __result)
    {
        if (__instance.IsAI && !SAINEnableClass.GetSAIN(__instance.ProfileId, out _))
        {
            return true;
        }

        __result = false;
        return false;
    }
}
#endif

public class GlobalShootSettingsPatch : ModulePatch
{
    // SPT 5.0: BotGlobalShootData.Update is inlined on 1.3.5 (never called natively). Its only 4.1 caller was
    // BotSettingsComponents.Create (CallerCount 1), which runs it on every new settings object; patch that.
    protected override MethodBase GetTargetMethod()
    {
#if SPT5
        return AccessTools.Method(typeof(BotSettingsComponents), nameof(BotSettingsComponents.Create));
#else
        return AccessTools.Method(typeof(BotGlobalShootData), nameof(BotGlobalShootData.Update));
#endif
    }

    [PatchPostfix]
#if SPT5
    public static void PatchPrefix(BotSettingsComponents __result)
    {
        if (__result?.Shoot == null)
        {
            return;
        }
        //__instance.CAN_STOP_SHOOT_CAUSE_ANIMATOR = true;
        __result.Shoot.MAX_DIST_COEF = 100f;
#else
    public static void PatchPrefix(BotGlobalShootData __instance)
    {
        __instance.MAX_DIST_COEF = 100f;
#endif
    }
}

public class StopShootCauseAnimatorPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(ShootData), nameof(ShootData.OnMoveStateChanged));
    }

    [PatchPrefix]
    public static bool PatchPostfix(ShootData __instance)
    {
#if SPT5
        if (!SAINEnableClass.GetSAIN(__instance._owner, out _))
#else
        if (!SAINEnableClass.GetSAIN(__instance._owner.ProfileId, out _))
#endif
        {
            return true;
        }

        __instance.CanShootByState = true;
        return false;
    }
}

public class PoseStaminaPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(Physical), nameof(Physical.ConsumePoseLevelChange));
    }

    [PatchPrefix]
    public static bool PatchPrefix(Physical __instance)
    {
#if SPT5
        return !SAINEnableClass.GetSAIN(__instance._player, out _);
#else
        return !__instance._player.IsAI || !SAINEnableClass.GetSAIN(__instance._player.ProfileId, out _);
#endif
    }
}

/// <summary>
/// Disable specific functions in Manual Update that might be causing erratic movement in sain bots.
/// </summary>
public class BotMoverManualUpdatePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotMover), nameof(BotMover.ManualUpdate));
    }

    [PatchPrefix]
#if SPT5
    public static bool PatchPrefix(BotMover __instance, out float? __state)
    {
        __state = null;
#else
    public static bool PatchPrefix(BotMover __instance)
    {
#endif
        if (!SAINEnableClass.IsBotInCombat(__instance._owner))
        {
#if SPT5
            // ChangePose is fully inlined into ManualUpdate on SPT 5. Restore the original
            // coefficient after the native tick so scaling never accumulates across frames.
            float coefficient = __instance._poseSpeedChangeFactor;
            __state = coefficient;
            __instance._poseSpeedChangeFactor = BotPoseTimingPatch.ScalePoseStep(coefficient);
#endif
            return true;
        }

        __instance.LocalAvoidance.DropOffset();
        __instance.PositionOnWayInner = __instance._owner.Position;

#if SPT5
        //__instance.method_16();
        //__instance.method_15();
        __instance.CheckPause(); // SPT 5.0: 4.1 method_14
        //__instance.LocalAvoidance.ManualUpdate();
#else
        __instance.method_14();
#endif
        return false;
#if SPT5
    }

    [PatchFinalizer]
    private static void RestorePoseStep(BotMover __instance, float? __state)
    {
        if (__state.HasValue)
        {
            __instance._poseSpeedChangeFactor = __state.Value;
        }
#endif
    }
}

/// <summary>
/// Disable specific functions in Manual Update that might be causing erratic movement in sain bots if they are in combat.
/// </summary>
public class BotMoverManualFixedUpdatePatch : ModulePatch
{
    // SPT 5.0: BotMover.ManualFixedUpdate is CallerCount(0) on 1.3.5, inlined into BotOwner.FixedUpdate/UpdateManual.
    // Its 4.1 body was MovePlayer() plus the navmesh snap-back (method_12), so patch MovePlayer (3 callers). The
    // snap-back's SetPosition calls are already handled by StopSetToNavMeshPatch.
    protected override MethodBase GetTargetMethod()
    {
#if SPT5
        return AccessTools.Method(typeof(BotMover), nameof(BotMover.MovePlayer));
#else
        return AccessTools.Method(typeof(BotMover), nameof(BotMover.ManualFixedUpdate));
#endif
    }

    [PatchPrefix]
    public static bool PatchPrefix(BotMover __instance)
    {
        return !SAINEnableClass.IsBotInCombat(__instance._owner);
    }
}

public class AimStaminaPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(Physical), nameof(Physical.Aim));
    }

    [PatchPrefix]
    public static bool PatchPrefix(Physical __instance)
    {
#if SPT5
        return !SAINEnableClass.GetSAIN(__instance._player, out _);
#else
        return !__instance._player.IsAI || !SAINEnableClass.GetSAIN(__instance._player.ProfileId, out _);
#endif
    }
}

public class CrawlPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotPathFinderCorePoints), nameof(BotPathFinderCorePoints.PreStartWay));
    }

    [PatchPrefix]
    public static bool PatchPrefix(BotPathFinderCorePoints __instance, ref bool __result)
    {
        if (!SAINEnableClass.IsBotInCombat(__instance._owner))
        {
            return true;
        }

        __result = false;
        return false;
    }
}

public class EncumberedPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(PhysicalBase), nameof(PhysicalBase.UpdateWeightLimits));
    }

    [PatchPrefix]
    public static bool PatchPrefix(PhysicalBase __instance)
    {
        IPlayer player = __instance._playerBridge.iPlayer;
        if (player == null)
        {
#if DEBUG
            Logger.LogWarning($"Player is Null, can't set weight limits for AI.");
#endif
            return true;
        }

        if (!player.IsAI)
        {
            return true;
        }

        if (SAINEnableClass.IsSAINDisabledForBot(player.AIData.BotOwner))
        {
            return true;
        }

        // Copy Pasted from original EFT code, there is a check to not enable weight limits for AI
        GlobalConfiguration.InertiaSettings inertia = Singleton<GlobalConfiguration>.Instance.Inertia;
        Vector3 b2 = new(
            inertia.InertiaLimitsStep * (float)__instance._playerBridge.Skills.Strength.SummaryLevel,
            inertia.InertiaLimitsStep * (float)__instance._playerBridge.Skills.Strength.SummaryLevel,
            0f
        );
        __instance.BaseInertiaLimits = inertia.InertiaLimits + b2;
        __instance.WalkOverweightLimits.Set(9000f, 10000f);
        __instance.BaseOverweightLimits.Set(9000f, 10000f);
        __instance.SprintOverweightLimits.Set(9000f, 10000f);
        __instance.WalkSpeedOverweightLimits.Set(9000f, 10000f);
        // End of CopyPaste

        return false;
    }
}
