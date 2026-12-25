using System.Reflection;
using EFT;
using HarmonyLib;
using SAIN.Components;
#if SPT5
using SPTushonka.Reflection.Patching;
#else
using SPT.Reflection.Patching;
#endif

namespace SAIN.Patches.GameWorld;

/// <summary>
/// This patch makes sure that when the <see cref="BotsController">BotsController</see> is activated, it also activates in SAIN's <see cref="GameWorldComponent">GameWorldComponent</see>
/// </summary>
public class GetBotControllerPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotsController), nameof(BotsController.Init));
    }

    [PatchPostfix]
    public static void Patch(BotsController __instance)
    {
#if SPT5
        // SPT 5.0: SAIN's world init may not have run yet (its GameWorld hook is inlined; see AddGameWorldPatch).
        AddGameWorldPatch.Poll();
        if (ModDetection.ProjectFikaLoaded && ModDetection.FikaInterop.IsClient())
        {
            return;
        }

#endif
        GameWorldComponent gameWorld = GameWorldComponent.Instance;
        if (gameWorld == null)
        {
            Logger.LogError("gameWorld Null");
            return;
        }

        gameWorld.Activate(__instance);
    }
}
