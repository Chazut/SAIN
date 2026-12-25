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
/// This patch makes sure that whenever a new bot is activated, that bot is also activated in SAIN
/// </summary>
public class ActivateBotComponentPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
#if SPT5
        return AccessTools.Method(typeof(BotOwner), nameof(BotOwner.Activate)); // SPT 5.0: 4.1 method_10 (activates the bot's sub-systems, called once from FixedUpdate);
#else
        return AccessTools.Method(typeof(BotOwner), nameof(BotOwner.method_10));
#endif
    }

    [PatchPostfix]
    public static void PatchPostfix(ref BotOwner __instance)
    {
        var component = __instance.GetComponent<BotComponent>();

        if (component != null)
        {
            component.Activate(__instance);
        }
    }
}
