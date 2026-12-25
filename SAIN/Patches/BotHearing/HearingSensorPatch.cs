using System.Reflection;
using HarmonyLib;
#if SPT5
using SPTushonka.Reflection.Patching;
#else
using SPT.Reflection.Patching;
#endif

namespace SAIN.Patches.BotHearing;

/// <summary>
/// This patch is used to disable BSG's bot hearing for a bot when using SAIN
/// </summary>
public class HearingSensorPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
#if SPT5
        // SPT 5.0: Init (which only subscribes OnSoundPlayed to GlobalEventDispatcher) is inlined into BotOwner.Activate on
        // this IL2CPP build, so a patch on it never fires. Block the handler itself instead: same effect for SAIN bots.
        return AccessTools.Method(typeof(BotHearingSensor), nameof(BotHearingSensor.OnSoundPlayed));
#else
        return AccessTools.Method(typeof(BotHearingSensor), nameof(BotHearingSensor.Init));
#endif
    }

    [PatchPrefix]
    public static bool PatchPrefix(BotHearingSensor __instance)
    {
        return SAINEnableClass.IsSAINDisabledForBot(__instance._botOwner);
    }
}
