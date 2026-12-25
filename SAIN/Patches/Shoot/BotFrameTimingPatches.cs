using System.Reflection;
using EFT;
using HarmonyLib;
using SAIN.Helpers;
using UnityEngine;
#if SPT5
using SPTushonka.Reflection.Patching;
#else
using System.Collections.Generic;
using System.Reflection.Emit;
using SPT.Reflection.Patching;
#endif

namespace SAIN.Patches.Shoot.Aim;

internal class BotMovementAimTimingPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotAimingData), nameof(BotAimingData.Move));
    }

#if SPT5
    [PatchPrefix]
    private static bool SmoothMovement(BotAimingData __instance, float speed)
    {
        float delta = BotFrameTiming.SmoothMovement(
            speed * BotFrameTiming.ReferenceStep, __instance._lastFrameMoveDelta, 0.1f, Time.deltaTime
#else
    [PatchTranspiler]
    public static IEnumerable<CodeInstruction> Transpile(IEnumerable<CodeInstruction> instructions)
    {
        var delta = AccessTools.PropertyGetter(typeof(Time), nameof(Time.deltaTime));
        var lerp = AccessTools.Method(typeof(Mathf), nameof(Mathf.Lerp));
        var matcher = new CodeMatcher(instructions).MatchForward(
            false,
            new CodeMatch(OpCodes.Ldarg_1),
            new CodeMatch(i => i.Calls(delta)),
            new CodeMatch(OpCodes.Mul)
#endif
        );
#if SPT5
        __instance._lastFrameMoveDelta = delta;
        __instance._lastFrameMove = delta > __instance.AimingSettings.BOT_MOVE_IF_DELTA;
        return false;
#else
        if (matcher.IsValid)
        {
            var sampleStep = matcher.Advance(1).Instruction;
            matcher.MatchForward(
                false,
                new CodeMatch(i => i.opcode == OpCodes.Ldfld && i.operand is FieldInfo { Name: "_lastFrameMoveDelta" }),
                new CodeMatch(OpCodes.Ldc_R4),
                new CodeMatch(i => i.Calls(lerp)),
                new CodeMatch(i => i.opcode == OpCodes.Stfld && i.operand is FieldInfo { Name: "_lastFrameMoveDelta" })
            );
            if (matcher.IsValid)
            {
                // Both changes belong together. Leave unrelated movement or interpolation hooks alone.
                sampleStep.opcode = OpCodes.Ldc_R4;
                sampleStep.operand = BotFrameTiming.ReferenceStep;
                matcher.Advance(2).Instruction.operand = AccessTools.Method(typeof(BotMovementAimTimingPatch), nameof(SmoothMovement));
            }
        }

        return matcher.InstructionEnumeration();
#endif
    }

#if !SPT5
    private static float SmoothMovement(float sample, float previous, float previousWeight)
    {
        return BotFrameTiming.SmoothMovement(sample, previous, previousWeight, Time.deltaTime);
    }
#endif
}

internal class LauncherMovementAimTimingPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(UnderbarrelLauncherBotAiming), nameof(UnderbarrelLauncherBotAiming.Move));
    }

#if SPT5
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
#else
    [PatchTranspiler]
    public static IEnumerable<CodeInstruction> Transpile(IEnumerable<CodeInstruction> instructions)
    {
        return BotMovementAimTimingPatch.Transpile(instructions);
    }
}

internal class BotPoseTimingPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotMover), "method_18");
    }

    [PatchTranspiler]
    public static IEnumerable<CodeInstruction> Transpile(IEnumerable<CodeInstruction> instructions)
    {
        var coefficient = AccessTools.Field(typeof(BotMover), "_poseSpeedChangeFactor");
        var scale = AccessTools.Method(typeof(BotPoseTimingPatch), nameof(ScalePoseStep));
        foreach (var instruction in instructions)
        {
            yield return instruction;
            if (instruction.LoadsField(coefficient))
            {
                yield return new CodeInstruction(OpCodes.Call, scale);
            }
        }
    }

    private static float ScalePoseStep(float coefficient)
#endif
    {
        return BotFrameTiming.Blend(coefficient, Time.deltaTime);
    }
}
