using System.Text.Json;
using SAIN.Preset.Shared.Enums;
using SAIN.Preset.Shared.Tactics;
using SAINServerMod.Generators;
using SPTarkov.DI.Annotations;

namespace SAINServerMod.Services;

[Injectable(InjectionType.Singleton)]
public sealed class TacticalPresetService
{
    private readonly TacticalPresetStore _store;

    public TacticalPresetService(
        ConfigService config,
        SainServerConfigService server,
        PresetService customs,
        PresetGenerationService generation
    )
    {
        _store = new(PathIn(config), () => PresetTactics(server, customs, generation));
    }

    /// <summary>Without a SAIN preset to follow. For tests.</summary>
    public TacticalPresetService(ConfigService config)
    {
        _store = new(PathIn(config));
    }

    private static string PathIn(ConfigService config)
    {
        return Path.Combine(config.ModPath, "config", "TacticalPresets.json");
    }

    /// <summary>Tactics difficulty for a SAIN preset. Custom presets go by the one they were made from.</summary>
    public static string TacticsFor(SAINDifficulty difficulty)
    {
        return difficulty switch
        {
            SAINDifficulty.easy => "Easy",
            SAINDifficulty.lesshard => "Normal",
            _ => "Hard",
        };
    }

    private static string PresetTactics(SainServerConfigService server, PresetService customs, PresetGenerationService generation)
    {
        string name = server.Config.ForcedPresetName;
        if (string.IsNullOrWhiteSpace(name))
        {
            return TacticsFor(SAINDifficulty.hard);
        }

        // Same order as everywhere else: a custom preset goes before a built-in one with its name.
        string? custom = customs.GetCustomAsync(name).GetAwaiter().GetResult();
        if (string.IsNullOrWhiteSpace(custom))
        {
            return TacticsFor(
                generation.Presets.FirstOrDefault(p => p.Info.Name == name)?.Info.BaseSAINDifficulty ?? SAINDifficulty.hard
            );
        }

        try
        {
            using var preset = JsonDocument.Parse(custom);
            return
                preset.RootElement.TryGetProperty("Info", out var info)
                && info.TryGetProperty("BaseSAINDifficulty", out var made)
                && Enum.TryParse(made.ToString(), out SAINDifficulty difficulty)
                ? TacticsFor(difficulty)
                : TacticsFor(SAINDifficulty.hard);
        }
        catch (JsonException)
        {
            return TacticsFor(SAINDifficulty.hard);
        }
    }

    public TacticalLibrary Read()
    {
        return _store.Read();
    }

    public TacticalProfile Active()
    {
        return _store.Active();
    }

    public TacticalProfile Active(out bool humanOpponentsOnly)
    {
        return _store.Active(out humanOpponentsOnly);
    }

    public void SetHumanOpponentsOnly(bool enabled, long revision)
    {
        _store.SetHumanOpponentsOnly(enabled, revision);
    }

    public void SetMatchPreset(bool enabled, long revision)
    {
        _store.SetMatchPreset(enabled, revision);
    }

    public void Save(TacticalProfile draft, long revision, string? originalName = null)
    {
        _store.Save(draft, revision, originalName);
    }

    public void Delete(string name, long revision)
    {
        _store.Delete(name, revision);
    }

    public void Activate(string name, long revision)
    {
        _store.Activate(name, revision);
    }
}
