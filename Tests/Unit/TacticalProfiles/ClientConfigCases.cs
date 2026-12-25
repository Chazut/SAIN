using System.Text.Json;
using SAIN.Preset.Server;
using SAIN.Preset.Shared.Tactics;
#if SPT5
using SPTushonka.Common.Http;
#else
using SPT.Common.Http;
#endif

internal static class ClientConfigCases
{
    internal static void Run()
    {
        static string Config(string name, bool canEdit, TacticalProfile tactics, bool humanOnly = false) =>
            JsonSerializer.Serialize(new { ForcedPresetName = name, EditingAllowed = canEdit, Tactics = tactics, HumanOpponentsOnly = humanOnly });

        RequestHandler.Reply = Config("Twitch Players", true, TacticalCatalog.BuiltIn("Hard"), true);
        ServerConfigClient.Fetch();
        var hard = ServerConfigClient.Tactics;
        if (!ServerConfigClient.HumanOpponentsOnly || hard?.Name != "Hard" || ServerConfigClient.ForcedPresetName != "Twitch Players")
            throw new Exception("Clean install did not load the server's base and tactical preset");
        var invalid = hard.Copy();
        invalid.Version = 999;
        foreach (var reply in new[] { Config("Unrelated", false, invalid), "{", "null", "" })
        {
            RequestHandler.Reply = reply;
            ServerConfigClient.Fetch();
            if (ServerConfigClient.ForcedPresetName != "Twitch Players" || !ServerConfigClient.EditingAllowed ||
                !ServerConfigClient.HumanOpponentsOnly || !ReferenceEquals(hard, ServerConfigClient.Tactics))
                throw new Exception("Invalid response partially changed the active server settings");
        }
        RequestHandler.Reply = Config("Twitch Players", false, TacticalCatalog.BuiltIn("Normal"));
        ServerConfigClient.Fetch();
        if (ServerConfigClient.Tactics?.Name != "Normal" || ServerConfigClient.ForcedPresetName != "Twitch Players" ||
            ServerConfigClient.EditingAllowed || ServerConfigClient.HumanOpponentsOnly)
            throw new Exception("The next valid response did not replace the previous snapshot");
        Console.WriteLine("Server snapshot: Hard, four invalid responses and recovery to Normal passed.");
    }
}
