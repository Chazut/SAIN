using SAIN.SAINComponent.Classes.EnemyClasses;
using UnityEngine;

namespace SAIN.Components.BotComponentSpace.Classes.EnemyClasses;

public class EnemyKnownChecker(EnemyData enemyData)
{
    private readonly Enemy Enemy = enemyData.Enemy;

    public void Init(BotComponent bot)
    {
        bot.BotActivation.BotActiveToggle.OnToggle += BotStateChanged;
    }

    public void TickEnemy(float currentTime, float forgetEnemyTime, bool botSearching)
    {
        bool enemyKnown = ShallKnowEnemy(currentTime, forgetEnemyTime, botSearching);
        SetEnemyKnown(enemyKnown, currentTime);
    }

    public void Dispose(BotComponent bot)
    {
        bot.BotActivation.BotActiveToggle.OnToggle -= BotStateChanged;
    }

    private void BotStateChanged(bool botActive)
    {
        if (!botActive)
        {
            SetEnemyKnown(false, Time.time);
        }
    }

    public void SetEnemyKnown(bool enemyKnown, float currentTime)
    {
        Enemy.Events.OnEnemyKnownChanged.CheckToggle(enemyKnown, currentTime);
    }

    private bool ShallKnowEnemy(float currentTime, float forgetEnemyTime, bool searching)
    {
        if (!Enemy.IsEnemyActive(Enemy))
        {
            return false;
        }

        var places = Enemy.KnownPlaces;
        if (places.LastKnownPlace == null)
        {
            //if (Enemy.EnemyKnown)
            //    Logger.LogDebug("enemy null lastknown");
            return false;
        }

        float timeSinceUpdate = currentTime - places.TimeLastKnownUpdated;

        //if (Enemy.EnemyKnown && Enemy.EnemyPlayer.IsYourPlayer)
        //    Logger.LogDebug($"timesince update [{timeSinceUpdate}]");

        if (timeSinceUpdate > LAST_KNOWN_TIME_UPDATE_UPPER_LIMIT)
        {
            //if (Enemy.EnemyKnown)
            //    Logger.LogDebug("enemy forgotten becuz update too long");

            return false;
        }

        // SPT 5.0 [own change 2026-12-17, not upstream]: let go of a far enemy that never comes closer (see FarAndNotClosing)
        if (!searching && FarAndNotClosing(currentTime))
        {
            return false;
        }

        if (timeSinceUpdate <= forgetEnemyTime)
        {
            return true;
        }

        if (searching && BotIsSearchingForMe())
        {
            return true;
        }

        //if (Enemy.EnemyKnown)
        //    Logger.LogDebug($"enemy forgotten. timesinceupdate: {timeSinceUpdate} forgetenemytime: {Bot.Info.ForgetEnemyTime}");

        return false;
    }

    private const float LAST_KNOWN_TIME_UPDATE_UPPER_LIMIT = 400f;

    // SPT 5.0 [own change 2026-12-17, not upstream]. Reserve test raid: three scavs held cover for 4-6 minutes against a
    // PMC 140-160 m away who never came closer. Each brief glimpse of him renewed the last known place, so he was never
    // forgotten and the bots stood still in SeekCover instead of going back to patrol. An enemy is let go once it has
    // been, for FAR_ENEMY_GIVE_UP_SEC in a row, over FAR_ENEMY_DISTANCE away, out of sight and not shooting at the bot.
    // Seeing it again, it closing in or it shooting at the bot restarts the timer. Bots searching for it are left alone.
    private const float FAR_ENEMY_DISTANCE = 100f;
    private const float FAR_ENEMY_GIVE_UP_SEC = 60f;
    private float _lastNearOrThreat = -1f;

    private bool FarAndNotClosing(float currentTime)
    {
        if (_lastNearOrThreat < 0f
            || Enemy.RealDistance <= FAR_ENEMY_DISTANCE
            || Enemy.IsVisible
            || Enemy.Status.ShotAtMeRecently)
        {
            _lastNearOrThreat = currentTime;
            return false;
        }
        return currentTime - _lastNearOrThreat > FAR_ENEMY_GIVE_UP_SEC;
    }

    public bool BotIsSearchingForMe()
    {
        if (Enemy.Events.OnSearch.Value)
        {
            return !Enemy.KnownPlaces.SearchedAllKnownLocations;
        }
        return false;
    }
}
