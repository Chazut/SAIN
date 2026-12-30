using EFT;
using SAIN.Components;
using SAIN.Interop;
using SAIN.Preset.Shared.Enums;
using SAIN.SAINComponent.Classes.EnemyClasses;
using UnityEngine;

int failed = 0, checks = 0;
void Check(bool ok, string what)
{
    checks++;
    if (!ok)
    {
        failed++;
        Console.WriteLine("FAIL: " + what);
    }
}

Time.time = 600;
var bot = new BotComponent();
var owner = bot.BotOwner = new BotOwner { Component = bot };
bool CanQuest() => SAINExternal.CanBotQuest(owner, new Vector3(-50, 0, 0));

// The enemy is long gone, so only the last shots decide. UnderFireTime is when the last bullet came close.
bot.GoalEnemy = new Enemy { LastKnownPosition = new(50, 0, 0), TimeSinceSeen = 300, TimeSinceHeard = 300 };
foreach (var (ago, can) in new[] { (1f, false), (9f, false), (11f, true), (120f, true), (600f, true) })
{
    owner.UnderFireTime = Time.time - ago;
    Check(CanQuest() == can, $"shot at {ago} s ago: {(can ? "can" : "can't")} quest");
}

owner.IsUnderFire = true;
Check(!CanQuest(), "under fire now: can't quest");
owner.IsUnderFire = false;
bot.GoalEnemy.TimeSinceSeen = 5;
Check(!CanQuest(), "seen 5 s ago: can't quest");
bot.GoalEnemy.TimeSinceSeen = 300;
bot.GoalEnemy.TimeSinceHeard = 2;
Check(!CanQuest(), "heard 2 s ago: can't quest");
bot.GoalEnemy.TimeSinceHeard = 300;
bot.GoalEnemy.Seen = false;
bot.GoalEnemy.TimeSinceSeen = -1;
Check(CanQuest(), "heard long ago and never seen: can quest");
bot.GoalEnemy = null;
owner.UnderFireTime = Time.time;
Check(CanQuest(), "no enemy: can quest");

Console.WriteLine(failed == 0 ? $"QuestAfterFire: {checks} checks passed" : $"QuestAfterFire: {failed} of {checks} checks failed");
return failed == 0 ? 0 : 1;

namespace UnityEngine
{
    internal static class Time { public static float time; }
}

namespace UnityEngine.AI
{
    public class NavMeshPath { }
}

namespace EFT
{
    public class BotOwner
    {
        public BotComponent Component;
        public string name;
        public float UnderFireTime;
        public bool IsUnderFire;
        public BotMemory Memory => new() { UnderFireTime = UnderFireTime, IsUnderFire = IsUnderFire };
        public T GetComponent<T>() where T : class => Component as T;
    }

    public class BotMemory
    {
        public float UnderFireTime;
        public bool IsUnderFire;
    }
}

namespace SAIN
{
    internal class SAINPlugin
    {
        public static bool NativeStartupComplete = true;
        public static SAINPlugin DebugSettings = new();
        public SAINPlugin Logs => this;
        public bool DebugExternal;
    }

    internal static class Logger
    {
        public static bool InfoEnabled => false;
        public static void LogInfo(string text) { }
    }
}

namespace SAIN.Components
{
    public class BotManagerComponent
    {
        public static BotManagerComponent Instance = new();
        public BotManagerComponent BotExtractManager => this;
        public List<string> ExtractedBots = [];
        public List<ExtractionInfo> BotExtractionInfos = [];
        public bool TryFindExfilForBot(BotComponent bot) => false;
        public bool GetSAIN(BotOwner owner, out BotComponent bot) => (bot = owner.Component) != null;
    }

    public class ExtractionInfo { }

    public class BotComponent
    {
        public BotOwner BotOwner;
        public Enemy GoalEnemy;
        public Vector3 Position;
        public ECombatDecision CurrentCombatDecision;
        public ESquadDecision CurrentSquadDecision;
        public bool ForceExtract, SearchedTargetPosition = true;
        public string Personality = "";
        public BotComponent Decision => this;
        public BotComponent Info => this;
        public BotComponent Search => this;
        public BotComponent PathFinder => this;
        public BotComponent Hearing => this;
        public BotComponent HearingInput => this;

        public bool SetIgnoreHearingExternal(bool value, bool ignoreUnderFire, float duration, out string reason)
        {
            reason = "";
            return true;
        }
    }
}

namespace SAIN.SAINComponent.Classes
{
    internal static class TacticalIntegration { public static string ProviderStatus => ""; }

    internal static class SAINBotSpaceAwareness
    {
        public static bool ArePathsDifferent(UnityEngine.AI.NavMeshPath a, UnityEngine.AI.NavMeshPath b, float ratio, float distance) => true;
    }
}

namespace SAIN.SAINComponent.Classes.EnemyClasses
{
    public class Enemy
    {
        public Vector3? LastKnownPosition;
        public bool IsVisible;
        public bool Seen = true;
        public float TimeSinceSeen, TimeSinceHeard, TimeSinceLastKnownUpdated;
        public Enemy Path => this;
        public UnityEngine.AI.NavMeshPath PathToEnemy;
    }
}
