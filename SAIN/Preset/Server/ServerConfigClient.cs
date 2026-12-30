#if SPT5
#nullable enable
#endif
using System;
#if SPT5
using SPTushonka.Common.Http;
using SAIN.Helpers;
#endif
using SAIN.Preset.Shared.Tactics;
#if !SPT5
using SPT.Common.Http;
using SPT.Common.Utils;
#endif

namespace SAIN.Preset.Server;

public static class ServerConfigClient
{
#if SPT5
    public static string? ForcedPresetName { get; private set; }
#else
    public static string ForcedPresetName { get; private set; }
#endif
    public static bool EditingAllowed { get; private set; } = true;
#if SPT5
    public static TacticalProfile? Tactics { get; private set; }
#else
    public static TacticalProfile Tactics { get; private set; }
#endif
    public static bool HumanOpponentsOnly { get; private set; }
    public static bool SaveDebugZips { get; private set; } = true;

    /// <summary>This player's SPT profile name, null until they made a character.</summary>
#if SPT5
    public static string? ProfileName { get; private set; }
#else
    public static string ProfileName { get; private set; }
#endif

    public static bool ForcedActive
    {
        get { return !string.IsNullOrEmpty(ForcedPresetName); }
    }

    /// <summary>Selection is locked (players can't switch presets) when the server forces one.</summary>
    public static bool PresetLocked
    {
        get { return ForcedActive; }
    }

    public static void Fetch()
    {
        try
        {
            string json = RequestHandler.GetJson("/sain/config");
            if (string.IsNullOrEmpty(json) || json == "null")
            {
                return;
            }

#if SPT5
            var config = SAINJson.Deserialize<ClientConfig>(json);
#else
            var config = Json.Deserialize<ClientConfig>(json);
#endif
            if (config != null)
            {
                if (config.Tactics != null)
                {
                    TacticalCatalog.Validate(config.Tactics);
                }

                ForcedPresetName = config.ForcedPresetName;
                EditingAllowed = config.EditingAllowed;
                Tactics = config.Tactics;
                HumanOpponentsOnly = config.HumanOpponentsOnly;
                SaveDebugZips = config.SaveDebugZips;
                ProfileName = string.IsNullOrEmpty(config.ProfileName) ? null : config.ProfileName;
                Logger.LogInfo($"[SAIN] Server config: forced='{ForcedPresetName}', editingAllowed={EditingAllowed}");
            }
        }
        catch (Exception ex)
        {
            Logger.LogError($"[SAIN] Failed to fetch server config: {ex.Message}");
        }
    }

    private sealed class ClientConfig
    {
#if SPT5
        public string? ForcedPresetName { get; set; }
        public bool EditingAllowed { get; set; } = true;
        public TacticalProfile? Tactics { get; set; }
        public bool HumanOpponentsOnly { get; set; }
        public bool SaveDebugZips { get; set; } = true;
        public string? ProfileName { get; set; }
#else
        public string ForcedPresetName;
        public bool EditingAllowed = true;
        public TacticalProfile Tactics;
        public bool HumanOpponentsOnly;
        public bool SaveDebugZips = true;
        public string ProfileName;
#endif
    }
}
