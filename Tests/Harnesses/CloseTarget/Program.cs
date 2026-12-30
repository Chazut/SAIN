using SAIN.Components;
using SAIN.Preset.Shared.Enums;
using SAIN.SAINComponent.Classes.Decision;
using SAIN.SAINComponent.Classes.EnemyClasses;

foreach (bool visible in new[] {true,false})
{
    var first = new Enemy { IsVisible = visible };
    first.Path.PathLength = 10;
    var bot = new BotComponent { GoalEnemy = first };
    var known = new EnemyList { first };
    var selection = new DogFightDecisionClass(bot);
    int checks = 0;
    void At(float at, Enemy expected)
    {
        UnityEngine.Time.time = at;
        var selected = selection.CheckShallDogFight(known,out var target);
        if (selected != (expected != null) || target != expected)
            throw new Exception($"Unexpected close target at {at}, visible={visible}");
        checks++;
    }

    At(1,null);
    first.EnemyKnown = true;
    float scan = 1 + (visible ? .1f : .5f);
    At(scan-.001f,null);
    At(scan+.001f,first);
    var alternative = new Enemy { IsVisible=true, EnemyKnown=true };
    known.Add(alternative);
    alternative.Path.PathLength = 6;
    At(2,first); // Exactly 60 percent of the old path.
    alternative.Path.PathLength = 5.99f;
    At(2.249f,first);
    alternative.IsVisible = false;
    At(2.25f,first);
    alternative.IsVisible = true;
    At(2.499f,first);
    At(2.5f,alternative);
    // Rushing or running low on ammo must also end an ongoing dogfight.
    var decision = bot.Decision;
    foreach (var abort in new[] { ECombatDecision.RushEnemy, ECombatDecision.Retreat })
    {
        decision.CurrentCombatDecision = ECombatDecision.None;
        At(3 + (int)abort, alternative);
        decision.CurrentCombatDecision = abort;
        decision.SelfActionDecisions.Low = abort == ECombatDecision.Retreat;
        At(3.1f + (int)abort, null);
        if (selection.DogFightActive)
            throw new Exception($"Dogfight stayed active after {abort}, visible={visible}");
    }
    decision.CurrentCombatDecision = ECombatDecision.None;
    decision.SelfActionDecisions.Low = false;
    Console.WriteLine($"Native close-target scan: {checks} boundaries passed, visible={visible}");
}

{
    // Shot by an enemy the bot never saw
    var shooter = new Enemy { Seen = false, TimeSinceSeen = -1, EnemyKnown = true };
    shooter.Path.PathLength = 10;
    shooter.Status.ShotMeRecently = true;
    var selection = new DogFightDecisionClass(new BotComponent { GoalEnemy = shooter });
    var known = new EnemyList { shooter };
    bool Fights(float at)
    {
        UnityEngine.Time.time = at;
        return selection.CheckShallDogFight(known, out _);
    }

    if (!Fights(100)) throw new Exception("A hit up close starts a dogfight");
    shooter.Status.ShotMeRecently = false;
    shooter.TimeSinceLastKnownUpdated = 3;
    if (!Fights(103)) throw new Exception("The dogfight ended too early");
    shooter.TimeSinceLastKnownUpdated = 5;
    if (Fights(105)) throw new Exception("The dogfight with a never seen enemy did not end");
    Console.WriteLine("Never seen shooter: 3 checks passed");
}

namespace UnityEngine { public static class Time { public static float time; } }
namespace SAIN.Preset.Shared.Enums { public enum ECombatDecision { None, RushEnemy, Retreat, SeekCover } }
namespace SAIN.SAINComponent.Classes.EnemyClasses
{
    public class EnemyList : List<Enemy> { }
    public class Enemy
    {
        public bool EnemyKnown, Seen=true, IsVisible;
        public string EnemyProfileId = Guid.NewGuid().ToString();
        public float TimeSinceSeen, TimeSinceLastKnownUpdated;
        public float TimeSinceSeenOrKnown => Seen ? TimeSinceSeen : TimeSinceLastKnownUpdated;
        public object LastKnownPosition = new();
        public PathInfo Path = new();
        public StatusInfo Status = new();
    }
    public class PathInfo { public float PathLength; }
    public class StatusInfo { public bool ShotMeRecently; }
}
namespace SAIN.Components
{
    public class BotBase(BotComponent bot)
    {
        protected BotComponent Bot => bot;
        protected Owner BotOwner => bot.Owner;
        public virtual void Init() { }
        public virtual void Dispose() { }
    }
    public class BotComponent
    {
        public Enemy GoalEnemy;
        public Owner Owner = new();
        public Brain Decision = new();
        public Controller EnemyController = new();
        public CoverState Cover = new();
        public Info Info = new();
    }
    public class Owner { public BotWeaponManager WeaponManager = new(); }
    public class BotWeaponManager { public bool HaveBullets=true; public ReloadState Reload = new(); }
    public class ReloadState { public bool Reloading; }
    public class Brain
    {
        public SAIN.Preset.Shared.Enums.ECombatDecision CurrentCombatDecision;
        public Ammo SelfActionDecisions = new();
    }
    public class Ammo { public bool Low; public bool LowOnAmmo(float threshold) => Low; }
    public class CoverState { public bool SprintingToCover; }
    public class Controller { public Events Events = new(); }
    public class Events { public Action<string,Enemy> OnEnemyRemoved; }
    public class Info { public Personality PersonalitySettings = new(); }
    public class Personality { public CloseSettings General = new(); }
    public class CloseSettings
    {
        public float DOGFIGHT_PATH_DIST_START=25, DOGFIGHT_PATH_DIST_END=30;
        public float DOGFIGHT_TIMESINCESEEN_START=2, DOGFIGHT_TIMESINCESEEN_END=4;
    }
    public static class TacticalRoleScope { public static bool Supports(BotComponent bot) => true; }
    public static class TacticalIntegration { public static bool Allows(BotComponent bot) => true; }
}
