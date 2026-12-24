#nullable enable
using System;
using SPTushonka.Common.Http;
using SAIN.Helpers;
using SAIN.Preset.Shared.Tactics;

namespace SAIN.Preset.Server;

public static class ServerConfigClient
{
    public static string? ForcedPresetName { get; private set; }
    public static bool EditingAllowed { get; private set; } = true;
    public static TacticalProfile? Tactics { get; private set; }
    public static bool HumanOpponentsOnly { get; private set; }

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

            var config = SAINJson.Deserialize<ClientConfig>(json);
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
        public string? ForcedPresetName { get; set; }
        public bool EditingAllowed { get; set; } = true;
        public TacticalProfile? Tactics { get; set; }
        public bool HumanOpponentsOnly { get; set; }
    }
}
