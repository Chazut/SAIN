using UnityEngine;

namespace SAIN.Helpers;

// A friend who stands at the muzzle, or beside a long barrel, is no longer in front of it. So the lane starts at the shooter's body.
internal static class FireLane
{
    private const float MaxReach = 1.5f;
    private const float MinDistance = 0.3f;
    private const float BesideBarrelRadius = 0.45f;

    // How far the muzzle is in front of the body
    public static float BarrelReach(Vector3 body, Vector3 firePort, Vector3 direction)
    {
        body.y = firePort.y;
        return Mathf.Clamp(Vector3.Dot(firePort - body, direction), 0f, MaxReach);
    }

    // point is measured from the start of the lane, and distance includes the reach.
    public static bool Blocks(Vector3 point, Vector3 direction, float distance, float reach, float radius)
    {
        float along = Vector3.Dot(point, direction);
        if (along < MinDistance || along > distance)
        {
            return false;
        }

        // Narrower beside the barrel, so that squadmates shoulder to shoulder can both fire
        if (along < reach + MinDistance)
        {
            radius = Mathf.Min(radius, BesideBarrelRadius);
        }

        return (point - direction * along).sqrMagnitude < radius * radius;
    }
}
