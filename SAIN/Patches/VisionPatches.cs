using System;
using System.Reflection;
using EFT;
using HarmonyLib;
using SAIN.Components;
using SAIN.Components.PlayerComponentSpace;
using SAIN.Helpers;
using SAIN.Preset.Shared.Enums;
using SAIN.Preset.Shared.GlobalSettings;
using SAIN.Preset.Shared.GlobalSettings.Categories.General;
using SAIN.SAINComponent.Classes.EnemyClasses;
using UnityEngine;
#if SPT5
using Il2CppInterop.Runtime.InteropTypes;
using SPTushonka.Reflection.Patching;
#else
using SPT.Reflection.Patching;
#endif

namespace SAIN.Patches.Vision;

public class UpdateLightEnablePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotLight), nameof(BotLight.UpdateLightEnable));
    }

    [PatchPrefix]
    public static bool PatchPrefix(float curLightDist, ref float __result, BotLight __instance)
    {
#if SPT5
        if (!__instance._owner || !SAINEnableClass.GetSAIN(__instance._owner, out var flashedBot))
#else
        if (!__instance._owner || !SAINEnableClass.GetSAIN(__instance._owner.ProfileId, out var flashedBot))
#endif
        {
            return true;
        }

        __result = curLightDist;
        if (flashedBot.Flashed.IsFlashed)
        {
            return false;
        }

        __instance._curLightDist = curLightDist;

        float timeModifier = BotManagerComponent.Instance.TimeVision.TimeVisionDistanceModifier;
        var lookSettings = GlobalSettingsClass.Instance.Look.Light;
        float turnOnRatio = lookSettings.LightOnRatio;
        float turnOffRatio = lookSettings.LightOffRatio;

        bool isOn = __instance.IsEnable;
        bool wantOn = !isOn && timeModifier <= turnOnRatio && __instance._owner.Memory.IsPeace;
        bool wantOff = isOn && timeModifier >= turnOffRatio;
        __instance._canUseNow = timeModifier < turnOffRatio;

        if (wantOn)
        {
            try
            {
                __instance.TurnOn(true);
            }
            catch { }
        }

        if (wantOff)
        {
            try
            {
                __instance.TurnOff(true, true);
            }
            catch { }
#if DEBUG
            try
            {
                __instance.TurnOff(true, true);
            }
            catch (Exception e)
            {
                if (SAINPlugin.DebugMode)
                {
                    Logger.LogError(e);
                }
            }
#endif

            if (__instance.IsEnable)
            {
                var gameworld = GameWorldComponent.Instance;
                if (gameworld == null)
                {
#if DEBUG
                    Logger.LogError($"GameWorldComponent is null, cannot check if bot has flashlight on!");
#endif
                    return false;
                }

                PlayerComponent playerComponent = gameworld.PlayerTracker.GetPlayerComponent(__instance._owner.ProfileId);
                if (playerComponent == null)
                {
#if DEBUG
                    Logger.LogError($"Player Component is null, cannot check if bot has flashlight on!");
#endif
                    return false;
                }

                if (playerComponent.Flashlight.WhiteLight || (__instance._owner.NightVision.UsingNow && playerComponent.Flashlight.IRLight))
                {
                    float min = __instance._owner.Settings.FileSettings.Look.VISIBLE_DISNACE_WITH_LIGHT;
                    __result = Mathf.Clamp(curLightDist, min, float.MaxValue);
                }
            }
        }

        return false;
    }
}

public class UpdateLightEnablePatch2 : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotLight), nameof(BotLight.LeaveDarkPlace));
    }

    [PatchPrefix]
    public static bool PatchPrefix(BotLight __instance)
    {
#if SPT5
        if (!SAINEnableClass.GetSAIN(__instance._owner, out _))
#else
        if (!SAINEnableClass.GetSAIN(__instance._owner.ProfileId, out _))
#endif
        {
            return true;
        }

        if (!__instance.IsEnable)
        {
            return false;
        }

        float timeModifier = BotManagerComponent.Instance.TimeVision.TimeVisionDistanceModifier;
        float turnOffRatio = GlobalSettingsClass.Instance.Look.Light.LightOffRatio;
        bool wantOff = timeModifier >= turnOffRatio;
        if (wantOff)
        {
            __instance.TurnOff(true, true);
        }

        return false;
    }
}

