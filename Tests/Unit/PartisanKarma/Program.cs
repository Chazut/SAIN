using System.Reflection;
#if SPT5
using SAIN.Patches.Fixes;
using World = Comfort.Common.Singleton<EFT.GameWorld>;

if (new PartisanKarmaWorldPatch().Target != typeof(AIPlaceLogicPartisan).GetMethod("PlayerWithWorstKarma"))
    throw new Exception("Wrong Partisan target.");
Check(false);
World.Instance = new EFT.GameWorld();
Check(false);
World.Instance.AllAlivePlayersList = [];
Check(true);
World.Instance.AllAlivePlayersList.Add(new object());
Check(true);
World.Instance = null;
Check(false);
World.Instance = new EFT.GameWorld { AllAlivePlayersList = [] };
Check(true);
Console.WriteLine("Partisan lookup follows world availability across raids.");

static void Check(bool enabled)
{
    if (PartisanKarmaWorldPatch.Prefix() != enabled) throw new Exception("Unexpected Partisan lookup decision.");
}

internal sealed class AIPlaceLogicPartisan { public object PlayerWithWorstKarma() => null; }
namespace EFT { internal sealed class GameWorld { public List<object> AllAlivePlayersList; } }
namespace Comfort.Common { internal static class Singleton<T> { public static T Instance; } }
namespace SPTushonka.Reflection.Patching
{
    internal abstract class ModulePatch
    {
        protected abstract MethodBase GetTargetMethod();
        public MethodBase Target => GetTargetMethod();
    }
    internal sealed class PatchPrefixAttribute : Attribute;
}
namespace HarmonyLib
{
    internal static class AccessTools { public static MethodBase Method(Type type, string name) => type.GetMethod(name); }
}
#else
if (Assembly.GetExecutingAssembly().GetType("SAIN.Patches.Fixes.PartisanKarmaWorldPatch") != null)
    throw new Exception("The SPT 5 Partisan patch leaked into the 4.1 build.");
Console.WriteLine("SPT 4.1 excludes the Partisan patch.");
#endif
