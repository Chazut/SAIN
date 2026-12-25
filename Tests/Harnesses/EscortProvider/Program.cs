using EFT;
using MoreBotsAPI.Components;
using SAIN.Components;
using SAIN.SAINComponent.Classes.Decision;
#if SPT5
using BepInEx.Unity.IL2CPP;
#else
using BepInEx.Bootstrap;
#endif

const string id = "com.morebotsapi.tacticaltoaster";
var firstWorld = GameWorldComponent.Instance = new();
var actor = new Player();
void Check(ContactFaction expected)
{
    if (CombatEscortIdentities.IdentityOf(actor).Faction != expected)
        throw new Exception($"Incorrect identity, expected {expected}");
}
#if SPT5
var plugins = IL2CPPChainloader.Instance.Plugins;
#else
var plugins = Chainloader.PluginInfos;
#endif
PluginInfo Plugin(string faction)
{
    var provider = new PluginInfo();
    provider.Instance.Registry.WildSpawnTypeFactionDict[WildSpawnType.custom] = [faction];
    return provider;
}
Check(ContactFaction.None);
var old = plugins[id] = Plugin("RUAF");
Check(ContactFaction.RUAF);
Check(ContactFaction.RUAF);
if (old.Instance.Lookups != 1) throw new Exception("Repeated lookup for same player");
var current = plugins[id] = Plugin("UNTAR");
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
plugins.Clear();
Check(ContactFaction.None);
#if SPT5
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
    public class PluginInfo { public BasePlugin Instance = new(); }
    public sealed class IL2CPPChainloader {
        public static readonly IL2CPPChainloader Instance = new();
        public readonly Dictionary<string,PluginInfo> Plugins = new();
    }
}
namespace SAIN {
    public static class Logger { public static void LogWarning(object message) => throw new Exception(message.ToString()); }
}
#else
Console.WriteLine("C32: absent, late discovery, cache, provider replacement, two worlds, stale disposal, removal passed.");

namespace BepInEx { public class BaseUnityPlugin {
    public readonly FactionManager Registry = new(); public int Lookups;
    public object GetComponent(Type type) { Lookups++; return type == typeof(FactionManager) ? Registry : null; }
} }
namespace BepInEx.Bootstrap {
    public class PluginInfo { public BepInEx.BaseUnityPlugin Instance = new(); }
    public static class Chainloader { public static Dictionary<string,PluginInfo> PluginInfos = new(); }
}
#endif
namespace EFT {
#if SPT5
    public enum WildSpawnType { custom, vsRF, pmcBotBlackDiv, exUsecFree }
#else
    public enum WildSpawnType { custom }
#endif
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
