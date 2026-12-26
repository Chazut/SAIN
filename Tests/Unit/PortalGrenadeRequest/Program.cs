using System.Reflection;

#if SPT5
using SAIN.Patches.Generic;

var target = new BlockPortalGrenadeRequestPatch().Target;
if (target != typeof(BotGrenadeToPortal).GetMethod(nameof(BotGrenadeToPortal.CheckPortalsToThrow)))
    throw new Exception("The guard must only intercept the portal request path.");

Check(null, allow: true);
Check(new BotOwner(IsAI: false, InCombat: true), allow: true);
Check(new BotOwner(IsAI: true, InCombat: false), allow: true);
Check(new BotOwner(IsAI: true, InCombat: true), allow: false);
Console.WriteLine("Portal grenade request targeting, pass-through and fallback checks passed.");

static void Check(BotOwner owner, bool allow)
{
    var portal = new BotGrenadeToPortal(owner);
    foreach (bool initial in new[] { false, true })
    {
        bool result = initial;
        bool invoke = BlockPortalGrenadeRequestPatch.Patch(portal, ref result);
        if (invoke != allow || result != (allow && initial))
            throw new Exception($"Unexpected portal result for {owner}, initial={initial}.");
    }
}

internal sealed record BotOwner(bool IsAI, bool InCombat);
internal sealed class BotGrenadeToPortal(BotOwner owner)
{
    public BotOwner _owner = owner;
    public bool CheckPortalsToThrow() => true;
}

namespace SAIN
{
    internal static class SAINEnableClass
    {
        public static bool IsBotInCombat(BotOwner owner) => owner.InCombat;
    }
}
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
if (Assembly.GetExecutingAssembly().GetType("SAIN.Patches.Generic.BlockPortalGrenadeRequestPatch") != null)
    throw new Exception("The portal hook is specific to SPT 5.");
Console.WriteLine("SPT 4.1 excludes the portal grenade request patch.");
#endif
