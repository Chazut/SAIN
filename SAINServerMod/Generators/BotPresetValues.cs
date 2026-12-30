using SAIN.Preset.Shared.BotSettings.SAINSettings;
using SAIN.Preset.Shared.Enums;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace SAINServerMod.Generators;

/// <summary>
/// The game has a newer list of bot values, bot_presets in globals.json, that goes on top of the bot files. Without it Sanitar's guards, Shturman
/// and others come out quicker and tighter than the game has them.
/// </summary>
public static class BotPresetValues
{
    public static void Apply(IEnumerable<BotPreset>? list, ESainWildSpawnType type, ESainBotDifficulty difficulty, SAINSettingsClass settings)
    {
        // PMCs keep the aim of the bot files, which is a lot better than the list's.
        if (list == null || type is ESainWildSpawnType.pmcBEAR or ESainWildSpawnType.pmcUSEC)
        {
            return;
        }

        foreach (BotPreset entry in list)
        {
            if (
                !entry.UseThis
                || !string.Equals(entry.Role, type.ToString(), StringComparison.OrdinalIgnoreCase)
                || !string.Equals(entry.BotDifficulty, difficulty.ToString(), StringComparison.OrdinalIgnoreCase)
            )
            {
                continue;
            }

            settings.Core.ScatteringPerMeter = (float)entry.ScatteringPerMeter;
            settings.Aiming.MAX_AIMING_UPGRADE_BY_TIME = (float)entry.MaxAimingUpgradeByTime;
            settings.Aiming.FIRST_CONTACT_ADD_SEC = (float)entry.FirstContactAddSec;
            settings.Aiming.COEF_IF_MOVE = (float)entry.CoefIfMove;
            return;
        }
    }
}