public class ToggleNightVisionPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotNightVisionData), nameof(BotNightVisionData.CheckWhatIWant));
    }

    [PatchPrefix]
    public static bool PatchPrefix(BotNightVisionData __instance)
    {
#if SPT5
        if (!SAINEnableClass.GetSAIN(__instance._owner, out var flashedBot))
#else
        if (!SAINEnableClass.GetSAIN(__instance._owner.ProfileId, out var flashedBot))
#endif
        {
            return true;
        }

        if (flashedBot.Flashed.IsFlashed)
        {
            return false;
        }

        float timeModifier = BotManagerComponent.Instance.TimeVision.TimeVisionDistanceModifier;
        var lookSettings = GlobalSettingsClass.Instance.Look.Light;
        float turnOnRatio = lookSettings.NightVisionOnRatio;
        float turnOffRatio = lookSettings.NightVisionOffRatio;

        if (__instance._nightVisionAtPocket)
        {
            if (timeModifier < turnOnRatio)
            {
                __instance.MoveToHeadAndToggleOn();
                return false;
            }
        }
        else
        {
            if (timeModifier < turnOnRatio)
            {
                __instance.ToggleOnIfNeed();
            }

            if (timeModifier >= turnOffRatio)
            {
                __instance.MoveToHeadPocket();
            }
        }

        return false;
    }
}

/// <summary>
/// Disable the ai task registration of SAIN bots for vision updates.
/// </summary>
public class DisableLookUpdatePatch : ModulePatch
{
    // SPT 5.0: LookSensor.Activate is inlined into BotOwner.Activate on 1.3.5 (CallerCount 0), so a patch on it never
    // fires. Its 4.1 body: CalcVisibleDistance(), two fields, then RegisterRegularTask(LookSensor, this), which makes
    // vanilla vision tick for the bot. SAIN only kept CalcVisibleDistance; blocking the registration for SAIN bots
    // gives the same result (the inlined body still runs CalcVisibleDistance).
    protected override MethodBase GetTargetMethod()
    {
#if SPT5
        return AccessTools.Method(typeof(AITaskManager), nameof(AITaskManager.RegisterRegularTask));
#else
        return AccessTools.Method(typeof(LookSensor), nameof(LookSensor.Activate));
#endif
    }

    [PatchPrefix]
#if SPT5
    public static bool Patch(EAITaskGroupType group, IAITaskUpdatable task)
    {
        if (group != EAITaskGroupType.LookSensor)
#else
    public static bool Patch(LookSensor __instance)
    {
        if (SAINEnableClass.IsSAINDisabledForBot(__instance._botOwner))
#endif
        {
            return true;
        }
#if SPT5
        BotOwner bot = (task as Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase)?.TryCast<LookSensor>()?._botOwner;
        return bot == null || SAINEnableClass.IsBotExcluded(bot);
#else

        __instance.CalcVisibleDistance();
        return false;
#endif
    }
}

public class GlobalLookSettingsPatch : ModulePatch
{
    // SPT 5.0: BotGlobalLookData.Update is inlined on 1.3.5 (never called natively). Its only 4.1 caller was
    // BotSettingsComponents.Create (CallerCount 1), which runs it on every new settings object; patch that.
    protected override MethodBase GetTargetMethod()
    {
#if SPT5
        return AccessTools.Method(typeof(BotSettingsComponents), nameof(BotSettingsComponents.Create));
#else
        return AccessTools.Method(typeof(BotGlobalLookData), nameof(BotGlobalLookData.Update));
#endif
    }

