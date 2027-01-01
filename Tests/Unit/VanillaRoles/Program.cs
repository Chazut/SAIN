// The shared enum has the same names and values as EFT.WildSpawnType.
global using WildSpawnType = SAIN.Preset.Shared.Enums.ESainWildSpawnType;
global using EPhraseTrigger = SAIN.Preset.Shared.Enums.ESainPhraseTrigger;
global using ETagStatus = SAIN.Preset.Shared.Enums.ESainTagStatus;
using EFT;
using SAIN.Preset.BotSettings;
using SAIN.Preset.Shared.BotSettings.SAINSettings;
using SAIN.Preset.Shared.Enums;
using SAINServerMod.Generators;
using static SAIN.Helpers.EnumValues;

static void Check(bool success, string name)
{
    if (!success) throw new InvalidOperationException(name);
}

// The server tells SAIN not to run these bots. If the client still strips their vanilla layers, they have no combat at all.
// Tutorial Scavs on SPT 5 never fired: their brain is also called "Assault", so they lost the same layers as normal Scavs.
foreach (WildSpawnType role in DefaultBotTypes.StrictExclusionList)
{
    Check(WildSpawn.IsAlwaysVanilla(role), $"{role} is excluded from SAIN but would lose its vanilla layers");
}

// Roles that share those brains must stay with SAIN.
foreach (var role in new[] { WildSpawnType.assault, WildSpawnType.assaultGroup, WildSpawnType.cursedAssault, WildSpawnType.exUsec,
    WildSpawnType.pmcBot, WildSpawnType.pmcBEAR, WildSpawnType.pmcUSEC, WildSpawnType.bossTagilla })
{
    Check(!WildSpawn.IsAlwaysVanilla(role), $"{role} belongs to SAIN");
}

var groups = new Dictionary<WildSpawnType, SAINSettingsGroupClass>();
var settings = new SAINBotSettingsClass(new SAIN.Preset.SAINPresetClass(), groups);
var boss = (WildSpawnType)86;
groups[WildSpawnType.bossGluhar] = new SAINSettingsGroupClass();
Check(!settings.TryGetRoleSettings(boss, out _), "Unknown roles must not borrow presets without SeasonBackport");
Check(!WildSpawn.IsNormalBoss(boss) && !WildSpawn.IsNormalFollower((WildSpawnType)87), "Unrelated mods can use the same numbers");

#if SPT5
Check(WildSpawn.IsAlwaysVanilla(WildSpawnType.assaultTutorial), "Tutorial Scavs");
foreach (var role in new[] { WildSpawnType.vsRF, WildSpawnType.vsRFSniper, WildSpawnType.exUsecFree, WildSpawnType.sentry, WildSpawnType.blackDivision })
{
    Check(!WildSpawn.IsAlwaysVanilla(role), $"{role} belongs to SAIN");
}
BepInEx.Unity.IL2CPP.IL2CPPChainloader.Instance.Plugins.Add("com.sptushonka.seasonbackport.client", new object());
WildSpawnType[] sources =
[
    WildSpawnType.bossGluhar, WildSpawnType.followerGluharSecurity, WildSpawnType.followerGluharScout,
    WildSpawnType.exUsec, WildSpawnType.exUsec, WildSpawnType.followerGluharSnipe,
    WildSpawnType.pmcBot, WildSpawnType.followerGluharSecurity,
];
foreach (var source in sources.Distinct())
{
    groups[source] = new SAINSettingsGroupClass(Enum.GetValues<ESainBotDifficulty>());
}
for (int i = 0; i < sources.Length; ++i)
{
    var role = (WildSpawnType)(86 + i);
    var expected = groups[sources[i]];
    Check(settings.TryGetRoleSettings(role, out var group) && group == expected, $"Difficulty group for {role}");
    foreach (var difficulty in Enum.GetValues<BotDifficulty>())
    {
        Check(settings.GetSAINSettings(role, difficulty) == expected.Settings[(ESainBotDifficulty)difficulty], $"{role} {difficulty}");
    }
    Check(!groups.ContainsKey(role), $"Reading {role} must not modify the preset");
    Check(WildSpawn.IsNormalBoss(role) == (i == 0), $"Boss exclusion for {role}");
    Check(WildSpawn.IsNormalFollower(role) == (i is 1 or 2 or 7), $"Follower exclusion for {role}");
}
Check(!settings.TryGetRoleSettings((WildSpawnType)94, out _), "Leave unrelated roles alone");
groups[boss] = new SAINSettingsGroupClass();
Check(settings.TryGetRoleSettings(boss, out var own) && own == groups[boss], "Explicit seasonal settings win");
groups[WildSpawnType.exUsecFree] = new SAINSettingsGroupClass();
Check(settings.TryGetRoleSettings(WildSpawnType.exUsecFree, out var rogue) && rogue == groups[WildSpawnType.exUsec], "Keep Rogue alias");
#endif

Console.WriteLine($"Vanilla roles: {DefaultBotTypes.StrictExclusionList.Count} excluded roles keep their layers.");

namespace EFT
{
    public enum BotDifficulty { easy, normal, hard, impossible }

    static class RoleExtensions
    {
        public static bool IsInfected(this WildSpawnType role) => role is WildSpawnType.infectedAssault or WildSpawnType.infectedPmc
            or WildSpawnType.infectedCivil or WildSpawnType.infectedLaborant or WildSpawnType.infectedTagilla;
    }
}

namespace SAIN
{
    static class Logger { public static void LogError(string message) => throw new InvalidOperationException(message); }
}

namespace SAIN.Preset
{
    public class SAINPresetClass { }
    public abstract class BasePreset { protected BasePreset(SAINPresetClass preset) { } }
}

#if SPT5
namespace BepInEx.Unity.IL2CPP
{
    class IL2CPPChainloader
    {
        public static IL2CPPChainloader Instance { get; } = new();
        public Dictionary<string, object> Plugins { get; } = new();
    }
}
#endif
