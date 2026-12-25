using System.Reflection;
using HarmonyLib;
using SAIN.Components;
#if SPT5
using SPTushonka.Reflection.Patching;
#else
using SPT.Reflection.Patching;
#endif

namespace SAIN.Patches.GameWorld;

public sealed class DisposeGameWorldPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(EFT.GameWorld), nameof(EFT.GameWorld.Dispose));
    }

    [PatchPrefix]
    public static void Prefix(EFT.GameWorld __instance)
    {
        // EFT's static OnDispose event has no sender and EFT clears its subscribers after each raid.
#if SPT5
        if (__instance.TryGetComponent<GameWorldComponent>(out var component) && GameIdentity.Same(component.GameWorld, __instance))
#else
        if (__instance.TryGetComponent<GameWorldComponent>(out var component) && ReferenceEquals(component.GameWorld, __instance))
#endif
        {
            component.DestroyComponent();
        }
    }
#if SPT5

    [PatchPostfix]
    public static void Postfix()
    {
        if (GameWorldComponent.Instance == null)
        {
            BigBrainHandler.RaidEnded();
        }
    }
}
#else
}
#endif
