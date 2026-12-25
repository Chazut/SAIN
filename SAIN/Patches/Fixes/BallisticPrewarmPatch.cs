#if SPT5
using System.Reflection;
using Comfort.Common;
using RaidWorld = EFT.GameWorld;
using EFT.Ballistics;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace SAIN.Patches.Fixes;

// During InitLevel on SPT 5 the prewarmer runs on the new world before registration.
// Shot.Init resolves its shooter's bridge through the singleton even for the dummy shot.
internal sealed class BallisticPrewarmPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BallisticCalculatorPrewarmer), nameof(BallisticCalculatorPrewarmer.SimulateShot));
    }

    [PatchPrefix]
    internal static void Begin(BallisticCalculatorPrewarmer __instance, out RaidWorld __state)
    {
        __state = null;
        if (Singleton<RaidWorld>.Instantiated || Singleton<RaidWorld>.Instance is not null)
        {
            return;
        }

        var owner = __instance.GetComponent<RaidWorld>();
        if (owner != null)
        {
            Singleton<RaidWorld>.Create(owner);
            __state = owner;
        }
    }

    // Harmony also runs this on failure. TryRelease only releases the matching instance.
    [PatchFinalizer]
    internal static void End(RaidWorld __state)
    {
        if (__state is not null && Singleton<RaidWorld>.Instance == __state)
        {
            Singleton<RaidWorld>.TryRelease(__state);
        }
    }
}
#endif
