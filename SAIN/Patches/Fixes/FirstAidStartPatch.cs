using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace SAIN.Patches.Fixes;

internal sealed class FirstAidStartPatch : ModulePatch
{
    // The native timer callback may arrive through a different managed wrapper.
    private static readonly Dictionary<IntPtr, float> _starts = new();

    internal static void ClearStarts() => _starts.Clear();

    internal static float TimeSinceStart(BotFirstAid aid)
    {
        return _starts.TryGetValue(aid.Pointer, out var start) ? Time.time - start : float.PositiveInfinity;
    }

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotFirstAid), nameof(BotFirstAid.ApplyToSelf));
    }

    [PatchPrefix]
    private static void RecordStart(BotFirstAid __instance)
    {
        _starts[__instance.Pointer] = Time.time;
    }
}
