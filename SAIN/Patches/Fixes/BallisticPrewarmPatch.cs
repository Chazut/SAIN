#if SPT5
using System.Reflection;
using Comfort.Common;
using RaidWorld = EFT.GameWorld;
using EFT.Ballistics;
using EFT.InventoryLogic;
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

    // The raid's shot handler reads the caliber of the finished shot, and the dummy round has none.
    [PatchPostfix]
    internal static void NameCaliber(Shot __result)
    {
        var round = __result?.Ammo?.Template?.TryCast<AmmoTemplate>();
        if (round != null && string.IsNullOrEmpty(round.Caliber))
        {
            round.Caliber = "Caliber556x45NATO";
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
