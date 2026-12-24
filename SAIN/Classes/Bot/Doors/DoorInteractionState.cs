using EFT.GlobalEvents;
using EFT.Interactive;

namespace SAIN.SAINComponent.Classes.Mover;

internal static class DoorInteractionState
{
    internal static WorldInteractiveObject.InteractionState Current(Door door)
    {
        return door._interaction;
    }

    internal static bool TryFinish(Door door, EDoorState target, float angle)
    {
        var current = Current(door);
        if (current == null || door._previousInteraction == null)
        {
            return false;
        }

        // Break a stalled interpolation before changing the physical leaf, or it overwrites the correction next frame.
        current.Break = true;
        current.ResultState = target;
        current.ResultAngle = angle;
        door.DoorState = target;
        if (!current.Break || current.ResultState != target || !GameIdentity.Same(current, Current(door)))
        {
            return false;
        }

        door.CurrentAngle = angle;
        var previous = door._previousInteraction;
        previous.SetEndData(current);
        GlobalEventsController.CreateEvent<InteractiveObjectInteractionResultEvent>().Invoke(door, door.DoorState);
        return true;
    }
}
