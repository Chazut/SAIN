using BepInEx.Unity.IL2CPP;
using EFT;
using MoreBotsAPI.Components;
using SAIN.Components;
using SAIN.SAINComponent.Classes.Decision;

const string id = "com.morebotsapi.tacticaltoaster";
var firstWorld = GameWorldComponent.Instance = new();
var actor = new Player();
void Check(ContactFaction expected)
{
    if (CombatEscortIdentities.IdentityOf(actor).Faction != expected)
        throw new Exception($"Incorrect identity, expected {expected}");
}
PluginInfo Plugin(string faction)
{
    var provider = new BasePlugin();
    provider.Registry.WildSpawnTypeFactionDict[WildSpawnType.custom] = [faction];
    return new PluginInfo { Instance = provider };
}
Check(ContactFaction.None);
var old = IL2CPPChainloader.Instance.Plugins[id] = Plugin("RUAF");
Check(ContactFaction.RUAF);
Check(ContactFaction.RUAF);
if (old.Instance.Lookups != 1) throw new Exception("Repeated lookup for same player");
var current = IL2CPPChainloader.Instance.Plugins[id] = Plugin("UNTAR");
Check(ContactFaction.UNTAR);
GameWorldComponent.Instance = new();
current.Instance.Registry.WildSpawnTypeFactionDict[WildSpawnType.custom] = ["Combine"];
Check(ContactFaction.Combine);
CombatEscortIdentities.ClearWorld(firstWorld);
Check(ContactFaction.Combine);
if (current.Instance.Lookups != 2) throw new Exception("Stale disposal affected new world");
CombatEscortIdentities.ClearWorld(GameWorldComponent.Instance);
current.Instance.Registry.WildSpawnTypeFactionDict[WildSpawnType.custom] = ["ISB"];
Check(ContactFaction.ISB);
IL2CPPChainloader.Instance.Plugins.Clear();
Check(ContactFaction.None);
actor.Profile.Info.Settings.Role = WildSpawnType.vsRF;
Check(ContactFaction.RUAF);
actor.Profile.Info.Settings.Role = WildSpawnType.pmcBotBlackDiv;
Check(ContactFaction.BlackDivision);
actor.Profile.Info.Settings.Role = WildSpawnType.exUsecFree;
Check(ContactFaction.Rogue);
Console.WriteLine("C32: native factions, absent, late discovery, cache, provider replacement, two worlds, stale disposal, removal passed.");

namespace BepInEx.Unity.IL2CPP {
    public class BasePlugin {
        internal readonly FactionManager Registry = new();
        public int Lookups;
        public FactionManager Manager { get { Lookups++; return Registry; } }
    }
    public class PluginInfo { public BasePlugin Instance; }
    public sealed class IL2CPPChainloader {
        public static readonly IL2CPPChainloader Instance = new();
        public readonly Dictionary<string,PluginInfo> Plugins = new();
    }
}
namespace SAIN {
    public static class Logger { public static void LogWarning(object message) => throw new Exception(message.ToString()); }
}
namespace EFT {
    public enum WildSpawnType { custom, vsRF, pmcBotBlackDiv, exUsecFree }
    public class Player { public Profile Profile = new(); }
    public class Profile { public Info Info = new(); }
    public class Info { public Settings Settings = new(); }
    public class Settings { public WildSpawnType Role; }
}
namespace MoreBotsAPI.Components { public class FactionManager {
    public Dictionary<WildSpawnType,List<string>> WildSpawnTypeFactionDict = new();
} }
namespace SAIN.Preset {
    public static class BotTypeDefinitions { public static Dictionary<WildSpawnType,Definition> BotTypes = new(); }
    public class Definition { public string Section; }
}
namespace SAIN.Components { public class GameWorldComponent { public static GameWorldComponent Instance; } }
// The role assessment in the same source file also refers to the score clamp.
namespace SAIN.SAINComponent.Classes.Decision { static class CombatUtilityScores {
    internal static double Unit(double value) => Math.Clamp(value, 0, 1);
} }