    [PatchPostfix]
#if SPT5
    public static void Patch(BotSettingsComponents __result)
    {
        BotGlobalLookData look = __result?.Look;
        if (look == null)
        {
            return;
        }
        look.CHECK_HEAD_ANY_DIST = true;
        look.MIDDLE_DIST_CAN_SHOOT_HEAD = true;
        look.SHOOT_FROM_EYES = false;
#else
    public static void Patch(BotGlobalLookData __instance)
    {
        __instance.CHECK_HEAD_ANY_DIST = true;
        __instance.MIDDLE_DIST_CAN_SHOOT_HEAD = true;
        __instance.SHOOT_FROM_EYES = false;
#endif
    }
}

public class NoAIESPPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        // SPT 5.0: the IPlayer overload is inlined into IsEnemyLookingAtMe(EnemyInfo) on this IL2CPP build (no other native
        // callers), so patch the EnemyInfo overload, which is what the game calls.
        return typeof(BotOwner).GetMethod(
            nameof(BotOwner.IsEnemyLookingAtMe),
            BindingFlags.Instance | BindingFlags.Public,
            null,
#if SPT5
            [typeof(EnemyInfo)],
#else
            [typeof(IPlayer)],
#endif
            null
        );
    }

    [PatchPrefix]
    public static bool PatchPrefix(BotOwner __instance, ref bool __result)
    {
#if SPT5
        if (!SAINEnableClass.GetSAIN(__instance, out _))
#else
        if (!SAINEnableClass.GetSAIN(__instance.ProfileId, out _))
#endif
        {
            return true;
        }

        __result = false;
        return false;
    }
}

public class BotLightTurnOnPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotLight), nameof(BotLight.TurnOn));
    }

    [PatchPrefix]
    public static bool PatchPrefix(BotLight __instance)
    {
#if SPT5
        if (!SAINEnableClass.GetSAIN(__instance._owner, out _))
#else
        if (!SAINEnableClass.GetSAIN(__instance._owner.ProfileId, out _))
#endif
        {
            return true;
        }

        if (__instance._isInDarkPlace && !SAINPlugin.LoadedPreset.GlobalSettings.General.Flashlight.AllowLightOnForDarkBuildings)
        {
            __instance._isInDarkPlace = false;
        }

        if (__instance._isInDarkPlace || __instance._owner.Memory.GoalEnemy != null)
        {
            return true;
        }

        if (!ShallTurnLightOff(__instance._owner.Profile.Info.Settings.Role))
        {
            return true;
        }

        __instance._owner.BotLight.TurnOff(false, true);
        return false;
    }

    private static bool ShallTurnLightOff(WildSpawnType wildSpawnType)
    {
        FlashlightSettings settings = SAINPlugin.LoadedPreset.GlobalSettings.General.Flashlight;
        if (EnumValues.WildSpawn.IsScav(wildSpawnType))
        {
            return settings.TurnLightOffNoEnemySCAV;
        }

        if (wildSpawnType.IsPmcBot())
        {
            return settings.TurnLightOffNoEnemyPMC;
        }

        if (EnumValues.WildSpawn.IsGoons(wildSpawnType))
        {
            return settings.TurnLightOffNoEnemyGOONS;
        }

        if (wildSpawnType.IsBoss())
        {
            return settings.TurnLightOffNoEnemyBOSS;
        }

        if (wildSpawnType.IsFollower())
        {
            return settings.TurnLightOffNoEnemyFOLLOWER;
        }

        return settings.TurnLightOffNoEnemyRAIDERROGUE;
    }
}

