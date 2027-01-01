using EFT;
using SAIN.Components;

namespace SAIN.SAINComponent.Classes;

internal static class TacticalRoleScope
{
    internal static bool HumanOpponentsOnly
    {
        get { return Preset.Server.ServerConfigClient.HumanOpponentsOnly; }
    }

    internal static bool AllowsOpponent(BotComponent bot, IPlayer opponent)
    {
        if (HumanOpponentsOnly)
        {
            return opponent?.IsAI == false;
        }

        return bot?.AILimit?.IsNearHuman == true
            || opponent?.IsAI != true
            || !SAINPlugin.LoadedPreset.GlobalSettings.General.AILimit.LimitAIvsAIGlobal;
    }

    // SAIN caches both SPT player-scav naming conventions in BotProfile.IsPlayerScav.
    // Only the assault role uses that marker in COMET's audience.
    internal static bool Supports(BotComponent bot, IPlayer opponent = null)
    {
        return MatchesRole(bot, false, opponent);
    }

    internal static bool OwnsNativeCorrections(BotComponent bot)
    {
        return bot?.BotActive == true && !bot.GameEnding && Supports(bot) && TacticalIntegration.Allows(bot);
    }

    // Native custom-role fixes also cover separately registered AI types.
    internal static bool AllowsCustomRole(BotComponent bot, IPlayer opponent = null)
    {
        return MatchesRole(bot, true, opponent);
    }

    private static bool MatchesRole(BotComponent bot, bool allowOtherRoles, IPlayer opponent)
    {
        var profile = bot?.Info?.Profile;
        if (profile == null || !TacticalIntegration.Enabled)
        {
            return false;
        }

        var settings = SAINPlugin.LoadedPreset.GlobalSettings.General;
        bool eligible = profile.WildSpawnType switch
        {
            WildSpawnType.pmcUSEC or WildSpawnType.pmcBEAR => settings.TacticsForPmcs,
            WildSpawnType.assault when profile.IsPlayerScav => settings.TacticsForAiPlayerScavs,
            _ => allowOtherRoles,
        };

        // Check the managed role before querying either native player. BotComponent.GoalEnemy
        // calls back into this scope, so read the controller's contact directly.
        return eligible
            && bot.Player?.IsAI == true
            && AllowsOpponent(bot, opponent ?? bot.EnemyController?.GoalEnemy?.EnemyPlayer);
    }
}
