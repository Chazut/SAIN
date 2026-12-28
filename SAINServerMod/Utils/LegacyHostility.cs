#if SPT5
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using SAIN.Preset.Shared.GlobalSettings;
using SAIN.Preset.Shared.GlobalSettings.Categories;

namespace SAINServerMod.Utils;

internal static class LegacyHostility
{
    // Only the startup importer uses these defaults. Explicit preset fields are
    // deserialized last, so a saved WebUI choice always wins on subsequent loads.
    internal static JsonSerializerOptions ForUpgrade(string path, Action<string> warn)
    {
        var values = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        try
        {
            if (!File.Exists(path))
                return SAINJsonUtil.Indented;

            bool combat = false;
            foreach (var raw in File.ReadLines(path))
            {
                var line = raw.Trim();
                if (line.StartsWith('['))
                    combat = line.Equals("[Combat]", StringComparison.OrdinalIgnoreCase);
                else if (combat && !line.StartsWith('#'))
                {
                    int split = line.IndexOf('=');
                    if (split > 0 && bool.TryParse(line[(split + 1)..], out bool enabled))
                        values[line[..split].Trim()] = enabled;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            warn($"[SAIN] Could not import legacy hostility settings. Using preset defaults. {ex.Message}");
            return SAINJsonUtil.Indented;
        }

        if (!values.ContainsValue(false))
            return SAINJsonUtil.Indented;

        CombatSettings CreateCombat() => new()
        {
            PmcRivalry = values.GetValueOrDefault("Hostile PMC Groups", true),
            PmcScavHostility = values.GetValueOrDefault("PMC and Scav Hostility", true),
            PmcCultistHostility = values.GetValueOrDefault("PMC and Cultist Hostility", true),
            BlackDivisionHostility = values.GetValueOrDefault("Black Division Hostility", true),
            LabsHostility = values.GetValueOrDefault("Labs Scourge Hostility", true),
        };

        return new JsonSerializerOptions(SAINJsonUtil.Indented)
        {
            TypeInfoResolver = SAINJsonUtil.Indented.TypeInfoResolver!.WithAddedModifier(type =>
            {
                if (type.Type == typeof(GlobalSettingsClass))
                    type.CreateObject = () => new GlobalSettingsClass { Combat = CreateCombat() };
                else if (type.Type == typeof(CombatSettings))
                    type.CreateObject = CreateCombat;
            }),
        };
    }
}
#endif
