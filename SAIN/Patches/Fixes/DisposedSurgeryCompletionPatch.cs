#if SPT5
using System.Reflection;
using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace SAIN.Patches.Fixes;

// On 48982, MedsInHandsOperation.Finish can still deliver a surgery result
// after shutdown has removed the selector needed by TakePrevWeapon.
internal sealed class DisposedSurgeryCompletionPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(
            typeof(BotSurgicalKit.__c__DisplayClass11_0),
            nameof(BotSurgicalKit.__c__DisplayClass11_0._ApplyToCurrentPart_b__1)
        );
    }

    [PatchPrefix]
    internal static bool Prefix(BotSurgicalKit.__c__DisplayClass11_0 __instance)
    {
        if (!WeaponCallbackGuard.SelectorDisposedAtShutdown(__instance?.__4__this?._owner?.WeaponManager))
        {
            return true;
        }

        SAIN.Logger.LogDebug("Skipped surgery completion after weapon manager disposal during raid shutdown.");
        return false;
    }
}
#endif