public class FlashbangDurationPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotFlashGrenade), nameof(BotFlashGrenade.AddBlindEffect));
    }

    [PatchPrefix]
    public static bool PatchPrefix(BotFlashGrenade __instance, float time, Vector3 position)
    {
#if SPT5
        if (!SAINEnableClass.GetSAIN(__instance._owner, out var bot) || bot.Flashed == null)
#else
        if (!SAINEnableClass.GetSAIN(__instance._owner.ProfileId, out var bot) || bot.Flashed == null)
#endif
        {
            return true;
        }

        bot.Flashed.ApplyFlash(time, position);
        return false;
    }
}

public class VisionSpeedPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(EnemyInfo), nameof(EnemyInfo.GetVisibilityChangeSpeedK));
    }

    [PatchPostfix]
    public static void PatchPostfix(ref float __result, EnemyInfo __instance)
    {
#if SPT5
        if (SAINEnableClass.GetSAIN(__instance.Owner, out var sain))
#else
        if (SAINEnableClass.GetSAIN(__instance.Owner.ProfileId, out var sain))
#endif
        {
            Enemy enemy = sain.EnemyController.GetEnemy(__instance.ProfileId, false);
            enemy ??= sain.EnemyController.CheckAddEnemy(__instance.Person);
            if (enemy != null)
            {
                float sainMod = EnemyGainSightClass.GetGainSightModifier(enemy);
                __result /= sainMod;
                enemy.Vision.LastGainSightResult = __result;
            }
        }
    }
}

public class WeatherVisionPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(EnemyInfo), nameof(EnemyInfo.GetWeatherK));
    }

    [PatchPrefix]
    public static bool PatchPrefix(EnemyInfo __instance, ref float __result)
    {
        if (SAINEnableClass.IsSAINDisabledForBot(__instance.Owner))
        {
            return true;
        }

        __result = 1f;
        return false;
    }
}

public class IsPointInVisibleSectorCallerPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(EnemyPartVision), nameof(EnemyPartVision.CheckLineOfSight));
    }

    [PatchPrefix]
    public static bool PatchPrefix(EnemyPartVision __instance, BotOwner owner, EnemyPart part)
    {
#if SPT5
        if (SAINEnableClass.GetSAIN(owner, out var sain))
#else
        if (SAINEnableClass.GetSAIN(owner.ProfileId, out var sain))
#endif
        {
            Enemy enemy = sain.EnemyController.GetEnemy(part.EnemyPlayer.ProfileId, false);
            if (enemy != null)
            {
                if (enemy.Vision.Angles.CanBeSeen && enemy.Vision.EnemyParts.CanBeSeen)
                {
                    // Allow original method to run, which ends up checking LookSensor.IsPointInVisibleSector next
                    return true;
                }
                else
                {
                    // Exit method early, set BotToTargetHit and HasLineOfSight back to default
                    __instance.BotToTargetHit = default;
                    __instance.HasLineOfSight = false;
                    return false;
                }
            }
        }

        // Run original method if SAIN is not enabled
        return true;
    }
}

public class IsPointInVisibleSectorPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(LookSensor), nameof(LookSensor.IsPointInVisibleSector));
    }

    [PatchPrefix]
    public static bool PatchPrefix(LookSensor __instance, ref bool __result)
    {
        // We already executed this check in the patch above, just need to patch this method to complete early.
#if SPT5
        if (SAINEnableClass.GetSAIN(__instance._botOwner, out var _))
#else
        if (SAINEnableClass.GetSAIN(__instance._botOwner.ProfileId, out var _))
#endif
        {
            __result = true;
            return false;
        }

        // Run original method if SAIN is not enabled
        return true;
    }
}

public class VisionDistancePatch : ModulePatch
{
    // SPT 5.0: GetAdditionalSensorDistance is inlined into EnemyInfo.CheckLookEnemy on 1.3.5, so a postfix on it never
    // fires. CheckLookEnemy hands its result to EnemyPartVision.CalculatePartVisibility (CallerCount 2) as
    // addSensorDistance, once per body part; add SAIN's distance there. A flashed bot gets -1 (no sensing), which 4.1
    // also forced after SAIN's postfix, so leave negative values alone.
    protected override MethodBase GetTargetMethod()
    {
#if SPT5
        return AccessTools.Method(typeof(EnemyPartVision), nameof(EnemyPartVision.CalculatePartVisibility));
    }

