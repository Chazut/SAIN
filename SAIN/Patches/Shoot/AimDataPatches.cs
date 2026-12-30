using System.Reflection;
using System.Text;
using EFT;
using HarmonyLib;
using RootMotion.FinalIK;
using SAIN.Components;
using SAIN.Components.PlayerComponentSpace;
using SAIN.Helpers;
using SAIN.Preset.Shared.BotSettings.SAINSettings.Categories;
using SAIN.Preset.Shared.GlobalSettings;
using SAIN.SAINComponent.Classes.EnemyClasses;
using SAIN.SAINComponent.Classes.WeaponFunction;
using SAIN.SAINComponent.SubComponents.CoverFinder;
using UnityEngine;
#if SPT5
using SPTushonka.Reflection.Patching;
#else
using SPT.Reflection.Patching;
#endif

namespace SAIN.Patches.Shoot.Aim;

/// <summary>
/// This method is usually called by NodeUpdate, we want to remove a few function calls from the original method.
/// </summary>
#if SPT5
// SPT 5.0: BotAimingData.LookTo shares its native code with UnderbarrelLauncherBotAiming.LookTo (same field layout,
// unrelated class), so the prefix checks the native class first and lets the launcher call run untouched.
[SAIN.Plugin.SharedCodeSafe(1)]
#endif
internal class BotAimSteerPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotAimingData), nameof(BotAimingData.LookTo));
    }

    [PatchPrefix]
    public static bool Patch(BotAimingData __instance, Vector3 dir)
    {
#if SPT5
        if (!SAIN.Plugin.NativeClass.Is<BotAimingData>(__instance) || !SAINEnableClass.IsBotInCombat(__instance._owner))
#else
        if (!SAINEnableClass.IsBotInCombat(__instance._owner))
#endif
        {
            return true;
        }

        return false;
    }
}

/// <summary>
/// In the original method it triggers a bot to set ADS, we control this in sain, and dont want it to override our settings.
/// This is just the original method, but without setting ADS.
/// </summary>
internal class HardAimDisablePatch1 : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotAimingData), nameof(BotAimingData.LoseTarget));
    }

    [PatchPrefix]
    public static bool Patch(BotAimingData __instance)
    {
        if (SAINEnableClass.IsBotInCombat(__instance._owner))
        {
            __instance.Status = AimStatus.NoTarget;
            return false;
        }

        return true;
    }
}

/// <summary>
/// In the original method it triggers a bot to set ADS, we control this in sain, and dont want it to override our settings.
/// This is just the original method, but without setting ADS.
/// </summary>
internal class HardAimDisablePatch2 : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.PropertySetter(typeof(BotAimingData), nameof(BotAimingData.Status));
    }

    [PatchPrefix]
    public static bool Patch(BotAimingData __instance, AimStatus value)
    {
        if (__instance._status == value)
        {
            return false;
        }

        BotOwner botOwner = __instance._owner;
        if (botOwner == null || botOwner.BotState != EBotState.Active)
        {
            return false;
        }

        if (!SAINEnableClass.IsBotInCombat(botOwner))
        {
            return true;
        }

        __instance._status = value;
        return false;
    }
}

internal class PlayerHitReactionDisablePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(HitReaction), nameof(HitReaction.Hit));
    }

    [PatchPrefix]
    public static bool Patch()
    {
        if (!GlobalSettingsClass.Instance.Aiming.HitEffects.HIT_REACTION_TOGGLE)
        {
            return true;
        }

        return false;
    }
}

internal class HitAffectApplyPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(AimingAffection), nameof(AimingAffection.Affect));
    }

    [PatchPrefix]
    public static bool Patch(AimingAffection __instance, ref Vector3 __result, Vector3 dir)
    {
        if (!GlobalSettingsClass.Instance.Aiming.HitEffects.HIT_REACTION_TOGGLE)
        {
            return true;
        }
#if SPT5
        if (SAINEnableClass.GetSAIN(__instance._owner, out var bot))
#else

        if (SAINEnableClass.GetSAIN(__instance._owner.ProfileId, out var bot))
#endif
        {
            __result = bot.Medical.HitReaction.AimHitEffect.ApplyEffect(dir);
            return false;
        }

        return true;
    }
}

internal class DoHitAffectPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(AimingAffection), nameof(AimingAffection.DoAffection));
    }

    [PatchPrefix]
    public static bool Patch(AimingAffection __instance)
    {
        if (!GlobalSettingsClass.Instance.Aiming.HitEffects.HIT_REACTION_TOGGLE)
        {
            return true;
        }
#if SPT5
        if (SAINEnableClass.GetSAIN(__instance._owner, out _))
#else

        if (SAINEnableClass.GetSAIN(__instance._owner.ProfileId, out _))
#endif
        {
            return false;
        }

        return true;
    }
}

