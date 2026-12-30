using System.Reflection;
using System.Text.Json.Serialization;
using SAIN.Preset.Shared.Attributes;
using SAIN.Preset.Shared.BotSettings.SAINSettings;
using SAIN.Preset.Shared.Enums;
using SAIN.Preset.Shared.Helpers;
using SAINServerMod.Generators;
using SAINServerMod.Utils;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Tables;

static void Check(bool success, string name)
{
    if (!success) throw new InvalidOperationException(name);
}

static void Near(float actual, float expected, string name) => Check(Math.Abs(actual - expected) < .0001f, $"{name}: expected {expected}, got {actual}");

// The server keeps the game's names only as JSON names, and its number types can differ.
var copied = new SAINSettingsClass();
var unmatched = new HashSet<string>();
SettingsCopier.CopyValues(new ServerRole(), copied, SettingsCopier.ShouldCopyDefault, unmatched);
Near(copied.Aiming.MAX_AIMING_UPGRADE_BY_TIME, .15f, "smallest aim error, by JSON name");
Near(copied.Aiming.MAX_AIM_TIME, .3f, "longest aim time, from a double");
Near(copied.Aiming.DAMAGE_TO_DISCARD_AIM_0_100, 16f, "hit knock chance, from an int");
Near(copied.Aiming.BASE_HIT_AFFECTION_DELAY_SEC, .57f, "hit knock time, by C# name");
Near(copied.Aiming.MIN_TIME_DISCARD_AIM_SEC, new SAINSettingsClass().Aiming.MIN_TIME_DISCARD_AIM_SEC, "an unset value keeps SAIN's default");
Near(copied.Aiming.FIRST_CONTACT_ADD_SEC, new SAINSettingsClass().Aiming.FIRST_CONTACT_ADD_SEC, "a field without [CopyValue] is left alone");
Check(!unmatched.Contains("Aiming.MIN_TIME_DISCARD_AIM_SEC"), "an unset value has a source");
Check(unmatched.Contains("Aiming.MAX_TIME_DISCARD_AIM_SEC"), "a field no server member matches is reported");
Check(unmatched.Contains("Shoot.AUTOMATIC_FIRE_SCATTERING_COEF"), "a missing category is reported");
SettingsCopier.CopyValues(new TextRole(), copied, SettingsCopier.ShouldCopyDefault, unmatched);
Check(unmatched.Contains("Grenade.GrenadePrecision"), "a value that is no number is reported");

// The installed SPT version must have a source for every [CopyValue] field.
unmatched.Clear();
var categories = Activator.CreateInstance<DifficultyCategories>();
foreach (var property in typeof(DifficultyCategories).GetProperties().Where(p => p.CanWrite && p.GetIndexParameters().Length == 0))
{
    if (property.PropertyType.GetConstructor(Type.EmptyTypes) != null) property.SetValue(categories, Activator.CreateInstance(property.PropertyType));
}
SettingsCopier.CopyValues(categories, new SAINSettingsClass(), SettingsCopier.ShouldCopyDefault, unmatched);
Check(unmatched.Count == 0, $"SPT has no {string.Join(", ", unmatched)}");

// The game's newer list goes on top of the bot files, for the right type and difficulty only, and never for PMCs.
BotPreset Entry(string role, bool use = true, string difficulty = "normal", double spread = .085) => new()
{
    UseThis = use, Role = role, BotDifficulty = difficulty, ScatteringPerMeter = spread, MaxAimingUpgradeByTime = .85, FirstContactAddSec = .75, CoefIfMove = 1.3,
};
float Spread(ESainWildSpawnType type, ESainBotDifficulty difficulty, params BotPreset[] list)
{
    var settings = new SAINSettingsClass();
    settings.Core.ScatteringPerMeter = .02f;
    BotPresetValues.Apply(list, type, difficulty, settings);
    return settings.Core.ScatteringPerMeter;
}
Check(Spread(ESainWildSpawnType.followerSanitar, ESainBotDifficulty.normal, Entry("bossKilla"), Entry("followerSanitar")) == .085f, "Newer list used");
Check(Spread(ESainWildSpawnType.followerSanitar, ESainBotDifficulty.hard, Entry("followerSanitar")) == .02f, "Only its own difficulty");
Check(Spread(ESainWildSpawnType.followerSanitar, ESainBotDifficulty.normal, Entry("followerSanitar", false)) == .02f, "Switched off entry");
Check(Spread(ESainWildSpawnType.pmcBEAR, ESainBotDifficulty.normal, Entry("pmcBEAR")) == .02f, "PMCs keep the bot files' aim");

