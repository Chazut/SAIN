using System.Reflection;
using EFT;
using EFT.Interactive;
using HarmonyLib;
using SAIN.Components;
#if SPT5
using SPTushonka.Reflection.Patching;
#else
using SPT.Reflection.Patching;
#endif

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
#if SPT5
        __state = GameIdentity.Cast<Door>(interactive) is { IsBroken: false };
#else
        __state = interactive is Door door && !door.IsBroken;
#endif
    }

    [PatchPostfix]
    private static void After(WorldInteractiveObject interactive, InteractionResult interactionResult, Player user, bool __state)
    {
#if SPT5
        if (
            __state
            && interactionResult?.InteractionType == EInteractionType.Breach
            && GameIdentity.Cast<Door>(interactive) is { IsBroken: true } door
        )
#else
        if (__state && interactionResult.InteractionType == EInteractionType.Breach && interactive is Door { IsBroken: true } door)
#endif
        {
            user?.AIData?.BotOwner?.GetComponent<BotComponent>()?.DoorOpener?.ObserveTacticalBreach(door);
        }
    }
}
