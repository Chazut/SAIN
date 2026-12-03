using System.Reflection;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace SAIN.Patches.BotHearing;

/// <summary>
/// This patch is used to disable BSG's bot hearing for a bot when using SAIN
/// </summary>
public class HearingSensorPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        // SPT 5.0: Init (which only subscribes OnSoundPlayed to GlobalEventDispatcher) is inlined into BotOwner.Activate on
        // this IL2CPP build, so a patch on it never fires. Block the handler itself instead: same effect for SAIN bots.
        return AccessTools.Method(typeof(BotHearingSensor), nameof(BotHearingSensor.OnSoundPlayed));
    }

    [PatchPrefix]
    public static bool PatchPrefix(BotHearingSensor __instance)
    {
        return SAINEnableClass.IsSAINDisabledForBot(__instance._botOwner);
    }
}