// Exercise the generator with different easy and normal inputs in both game tables.
static DifficultyCategories WithHitChance(float chance)
{
    var settings = Activator.CreateInstance<DifficultyCategories>();
    settings.Aiming = new() { DamageToDiscardAim0100 = chance };
    return settings;
}
var bots = new BotTable { Types = [], Base = null!, Core = null! };
var botFile = new BotType { BotDifficulty = new() { ["easy"] = WithHitChance(5), ["normal"] = WithHitChance(16) } };
bots.Types["pmcbear"] = botFile;
bots.Types["assault"] = botFile;
#if SPT5
var overlay = new List<BotPreset>();
foreach (string role in new[] { "pmcBotBlackDiv", "bossWedge", "followerWedgeLab" })
{
    bots.Types[role.ToLowerInvariant()] = botFile;
    overlay.Add(Entry(role, difficulty: "easy", spread: .045));
    overlay.Add(Entry(role));
}
var game = new GlobalTable
{
    BotPresets = overlay, Configuration = null!, LocationInfection = [], BotWeaponScatterings = [],
    ItemPresets = [], InventoryTarcoinMigrationProdAllowedAids = [],
};
#else
GlobalTable game = null!;
#endif
var generation = new PresetGenerationService(bots, game, null!, null!, new SPTarkov.Server.Core.Utils.Cloners.FastCloner(), null!);
var presets = generation.GenerateDefaults();
var baseline = presets.Single(p => p.Info.BaseSAINDifficulty == SAINDifficulty.hard);
Near(baseline.BotSettings[ESainWildSpawnType.pmcBEAR].Settings[ESainBotDifficulty.easy].Aiming.DAMAGE_TO_DISCARD_AIM_0_100, 16, "PMCs use normal bot data on easy");
Near(baseline.BotSettings[ESainWildSpawnType.assault].Settings[ESainBotDifficulty.easy].Aiming.DAMAGE_TO_DISCARD_AIM_0_100, 5, "Scavs keep easy bot data");
#if SPT5
Near(baseline.BotSettings[ESainWildSpawnType.followerWedgeLab].Settings[ESainBotDifficulty.easy].Core.ScatteringPerMeter, .085f, "Wedge guards use normal bot_presets on easy");
#endif
var custom = generation.Generate(SAINDifficulty.hard, "Custom", "").ToBundle();
custom.BotSettings[ESainWildSpawnType.pmcBEAR].Settings[ESainBotDifficulty.easy].Aiming.DAMAGE_TO_DISCARD_AIM_0_100 = 42;
var saved = generation.ComposeCustom(custom).BotSettings[ESainWildSpawnType.pmcBEAR].Settings;
Near(saved[ESainBotDifficulty.easy].Aiming.DAMAGE_TO_DISCARD_AIM_0_100, 42, "Custom easy edits survive");
Near(saved[ESainBotDifficulty.normal].Aiming.DAMAGE_TO_DISCARD_AIM_0_100, 16, "Editing easy leaves normal alone");

foreach (var preset in presets)
{
    bool quick = preset.Info.BaseSAINDifficulty is SAINDifficulty.veryhard or SAINDifficulty.deathwish;
    float shortest = preset.Info.BaseSAINDifficulty switch { SAINDifficulty.deathwish => .12f, SAINDifficulty.veryhard => .2f, _ => .3f };
    Check(preset.GlobalSettings.Aiming.MinAimTime == shortest, $"{preset.Info.Name}: shortest aim time");
    var scav = preset.BotSettings[ESainWildSpawnType.assault].Settings[ESainBotDifficulty.normal];
    Check(scav.Aiming.FirstShotsMiss == !quick, $"{preset.Info.Name}: scavs' first shots miss");
}
ESainWildSpawnType[] easyIsNormal =
[
    ESainWildSpawnType.pmcBEAR, ESainWildSpawnType.pmcUSEC,
#if SPT5
    ESainWildSpawnType.blackDivision, ESainWildSpawnType.pmcBotBlackDiv, ESainWildSpawnType.bossBullyBlackDiv,
    ESainWildSpawnType.followerBullyBlackDiv, ESainWildSpawnType.bossWedge, ESainWildSpawnType.followerWedgeLab,
    ESainWildSpawnType.vsRF, ESainWildSpawnType.vsRFSniper, ESainWildSpawnType.sentry,
#endif
];
foreach (var preset in presets)
{
    foreach (var (role, group) in preset.BotSettings)
    {
        string difference = Differences(group.Settings[ESainBotDifficulty.easy], group.Settings[ESainBotDifficulty.normal]);
        bool expected = easyIsNormal.Contains(role);
        Check(role.IsEasySameAsNormal() == expected, $"{role}: easy rule");
        if (expected) Check(difference == "", $"{preset.Info.Name}, {role}: easy differs from normal in {difference}");
    }

    // The rule must not reach other roles.
    var scav = preset.BotSettings[ESainWildSpawnType.assault].Settings;
    Check(scav[ESainBotDifficulty.easy].Move.STRAFE_SPEED < scav[ESainBotDifficulty.normal].Move.STRAFE_SPEED, $"{preset.Info.Name}: easy Scavs stay easy");

    foreach (var (role, group) in preset.BotSettings)
    {
        bool lies = true;
#if SPT5
        lies = role is not (ESainWildSpawnType.bossWedge or ESainWildSpawnType.followerWedgeLab);
#endif
        Check(group.Settings.Values.All(s => s.Move.PRONE_TOGGLE == lies), $"{preset.Info.Name}, {role}: prone");
    }
}

