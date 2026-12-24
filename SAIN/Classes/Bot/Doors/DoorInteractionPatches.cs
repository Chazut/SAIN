using System.Reflection;
using EFT.Interactive;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace SAIN.SAINComponent.Classes.Mover;

internal sealed class NewDoorInteractionPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        // IL2CPP inlines the parameterless overload into this call.
        return AccessTools.Method(typeof(WorldInteractiveObject), nameof(WorldInteractiveObject.LockForInteractionAs));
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
