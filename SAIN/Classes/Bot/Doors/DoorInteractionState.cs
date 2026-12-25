using EFT.GlobalEvents;
using EFT.Interactive;
#if !SPT5
using System.Reflection;
using HarmonyLib;
#endif

namespace SAIN.SAINComponent.Classes.Mover;

internal static class DoorInteractionState
{
#if !SPT5
    private static readonly FieldInfo _interaction = AccessTools.Field(typeof(WorldInteractiveObject), "_interaction");
    private static readonly FieldInfo _previous = AccessTools.Field(typeof(WorldInteractiveObject), "_previousInteraction");

#endif
    internal static WorldInteractiveObject.InteractionState Current(Door door)
    {
#if SPT5
        return door._interaction;
#else
        return (WorldInteractiveObject.InteractionState)_interaction.GetValue(door);
#endif
    }

    internal static bool TryFinish(Door door, EDoorState target, float angle)
    {
        var current = Current(door);
#if SPT5
        if (current == null || door._previousInteraction == null)
        {
            return false;
        }

#endif
        // Break a stalled interpolation before changing the physical leaf, or it overwrites the correction next frame.
        current.Break = true;
        current.ResultState = target;
        current.ResultAngle = angle;
        door.DoorState = target;
#if SPT5
        if (!current.Break || current.ResultState != target || !GameIdentity.Same(current, Current(door)))
#else
        if (!current.Break || current.ResultState != target || !ReferenceEquals(current, Current(door)))
#endif
        {
            return false;
        }

        door.CurrentAngle = angle;
#if SPT5
        var previous = door._previousInteraction;
#else
        var previous = (WorldInteractiveObject.InteractionState)_previous.GetValue(door);
#endif
        previous.SetEndData(current);
        GlobalEventsController.CreateEvent<InteractiveObjectInteractionResultEvent>().Invoke(door, door.DoorState);
        return true;
    }
}
