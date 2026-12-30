using EFT;
using SAIN.Components;
using SAIN.Components.BotController;
using SAIN.Plugin;
using SAIN.Preset.Shared.GlobalSettings.Categories.General;
using static SAIN.Helpers.EnumValues;
#if SPT5
using SAIN.Extensions;
using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes;
#endif

namespace SAIN;

public static class SAINEnableClass
{
    /// <summary>
    /// Checks if this bot has SAIN enabled or if it is a vanilla bot.
    /// </summary>
    public static bool IsSAINDisabledForBot(BotOwner botOwner)
    {
        Player player = botOwner?.GetPlayer;
        if (player == null || string.IsNullOrEmpty(player.ProfileId))
        {
            return true;
        }

        var cache = GameWorldComponent.Instance?.BotEligibility;
        if (cache != null && cache.TryGet(player, out var cached))
        {
            return cached;
        }

        ProfileSettings settings = botOwner.Profile?.Info?.Settings;
        if (settings == null)
        {
            return true;
        }

        bool excluded = IsBotExcluded(botOwner);
        var registered = BotSpawnController.Instance?.GetSAIN(player.ProfileId);
#if SPT5
        if (registered == null || registered.BotOwner == botOwner)
#else
        if (registered == null || ReferenceEquals(registered.BotOwner, botOwner))
#endif
        {
            cache?.Remember(player, excluded);
        }

        return excluded;
    }

    /// <summary>
    /// Checks if this IPlayer has SAIN enabled or if it is a vanilla bot.
    /// </summary>
    public static bool IsSAINDisabledForBot(IPlayer iPlayer)
    {
        return iPlayer?.IsAI != true || IsSAINDisabledForBot(iPlayer.AIData?.BotOwner);
#if SPT5
    }

    // SPT 5.0: hot patches (vision per body part, MovePlayer per FixedUpdate) find the bot by native pointer. Reading
    // ProfileId marshals an IL2CPP string (an allocation) on every call. Both the BotOwner and its Player are keys,
    // because patches pass either (BotOwner is an IPlayer too). Cleared with the raid eligibility cache.
    private static readonly Dictionary<IntPtr, BotComponent> _byPointer = [];

    /// <summary>Managed frame counter, bumped once per Update by SAINPluginUpdater (Time.frameCount is a bridge call).</summary>
    internal static int Frame;

    internal static void ClearRegisteredBots()
    {
        _byPointer.Clear();
        Patches.Fixes.FirstAidStartPatch.ClearStarts();
        SAINComponent.Classes.Mover.DoorOpener.ClearDoorHistories();
    }

    internal static void RegisterBot(BotComponent bot)
    {
        if (bot?.BotOwner != null)
        {
            _byPointer[bot.BotOwner.Pointer] = bot;
        }
        if (bot?.Player != null)
        {
            _byPointer[bot.Player.Pointer] = bot;
        }
    }

    internal static void UnregisterBot(BotComponent bot)
    {
        if (bot == null)
        {
            return;
        }
        if (bot.BotOwner != null && _byPointer.TryGetValue(bot.BotOwner.Pointer, out var a) && ReferenceEquals(a, bot))
        {
            _byPointer.Remove(bot.BotOwner.Pointer);
        }
        if (bot.Player != null && _byPointer.TryGetValue(bot.Player.Pointer, out var b) && ReferenceEquals(b, bot))
        {
            _byPointer.Remove(bot.Player.Pointer);
        }
    }

    /// <summary>SAIN bot for a BotOwner or Player, by native pointer. No string reads.</summary>
    public static bool GetSAIN(IPlayer player, out BotComponent sain)
    {
        sain = null;
        return (player as IIl2CppObjectBase) is { } native && native.Pointer != IntPtr.Zero && _byPointer.TryGetValue(native.Pointer, out sain);
#endif
    }

    /// <summary>
    /// Checks if this bot has SAIN enabled or if it is a vanilla bot.
    /// </summary>
    public static bool IsBotExcluded(string profileId)
    {
        return GameWorldComponent.Instance?.BotEligibility.IsEnabled(profileId) != true;
    }

    /// <summary>
    /// Checks if this bot has SAIN enabled or if it is a vanilla bot.
    /// </summary>
    public static bool IsBotExcluded(BotOwner botOwner)
    {
        var settings = botOwner.Profile?.Info?.Settings;
        if (settings == null)
        {
            return true;
        }

        WildSpawnType type = settings.Role;

        if (WildSpawn.IsAlwaysVanilla(type) || BotSpawnController.IsExcluded(type))
        {
            return true;
        }

        if (IsAlwaysEnabled(type, botOwner))
        {
            return false;
        }

        return ShallExludeByWildSpawnType(type, botOwner);
    }

