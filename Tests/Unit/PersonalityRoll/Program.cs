// The shared enum has the same names and values as EFT.WildSpawnType.
global using WildSpawnType = SAIN.Preset.Shared.Enums.ESainWildSpawnType;
using SAIN.Helpers;
using SAIN.Models.Preset.Personalities;
using SAIN.Preset.Shared.Models.Preset.Personalities;
using SAIN.Preset.Shared.Personalities.BasePersonality;
using SAIN.SAINComponent.Classes.Info;
using SAINServerMod.Generators;

static void Check(bool success, string name)
{
    if (!success) throw new InvalidOperationException(name);
}

var defaults = PersonalityGenerator.BuildDefaults();

// Each personality on its own with dice that always pass. No power, so only the random roll can give it.
bool Rolls(EPersonality personality, WildSpawnType role)
{
    var personalities = new PersonalityDictionary { [personality] = defaults[personality] };
    personalities.TryAdd(EPersonality.Normal, defaults[EPersonality.Normal]);
    return personalities.GetPersonality(new SAINBotInfoClass(role), out _) == personality;
}

List<WildSpawnType> soldiers = [WildSpawnType.exUsec, WildSpawnType.pmcBot, WildSpawnType.arenaFighter];
#if SPT5
soldiers.AddRange([
    WildSpawnType.blackDivision, WildSpawnType.pmcBotBlackDiv, WildSpawnType.bossBullyBlackDiv, WildSpawnType.followerBullyBlackDiv,
    WildSpawnType.bossWedge, WildSpawnType.followerWedgeLab, WildSpawnType.vsRF, WildSpawnType.vsRFSniper, WildSpawnType.sentry,
]);
#endif
foreach (var role in soldiers)
{
    Check(!Rolls(EPersonality.Rat, role), $"{role} must not be a Rat");
    Check(!Rolls(EPersonality.Coward, role), $"{role} must not be a Coward");
}

foreach (var role in new[] { WildSpawnType.assault, WildSpawnType.pmcUSEC, WildSpawnType.followerBully })
{
    Check(Rolls(EPersonality.Rat, role), $"{role} can still be a Rat");
    Check(Rolls(EPersonality.Coward, role), $"{role} can still be a Coward");
}

// These list PMCs only, or everyone, and stay open to a random roll by any bot.
foreach (var personality in new[] { EPersonality.Wreckless, EPersonality.GigaChad, EPersonality.Chad, EPersonality.SnappingTurtle })
{
    foreach (var role in soldiers.Append(WildSpawnType.assault)) Check(Rolls(personality, role), $"{role} can still be a {personality}");
}

// Gear past the end of the scale must not push the chance over the preset's maximum.
var geared = new PersonalityDictionary { [EPersonality.GigaChad] = defaults[EPersonality.GigaChad] };
geared.TryAdd(EPersonality.Normal, defaults[EPersonality.Normal]);
geared[EPersonality.GigaChad].Assignment.CanBeRandomlyAssigned = false;
float ChanceAt(float power)
{
    EFTMath.LastChance = -1;
    geared.GetPersonality(new SAINBotInfoClass(WildSpawnType.pmcUSEC, power), out _);
    return EFTMath.LastChance;
}
var rule = geared[EPersonality.GigaChad].Assignment;
Check(ChanceAt(rule.PowerLevelScaleEnd) == rule.MaxChanceIfMeetRequirements, "full chance at the end of the scale");
Check(ChanceAt(rule.PowerLevelScaleEnd * 1.5f) == rule.MaxChanceIfMeetRequirements, "no more than the maximum past it");

// A boss set to Normal is Normal, not a roll.
var bosses = SAIN.Preset.Shared.GlobalSettings.GlobalSettingsClass.Instance.Mind.PERS_BOSSES;
bosses[WildSpawnType.bossKilla] = EPersonality.Normal;
var everyone = new PersonalityDictionary();
foreach (var pair in defaults) everyone[pair.Key] = pair.Value;
Check(everyone.GetPersonality(new SAINBotInfoClass(WildSpawnType.bossKilla), out _) == EPersonality.Normal, "a boss set to Normal stays Normal");
Check(everyone.GetPersonality(new SAINBotInfoClass(WildSpawnType.bossKnight), out _) == EPersonality.GigaChad, "the other bosses keep theirs");

Console.WriteLine($"Personality rolls: {soldiers.Count} soldier roles passed.");

// Stand-ins for the game and the client.
static class EFTMath { public static float LastChance; public static bool RandomBool(float chance) { LastChance = chance; return chance > 0; } }
static class Text { public static bool IsNullOrEmpty(this string value) => string.IsNullOrEmpty(value); }

namespace SAIN.Helpers
{
    static class SAINJson { public static T Deserialize<T>(string json) where T : new() => new(); }
}

namespace SAIN.Extensions
{
    static class Roles { public static WildSpawnType ToESain(this WildSpawnType role) => role; }
}

namespace SAIN.Models.Preset.Personalities
{
    class NicknamesModel { public Dictionary<string, EPersonality> NicknamePersonalities { get; } = []; }
}

namespace SAIN.SAINComponent.Classes.Info
{
    public class SAINBotInfoClass(WildSpawnType role, float power = 0) { public BotProfile Profile { get; } = new(role, power); }

    public class BotProfile(WildSpawnType role, float power)
    {
        public string NickName => "";
        public WildSpawnType WildSpawnType => role;
        public bool IsPMC => false;
        public float PowerLevel => power;
        public int PlayerLevel => 1;
    }
}

namespace SAIN
{
    static class SAINPlugin { public static readonly LoadedPresetStub LoadedPreset = new(); }
    class LoadedPresetStub { public SAIN.Preset.Shared.GlobalSettings.GlobalSettingsClass GlobalSettings { get; } = SAIN.Preset.Shared.GlobalSettings.GlobalSettingsClass.Instance ?? new(); }
}

namespace UnityEngine { static class Mathf { public static float Clamp(float v, float a, float b) => Math.Clamp(v, a, b); public static float Clamp01(float v) => Math.Clamp(v, 0, 1); } }
namespace SPT.Common.Http { static class RequestHandler { public static string GetJson(string path) => ""; } }
namespace SPTushonka.Common.Http { static class RequestHandler { public static string GetJson(string path) => ""; } }
namespace SPT.Common.Utils { static class Json { public static T Deserialize<T>(string json) where T : new() => new(); } }
namespace EFT { class BotOwner { } }
