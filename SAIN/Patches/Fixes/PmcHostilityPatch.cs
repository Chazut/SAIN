#if SPT5
using System;
using System.Reflection;
using Comfort.Common;
using EFT;
using HarmonyLib;
using SAIN.Preset.Shared.GlobalSettings.Categories;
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

        var group = __instance;
        var combat = SAINPlugin.LoadedPreset?.GlobalSettings?.Combat ?? new CombatSettings();
        if (combat.BlackDivisionHostility && SupportsBlackDivisionHostility())
        {
            ApplyBlackDivisionHostility(group);
        }

        switch (group.InitialBotRole)
        {
            case WildSpawnType.pmcBEAR:
            case WildSpawnType.pmcUSEC:
                if (combat.PmcRivalry)
                {
                    MakePmcsEnemies(group);
                }
                if (combat.PmcScavHostility)
                {
                    MakeScavsEnemies(group);
                }
                if (combat.PmcCultistHostility)
                {
                    MakeEnemy(group, WildSpawnType.sectantPriest);
                    MakeEnemy(group, WildSpawnType.sectantWarrior);
                }
                break;

            case WildSpawnType.assault:
            case WildSpawnType.assaultGroup:
            case WildSpawnType.marksman:
                if (combat.PmcScavHostility)
                {
                    MakePmcsEnemies(group);
                }
                break;

            case WildSpawnType.sectantPriest:
            case WildSpawnType.sectantWarrior:
                if (combat.PmcCultistHostility)
                {
                    MakePmcsEnemies(group);
                }
                break;

            case WildSpawnType.pmcBot:
            case WildSpawnType.pmcBotBlackDiv:
                if (combat.LabsHostility && OnLabs())
                {
                    MakeEnemy(group, WildSpawnType.bossScourgeEventLab);
                    MakeEnemy(group, WildSpawnType.followerScourgeEventLab);
                }
                break;

            case WildSpawnType.bossScourgeEventLab:
            case WildSpawnType.followerScourgeEventLab:
                if (combat.LabsHostility && OnLabs())
                {
                    MakeEnemy(group, WildSpawnType.pmcBot);
                    MakeEnemy(group, WildSpawnType.pmcBotBlackDiv);
                }
                break;
        }
    }

    // The group can be created before SAIN's first location update.
    private static bool OnLabs() =>
        string.Equals(Singleton<EFT.GameWorld>.Instance?.LocationId, "laboratory", StringComparison.OrdinalIgnoreCase);

    private static bool SupportsBlackDivisionHostility()
    {
        var map = Singleton<EFT.GameWorld>.Instance?.LocationId;
        const StringComparison comparison = StringComparison.OrdinalIgnoreCase;
        return !string.IsNullOrWhiteSpace(map)
            && !map.StartsWith("terminal", comparison)
            && !map.StartsWith("icebreaker", comparison)
            && !map.StartsWith("laboratory_", comparison)
            && !map.Equals("sandbox_start", comparison);
    }

    private static void ApplyBlackDivisionHostility(BotGroupInnerHostilityData group)
    {
        // The seasonal role has its own hostility entry even when it shares a preset.
        // Bully and his event followers keep their scripted relationships.
        switch (group.InitialBotRole)
        {
            case WildSpawnType.blackDivision:
            case WildSpawnType.pmcBotBlackDiv:
            case WildSpawnType.pmcBotBlackDivSeason:
                MakePmcsEnemies(group);
                MakeScavsEnemies(group);
                break;

            case WildSpawnType.pmcBEAR:
            case WildSpawnType.pmcUSEC:
            case WildSpawnType.assault:
            case WildSpawnType.assaultGroup:
            case WildSpawnType.marksman:
                MakeEnemy(group, WildSpawnType.blackDivision);
                MakeEnemy(group, WildSpawnType.pmcBotBlackDiv);
                MakeEnemy(group, WildSpawnType.pmcBotBlackDivSeason);
                break;
        }
    }

    private static void MakeScavsEnemies(BotGroupInnerHostilityData group)
    {
        MakeEnemy(group, WildSpawnType.assault);
        MakeEnemy(group, WildSpawnType.assaultGroup);
        MakeEnemy(group, WildSpawnType.marksman);
    }

    private static void MakePmcsEnemies(BotGroupInnerHostilityData group)
    {
        MakeEnemy(group, WildSpawnType.pmcBEAR);
        MakeEnemy(group, WildSpawnType.pmcUSEC);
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
