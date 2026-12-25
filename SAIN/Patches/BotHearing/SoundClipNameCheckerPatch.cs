using System.Reflection;
using EFT;
using HarmonyLib;
using SAIN.Components;
using SAIN.Components.Helpers;
#if SPT5
using SPTushonka.Reflection.Patching;
#else
using SPT.Reflection.Patching;
#endif

namespace SAIN.Patches.BotHearing;

/// <summary>
/// This patch hooks into the base sound player and passes certain events on to SAIN to use as hearing for bots
/// </summary>
#if SPT5
// SPT 5.0: SoundEventHandler shares its native code with BaseSoundPlayer.IEventsConsumer.OnSound, the same class's
// interface method that forwards to it, so the prefix runs once per sound either way.
[SAIN.Plugin.SharedCodeSafe(1)]
#endif
public class SoundClipNameCheckerPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BaseSoundPlayer), nameof(BaseSoundPlayer.SoundEventHandler));
    }

    [PatchPrefix]
#if SPT5
    public static void PatchPrefix(string soundName, BaseSoundPlayer __instance)
#else
    public static void PatchPrefix(string soundName, BaseSoundPlayer.IObserverToPlayerBridge ___playersBridge)
#endif
    {
        if (BotManagerComponent.Instance != null)
        {
#if SPT5
            // SPT 5.0: Harmony ___field injection does not work on interop (fields are properties).
            Player player = GameIdentity.Cast<Player>(__instance.playersBridge?.iPlayer);
#else
            Player player = ___playersBridge.iPlayer as Player;
#endif
            SAINSoundTypeHandler.AISoundFileChecker(soundName, player);
        }
    }
}