// PMCs see further than most, and no preset called harder may give them a looser aim than Default.
var byName = presets.ToDictionary(p => p.Info.Name, p => p.BotSettings);
foreach (var difficulty in new[] { ESainBotDifficulty.easy, ESainBotDifficulty.normal, ESainBotDifficulty.hard, ESainBotDifficulty.impossible })
{
    SAINSettingsClass Of(string preset, ESainWildSpawnType role) => byName[preset][role].Settings[difficulty];
    Check(Of("Default", ESainWildSpawnType.pmcBEAR).Core.VisibleDistance > Of("Default", ESainWildSpawnType.assault).Core.VisibleDistance, $"{difficulty}: PMCs see further than Scavs");
    Check(Of("Default", ESainWildSpawnType.exUsec).Core.VisibleDistance == 225f, $"{difficulty}: Rogues keep the game's long sight");
    foreach (var role in new[] { ESainWildSpawnType.pmcBEAR, ESainWildSpawnType.pmcUSEC })
    {
        var harder = Of("Default with Harder PMCs", role).Aiming;
        var plain = Of("Default", role).Aiming;
        Check(harder.MAX_AIMING_UPGRADE_BY_TIME < plain.MAX_AIMING_UPGRADE_BY_TIME, $"{difficulty} {role}: Harder PMCs aim closer");
        Check(harder.MAX_AIM_TIME < plain.MAX_AIM_TIME, $"{difficulty} {role}: Harder PMCs aim faster");
    }
}

// From the easiest preset to the hardest, nothing may get weaker again.
string[] ladder = ["Baby Bots", "Less Difficult", "Default", "Default with Harder PMCs", "I Like Pain", "Death Wish"];
foreach (var role in byName["Default"].Keys)
{
    foreach (var difficulty in byName["Default"][role].Settings.Keys)
    {
        for (int i = 1; i < ladder.Length; i++)
        {
            var (easier, harder) = (byName[ladder[i - 1]][role], byName[ladder[i]][role]);
            var (from, to) = (easier.Settings[difficulty], harder.Settings[difficulty]);
            string step = $"{role} {difficulty}, {ladder[i - 1]} to {ladder[i]}";
            Check(harder.DifficultyModifier >= easier.DifficultyModifier, $"{step}: weapon handling");
            Check(to.Move.STRAFE_SPEED >= from.Move.STRAFE_SPEED, $"{step}: strafe speed {from.Move.STRAFE_SPEED} {to.Move.STRAFE_SPEED}");
            Check(to.Shoot.FireratMulti >= from.Shoot.FireratMulti, $"{step}: fire rate");
            Check(to.Shoot.BurstMulti >= from.Shoot.BurstMulti, $"{step}: burst length");
            Check(to.Core.VisibleAngle >= from.Core.VisibleAngle, $"{step}: field of view");
            Check(to.Core.VisibleDistance >= from.Core.VisibleDistance, $"{step}: sight range");
            Check(to.Aiming.MAX_AIMING_UPGRADE_BY_TIME <= from.Aiming.MAX_AIMING_UPGRADE_BY_TIME, $"{step}: closest aim");
            Check(to.Aiming.MAX_AIM_TIME <= from.Aiming.MAX_AIM_TIME, $"{step}: aim time");
            Check(to.Aiming.FIRST_CONTACT_ADD_SEC <= from.Aiming.FIRST_CONTACT_ADD_SEC, $"{step}: first contact");
            Check(to.Aiming.COEF_IF_MOVE <= from.Aiming.COEF_IF_MOVE, $"{step}: aim on the move");
            Check(to.Difficulty.ScatteringCoef <= from.Difficulty.ScatteringCoef, $"{step}: scatter");
            Check(to.Difficulty.ACCURACY_SPEED_COEF <= from.Difficulty.ACCURACY_SPEED_COEF, $"{step}: aim speed");
        }
    }
}

