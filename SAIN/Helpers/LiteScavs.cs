namespace SAIN.Helpers;

/// <summary>
/// Plain statics mirrored from the BepInEx config so hot paths don't walk ConfigEntry chains.
/// </summary>
public static class LiteScavs
{
    public static bool Enabled = true;

    // Unknown, unseen AI enemies of a scav only need bookkeeping a few times a second.
    public const float IDLE_AI_ENEMY_TICK = 0.25f;

    // NavMesh samples per heard sound (others get 20, each with a path calc).
    public const int HEARING_DISPERSION_TRIES = 5;

    // Every Nth pass of the enemy place and direction jobs.
    public const int PLACE_JOB_STRIDE = 3;
    public const int DIRECTION_JOB_STRIDE = 3;
}
