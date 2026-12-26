#if SPT5
using System;
using UnityEngine;

namespace SAIN.ManagedJobs;

// Unity's Vector3 operators are IL2CPP calls on SPT 5. Keep the per-ray
// arithmetic on the managed side, including each caller's zero-length policy.
internal static class RayGeometry
{
    internal static Vector3 Direction(Vector3 origin, Vector3 target, out float distance, float threshold = 0f, float fallbackZ = 0f)
    {
        float x = target.x - origin.x;
        float y = target.y - origin.y;
        float z = target.z - origin.z;
        distance = MathF.Sqrt(x * x + y * y + z * z);
        Vector3 direction = default;
        if (distance > threshold)
        {
            direction.x = x / distance;
            direction.y = y / distance;
            direction.z = z / distance;
        }
        else
        {
            direction.z = fallbackZ;
        }

        return direction;
    }
}
#endif
