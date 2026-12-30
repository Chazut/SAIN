using UnityEngine;

namespace SAIN.SAINComponent.Classes.WeaponFunction;

internal static class ContactAimPoint
{
    // The game moves a bot's bullets with drag but no gravity (TrajectoryCalculator.NextForBot). So lead a moving target and never lift the aim,
    // otherwise a chest shot at range goes for the head.
    internal static Vector3 Calculate(Vector3 muzzle, Vector3 target, Vector3 velocity, float speed)
    {
        if (velocity.sqrMagnitude == 0f || !float.IsFinite(speed) || speed <= 0f)
        {
            return target;
        }

        return target + velocity * ((target - muzzle).magnitude / speed);
    }
}
