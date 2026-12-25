using EFT;
using SAIN.Components;
using SAIN.SAINComponent.Classes.EnemyClasses;
using UnityEngine;

namespace SAIN.SAINComponent.Classes.Memory;

public class SAINMemoryClass : BotComponentClassBase
{
    public IPlayer LastUnderFireSource { get; private set; }
    public Enemy LastUnderFireEnemy { get; private set; }
    public Vector3 UnderFireFromPosition { get; set; }

    public SAINExtract Extract { get; } = new SAINExtract();
    public HealthTracker Health { get; private set; }
    public LocationTracker Location { get; private set; }

    public SAINMemoryClass(BotComponent sain)
        : base(sain)
    {
        TickRequirement = ESAINTickState.OnlyNoSleep;
        Health = new HealthTracker(sain);
        Location = new LocationTracker(sain);
    }

    public override void Init()
    {
        Bot.EnemyController.Events.OnEnemyRemoved += clearEnemy;
        base.Init();
    }

    public override void ManualUpdate()
    {
        Health.ManualUpdate();
        Location.ManualUpdate();
        checkResetUnderFire();
        base.ManualUpdate();
    }

    public override void Dispose()
    {
        Bot.EnemyController.Events.OnEnemyRemoved -= clearEnemy;
        base.Dispose();
    }

    public void SetUnderFire(Enemy enemy, Vector3 position)
    {
        if (
            enemy?.EnemyPlayer == null
            || !float.IsFinite(position.sqrMagnitude)
            || BotOwner == null
            || BotOwner.IsDead
            || enemy.EnemyPlayer is EFT.Player p && (p == null || p.Transform?.Original == null)
        )
        {
            return;
        }

        try
        {
            BotOwner.Memory.SetUnderFire(enemy.EnemyPlayer);
        }
        catch { }

        LastUnderFireSource = enemy.EnemyPlayer;
        UnderFireFromPosition = position;
        LastUnderFireEnemy = enemy;
    }

    private void clearEnemy(string profileId, Enemy enemy)
    {
        if (LastUnderFireEnemy == enemy)
        {
            LastUnderFireEnemy = null;
            resetUnderFire();
        }
    }

    private void checkResetUnderFire()
    {
        if (_nextCheckDeadTime < Time.time)
        {
            _nextCheckDeadTime = Time.time + 0.5f;
            resetUnderFire();
        }
    }

    private void resetUnderFire()
    {
        if (BotOwner.Memory.IsUnderFire && (LastUnderFireSource == null || LastUnderFireSource.HealthController.IsAlive == false))
        {
            //Reset the UnderFireTime
#if SPT5
            // SPT 5.0: 4.1's float_4 was the under-fire end time (IsUnderFire => float_4 > Time.time). On 1.3.5 the
            // matching field looks like _lastUnderFireTimeEnd. Unproven: check IsUnderFire drops after this in game.
            BotOwner.Memory._lastUnderFireTimeEnd = Time.time;
#else
            BotOwner.Memory.float_4 = Time.time;
#endif
        }
    }

    private float _nextCheckDeadTime;
}
