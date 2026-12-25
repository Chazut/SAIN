using System;
using System.Reflection;
using EFT;
using HarmonyLib;
using SAIN.Components.BotController;
#if SPT5
using SPTushonka.Reflection.Patching;
#else
using SPT.Reflection.Patching;
#endif

namespace SAIN.Patches.GameWorld;

/// <summary>
/// This patch makes sure that whenever a new bot is spawned, that bot is also added in SAIN
/// </summary>
public class AddBotComponentPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotOwner), nameof(BotOwner.PreActivate));
    }

    [PatchPostfix]
    public static void PatchPostfix(ref BotOwner __instance)
    {
#if SPT5
        // SPT 5.0: SAIN's world init may not have run yet (its GameWorld hook is inlined; see AddGameWorldPatch).
        AddGameWorldPatch.Poll();
        if (ModDetection.ProjectFikaLoaded && ModDetection.FikaInterop.IsClient())
        {
            return;
        }

#endif
        try
        {
            BotSpawnController.Instance.AddBot(__instance);
        }
        catch (Exception ex)
        {
            Logger.LogError($" SAIN Add Bot Error: {ex}");
        }
    }
}