internal class AimOffsetPatch : ModulePatch
{
    // SPT 5.0: UpdateEndTargetPoint is CallerCount(0) on 1.3.5 (inlined into its one caller, CheckDistAndRecalc), so a
    // prefix on it never fires. It only writes EndTargetPoint, as the last step of CheckDistAndRecalc, so a postfix
    // there that overwrites EndTargetPoint gives the same result.
    protected override MethodBase GetTargetMethod()
    {
#if SPT5
        return AccessTools.Method(typeof(BotAimingData), nameof(BotAimingData.CheckDistAndRecalc));
    }

    internal static bool Restarted;

    [PatchPrefix]
    public static void BeforeCheck()
    {
        Restarted = false;
    }

    [PatchPostfix]
    public static void PatchPostfix(BotAimingData __instance)
    {
        // The game either starts a new aim here or moves the end point, never both.
        if (!Restarted)
        {
            PatchPrefix(__instance);
        }
    }

#else
        return AccessTools.Method(typeof(BotAimingData), nameof(BotAimingData.UpdateEndTargetPoint));
    }

    [PatchPrefix]
#endif
    public static bool PatchPrefix(BotAimingData __instance)
    {
        if (!SAINEnableClass.IsBotInCombat(__instance._owner, out BotComponent bot))
        {
            return true;
        }

        // Applies aiming offset, recoil offset, and scatter offsets
        // Default Setup :: Vector3 finalTarget = __instance.RealTargetPoint + badShootOffset + (AimUpgradeByTime * (AimOffset + ___botOwner_0.RecoilData.RecoilOffset));

        float aimUpgradeByTime = __instance._timeCoef;
        Vector3 aimOffset = bot.Aim.AimError(__instance._offsetStandart);
        Vector3 realTargetPoint = __instance.RealTargetPoint;
        Vector3 result = realTargetPoint + (aimOffset * aimUpgradeByTime);

        // The game counts how many of the first shots at an enemy have to go wide, more of them further away. It leaves its last value
        // standing when an enemy is too close for any aim error.
        if (
            FirstShotMiss.Applies(bot.Info.FileSettings.Aiming.FirstShotsMiss, Time.time - bot.PlayerComponent.TimeLastShot)
            && __instance.LastDist2Target > __instance.AimingSettings.DIST_TO_SHOOT_NO_OFFSET
        )
        {
            result += __instance._offsetBadShoots;
        }

        __instance.EndTargetPoint = result;

#if DEBUG
        if (SAINPlugin.LoadedPreset.GlobalSettings.General.Debug.Gizmos.DebugDrawAimGizmos)
        {
            Vector3 weaponRoot = __instance._owner.WeaponRoot.position;
            DebugGizmos.DrawLine(weaponRoot, result, Color.red, 0.02f, 0.25f, true);
            DebugGizmos.DrawSphere(result, 0.025f, Color.red, 10f);
            DebugGizmos.DrawLine(result, realTargetPoint, Color.white, 0.02f, 0.25f, true);
        }
#endif
        return false;
    }
}

#if SPT5
internal class AimRestartPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotAimingData), nameof(BotAimingData.RecalcTarget));
    }

    [PatchPrefix]
    public static void Patch()
    {
        AimOffsetPatch.Restarted = true;
    }
}

