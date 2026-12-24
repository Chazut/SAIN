using System.Reflection;
using EFT;
using EFT.Interactive;
using HarmonyLib;
using SAIN.Components;
using SPTushonka.Reflection.Patching;

namespace SAIN.Patches.GameWorld;

public sealed class TacticalDoorBreachPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BreachDoorState), nameof(BreachDoorState.ExecuteDoorInteraction));
    }

    [PatchPrefix]
    private static void Before(WorldInteractiveObject interactive, out bool __state)
    {
        __state = GameIdentity.Cast<Door>(interactive) is { IsBroken: false };
    }

    [PatchPostfix]
    private static void After(WorldInteractiveObject interactive, InteractionResult interactionResult, Player user, bool __state)
    {
        if (
            __state
            && interactionResult?.InteractionType == EInteractionType.Breach
            && GameIdentity.Cast<Door>(interactive) is { IsBroken: true } door
        )
        {
            user?.AIData?.BotOwner?.GetComponent<BotComponent>()?.DoorOpener?.ObserveTacticalBreach(door);
        }
    }
}
