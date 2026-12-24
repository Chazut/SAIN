using System.Text.Json;
using System.Text.Json.Nodes;
using SAIN.Helpers;
using SAIN.Preset.Server;
using SAIN.Preset.Shared.Enums;
using SAIN.Preset.Shared.GlobalSettings;
using SAIN.Preset.Shared.Models.WS;
using SAIN.Preset.Shared.Preset;
using SAIN.Preset.Shared.Tactics;
using SAINServerMod.Callbacks;
using SAINServerMod.Generators;
using SAINServerMod.Services;
using SAINServerMod.Utils;
using SAINServerMod.Web.Updates;
using SPTarkov.Server.Core.Utils;
using SPTushonka.Common.Http;

internal static class ServerRoundTrip
{
    internal static async Task Verify(
        SainServerConfigService server, PresetGenerationService generation, TacticalPresetService tactics, ActivePresetService api)
    {
        int checks = 0;
        void Require(bool ok, string detail)
        {
            checks++;
            if (!ok) throw new Exception(detail);
        }

        // Exercise the HTTP callbacks and client serializers without starting a game or writing to the installation.
        var routes = new SAINCallbacks(new JsonUtil([]), null!, generation, null!, null!, null!, server, tactics, null!);
        server.Config.ForcedPresetName = "Default";
        server.Config.AllowClientEditing = false;
        server.Config.EditAllowlist.Add("editor");
        var defaults = await routes.GetDefaultPresets("", null!, "guest");
        var bundles = SAINJson.Deserialize<List<SAINPresetBundle>>(JsonSerializer.Serialize(defaults.Payload))!;
        Require(bundles.Count == generation.Presets.Count, "Default preset count");
        var preset = bundles.Single(p => p.Info.Name == "Default");
        foreach (var role in new[]
        {
            ESainWildSpawnType.blackDivision, ESainWildSpawnType.vsRF, ESainWildSpawnType.vsRFSniper,
            ESainWildSpawnType.sentry, ESainWildSpawnType.bossWedge, ESainWildSpawnType.pmcBotBlackDiv,
            ESainWildSpawnType.followerWedgeLab, ESainWildSpawnType.bossScourgeEventLab,
        })
            Require(bundles.All(b => b.BotSettings[role].Settings.Count == 4), $"SPT 5 role {role}");

        var globals = preset.GlobalSettings;
        GlobalSettingsClass.Instance = globals;
        globals.General.VanillaBots.VanillaRUAF = true;
        globals.General.VanillaBots.VanillaBlackDivision = true;
        globals.General.VanillaBots.VanillaWedge = true;
        globals.Talk.TalkativeBlackDivision = false;
        var exported = SAINJson.Serialize(preset);
        var reloaded = SAINJsonUtil.Deserialize<SAINPresetBundle>(exported)!;
        Require(JsonNode.DeepEquals(JsonNode.Parse(exported), JsonNode.Parse(SAINJsonUtil.Serialize(reloaded))),
            "Full preset round trip between SPT 5 client and server");
        Require(ReferenceEquals(globals, GlobalSettingsClass.Instance), "Loading another preset kept the active globals");
        Require(reloaded.GlobalSettings.General.VanillaBots is { VanillaRUAF: true, VanillaBlackDivision: true, VanillaWedge: true }
            && !reloaded.GlobalSettings.Talk.TalkativeBlackDivision, "SPT 5 role options");

        var custom = TacticalCatalog.BuiltIn("Hard");
        custom.Name = "Test bushes";
        custom.Values["General.BushSuppression.RustleChance"] = "21";
        custom.Values["General.BushSuppression.AimRadius"] = "0.75";
        tactics.Save(custom, tactics.Read().Revision);
        foreach (var mode in new[] { "Off", "Easy", "Normal", "Hard", custom.Name })
        {
            tactics.Activate(mode, tactics.Read().Revision);
            bool humansOnly = mode == custom.Name;
            tactics.SetHumanOpponentsOnly(humansOnly, tactics.Read().Revision);
            foreach (var session in new[] { "editor", "guest" })
            {
                var response = await routes.GetClientConfig("", null!, session);
                RequestHandler.Reply = JsonSerializer.Serialize(response.Payload);
                ServerConfigClient.Fetch();
                Require(ServerConfigClient.Tactics?.Name == mode && ServerConfigClient.ForcedPresetName == "Default",
                    $"Client selected {mode}");
                Require(ServerConfigClient.HumanOpponentsOnly == humansOnly && ServerConfigClient.EditingAllowed == (session == "editor"),
                    $"Session and opponent filters for {mode}");
            }
            var client = SAINJson.Deserialize<GlobalSettingsClass>(SAINJson.Serialize(globals))!;
            TacticalCatalog.Apply(ServerConfigClient.Tactics!, client);
            var active = await api.GetActivePresetAsync() ?? throw new Exception("No active preset");
            Require(active.GlobalSettings.CombatTacticsEnabled == (mode != "Off")
                && active.GlobalSettings.CombatTacticsEnabled == client.CombatTacticsEnabled, $"Mode {mode}");
            Require(active.GlobalSettings.General.BushSuppression.AimRadius == client.General.BushSuppression.AimRadius
                && active.GlobalSettings.General.BushSuppression.RustleChance == client.General.BushSuppression.RustleChance,
                $"Bush settings in {mode}");
            if (humansOnly)
                Require(client.General.BushSuppression is { RustleChance: 21f, AimRadius: 0.75f }, "Custom bush settings");
        }

        foreach (var change in Enum.GetValues<EPresetSyncChange>())
        {
            var message = new SAINPresetSyncMessage { PresetName = custom.Name, Change = change };
            var decoded = SAINJson.Deserialize<SAINPresetSyncMessage>(SAINJsonUtil.Serialize(message));
            Require(decoded?.Change == change && decoded.PresetName == message.PresetName, $"Sync message {change}");
        }

        static bool Compatible(string body) => GitHubReleaseService.IsCompatible(new GitHubRelease { Body = body });
        Require(Compatible("<!-- compat: SPT 5.0 -->"), "SPT 5 release");
        Require(Compatible("<!-- compatibility: SPT 4.1, SPT 5.0 -->"), "Dual-target release");
        Require(!Compatible("<!-- compat: SPT 4.1 -->") && !Compatible(""), "Unverified or incompatible release");
        Console.WriteLine($"{checks} SPT 5 round-trip checks passed across {bundles.Count} presets and {preset.BotSettings.Count} roles.");
    }
}
