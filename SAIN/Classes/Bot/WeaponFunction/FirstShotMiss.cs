namespace SAIN.SAINComponent.Classes.WeaponFunction;

/// <summary>
/// The game's rule that a bot's first shots at an enemy go wide. It counts trigger pulls, so on full auto it would cost a whole burst each time.
/// Only the first round of a burst goes wide, the bot walks the rest onto its target.
/// </summary>
internal static class FirstShotMiss
{
    private const float MID_BURST = 0.25f;

    internal static bool Applies(bool enabled, float timeSinceShot) => enabled && timeSinceShot > MID_BURST;
}
