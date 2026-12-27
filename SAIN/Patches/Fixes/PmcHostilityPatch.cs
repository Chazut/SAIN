#if SPT5
using System.Reflection;
using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace SAIN.Patches;

/// <summary>
/// Set the group's bot-only rules once, after EFT has read the active spawner's settings.
/// EFT still resolves squad membership, scripted encounters and attacks on players separately.
/// </summary>
internal sealed class PmcHostilityPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Constructor(
            typeof(BotGroupInnerHostilityData),
            new[] { typeof(IBotsGroup), typeof(BotSettingsComponents), typeof(AdditionalHostilitySettings), typeof(int) }
        );
    }

    [PatchPostfix]
    internal static void Apply(BotGroupInnerHostilityData __instance)
    {
        if (ModDetection.ProjectFikaLoaded && ModDetection.FikaInterop.IsClient())
        {
            return;
        }

        switch (__instance.InitialBotRole)
        {
            case WildSpawnType.pmcBEAR:
            case WildSpawnType.pmcUSEC:
                if (SAINPlugin.PmcRivalry)
                {
                    MakeEnemy(__instance, WildSpawnType.pmcBEAR);
                    MakeEnemy(__instance, WildSpawnType.pmcUSEC);
                }
                if (SAINPlugin.PmcScavHostility)
                {
                    MakeEnemy(__instance, WildSpawnType.assault);
                    MakeEnemy(__instance, WildSpawnType.assaultGroup);
                    MakeEnemy(__instance, WildSpawnType.marksman);
                }
                break;

            case WildSpawnType.assault:
            case WildSpawnType.assaultGroup:
            case WildSpawnType.marksman:
                if (SAINPlugin.PmcScavHostility)
                {
                    MakeEnemy(__instance, WildSpawnType.pmcBEAR);
                    MakeEnemy(__instance, WildSpawnType.pmcUSEC);
                }
                break;
        }
    }

    private static void MakeEnemy(BotGroupInnerHostilityData group, WildSpawnType role)
    {
        var enemies = group.EnemiesByBackendHostility;
        if (enemies == null)
        {
            return;
        }

        enemies.Add(role);
        group.AlwaysFriendsByBackendHostility?.Remove(role);
        group.WarnByBackendHostility?.Remove(role);
        group.ChancedEnemiesByBackendHostility?.Remove(role);
    }
}
#endif
