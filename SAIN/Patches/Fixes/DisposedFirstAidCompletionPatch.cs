#if SPT5
using System.Reflection;
using Comfort.Common;
using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace SAIN.Patches.Fixes;

// On 48982 an effect can finish during raid shutdown after BotOwner.Dispose has
// disposed the weapon manager. EFT's completion callback still calls Selector.TakePrevWeapon().
internal sealed class DisposedFirstAidCompletionPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotFirstAid.__c__DisplayClass42_0), nameof(BotFirstAid.__c__DisplayClass42_0._ApplyToSelf_b__1));
    }

    [PatchPrefix]
    internal static bool Prefix(BotFirstAid.__c__DisplayClass42_0 __instance)
    {
        if (Singleton<AbstractGame>.Instance?.Status is not (GameStatus.SoftStopping or GameStatus.Stopping or GameStatus.Stopped))
        {
            return true;
        }

        if (__instance?.__4__this?._owner?.WeaponManager is not { _disposed: true, Selector: null })
        {
            return true;
        }

        SAIN.Logger.LogDebug("Skipped first aid completion after weapon manager disposal during raid shutdown.");
        return false;
    }
}
#endif
