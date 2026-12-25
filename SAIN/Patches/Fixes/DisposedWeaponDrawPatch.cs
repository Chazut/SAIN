#if SPT5
using System.Reflection;
using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace SAIN.Patches.Fixes;

// On 48982, BotOwner.Dispose returns the owner to NonActive after tearing down
// the weapon manager. A late WeaponAppeared callback then passes the game's
// Disposed state check and UpdateHandsController dereferences the old Melee.
internal sealed class DisposedWeaponDrawPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(
            typeof(BotWeaponSelector.__c__DisplayClass58_0),
            nameof(BotWeaponSelector.__c__DisplayClass58_0._TryChangeToSlot_b__0)
        );
    }

    [PatchPrefix]
    internal static bool Prefix(BotWeaponSelector.__c__DisplayClass58_0 __instance)
    {
        if (!IsStale(__instance?.__4__this))
        {
            return true;
        }

        SAIN.Logger.LogDebug("Skipped a weapon draw completion after weapon manager disposal during raid shutdown.");
        return false;
    }

    internal static bool IsStale(BotWeaponSelector selector)
    {
        var owner = selector?._owner;
        var manager = owner?.WeaponManager;
        return WeaponCallbackGuard.SelectorDisposedAtShutdown(manager) && owner.BotState == EBotState.NonActive && manager.Melee == null;
    }
}

// TryProceed can also invoke OnWeaponTaken directly, bypassing the slot-change callback.
internal sealed class DisposedWeaponTakenPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotWeaponSelector), nameof(BotWeaponSelector.OnWeaponTaken));
    }

    [PatchPrefix]
    internal static bool Prefix(BotWeaponSelector __instance)
    {
        if (!DisposedWeaponDrawPatch.IsStale(__instance))
        {
            return true;
        }

        SAIN.Logger.LogDebug("Skipped a direct weapon completion after weapon manager disposal during raid shutdown.");
        return false;
    }
}
#endif
