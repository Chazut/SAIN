using System;
using EFT.Interactive;
using UnityEngine;
#if SPT5
using Il2CppInterop.Runtime.InteropTypes.Arrays;
#endif

namespace SAIN.SAINComponent.Classes.Mover;

internal static class DoorPanelClearance
{
    // Physics queries run on Unity's main thread. Do not retain world colliders between queries.
#if SPT5
    private static readonly Il2CppReferenceArray<Collider> _panels = new(32);
#else
    private static readonly Collider[] _panels = new Collider[32];
#endif

    internal static bool CanStandAt(Door door, Vector3 feet)
    {
        if (door == null)
        {
            return false;
        }

        var colliders = DoorSwingSpace.LivePanels(door);
        if (colliders.Count > 16)
        {
            return false;
        }

        float bottom = float.PositiveInfinity;
        foreach (var panel in colliders)
        {
            bottom = Math.Min(bottom, panel.bounds.min.y);
        }

        return Math.Abs(feet.y - bottom) <= .6f && IsClear(feet);
    }

    internal static bool IsClear(Vector3 feet)
    {
        if (!float.IsFinite(feet.x) || !float.IsFinite(feet.y) || !float.IsFinite(feet.z))
        {
            return false;
        }

        var settings = SAINPlugin.LoadedPreset.GlobalSettings.General.Doors;
        if (!settings.CheckLiveDoorPanels)
        {
            return true;
        }

        int count = 0;
        try
        {
            count = Physics.OverlapCapsuleNonAlloc(
                feet + Vector3.up * .4f,
                feet + Vector3.up * 1.45f,
                settings.DoorPanelClearance,
                _panels,
                (int)LayersMaskController.PlayerStaticCollisionsMask,
                QueryTriggerInteraction.Ignore
            );
            if (count >= _panels.Length)
            {
                return false;
            }

            for (int i = 0; i < count; i++)
            {
                if (_panels[i] != null && _panels[i].GetComponentInParent<Door>() != null)
                {
                    return false;
                }
            }

            return true;
        }
#if SPT5
        catch (Il2CppInterop.Runtime.Il2CppException)
#else
        catch (UnityException)
#endif
        {
            return false;
        }
        finally
        {
#if SPT5
            for (int i = 0; i < count; i++)
            {
                _panels[i] = null;
            }
        }
    }
}
#else
            Array.Clear(_panels, 0, _panels.Length);
        }
    }
}
#endif