var globals = presets.ToDictionary(p => p.Info.Name, p => p.GlobalSettings);
for (int i = 1; i < ladder.Length; i++)
{
    var (from, to) = (globals[ladder[i - 1]], globals[ladder[i]]);
    string step = $"{ladder[i - 1]} to {ladder[i]}";
    // Harder PMCs is Default for everybody else.
    bool same = ladder[i] == "Default with Harder PMCs";
    void Falls(float a, float b, string what) => Check(same ? b == a : b < a, $"{step}: {what} {a} {b}");
    Falls(from.Shoot.BOT_RECOIL_COEF, to.Shoot.BOT_RECOIL_COEF, "recoil");
    Falls(from.Move.LONG_RANGE_SIDESTEP_PAUSE, to.Move.LONG_RANGE_SIDESTEP_PAUSE, "time between long range sidesteps");
    Falls(from.Difficulty.ScatteringCoef, to.Difficulty.ScatteringCoef, "scatter");
    Falls(from.Difficulty.ACCURACY_SPEED_COEF, to.Difficulty.ACCURACY_SPEED_COEF, "aim speed");
    Falls(-from.Difficulty.PRECISION_SPEED_COEF, -to.Difficulty.PRECISION_SPEED_COEF, "precision");
    Falls(-from.Difficulty.VisibleDistCoef, -to.Difficulty.VisibleDistCoef, "sight range");
    Falls(-from.Difficulty.GainSightCoef, -to.Difficulty.GainSightCoef, "spotting");
    Check(to.Difficulty.HearingDistanceCoef >= from.Difficulty.HearingDistanceCoef, $"{step}: hearing");
}

// The in-game editor clamps and rounds a value as soon as it shows it, so a preset may only use what its slider can show.
var misfits = new SortedSet<string>();
foreach (var preset in presets)
{
    Sliders(preset.GlobalSettings, "Global", preset.Info.Name);
    foreach (var group in preset.BotSettings.Values)
    {
        Sliders(group, "Bot", preset.Info.Name);
        foreach (var settings in group.Settings.Values) Sliders(settings, "Bot", preset.Info.Name);
    }
    foreach (var personality in preset.Personalities.Values) Sliders(personality, "Personality", preset.Info.Name);
}
Check(misfits.Count == 0, "Outside their slider: " + string.Join("; ", misfits));

void Sliders(object owner, string path, string preset)
{
    foreach (var field in owner.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public))
    {
        if (field.Name == "Defaults" || field.GetCustomAttribute<HiddenAttribute>() != null || field.GetValue(owner) is not { } value) continue;
        string name = $"{path}.{field.Name}";
        if (value is float number)
        {
            if (field.GetCustomAttribute<GUIValuesAttribute>() is { } slider && (number < slider.Min || number > slider.Max || Math.Abs(slider.Round(number) - number) > .00001f))
                misfits.Add($"{name} {number} on {preset}, slider {slider.Min} to {slider.Max} in steps of {1 / slider.Rounding}");
        }
        else if (field.FieldType.IsClass && field.FieldType.Namespace?.StartsWith("SAIN") == true) Sliders(value, name, preset);
    }
}

Console.WriteLine($"Live bot defaults: {presets.Count} presets passed.");

static string Differences(SAINSettingsClass a, SAINSettingsClass b)
{
    const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public;
    return string.Join(", ",
        from category in typeof(SAINSettingsClass).GetFields(flags)
        where category.FieldType.IsClass && category.FieldType.Name.EndsWith("Settings")
        from field in category.FieldType.GetFields(flags)
        where field.FieldType.IsPrimitive && !Equals(field.GetValue(category.GetValue(a)), field.GetValue(category.GetValue(b)))
        select $"{category.Name}.{field.Name}");
}

class ServerRole
{
    public ServerAiming Aiming { get; } = new();
    public ServerCore Core { get; } = new();
}

class TextRole
{
    public ServerGrenade Grenade { get; } = new();
}

class ServerAiming
{
    [JsonPropertyName("MAX_AIMING_UPGRADE_BY_TIME")]
    public float? MaxAimingUpgradeByTime { get; set; } = .15f;

    [JsonPropertyName("MAX_AIM_TIME")]
    public double? MaxAimTime { get; set; } = .3;

    [JsonPropertyName("DAMAGE_TO_DISCARD_AIM_0_100")]
    public int DamageToDiscardAim0100 { get; set; } = 16;

    public float BASE_HIT_AFFECTION_DELAY_SEC { get; set; } = .57f;

    [JsonPropertyName("MIN_TIME_DISCARD_AIM_SEC")]
    public float? MinTimeDiscardAimSec { get; set; }

    [JsonPropertyName("FIRST_CONTACT_ADD_SEC")]
    public float FirstContactAddSec { get; set; } = 9f;
}

class ServerCore
{
    public float AccuratySpeed = .2f;
    public float ScatteringPerMeter = .1f;
    public float ScatteringClosePerMeter = .1f;
}

class ServerGrenade
{
    public string GrenadePrecision { get; set; } = "none";
}