    public static bool ShallExludeByWildSpawnType(WildSpawnType wildSpawnType, BotOwner botOwner)
    {
        return ExcludeScav(wildSpawnType, botOwner)
            || ExcludeNormalBoss(wildSpawnType)
            || ExcludeNormalFollower(wildSpawnType)
            || ExcludeGoons(wildSpawnType)
            || ExcludeCultists(wildSpawnType)
            || ExcludeRogues(wildSpawnType)
            || ExcludeRaiders(wildSpawnType)
            || ExcludeBloodHounds(wildSpawnType)
#if SPT5
            || ExcludeSentries(wildSpawnType)
            || (SAINEnabled.VanillaBlackDivision && WildSpawn.IsBlackDivision(wildSpawnType))
            || (SAINEnabled.VanillaRUAF && WildSpawn.IsRUAF(wildSpawnType))
            || (SAINEnabled.VanillaWedge && WildSpawn.IsWedge(wildSpawnType))
#endif
            || ExcludeLabyrinthBots(wildSpawnType)
            || ExcludeSpecialBots(wildSpawnType);
    }

    private static bool IsAlwaysEnabled(WildSpawnType wildSpawnType, BotOwner botOwner)
    {
        return wildSpawnType.IsPmcBot()
            || (
#if SPT5
                BotSpawnController.Instance?.GetSAIN(botOwner.ProfileId) is { } registered && registered.BotOwner == botOwner
#else
                BotSpawnController.Instance?.GetSAIN(botOwner.ProfileId) is { } registered && ReferenceEquals(registered.BotOwner, botOwner)
#endif
            );
    }

    private static bool ExcludeScav(WildSpawnType wildSpawnType, BotOwner botOwner)
    {
        return SAINEnabled.VanillaScavs && WildSpawn.IsScav(wildSpawnType) && !IsPlayerScav(botOwner.Profile);
    }

    private static bool ExcludeNormalBoss(WildSpawnType wildSpawnType)
    {
        return SAINEnabled.VanillaBosses && WildSpawn.IsNormalBoss(wildSpawnType);
    }

    private static bool ExcludeNormalFollower(WildSpawnType wildSpawnType)
    {
        return SAINEnabled.VanillaFollowers && WildSpawn.IsNormalFollower(wildSpawnType);
    }

    private static bool ExcludeGoons(WildSpawnType wildSpawnType)
    {
        return SAINEnabled.VanillaGoons && WildSpawn.IsGoons(wildSpawnType);
    }

    private static bool ExcludeCultists(WildSpawnType wildSpawnType)
    {
        return SAINEnabled.VanillaCultists && wildSpawnType.IsSectant();
    }

    private static bool ExcludeRogues(WildSpawnType wildSpawnType)
    {
#if SPT5
        return SAINEnabled.VanillaRogues && wildSpawnType.IsRogue();
#else
        return SAINEnabled.VanillaRogues && wildSpawnType == WildSpawnType.exUsec;
#endif
    }

    private static bool ExcludeRaiders(WildSpawnType wildSpawnType)
    {
        return SAINEnabled.VanillaRaiders && wildSpawnType == WildSpawnType.pmcBot;
#if SPT5
    }

    private static bool ExcludeSentries(WildSpawnType wildSpawnType)
    {
        return SAINEnabled.VanillaSentries && wildSpawnType == WildSpawnType.sentry;
#endif
    }

    private static bool ExcludeBloodHounds(WildSpawnType wildSpawnType)
    {
        return SAINEnabled.VanillaBloodHounds
            && (wildSpawnType == WildSpawnType.arenaFighter || wildSpawnType == WildSpawnType.arenaFighterEvent);
    }

    private static bool ExcludeLabyrinthBots(WildSpawnType wildSpawnType)
    {
        return SAINEnabled.VanillaLabyrinthBots && WildSpawn.IsLabyrinthBot(wildSpawnType);
    }

    private static bool ExcludeSpecialBots(WildSpawnType wildSpawnType)
    {
        return SAINEnabled.VanillaSpecialBots && WildSpawn.IsSpecialBot(wildSpawnType);
    }

    public static bool IsPlayerScav(Profile profile)
    {
        // Handle the old version of creating player Scavs
        if (profile?.Info?.Nickname?.Contains(" (") == true)
        {
            return true;
        }

        // Check for player Scavs created by SPT
        return profile?.Info?.Settings?.Role == WildSpawnType.assault && !string.IsNullOrEmpty(profile.Info.MainProfileNickname);
    }

    /// <summary>
    /// Is this player a sain bot, and are they also in combat state?
    /// </summary>
    /// <param name="player"></param>
    /// <returns></returns>
    public static bool IsBotInCombat(IPlayer player)
    {
        return IsBotInCombat(player, out _);
    }

    public static bool IsBotInCombat(IPlayer player, out BotComponent bot)
    {
#if SPT5
        return GetSAIN(player, out bot) && bot.SAINLayersActive;
#else
        GetSAIN(player.ProfileId, out bot);
        return bot != null && bot.SAINLayersActive;
#endif
    }

    public static bool GetSAIN(string profileId, out BotComponent sain)
    {
        sain = null;
        if (profileId.IsNullOrEmpty())
        {
            return false;
        }

        if (IsBotExcluded(profileId))
        {
            return false;
        }

        return BotManagerComponent.Instance != null
            && BotManagerComponent.Instance.BotSpawnController.BotDictionary.TryGetValue(profileId, out sain);
    }

    // The switches as last applied to the brain layers, so a bot's component always matches its layers
    private static VanillaBotSettings SAINEnabled
    {
        get { return BigBrainHandler.BrainAssignment.AppliedVanillaBots; }
    }
}
