namespace SAIN.SAINComponent.Classes.EnemyClasses;

internal static class InitialSight
{
    // Unaware PMCs notice a clear first contact at 40% of the full rate.
    // Scale the rate, never the elapsed time or the gun.
    private const float PmcRate = 0.4f;

    internal static float AdjustDelay(float delay, bool isPmc, bool seen, bool alerted)
    {
        return isPmc && !seen && !alerted ? delay / PmcRate : delay;
    }
}
