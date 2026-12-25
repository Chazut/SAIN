using System.Reflection;
using HarmonyLib;
#if SPT5
using SPTushonka.Reflection.Patching;
#else
using SPT.Reflection.Patching;
#endif

namespace SAIN.Patches.Fixes;

/// <summary>
///     Lets bots heal any part that is not destroyed. The game skips parts at or under 5 percent, which leaves a limb restored by surgery at 1 health
/// </summary>
internal sealed class LowHealthPartHealPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
#if SPT5
        // get_min_percent is an inlined constant with a shared native body on IL2CPP.
        return AccessTools.Method(typeof(BotFirstAid), nameof(BotFirstAid.FindDamagedPart));
#else
        return AccessTools.PropertyGetter(typeof(BotFirstAid), nameof(BotFirstAid.min_percent));
#endif
    }

    [PatchPostfix]
#if SPT5
    private static void AllowAnyLivePart(BotFirstAid __instance)
    {
        // Keep the game's chosen part, especially when treating a bleed. Only fill an empty selection.
        if (__instance.Damaged || __instance.CurUsingMeds == null)
        {
            return;
        }

        var mind = __instance._owner?.Settings?.FileSettings?.Mind;
        var health = __instance._health;
        var parts = __instance.parts;
        if (mind?.CAN_USE_MEDS != true || health?.IsAlive != true || parts == null)
        {
            return;
        }

        for (int i = 0; i < parts.Length; ++i)
        {
            var part = parts[i];
            var hp = health.GetBodyPartHealth(part, false).Normalized;
            if (hp > 0f && hp <= 0.05f && hp < mind.PART_PERCENT_TO_HEAL && !health.IsBodyPartDestroyed(part))
            {
                __instance._bodyPartToHeal = part;
                __instance.Damaged = true;
                return;
            }
        }
    }
}
#else
    private static void AllowAnyLivePart(ref float __result)
    {
        __result = 0f;
    }
}
#endif
