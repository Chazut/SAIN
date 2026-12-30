using EFT;
using SAIN.Preset.Shared.GlobalSettings.Categories.Look;
using SAIN.SAINComponent.Classes.EnemyClasses;
using UnityEngine;

namespace SAIN.SAINComponent.Classes;

public static class SAINNotLooking
{
    private static LookSettings Settings
    {
        get { return SAINPlugin.LoadedPreset.GlobalSettings.Look; }
    }

    /// <summary>
    /// Extra spread in meters while the enemy looks away, for the first seconds a bot has them in sight.
    /// </summary>
    public static float GetSpreadIncrease(Enemy enemy)
    {
        if (
            Settings.NotLooking.NotLookingToggle
            && enemy != null
            && !enemy.IsAI
            && enemy.IsVisible
            && Time.time - enemy.Vision.VisibleStartTime <= Settings.NotLooking.NotLookingTimeLimit
            && LooksAway(enemy.EnemyPlayer, enemy.BotOwner)
        )
        {
            return Settings.NotLooking.NotLookingAccuracyAmount;
        }

        return 0f;
    }

    public static float GetVisionSpeedDecrease(EnemyInfo enemyInfo)
    {
        if (Settings.NotLooking.NotLookingToggle && CheckIfPlayerNotLooking(enemyInfo))
        {
            return Settings.NotLooking.NotLookingVisionSpeedModifier;
        }

        return 1f;
    }

    private static bool LooksAway(IPlayer player, BotOwner botOwner)
    {
        Vector3 botDir = botOwner.Position - player.Position;
        return Vector3.Angle(botDir, player.LookDirection) >= Settings.NotLooking.NotLookingAngle;
    }

    private static bool CheckIfPlayerNotLooking(EnemyInfo enemyInfo)
    {
        if (enemyInfo == null || enemyInfo.Owner == null)
        {
            return false;
        }

        IPlayer player = enemyInfo.Person;
        if (player == null)
        {
            return false;
        }

        if (
            !enemyInfo.HaveSeenPersonal
            || Time.time - enemyInfo.PersonalSeenTime <= Settings.NotLooking.NotLookingTimeLimit
            || !enemyInfo.IsVisible
        )
        {
            return LooksAway(player, enemyInfo.Owner);
        }

        return false;
    }
}
