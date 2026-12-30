using System.Reflection;
using EFT;
using SAIN;
using SAIN.Patches.Fixes;
using SAIN.SAINComponent.Classes.WeaponFunction;

static void Check(bool success, string name)
{
    if (!success) throw new InvalidOperationException(name);
}

var target = (MethodBase)typeof(RemoveSkillIssueController)
    .GetMethod("GetTargetMethod", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(new RemoveSkillIssueController(), null);
Check(target?.Name == "ShouldApplyDamage", "Entry point");

// Returns what the game ends up using when its own rule says "cancel the hit".
static bool Counts(BotOwner owner)
{
    bool result = false;
#if SPT5
    bool game = RemoveSkillIssueController.Patch(new BotEnemiesMissController { _owner = owner }, ref result);
#else
    bool game = RemoveSkillIssueController.Patch(owner, ref result);
#endif
    return !game && result;
}

var sniper = new BotOwner("sniper");
var sain = new BotOwner("sain");
var vanilla = SAINPlugin.LoadedPreset.GlobalSettings.General.VanillaBots;
Check(!Counts(sniper), "A vanilla bot keeps the game's rule");
Check(Counts(sain), "A SAIN bot's hit counts");
vanilla.VanillaBotsKeepMissRule = false;
Check(Counts(sniper) && Counts(sain), "Option off: every hit counts");
SAINPlugin.LoadedPreset = null;
Check(!Counts(sniper) && Counts(sain), "No preset yet: as by default");
#if SPT5
Check(Counts(null), "No owner");
#endif
Check(FirstShotMiss.Applies(true, float.PositiveInfinity), "The first shot goes wide");
Check(!FirstShotMiss.Applies(true, 0.1f), "The rest of a burst does not");
Check(FirstShotMiss.Applies(true, 0.6f), "The next trigger pull can go wide again");
Check(!FirstShotMiss.Applies(false, float.PositiveInfinity), "Switched off: never");
Console.WriteLine("PASS: vanilla miss rule");

class BotEnemiesMissController
{
    public BotOwner _owner;
    public bool ShouldApplyDamage() => false;
}

namespace EFT
{
    class BotOwner(string id)
    {
        public string ProfileId => id;
        public bool ShouldApplyDamage() => false;
    }
}

namespace SAIN
{
    class Preset
    {
        public Preset GlobalSettings => this;
        public Preset General => this;
        public Preset VanillaBots => this;
        public bool VanillaBotsKeepMissRule = true;
    }

    static class SAINPlugin { public static Preset LoadedPreset = new(); }
    static class SAINEnableClass { public static bool IsBotExcluded(string id) => id != "sain"; }
}

namespace HarmonyLib
{
    static class AccessTools { public static MethodInfo Method(Type type, string name) => type.GetMethod(name); }
}

#if SPT5
namespace SPTushonka.Reflection.Patching
#else
namespace SPT.Reflection.Patching
#endif
{
    public abstract class ModulePatch { protected abstract MethodBase GetTargetMethod(); }
    class PatchPrefixAttribute : Attribute;
}