    [PatchPrefix]
    public static void PatchPrefix(BotOwner owner, EnemyPart enemyPart, ref float addSensorDistance)
    {
        // Hot path: every bot x enemy x body part. No string reads; the bot by pointer, the enemy cached for the
        // consecutive body parts of one enemy within a frame.
        if (addSensorDistance < 0f || owner == null || enemyPart == null)
        {
            return;
        }
        IntPtr ownerPtr = owner.Pointer;
        int frame = SAINEnableClass.Frame;
        if (ownerPtr != _lastOwner || frame != _lastFrame)
        {
            _lastOwner = ownerPtr;
            _lastFrame = frame;
            _lastEnemyPlayer = IntPtr.Zero;
            _lastEnemy = null;
            SAINEnableClass.GetSAIN(owner, out _lastBot);
        }
        if (_lastBot == null)
        {
            return;
        }
        IPlayer enemyPlayer = enemyPart.EnemyPlayer;
        IntPtr enemyPtr = (enemyPlayer as IIl2CppObjectBase)?.Pointer ?? IntPtr.Zero;
        if (enemyPtr == IntPtr.Zero)
        {
            return;
        }
        if (enemyPtr != _lastEnemyPlayer)
        {
            _lastEnemyPlayer = enemyPtr;
            _lastEnemy = _lastBot.EnemyController.GetEnemy(enemyPlayer.ProfileId, false);
        }
        if (_lastEnemy != null)
        {
            addSensorDistance += _lastEnemy.Vision._visionDistance.Value;
        }
    }

    private static IntPtr _lastOwner;
    private static IntPtr _lastEnemyPlayer;
    private static int _lastFrame = -1;
    private static BotComponent _lastBot;
    private static Enemy _lastEnemy;
#else
        return AccessTools.Method(typeof(EnemyInfo), nameof(EnemyInfo.GetAdditionalSensorDistance));
    }

    [PatchPostfix]
    public static void PatchPrefix(ref float __result, EnemyInfo __instance)
    {
        if (SAINEnableClass.GetSAIN(__instance.Owner.ProfileId, out var sain))
        {
            Enemy enemy = sain.EnemyController.GetEnemy(__instance.ProfileId, false);
            if (enemy != null)
            {
                __result += enemy.Vision._visionDistance.Value;
            }
        }
    }
#endif
}

public class CheckFlashlightPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(Player.FirearmController), nameof(Player.FirearmController.SetLightsState));
    }

    [PatchPostfix]
#if SPT5
    public static void PatchPostfix(Player.FirearmController __instance)
    {
        PlayerComponent playerComponent = GameWorldComponent.Instance?.PlayerTracker.GetPlayerComponent(__instance._player?.ProfileId);
#else
    public static void PatchPostfix(Player ____player)
    {
        PlayerComponent playerComponent = GameWorldComponent.Instance?.PlayerTracker.GetPlayerComponent(____player?.ProfileId);
#endif
        if (playerComponent != null)
        {
            BotManagerComponent.Instance.BotHearing.PlayAISound(
                playerComponent,
                SAINSoundType.GearSound,
                playerComponent.Player.WeaponRoot.position,
                35f,
                1f,
                true
            );
            var flashLight = playerComponent.Flashlight;
            flashLight.CheckDevice();

#if SPT5
            if (!flashLight.WhiteLight && !flashLight.Laser && GameIdentity.Cast<AIData>(__instance._player.AIData) is { } data)
            {
                data.UsingLight = false;
#else
            if (!flashLight.WhiteLight && !flashLight.Laser)
            {
                (____player.AIData as AIData).UsingLight = false;
#endif
            }
        }
    }
}
