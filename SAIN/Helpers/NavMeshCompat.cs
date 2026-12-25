#if SPT5
using UnityEngine;
using UnityEngine.AI;

namespace SAIN.Helpers;

/// <summary>
/// SPT 5.0: stand-ins for Unity navmesh calls that are dead on this IL2CPP build.
///
/// NavMesh.Raycast is a stripped method the interop restored as managed code ending in the icall
/// "UnityEngine.AI.NavMesh::Raycast_Injected", and that icall is not resolved on this build (runtime scan,
/// 2026-11-29), so calling it throws. NavMesh.SamplePosition is the game's real method, so the raycast is rebuilt
/// from it: walk the segment in short steps and stop at the first step that has no navmesh under it.
/// It is an approximation of Unity's walkability raycast (it checks for navmesh along the line, not edge crossings),
/// with the same contract: true and the last good point when blocked, false when the whole line is on the navmesh.
/// </summary>
public static class NavMeshCompat
{
    private const float STEP = 0.5f;
    private const int MAX_STEPS = 40;
    private const float SAMPLE_RADIUS = 1f;
    private const float MAX_HORIZONTAL_OFFSET_SQR = 0.3f * 0.3f;

    public static bool Raycast(Vector3 sourcePosition, Vector3 targetPosition, out NavMeshHit hit, int areaMask)
    {
        hit = default;
        if (!NavMesh.SamplePosition(sourcePosition, out NavMeshHit start, SAMPLE_RADIUS, areaMask))
        {
            hit.position = sourcePosition;
            hit.distance = 0f;
            hit.hit = true;
            return true;
        }

        Vector3 from = start.position;
        Vector3 delta = targetPosition - from;
        float length = delta.magnitude;
        if (length < 0.01f)
        {
            hit.position = from;
            hit.distance = 0f;
            return false;
        }

        int steps = Mathf.Clamp(Mathf.CeilToInt(length / STEP), 1, MAX_STEPS);
        Vector3 lastGood = from;
        float lastGoodDistance = 0f;
        for (int i = 1; i <= steps; i++)
        {
            float t = (float)i / steps;
            Vector3 point = from + (delta * t);
            if (!NavMesh.SamplePosition(point, out NavMeshHit sample, SAMPLE_RADIUS, areaMask) || !CloseHorizontally(sample.position, point))
            {
                hit.position = lastGood;
                hit.distance = lastGoodDistance;
                hit.hit = true;
                return true;
            }
            lastGood = sample.position;
            lastGoodDistance = length * t;
        }

        hit.position = lastGood;
        hit.distance = length;
        return false;
    }

    private static bool CloseHorizontally(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x;
        float dz = a.z - b.z;
        return (dx * dx) + (dz * dz) <= MAX_HORIZONTAL_OFFSET_SQR;
    }

    /// <summary>
    /// NavMeshPath.GetCornersNonAlloc ends in a missing icall on this build, and a managed array passed to an interop
    /// call is copied, so the game would fill the copy anyway. NavMeshPath.corners is the game's real getter.
    /// Copies the corners into <paramref name="buffer"/>, growing it up to <paramref name="maxCorners"/>.
    /// </summary>
    public static int GetCorners(NavMeshPath path, ref Vector3[] buffer, int maxCorners)
    {
        var corners = path.corners;
        int count = corners?.Length ?? 0;
        if (count > buffer.Length)
        {
            int size = buffer.Length;
            while (size < count && size < maxCorners)
            {
                size *= 2;
            }
            buffer = new Vector3[Mathf.Min(size, maxCorners)];
        }
        count = Mathf.Min(count, buffer.Length);
        for (int i = 0; i < count; i++)
        {
            buffer[i] = corners[i];
        }
        return count;
    }
}
#endif
