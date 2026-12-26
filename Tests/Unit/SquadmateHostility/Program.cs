using System.Reflection;
using EFT;
using SAIN.Patches;

static void Check(bool success, string name)
{
    if (!success) throw new InvalidOperationException(name);
}

var lead = new BotOwner("lead");
var joiner = new BotOwner("joiner");
var outsider = new BotOwner("outsider");
var target = typeof(SquadmateHostilityPatch).GetMethod("GetTargetMethod", BindingFlags.NonPublic | BindingFlags.Instance);
var method = (MethodBase)target.Invoke(new SquadmateHostilityPatch(), null);
#if SPT5
Check(method.GetParameters().Length == 2, "IL2CPP entry point");
#else
Check(method.GetParameters().Length == 1, "Mono entry point");
#endif
var group = new BotsGroup(lead, outsider);
group.Enemies.Add(joiner.GetPlayer, true);
group.Enemies.Add(outsider.GetPlayer, true);
lead.EnemiesController.EnemyInfos.Add(joiner.GetPlayer, true);
lead.EnemiesController.EnemyInfos.Add(outsider.GetPlayer, true);
lead.Memory.GoalEnemy = joiner.GetPlayer;
lead.Memory.LastEnemy = outsider.GetPlayer;

SquadmateHostilityPatch.AfterJoin(group, joiner);
Check(group.Enemies.Count == 2 && lead.Memory.GoalEnemy != null, "Rejected join");

group.Members[1] = joiner;
lead.Disabled = joiner.Disabled = true;
SquadmateHostilityPatch.AfterJoin(group, joiner);
Check(group.Enemies.Count == 2 && lead.Memory.GoalEnemy != null, "Vanilla group");

lead.Disabled = joiner.Disabled = false;
SquadmateHostilityPatch.AfterJoin(group, joiner);
Check(group.Enemies.Count == 1 && group.Enemies.ContainsKey(outsider.GetPlayer), "Group cleanup before registration");
Check(lead.Memory.GoalEnemy == null && lead.Memory.LastEnemy == outsider.GetPlayer, "Only clear matching goals");
Check(lead.EnemiesController.EnemyInfos.Count == 1 && lead.EnemiesController.EnemyInfos.ContainsKey(outsider.GetPlayer), "Native cache");

SAINEnableClass.Register(lead);
SAINEnableClass.Register(joiner);
lead.EnemyController.Enemies.UnionWith(["joiner", "outsider"]);
joiner.EnemyController.Enemies.Add("lead");
joiner.Memory.GoalEnemy = outsider.GetPlayer;
joiner.Memory.LastEnemy = lead.GetPlayer;
joiner.EnemiesController.EnemyInfos.Add(lead.GetPlayer, true);
SquadmateHostilityPatch.AfterJoin(group, joiner);
SquadmateHostilityPatch.AfterJoin(group, joiner);
Check(lead.EnemyController.Enemies.SetEquals(["outsider"]) && joiner.EnemyController.Enemies.Count == 0, "Both SAIN caches");
Check(joiner.Memory.LastEnemy == null && joiner.Memory.GoalEnemy == outsider.GetPlayer, "Reverse goal");
Check(joiner.EnemiesController.EnemyInfos.Count == 0 && group.Removals == 1, "Idempotent removal");
lead.Disabled = true;
lead.EnemyController.Enemies.Add("joiner");
lead.Memory.GoalEnemy = joiner.GetPlayer;
SquadmateHostilityPatch.AfterJoin(group, joiner);
Check(lead.Memory.GoalEnemy == joiner.GetPlayer && lead.EnemyController.Enemies.Contains("joiner"), "Excluded member");
Console.WriteLine("Squadmate hostility checks passed.");

static class SAINEnableClass
{
    static readonly Dictionary<string, Component> Registered = [];
    public static bool IsSAINDisabledForBot(BotOwner owner) => owner.Disabled;
    public static void Register(BotOwner owner) => Registered.Add(owner.ProfileId, new Component(owner));
    public static bool GetSAIN(string id, out Component owner) => Registered.TryGetValue(id, out owner);
}

class BotsGroup(params BotOwner[] members)
{
    public BotOwner[] Members = members;
    public int MembersCount => Members.Length;
    public BotOwner Member(int i) => Members[i];
    public Dictionary<IPlayer, bool> Enemies = [];
    public int Removals;
#if SPT5
    public BotsGroup BotGroupHostility => this;
    public void AddMember(BotOwner owner, bool activation) { }
    public void RemoveEnemyAction(IPlayer player) => Removals++;
#else
    public void AddMember(BotOwner owner) { }
    public void RemoveEnemy(IPlayer player, EBotEnemyCause cause) { Removals++; Enemies.Remove(player); }
#endif
}

namespace EFT
{
    record Component(BotOwner BotOwner) { public BotOwner EnemyController => BotOwner; }
    enum EBotEnemyCause { AddNewMember }
    record IPlayer(string ProfileId);
    class BotOwner(string id)
    {
        public IPlayer GetPlayer = new(id);
        public string ProfileId => GetPlayer.ProfileId;
        public bool Disabled;
        public BotOwner Memory => this;
        public IPlayer GoalEnemy, LastEnemy;
        public BotOwner EnemiesController => this;
        public Dictionary<IPlayer, bool> EnemyInfos = [];
        public void Remove(IPlayer player) => EnemyInfos.Remove(player);
        public BotOwner EnemyController => this;
        public HashSet<string> Enemies = [];
        public void RemoveEnemy(string who) => Enemies.Remove(who);
        public T TryCast<T>() where T : class => this as T;
    }
}

namespace HarmonyLib
{
    static class AccessTools
    {
        public static MethodInfo Method(Type type, string name, Type[] args) => type.GetMethod(name, args);
    }
}

#if SPT5
namespace SPTushonka.Reflection.Patching
#else
namespace SPT.Reflection.Patching
#endif
{
    abstract class ModulePatch { protected abstract MethodBase GetTargetMethod(); }
    class PatchPostfixAttribute : Attribute;
}