#endif
public partial class AimTimePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotAimingData), nameof(BotAimingData.CalcTimeShoot));
    }

    private static float CalculateAim(BotComponent botComponent, float distance, float angle, bool moving, bool panicing, float aimDelay)
    {
        BotOwner botOwner = botComponent.BotOwner;
        StringBuilder stringBuilder = SAINPlugin.LoadedPreset.GlobalSettings.General.Debug.Logs.DebugAimCalculations
            ? new StringBuilder()
            : null;
        stringBuilder?.AppendLine(
            $"Aim Time Calculation for [{botOwner?.name} : {botOwner?.Profile?.Info?.Settings?.Role} : {botOwner?.Profile?.Info?.Settings?.BotDifficulty}]"
        );

        SAINAimingSettings sainAimSettings = botComponent.Info.FileSettings.Aiming;
        BotSettingsComponents fileSettings = botOwner.Settings.FileSettings;

        float baseAimTime = fileSettings.Aiming.BOTTOM_COEF;
        stringBuilder?.AppendLine($"baseAimTime [{baseAimTime}]");
        baseAimTime = CalcCoverMod(baseAimTime, botOwner, botComponent, fileSettings, stringBuilder);
        BotCurvSettings curve = botOwner.Settings.Curv;
        float angleTime = CalcCurveOutput(curve.AimAngCoef, angle, sainAimSettings.AngleAimTimeMultiplier, stringBuilder, "Angle");
        float distanceTime = CalcCurveOutput(
            curve.AimTime2Dist,
            distance,
            sainAimSettings.DistanceAimTimeMultiplier,
            stringBuilder,
            "Distance"
        );
        float calculatedAimTime = CalcAimTime(angleTime, distanceTime, botOwner, stringBuilder);
        calculatedAimTime = CalcPanic(panicing, calculatedAimTime, fileSettings, stringBuilder);

        float timeToAimResult = (baseAimTime + calculatedAimTime + aimDelay);
        stringBuilder?.AppendLine($"timeToAimResult [{timeToAimResult}] (baseAimTime + calculatedAimTime + aimDelay)");

        timeToAimResult = CalcMoveModifier(moving, timeToAimResult, fileSettings, stringBuilder);
        timeToAimResult = CalcADSModifier(botOwner.WeaponManager?.ShootController?.IsAiming == true, timeToAimResult, stringBuilder);
        timeToAimResult = CalcFasterCQB(distance, timeToAimResult, sainAimSettings, stringBuilder);
        timeToAimResult = CalcAttachmentMod(botComponent, timeToAimResult, stringBuilder);
        timeToAimResult = ClampAimTime(timeToAimResult, fileSettings, stringBuilder);

        if (stringBuilder != null && botOwner?.Memory?.GoalEnemy?.Person?.IsYourPlayer == true)
        {
            Logger.LogDebug(stringBuilder.ToString());
        }

        return timeToAimResult;
    }

    private static float CalcAimTime(float angleTime, float distanceTime, BotOwner botOwner, StringBuilder stringBuilder)
    {
        float accuracySpeed = botOwner.Settings.Current.CurrentAccuratySpeed;
        stringBuilder?.AppendLine($"accuracySpeed [{accuracySpeed}]");

        float calculatedAimTime = angleTime * distanceTime * accuracySpeed;
        stringBuilder?.AppendLine($"calculatedAimTime [{calculatedAimTime}] (angleTime * distanceTime * accuracySpeed)");
        return calculatedAimTime;
    }

    private static float CalcCoverMod(
        float baseAimTime,
        BotOwner botOwner,
        BotComponent botComponent,
        BotSettingsComponents fileSettings,
        StringBuilder stringBuilder
    )
    {
        CoverPoint coverInUse = botComponent?.Cover.CoverInUse;
        bool inCover = botOwner.Memory.IsInCover || coverInUse?.BotInThisCover == true;
        if (inCover)
        {
            baseAimTime *= fileSettings.Aiming.COEF_FROM_COVER;
            stringBuilder?.AppendLine($"In Cover: [{baseAimTime}] : COEF_FROM_COVER [{fileSettings.Aiming.COEF_FROM_COVER}]");
        }

        return baseAimTime;
    }

    private static float CalcCurveOutput(
        AnimationCurve aimCurve,
        float input,
        float modifier,
        StringBuilder stringBuilder,
        string curveType
    )
    {
        float result = aimCurve.Evaluate(input);
        result *= modifier;
        stringBuilder?.AppendLine($"{curveType} Curve Output [{result}] : input [{input}] : Multiplier: [{modifier}]");
        return result;
    }

    private static float CalcMoveModifier(
        bool moving,
        float timeToAimResult,
        BotSettingsComponents fileSettings,
        StringBuilder stringBuilder
    )
    {
        if (moving)
        {
            timeToAimResult *= fileSettings.Aiming.TIME_COEF_IF_MOVE;
            stringBuilder?.AppendLine($"Moving [{timeToAimResult}] : Moving Coef [{fileSettings.Aiming.TIME_COEF_IF_MOVE}]");
        }

        return timeToAimResult;
    }

    private static float CalcADSModifier(bool aiming, float timeToAimResult, StringBuilder stringBuilder)
    {
        if (aiming)
        {
            float adsMulti = SAINPlugin.LoadedPreset.GlobalSettings.Aiming.AimDownSightsAimTimeMultiplier;
            timeToAimResult *= adsMulti;
            stringBuilder?.AppendLine($"Aiming Down Sights [{timeToAimResult}] : ADS Multiplier [{adsMulti}]");
        }

        return timeToAimResult;
    }

    private static float ClampAimTime(float timeToAimResult, BotSettingsComponents fileSettings, StringBuilder stringBuilder)
    {
        float minAimTime = SAINPlugin.LoadedPreset.GlobalSettings.Aiming.MinAimTime;
        float maxAimTime = fileSettings.Aiming.MAX_AIM_TIME;
        float clampedResult = Mathf.Clamp(timeToAimResult, minAimTime, maxAimTime);
        if (clampedResult != timeToAimResult)
        {
            stringBuilder?.AppendLine($"Clamped Aim Time [{clampedResult}] : MIN_AIM_TIME: {minAimTime} MAX_AIM_TIME [{maxAimTime}]");
        }

        return clampedResult;
    }

    private static float CalcPanic(bool panicing, float calculatedAimTime, BotSettingsComponents fileSettings, StringBuilder stringBuilder)
    {
        if (panicing)
        {
            calculatedAimTime *= fileSettings.Aiming.PANIC_COEF;
            stringBuilder?.AppendLine($"Panicing [{calculatedAimTime}] : Panic Coef [{fileSettings.Aiming.PANIC_COEF}]");
        }

        return calculatedAimTime;
    }

    private static float CalcFasterCQB(float distance, float aimTimeResult, SAINAimingSettings aimSettings, StringBuilder stringBuilder)
    {
        if (!SAINPlugin.LoadedPreset.GlobalSettings.Aiming.FasterCQBReactionsGlobal)
        {
            return aimTimeResult;
        }

        if (aimSettings?.FasterCQBReactions == true && distance <= aimSettings.FasterCQBReactionsDistance)
        {
            float ratio = distance / aimSettings.FasterCQBReactionsDistance;
            float fasterTime = aimTimeResult * ratio;
            // The minimum must not slow down a bot that already aims quicker than it.
            fasterTime = CombatModifiers.FasterAim(fasterTime, aimSettings.FasterCQBReactionsMinimum, aimTimeResult);
            stringBuilder?.AppendLine(
                $"Faster CQB Aim Time: Result [{fasterTime}] : Original [{aimTimeResult}] : At Distance [{distance}] with maxDist [{aimSettings.FasterCQBReactionsDistance}]"
            );
            return fasterTime;
        }

        return aimTimeResult;
    }

    private static float CalcAttachmentMod(BotComponent bot, float aimTimeResult, StringBuilder stringBuilder)
    {
        Enemy enemy = bot?.GoalEnemy;
        if (enemy != null)
        {
            float modifier = enemy.Aim.AimAndScatterMultiplier;
            stringBuilder?.AppendLine(
                $"Bot Attachment Mod: Result [{aimTimeResult / modifier}] : Original [{aimTimeResult}] : Modifier [{modifier}]"
            );
            aimTimeResult /= modifier;
        }

        return aimTimeResult;
    }
}

