// The shared enum has the same names and values as EFT.WildSpawnType.
global using WildSpawnType = SAIN.Preset.Shared.Enums.ESainWildSpawnType;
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

#if SPT5
Check(WildSpawn.IsAlwaysVanilla(WildSpawnType.assaultTutorial), "Tutorial Scavs");
foreach (var role in new[] { WildSpawnType.vsRF, WildSpawnType.vsRFSniper, WildSpawnType.exUsecFree, WildSpawnType.sentry, WildSpawnType.blackDivision })
{
    Check(!WildSpawn.IsAlwaysVanilla(role), $"{role} belongs to SAIN");
}
#endif

Console.WriteLine($"Vanilla roles: {DefaultBotTypes.StrictExclusionList.Count} excluded roles keep their layers.");

namespace EFT
{
    enum BotDifficulty { easy, normal, hard, impossible }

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
