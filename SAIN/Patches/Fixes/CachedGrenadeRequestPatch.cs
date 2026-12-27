#if SPT5
using System.Reflection;
using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace SAIN.Patches.Generic.Fixes;

internal sealed class CachedGrenadeRequestPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(
            typeof(BotRequestController),
            nameof(BotRequestController.TryActivateThrowGrenadeRequest),
            new[] { typeof(Player), typeof(bool), typeof(Il2CppSystem.Action) }
        );
    }

    // BossDecider passes the result of GetAlivePlayerByRaidID straight to the cached request.
    // A missing PlaceInfo is handled by EFT, but a missing player, AIData or grenade array is not.
    [PatchPrefix]
    internal static bool Patch(Player targetToThrow, bool onlyCached, ref bool __result)
    {
        if (!onlyCached)
        {
            return true;
        }

        if (targetToThrow != null && targetToThrow.AIData is { } data)
        {
            var place = data.PlaceInfo;
            if (place == null || place.GrenadePlaces != null)
            {
                return true;
            }
        }

        __result = false;
        return false;
    }
}
#endif
