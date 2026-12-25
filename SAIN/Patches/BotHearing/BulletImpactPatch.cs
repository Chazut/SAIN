using System.Reflection;
using EFT.Ballistics;
using HarmonyLib;
#if !SPT5
using SAIN.Components;
using SPT.Reflection.Patching;
using Systems.Effects;
#endif

#if SPT5
using Il2CppSystems.Effects; // SPT 5.0: interop prefixes game namespaces that start with "System"
using SAIN.Components;
using SPTushonka.Reflection.Patching;

#endif
namespace SAIN.Patches.BotHearing;

/// <summary>
/// This patch allows bots to hear if a bullet has impacted nearby
/// </summary>
public class BulletImpactPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(EffectsCommutator), nameof(EffectsCommutator.PlayHitEffect));
    }

    [PatchPostfix]
    public static void PatchPostfix(Shot info)
    {
        if (BotManagerComponent.Instance != null)
        {
            BotManagerComponent.Instance.BotHearing.BulletImpacted(info);
        }
    }
}
