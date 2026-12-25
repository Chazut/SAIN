using System.Reflection;
using HarmonyLib;
using UnityEngine;
#if SPT5
using System;
using System.Collections.Generic;
using SPTushonka.Reflection.Patching;
#else
using System.Runtime.CompilerServices;
using SPT.Reflection.Patching;
#endif

namespace SAIN.Patches.Fixes;

internal sealed class FirstAidStartPatch : ModulePatch
{
#if SPT5
    // The native timer callback may arrive through a different managed wrapper.
    private static readonly Dictionary<IntPtr, float> _starts = new();

    internal static void ClearStarts() => _starts.Clear();
#else
    private static readonly ConditionalWeakTable<BotFirstAid, StartTime> _starts = new();
#endif

    internal static float TimeSinceStart(BotFirstAid aid)
    {
#if SPT5
        return _starts.TryGetValue(aid.Pointer, out var start) ? Time.time - start : float.PositiveInfinity;
#else
        return _starts.TryGetValue(aid, out var start) ? Time.time - start.Value : float.PositiveInfinity;
#endif
    }

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotFirstAid), nameof(BotFirstAid.ApplyToSelf));
    }

    [PatchPrefix]
    private static void RecordStart(BotFirstAid __instance)
    {
#if SPT5
        _starts[__instance.Pointer] = Time.time;
#else
        _starts.GetOrCreateValue(__instance).Value = Time.time;
#endif
    }

#if !SPT5
    private sealed class StartTime
    {
        public float Value;
    }
#endif
}
