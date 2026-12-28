using System.Reflection;
#if SPT5
using Comfort.Common;
using EFT;
using SAIN;
using SAIN.Patches;
using SAIN.Preset.Shared.Preset;
using SPTushonka.Reflection.Patching;
using static EFT.WildSpawnType;

static void Check(bool success, string name)
{
    if (!success) throw new InvalidOperationException(name);
}

var patch = typeof(PmcHostilityPatch);
var target = patch.GetMethod("GetTargetMethod", BindingFlags.NonPublic | BindingFlags.Instance);
var ctor = target.Invoke(new PmcHostilityPatch(), null);
Check(ctor != null && ctor.Equals(typeof(BotGroupInnerHostilityData).GetConstructor(
    [typeof(IBotsGroup), typeof(BotSettingsComponents), typeof(AdditionalHostilitySettings), typeof(int)])), "Group constructor");
Check(patch.GetMethod("Apply", BindingFlags.NonPublic | BindingFlags.Static)
    .IsDefined(typeof(PatchPostfixAttribute)), "Apply after backend initialization");

WildSpawnType[] pmcs = [pmcBEAR, pmcUSEC];
WildSpawnType[] scavs = [assault, assaultGroup, marksman];
WildSpawnType[] cultists = [sectantPriest, sectantWarrior];
WildSpawnType[] raiders = [pmcBot, pmcBotBlackDiv];
WildSpawnType[] scourge = [bossScourgeEventLab, followerScourgeEventLab];
WildSpawnType[] ruaf = [vsRF, vsRFSniper];
WildSpawnType[] division = [blackDivision, pmcBotBlackDiv, pmcBotBlackDivSeason];
// Expected map gates are independent of the setting switches.
(string map, bool labs, bool ordinaryRaid)[] maps =
[
    (null, false, false), ("", false, false),
    ("TarkovStreets", false, true), ("Woods", false, true), ("Interchange", false, true),
    ("Sandbox", false, true), ("sandbox_high", false, true), ("Sandbox_start", false, false),
    ("LaBoRaToRy", true, true), ("laboratory_dark", false, false), ("laboratory_event", false, false),
    ("Terminal", false, false), ("tErMiNaL_UI", false, false), ("terminal_event", false, false),
    ("Icebreaker", false, false)
];
var roles = Enum.GetValues<WildSpawnType>();
bool[] options = [false, true];
foreach (var (map, labs, ordinaryRaid) in maps)
foreach (var mode in new[] { "solo", "host", "client" })
foreach (bool rivalry in options)
foreach (bool scavHostility in options)
foreach (bool cultistHostility in options)
foreach (bool labsHostility in options)
foreach (bool divisionHostility in options)
foreach (var actor in roles)
{
    Singleton<GameWorld>.Instance = map == null ? null : new() { LocationId = map };
    ModDetection.ProjectFikaLoaded = mode != "solo";
    ModDetection.FikaInterop.Client = mode == "client";
    var combat = SAINPlugin.LoadedPreset.GlobalSettings.Combat;
    combat.PmcRivalry = rivalry;
    combat.PmcScavHostility = scavHostility;
    combat.PmcCultistHostility = cultistHostility;
    combat.LabsHostility = labsHostility;
    combat.BlackDivisionHostility = divisionHostility;

    // Include conflicting rules and unrelated entries, including roles absent on most maps.
    HashSet<WildSpawnType> baseline = [sentry];
    if (pmcs.Contains(actor)) baseline.UnionWith(ruaf.Append(blackDivision));
    if (ruaf.Contains(actor) || actor == blackDivision) baseline.UnionWith(pmcs);
    var group = new BotGroupInnerHostilityData(null, null, null, 123)
    {
        InitialBotRole = actor,
        EnemiesByBackendHostility = [.. baseline],
        AlwaysFriendsByBackendHostility = [.. roles],
        WarnByBackendHostility = [.. roles],
        ChancedEnemiesByBackendHostility = roles.ToDictionary(role => role, role => (int)role + 1)
    };
    var forced = new HashSet<WildSpawnType>();
    void BothWays(WildSpawnType[] left, WildSpawnType[] right, HashSet<WildSpawnType> targets)
    {
        if (left.Contains(actor)) targets.UnionWith(right);
        if (right.Contains(actor)) targets.UnionWith(left);
    }

    if (mode != "client")
    {
        if (rivalry && pmcs.Contains(actor)) forced.UnionWith(pmcs);
        if (scavHostility) BothWays(pmcs, scavs, forced);
        if (cultistHostility) BothWays(pmcs, cultists, forced);
        if (labs && labsHostility) BothWays(raiders, scourge, forced);
        if (ordinaryRaid && divisionHostility)
        {
            BothWays(division, pmcs, forced);
            BothWays(division, scavs, forced);
        }
    }

    var retained = roles.Except(forced).ToArray();
    var enemies = baseline.Concat(forced).ToArray();
    for (int pass = 1; pass <= 2; pass++)
    {
        PmcHostilityPatch.Apply(group);
        var caseName = $"{map ?? "no world"}, {mode}, {actor}, pass={pass}, rivalry={rivalry}, scavs={scavHostility}, " +
            $"cultists={cultistHostility}, labs={labsHostility}, division={divisionHostility}";
        Check(group.EnemiesByBackendHostility.SetEquals(enemies), $"Enemies {caseName}");
        Check(group.AlwaysFriendsByBackendHostility.SetEquals(retained), $"Friends {caseName}");
        Check(group.WarnByBackendHostility.SetEquals(retained), $"Warnings {caseName}");
        Check(group.ChancedEnemiesByBackendHostility.Count == retained.Length &&
            retained.All(role => group.ChancedEnemiesByBackendHostility.GetValueOrDefault(role) == (int)role + 1), $"Chances {caseName}");
        Check(group.BackendBearBehaviour == EWarnBehaviour.Neutral && group.BackendUsecBehaviour == EWarnBehaviour.Warn &&
            group.BackendSavageBehaviour == EWarnBehaviour.ChancedEnemies && group.BearEnemyChance == 10 &&
            group.UsecEnemyChance == 30 && group.SavageEnemyChance == 95, $"Human player rules {caseName}");
        Check(group.InitialBotRole == actor && group.EnemiesByDefault.SetEquals([pmcBEAR, assault]) &&
            group.WarnByDefault.SetEquals([pmcUSEC, marksman, vsRFSniper]) && group.NeutralsByVsRF.SetEquals([123]) &&
            group.EnemiesByHitVsRF.Count == 1 && group.EnemiesByHitVsRF[456] == 7f, $"Native rules {caseName}");
    }
}

