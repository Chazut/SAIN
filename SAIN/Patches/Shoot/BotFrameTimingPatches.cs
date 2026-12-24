using System.Reflection;
using EFT;
using HarmonyLib;
using SAIN.Helpers;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace SAIN.Patches.Shoot.Aim;

internal class BotMovementAimTimingPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotAimingData), nameof(BotAimingData.Move));
    }

    [PatchPrefix]
    private static bool SmoothMovement(BotAimingData __instance, float speed)
    {
        float delta = BotFrameTiming.SmoothMovement(
            speed * BotFrameTiming.ReferenceStep, __instance._lastFrameMoveDelta, 0.1f, Time.deltaTime
        );
        __instance._lastFrameMoveDelta = delta;
        __instance._lastFrameMove = delta > __instance.AimingSettings.BOT_MOVE_IF_DELTA;
        return false;
    }
}

internal class LauncherMovementAimTimingPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(UnderbarrelLauncherBotAiming), nameof(UnderbarrelLauncherBotAiming.Move));
    }

    [PatchPrefix]
    private static bool SmoothMovement(UnderbarrelLauncherBotAiming __instance, float speed)
    {
        float delta = BotFrameTiming.SmoothMovement(
            speed * BotFrameTiming.ReferenceStep, __instance._lastFrameMoveDelta, 0.1f, Time.deltaTime
        );
        __instance._lastFrameMoveDelta = delta;
        __instance._lastFrameMove = delta > __instance.AimingSettings.BOT_MOVE_IF_DELTA;
        return false;
    }
}

internal static class BotPoseTimingPatch
{
    internal static float ScalePoseStep(float coefficient)
    {
        return BotFrameTiming.Blend(coefficient, Time.deltaTime);
    }
}
