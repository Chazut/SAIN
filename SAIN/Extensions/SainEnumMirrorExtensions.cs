using System;
using System.Collections.Generic;
using EFT;
using SAIN.Preset.Shared.Enums;

namespace SAIN.Extensions;

public static class SainEnumMirrorExtensions
{
    private static readonly HashSet<int> _esainBotDifficultyValues = ValueSet(typeof(ESainBotDifficulty));

    public static ESainWildSpawnType ToESain(this WildSpawnType type)
    {
#if SPT5
        return (ESainWildSpawnType)(int)type.PresetType();
    }

    /// <summary>
    /// SPT 5.0 (game 1.3.5): the role whose preset entry, personalities and settings this role uses. Some new roles are
    /// copies of another role and have no preset entry of their own, so each shows once in the editor: free-roaming
    /// Rogues use the Rogues', Wedge on Labs uses Wedge's, and the seasonal Black Division raiders use the Black Division
    /// raiders'. The game still loads each role's own difficulty file for the values SAIN doesn't set.
    /// </summary>
    public static WildSpawnType PresetType(this WildSpawnType type)
    {
        switch (type)
        {
            case WildSpawnType.exUsecFree:
                return WildSpawnType.exUsec;
            case WildSpawnType.bossWedgeLab:
                return WildSpawnType.bossWedge;
            case WildSpawnType.pmcBotBlackDivSeason:
                return WildSpawnType.pmcBotBlackDiv;
            default:
                return type;
        }
    }

    // Rogues: exUsec, and exUsecFree (new in game 1.3.5, the free-roaming Rogues on Lighthouse).
    public static bool IsRogue(this WildSpawnType type) => type == WildSpawnType.exUsec || type == WildSpawnType.exUsecFree;
#else
        return (ESainWildSpawnType)(int)type;
    }
#endif

    public static ESainBotDifficulty ToESain(this BotDifficulty difficulty)
    {
        int value = (int)difficulty;
        if (!_esainBotDifficultyValues.Contains(value))
        {
            throw new ArgumentOutOfRangeException(
                nameof(difficulty),
                difficulty,
                $"No {nameof(ESainBotDifficulty)} mapping exists for BotDifficulty '{difficulty}' ({value})."
            );
        }

        return (ESainBotDifficulty)value;
    }

    public static WildSpawnType ToEft(this ESainWildSpawnType type)
    {
        return (WildSpawnType)(int)type;
    }

    public static EPhraseTrigger ToEft(this ESainPhraseTrigger trigger)
    {
        return (EPhraseTrigger)trigger;
    }

    public static ETagStatus ToEft(this ESainTagStatus status)
    {
        return (ETagStatus)status;
    }

    private static HashSet<int> ValueSet(Type enumType)
    {
        var set = new HashSet<int>();
        foreach (object value in Enum.GetValues(enumType))
        {
            set.Add(Convert.ToInt32(value));
        }

        return set;
    }
}
