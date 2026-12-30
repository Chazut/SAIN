Scene.Verify();

internal partial class Scene
{
    private static readonly List<string> _failed = [];
    private static int _checks;

    private static void Check(bool ok, string label)
    {
        _checks++;
        if (!ok)
        {
            _failed.Add(label);
        }
    }

    internal static void Verify()
    {
        VerifySurgery();
        VerifyStims();
        VerifyUnseenEnemy();
        if (_failed.Count > 0)
        {
            throw new Exception($"{_failed.Count} of {_checks} failed: {string.Join("; ", _failed)}");
        }

        Console.WriteLine($"Self actions and never seen enemies: {_checks} checks passed");
    }

    private static void VerifySurgery()
    {
        // An enemy 40 m away keeps the area unsafe for the whole minute
        var enemy = new Enemy { TimeSinceSeen = 100, TimeSinceLastKnownUpdated = 100, PathLength = 40 };
        var bot = new Scene { KitReady = true, GoalEnemy = enemy, KnownEnemies = [enemy] };
        int changes = 0;
        for (Time.time = 10; Time.time < 70; Time.time += .1f)
        {
            var before = bot.CurrentSelfAction;
            changes += bot.Decide() == before ? 0 : 1;
        }

        Check(changes == 0, "surgery is not picked and dropped over and over near an enemy");

        enemy.PathLength = 90;
        Time.time += 3;
        Check(bot.Decide() == ESelfActionType.Surgery, "surgery starts once the area is clear");
        Time.time += 5;
        Check(bot.Decide() == ESelfActionType.Surgery, "surgery goes on while it stays clear");
        enemy.IsVisible = true;
        Time.time += .2f;
        Check(bot.Decide() == ESelfActionType.None, "surgery stops for a visible enemy");
    }

    private static void VerifyStims()
    {
        foreach (bool bleeding in new[] { false, true })
        {
            // The bot runs for cover and never gets there, so the stim has to come when the wait is over
            var (bot, start) = StartStim(bleeding);
            float ready = -1;
            for (Time.time = start + .1f; Time.time < start + 12 && ready < 0; Time.time += .1f)
            {
                if (bot.Decide() != ESelfActionType.Stims)
                {
                    break;
                }

                ready = bot.ReadyForMeds() ? Time.time : -1;
            }

            Check(ready > 0 && ready - start >= bot.CoverWaitLimit, $"the stim outlasts the wait for cover, bleeding={bleeding}");

            bot.Stimulators.Using = true;
            Time.time += .1f;
            float used = Time.time;
            Check(bot.Decide() == ESelfActionType.Stims, "keep the decision while the stim is used");
            bot.Stimulators.Using = false;
            bot.StimDue = false;
            Time.time = used + 2.9f;
            Check(bot.Decide() == ESelfActionType.Stims, "a used stim keeps its three seconds");
            Time.time = used + 3.1f;
            Check(bot.Decide() == ESelfActionType.None, "a used stim ends after three seconds");
        }

        var (stuck, begin) = StartStim(false);
        Time.time = begin + .1f;
        stuck.Decide();
        Time.time = begin + 9.3f;
        Check(stuck.Decide() == ESelfActionType.None, "a stim that never starts is given up and not picked again at once");
    }

    private static (Scene, float) StartStim(bool bleeding)
    {
        Time.time += 100;
        var enemy = new Enemy { TimeSinceSeen = 10, TimeSinceLastKnownUpdated = 10 };
        var bot = new Scene { StimDue = true, HeavyBleeding = bleeding, GoalEnemy = enemy, KnownEnemies = [enemy] };
        Check(bot.Decide() == ESelfActionType.Stims, "the stim is picked");
        bot._waitStartTime = Time.time;
        return (bot, Time.time);
    }

    private static void VerifyUnseenEnemy()
    {
        Check(CheckReloadByAmmoRemaining(Enemy.OnlyHeard(10), .7f), "reload with a far enemy that was only heard");
        Check(!CheckReloadByAmmoRemaining(Enemy.OnlyHeard(1), .7f), "no reload right after it was heard");
        var shooter = Enemy.OnlyHeard(10);
        shooter.ShotAtMe = true;
        Check(CheckReloadByAmmoRemaining(shooter, .1f), "reload a near empty gun after an unseen enemy fired");
        Check(!CheckReloadByAmmoRemaining(new Enemy { TimeSinceSeen = 1, TimeSinceLastKnownUpdated = 1 }, .1f), "no reload right after it was seen");

        var bot = new Scene();
        Check(bot.ShallFirstAidCheckEnemy(Enemy.OnlyHeard(6)), "heal with a far enemy that was only heard");
        Check(!bot.ShallFirstAidCheckEnemy(Enemy.OnlyHeard(4)), "no heal right after it was heard");
        Check(!bot.ShallFirstAidCheckEnemy(new Enemy { TimeSinceSeen = 4, TimeSinceLastKnownUpdated = 6 }), "no heal right after it was seen");

        bot.GoalEnemy = Enemy.OnlyHeard(20);
        Check(!bot.WantToKick(), "no door is kicked for an enemy that was only heard");
        Check(!bot.TauntEnemy(), "no taunt at an enemy that was only heard");
        Check(bot.HasActiveThreat() && !bot.ExtractFromInjury(), "an enemy heard 20 s ago still holds up an extraction");
        bot.said = 0;
        bot.enemyHeard(new EnemyPlace(), bot.GoalEnemy, SAINSoundType.FootStep);
        Check(bot.said == 1, "call out a noise from an enemy that was only heard");
        bot.GoalEnemy = Enemy.OnlyHeard(40);
        Check(!bot.HasActiveThreat() && bot.ExtractFromInjury(), "an enemy heard 40 s ago does not");

        bot.GoalEnemy = new Enemy { TimeSinceSeen = 2, TimeSinceLastKnownUpdated = 2 };
        Check(bot.WantToKick() && bot.TauntEnemy() && bot.HasActiveThreat(), "a recent sighting counts as before");
        Time.time += 10;
        bot.said = 0;
        bot.enemyHeard(new EnemyPlace(), bot.GoalEnemy, SAINSoundType.FootStep);
        Check(bot.said == 0, "no noise call with an enemy in recent sight");
    }
}