ModDetection.ProjectFikaLoaded = false;
SAINPlugin.LoadedPreset = null;
var sparse = new BotGroupInnerHostilityData(null, null, null, 0) { InitialBotRole = assault, EnemiesByBackendHostility = [] };
PmcHostilityPatch.Apply(sparse);
Check(sparse.EnemiesByBackendHostility.SetEquals(pmcs), "Defaults before preset load, missing optional collections");
SAINPlugin.LoadedPreset = new() { GlobalSettings = new() { Combat = new() { PmcScavHostility = false } } };
var next = new BotGroupInnerHostilityData(null, null, null, 0) { InitialBotRole = assault, EnemiesByBackendHostility = [] };
PmcHostilityPatch.Apply(next);
Check(next.EnemiesByBackendHostility.Count == 0 && sparse.EnemiesByBackendHostility.SetEquals(pmcs),
    "Loading another preset affects new groups only");
SAINPlugin.LoadedPreset = new() { GlobalSettings = new() };
var missingEnemies = new BotGroupInnerHostilityData(null, null, null, 0) { InitialBotRole = pmcBEAR, WarnByBackendHostility = [assault] };
PmcHostilityPatch.Apply(missingEnemies);
Check(missingEnemies.WarnByBackendHostility.Contains(assault), "Keep existing rules when unable to add an enemy");
Console.WriteLine("PMC hostility checks passed.");

interface IBotsGroup;
class BotSettingsComponents;
class AdditionalHostilitySettings;
enum EWarnBehaviour { Neutral, Warn, ChancedEnemies }
class BotGroupInnerHostilityData
{
    public BotGroupInnerHostilityData(IBotsGroup group, BotSettingsComponents settings, AdditionalHostilitySettings rules, int seed) { }
    public WildSpawnType InitialBotRole;
    public HashSet<WildSpawnType> EnemiesByBackendHostility, AlwaysFriendsByBackendHostility, WarnByBackendHostility;
    public Dictionary<WildSpawnType, int> ChancedEnemiesByBackendHostility;
    public HashSet<WildSpawnType> EnemiesByDefault = [pmcBEAR, assault], WarnByDefault = [pmcUSEC, marksman, vsRFSniper];
    public HashSet<int> NeutralsByVsRF = [123];
    public Dictionary<int, float> EnemiesByHitVsRF = new() { [456] = 7f };
    public EWarnBehaviour BackendBearBehaviour = EWarnBehaviour.Neutral, BackendUsecBehaviour = EWarnBehaviour.Warn,
        BackendSavageBehaviour = EWarnBehaviour.ChancedEnemies;
    public int BearEnemyChance = 10, UsecEnemyChance = 30, SavageEnemyChance = 95;
}

namespace Comfort.Common
{
    static class Singleton<T> { public static T Instance { get; set; } }
}

namespace EFT
{
    class GameWorld { public string LocationId { get; set; } }
    enum WildSpawnType
    {
        pmcBEAR, pmcUSEC, assault, assaultGroup, marksman, assaultTutorial, cursedAssault, infectedPmc,
        pmcBot, exUsec, blackDivision, pmcBotBlackDiv, pmcBotBlackDivSeason, vsRF, vsRFSniper, vsRFFight, sentry,
        bossScourgeEventLab, followerScourgeEventLab, bossWedgeLab, followerWedgeLab, bossBullyBlackDiv, followerBullyBlackDiv,
        sectantPriest, sectantWarrior, sectactPriestEvent, sectantOni, sectantPrizrak, sectantPredvestnik
    }
}

namespace SAIN
{
    static class SAINPlugin
    {
        internal static SAINPresetBundle LoadedPreset = new() { GlobalSettings = new() };
    }
    static class ModDetection
    {
        internal static bool ProjectFikaLoaded;
        internal static class FikaInterop
        {
            internal static bool Client;
            internal static bool IsClient() => ProjectFikaLoaded ? Client : throw new InvalidOperationException("Fika absent");
        }
    }
}

namespace HarmonyLib
{
    static class AccessTools
    {
        public static ConstructorInfo Constructor(Type type, Type[] args) => type.GetConstructor(args);
    }
}

namespace SPTushonka.Reflection.Patching
{
    abstract class ModulePatch { protected abstract MethodBase GetTargetMethod(); }
    class PatchPostfixAttribute : Attribute;
}
#else
if (Assembly.GetExecutingAssembly().GetType("SAIN.Patches.PmcHostilityPatch") != null)
    throw new InvalidOperationException("PMC hostility patch must remain exclusive to SPT 5.");
Console.WriteLine("SPT 4.1 exclusion check passed.");
#endif
