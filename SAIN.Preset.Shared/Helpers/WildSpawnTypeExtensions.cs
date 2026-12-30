using System;
using SAIN.Preset.Shared.Enums;

namespace SAIN.Preset.Shared.Helpers;

public static class WildSpawnTypeExtensions
{
    public static bool IsPMC(this ESainWildSpawnType type)
    {
        return type == ESainWildSpawnType.pmcBEAR || type == ESainWildSpawnType.pmcUSEC;
    }

    public static bool IsBoss(this ESainWildSpawnType type)
    {
        return type.ToString().StartsWith("boss", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsFollower(this ESainWildSpawnType type)
    {
        return type.ToString().StartsWith("follower", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsBossOrFollower(this ESainWildSpawnType type)
    {
        return type.IsBoss() || type.IsFollower();
    }

    /// <summary>PMCs, Black Division, Wedge and RUAF: the game gives them the same aim and sight on easy as on normal, so SAIN does too.</summary>
    public static bool IsEasySameAsNormal(this ESainWildSpawnType type)
    {
        switch (type)
        {
            case ESainWildSpawnType.pmcBEAR:
            case ESainWildSpawnType.pmcUSEC:
#if SPT5
            case ESainWildSpawnType.blackDivision:
            case ESainWildSpawnType.pmcBotBlackDiv:
            case ESainWildSpawnType.pmcBotBlackDivSeason:
            case ESainWildSpawnType.bossBullyBlackDiv:
            case ESainWildSpawnType.followerBullyBlackDiv:
            case ESainWildSpawnType.bossWedge:
            case ESainWildSpawnType.bossWedgeLab:
            case ESainWildSpawnType.followerWedgeLab:
            case ESainWildSpawnType.vsRF:
            case ESainWildSpawnType.vsRFSniper:
            case ESainWildSpawnType.sentry:
#endif
                return true;
        }
        return false;
    }
}
