using System.Reflection;
using EFT.Interactive;
using HarmonyLib;
#if SPT5
using SPTushonka.Reflection.Patching;
#else
using SPT.Reflection.Patching;
#endif

namespace SAIN.SAINComponent.Classes.Mover;

internal sealed class NewDoorInteractionPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
#if SPT5
        // IL2CPP inlines the parameterless overload into this call.
        return AccessTools.Method(typeof(WorldInteractiveObject), nameof(WorldInteractiveObject.LockForInteractionAs));
#else
        return AccessTools.Method(typeof(WorldInteractiveObject), "LockForInteraction");
#endif
    }

    [PatchPrefix]
    public static void Prefix(WorldInteractiveObject __instance)
    {
        DoorOpener.AdvanceDoorGeneration(__instance);
    }
}

internal sealed class SmoothDoorMotionPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(WorldInteractiveObject), "InitializeSmoothOpenInteraction");
    }

    [PatchPrefix]
    public static void Prefix(WorldInteractiveObject __instance)
    {
        DoorOpener.AdvanceDoorGeneration(__instance);
    }
}