public class SmoothTurnPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotSteering), nameof(BotSteering.Steering));
    }

    [PatchPrefix]
    public static bool Patch(BotSteering __instance)
    {
        BotOwner botOwner = __instance._owner;
        if (GameWorldComponent.TryGetPlayerComponent(botOwner, out PlayerComponent playerComponent) && playerComponent.BotComponent != null)
        {
            if (playerComponent.BotComponent.SAINLayersActive)
            {
                var controller = playerComponent.CharacterController;
                controller.UpdateTurnSettings(
                    Time.deltaTime,
                    botOwner,
                    playerComponent.BotComponent,
                    GlobalSettingsClass.Instance.Steering.RANDOMSWAY_TOGGLE
                );
                controller.UpdateBotTurnData(Time.deltaTime);
                controller.RotatePlayer(playerComponent);
                __instance._lookDirection = playerComponent.CharacterController.TurnData.CurrentLookDirection;
                return false;
            }

            var turnData = playerComponent.CharacterController.TurnData;
            var steeringDir = __instance._lookDirection;
            turnData.CurrentLookDirection = steeringDir;
            turnData.NewTargetLookDirection = steeringDir;
            turnData.LastTargetLookDirection = steeringDir;
            playerComponent.CharacterController.TurnData = turnData;
        }

        return true;
    }
}

public class BotSteeringPitchLimitPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotSteering), nameof(BotSteering.SetYAngle));
    }

    [PatchPrefix]
    public static void Patch(ref float angle)
    {
        angle = Mathf.Max(angle, -65f); // Prevents bots from looking too far down
    }
}
