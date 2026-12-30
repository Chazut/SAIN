using SAIN.SAINComponent.Classes.EnemyClasses;
using UnityEngine;

namespace SAIN.Components.BotComponentSpace.Classes.EnemyClasses;

public partial class EnemyKnownChecker(EnemyData enemyData)
{
    private readonly Enemy Enemy = enemyData.Enemy;

    private bool _searchWatchUsed;

    public void Init(BotComponent bot)
    {
        bot.BotActivation.BotActiveToggle.OnToggle += BotStateChanged;
    }

    public void TickEnemy(float currentTime, float forgetEnemyTime, bool botSearching)
    {
        bool watching =
            Enemy.EnemyKnown
            && ReferenceEquals(Enemy.Bot.GoalEnemy, Enemy)
            && Enemy.Bot.Squad?.SquadInfo?.Siege.RetainsContact(Enemy.Bot, Enemy.EnemyProfileId, currentTime) == true;
        bool enemyKnown = ShallKnowEnemy(currentTime, forgetEnemyTime, botSearching, watching);
        if (enemyKnown && !watching && Enemy.Bot.Decision.EnemyDecisions.LeaveQuietly(Enemy))
        {
            enemyKnown = false;
        }

        // An unknown contact cannot start a search. Reset the monitors once on
        // transition instead of clearing seven structs every frame for every pair.
        bool monitor = enemyKnown && !watching;
        LastSearchRelease = monitor ? CheckTacticalSearch(currentTime) : null;
        if (!monitor && _searchWatchUsed)
        {
            ClearSearchWatch();
        }

        _searchWatchUsed = monitor;
        bool released = LastSearchRelease != null && Enemy.Events.OnEnemyKnownChanged.Value;
        _knownLastTick = enemyKnown && LastSearchRelease == null;
        SetEnemyKnown(_knownLastTick, currentTime);
        if (released)
        {
            Enemy.Bot.Search.Decider.ReportTacticalSearch(Enemy, LastSearchRelease, 0f, 0f);
        }
    }

    private bool _knownLastTick;

    public void Dispose(BotComponent bot)
    {
        bot.BotActivation.BotActiveToggle.OnToggle -= BotStateChanged;
    }

    private void BotStateChanged(bool botActive)
    {
        if (!botActive)
        {
            ClearSearchWatch();
            _searchWatchUsed = false;
            _knownLastTick = false;
            SetEnemyKnown(false, Time.time);
        }
    }

    public void SetEnemyKnown(bool enemyKnown, float currentTime)
    {
        Enemy.Events.OnEnemyKnownChanged.CheckToggle(enemyKnown, currentTime);
    }

    private bool ShallKnowEnemy(float currentTime, float forgetEnemyTime, bool searching, bool watching)
    {
        var places = Enemy.KnownPlaces;
        if (places.LastKnownPlace == null || !Enemy.IsEnemyActive(Enemy))
        {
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

#if SPT5
        // SPT 5.0 [own change 2026-12-17, not upstream]: let go of a far enemy that never comes closer (see FarAndNotClosing)
        if (watching || (searching && BotIsSearchingForMe()))
        {
            FarGivenUp = false;
        }
        else if (FarAndNotClosing(currentTime))
        {
            return false;
        }

#endif
        if (watching || timeSinceUpdate <= forgetEnemyTime)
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

#if SPT5
    // SPT 5.0 [own change 2026-12-17, not upstream]. Reserve test raid: three scavs held cover for 4-6 minutes against a
    // PMC 140-160 m away who never came closer. Each brief glimpse of him renewed the last known place, so he was never
    // forgotten and the bots stood still in SeekCover instead of going back to patrol. An enemy is let go once it has
    // been, for FAR_ENEMY_GIVE_UP_SEC in a row, over FAR_ENEMY_DISTANCE away, out of sight and not shooting at the bot.
    // Seeing it again, it closing in or it shooting at the bot restarts the timer. Bots searching for it are left alone.
    private const float FAR_ENEMY_DISTANCE = 100f;
    private const float FAR_ENEMY_GIVE_UP_SEC = 60f;
    private FarEnemyGiveUp _farGiveUp = new();

    // While this is set, new information about the enemy must not make it known: the next tick would only drop it again.
    // Letting go clears the enemy's places, so it has to outlast the ticks without one.
    internal bool FarGivenUp { get; private set; }

    private bool FarAndNotClosing(float currentTime)
    {
        return FarGivenUp = _farGiveUp.ShallGiveUp(
            currentTime,
            _knownLastTick,
            Enemy.KnownPlaces.TimeLastKnownUpdated,
            Enemy.RealDistance <= FAR_ENEMY_DISTANCE || Enemy.IsVisible || Enemy.Status.ShotAtMeRecently,
            FAR_ENEMY_GIVE_UP_SEC
        );
    }

#endif
    public bool BotIsSearchingForMe()
    {
        if (Enemy.Events.OnSearch.Value)
        {
            return !Enemy.KnownPlaces.SearchedAllKnownLocations;
        }

        return false;
    }
}
