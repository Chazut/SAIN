using System.Reflection;
#if SPT5
using EFT;
using SAIN;
using SAIN.Patches;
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
var roles = Enum.GetValues<WildSpawnType>();
bool[] options = [false, true];
foreach (var mode in new[] { "solo", "host", "client" })
foreach (bool rivalry in options)
foreach (bool scavHostility in options)
foreach (var actor in roles)
{
    ModDetection.ProjectFikaLoaded = mode != "solo";
    ModDetection.FikaInterop.Client = mode == "client";
    SAINPlugin.PmcRivalry = rivalry;
    SAINPlugin.PmcScavHostility = scavHostility;

    // Include conflicting rules and unrelated entries, including roles absent on most maps.
    var group = new BotGroupInnerHostilityData(null, null, null, 123)
    {
        InitialBotRole = actor,
        EnemiesByBackendHostility = [bossScourgeEventLab],
        AlwaysFriendsByBackendHostility = [.. roles],
        WarnByBackendHostility = [.. roles],
        ChancedEnemiesByBackendHostility = roles.ToDictionary(role => role, role => (int)role + 1)
    };
    var forced = new HashSet<WildSpawnType>();
    if (mode != "client")
    {
        if (rivalry && pmcs.Contains(actor)) forced.UnionWith(pmcs);
        if (scavHostility && pmcs.Contains(actor)) forced.UnionWith(scavs);
        if (scavHostility && scavs.Contains(actor)) forced.UnionWith(pmcs);
    }

    for (int pass = 1; pass <= 2; pass++)
    {
        PmcHostilityPatch.Apply(group);
        var caseName = $"{mode}, {actor}, rivalry={rivalry}, scavHostility={scavHostility}, pass={pass}";
        var retained = roles.Except(forced).ToArray();
        Check(group.EnemiesByBackendHostility.SetEquals(forced.Append(bossScourgeEventLab)), $"Enemies {caseName}");
        Check(group.AlwaysFriendsByBackendHostility.SetEquals(retained), $"Friends {caseName}");
        Check(group.WarnByBackendHostility.SetEquals(retained), $"Warnings {caseName}");
        Check(group.ChancedEnemiesByBackendHostility.Count == retained.Length &&
            retained.All(role => group.ChancedEnemiesByBackendHostility.GetValueOrDefault(role) == (int)role + 1), $"Chances {caseName}");
        Check(group.BackendBearBehaviour == EWarnBehaviour.Neutral && group.BackendUsecBehaviour == EWarnBehaviour.Warn &&
            group.BackendSavageBehaviour == EWarnBehaviour.ChancedEnemies && group.BearEnemyChance == 10 &&
            group.UsecEnemyChance == 30 && group.SavageEnemyChance == 95, $"Human player rules {caseName}");
        Check(group.InitialBotRole == actor && group.EnemiesByDefault.SetEquals([pmcBEAR, assault]) &&
            group.WarnByDefault.SetEquals([pmcUSEC, marksman]) && group.NeutralsByVsRF.SetEquals([123]), $"Native rules {caseName}");
    }
}

ModDetection.ProjectFikaLoaded = false;
SAINPlugin.PmcScavHostility = SAINPlugin.PmcRivalry = true;
var sparse = new BotGroupInnerHostilityData(null, null, null, 0) { InitialBotRole = assault, EnemiesByBackendHostility = [] };
PmcHostilityPatch.Apply(sparse);
Check(sparse.EnemiesByBackendHostility.SetEquals(pmcs), "Missing optional collections");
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
    public HashSet<WildSpawnType> EnemiesByDefault = [pmcBEAR, assault], WarnByDefault = [pmcUSEC, marksman];
    public HashSet<int> NeutralsByVsRF = [123];
    public EWarnBehaviour BackendBearBehaviour = EWarnBehaviour.Neutral, BackendUsecBehaviour = EWarnBehaviour.Warn,
        BackendSavageBehaviour = EWarnBehaviour.ChancedEnemies;
    public int BearEnemyChance = 10, UsecEnemyChance = 30, SavageEnemyChance = 95;
}

namespace EFT
{
    enum WildSpawnType
    {
        pmcBEAR, pmcUSEC, assault, assaultGroup, marksman, assaultTutorial, cursedAssault, infectedPmc,
        pmcBot, exUsec, blackDivision, pmcBotBlackDivSeason, vsRF, vsRFSniper, sentry, bossScourgeEventLab, sectantWarrior
    }
}

namespace SAIN
{
    static class SAINPlugin { internal static bool PmcRivalry, PmcScavHostility; }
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
