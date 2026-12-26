#if SPT5
using System.Reflection;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace SAIN.Patches.Generic;

// 1.3.5 inlines AIDataRequestController.TryAdd here. The portal owner is also
// the requester. Returning false preserves Check's normal throw-place fallback.
internal sealed class BlockPortalGrenadeRequestPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotGrenadeToPortal), nameof(BotGrenadeToPortal.CheckPortalsToThrow));
    }

    [PatchPrefix]
    internal static bool Patch(BotGrenadeToPortal __instance, ref bool __result)
    {
        var owner = __instance._owner;
        if (owner == null || !SAINEnableClass.IsBotInCombat(owner) || !owner.IsAI)
        {
            return true;
        }

        __result = false;
        return false;
    }
}
#endif
