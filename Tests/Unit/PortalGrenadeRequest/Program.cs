using System.Reflection;

#if SPT5
using EFT;
using SAIN.Patches.Generic;
using SAIN.Patches.Generic.Fixes;

var target = new BlockPortalGrenadeRequestPatch().Target;
if (target != typeof(BotGrenadeToPortal).GetMethod(nameof(BotGrenadeToPortal.CheckPortalsToThrow)))
    throw new Exception("The guard must only intercept the portal request path.");

Check(null, allow: true);
Check(new BotOwner(IsAI: false, InCombat: true), allow: true);
Check(new BotOwner(IsAI: true, InCombat: false), allow: true);
Check(new BotOwner(IsAI: true, InCombat: true), allow: false);
Console.WriteLine("Portal grenade request targeting, pass-through and fallback checks passed.");

var cached = new CachedGrenadeRequestPatch().Target;
if (cached != typeof(BotRequestController).GetMethod(
        nameof(BotRequestController.TryActivateThrowGrenadeRequest), [typeof(Player), typeof(bool), typeof(Il2CppSystem.Action)]))
    throw new Exception("The cached request must target the native player overload.");

CheckCached(null, allow: false);
CheckCached(new Player(null), allow: false);
CheckCached(new Player(new AIData(null)), allow: true);
CheckCached(new Player(new AIData(new AIPlaceInfo(null))), allow: false);
CheckCached(new Player(new AIData(new AIPlaceInfo([]))), allow: true);
CheckCached(new Player(new AIData(new AIPlaceInfo([new object()]))), allow: true);
Console.WriteLine("Cached grenade request targeting, missing target and cache checks passed.");

static void CheckCached(Player target, bool allow)
{
    foreach (bool onlyCached in new[] { false, true })
    foreach (bool initial in new[] { false, true })
    {
        bool result = initial;
        bool expected = !onlyCached || allow;
        if (CachedGrenadeRequestPatch.Patch(target, onlyCached, ref result) != expected || result != (expected && initial))
            throw new Exception($"Unexpected grenade request result for {target}, cached={onlyCached}, initial={initial}.");
    }
}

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

internal sealed class BotRequestController
{
    public bool TryActivateThrowGrenadeRequest(Player targetToThrow, bool onlyCached, System.Action callbackFinish) => true;
    public bool TryActivateThrowGrenadeRequest(Player targetToThrow, bool onlyCached, Il2CppSystem.Action callbackFinish) => true;
}

namespace Il2CppSystem
{
    internal sealed class Action;
}
namespace EFT
{
    internal sealed record Player(AIData AIData);
    internal sealed record AIData(AIPlaceInfo PlaceInfo);
    internal sealed record AIPlaceInfo(object[] GrenadePlaces);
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
    internal static class AccessTools
    {
        public static MethodBase Method(Type type, string name) => type.GetMethod(name);
        public static MethodBase Method(Type type, string name, Type[] parameters) => type.GetMethod(name, parameters);
    }
}
#else
if (Assembly.GetExecutingAssembly().GetType("SAIN.Patches.Generic.BlockPortalGrenadeRequestPatch") != null)
    throw new Exception("The portal hook is specific to SPT 5.");
Console.WriteLine("SPT 4.1 excludes the portal grenade request patch.");
if (Assembly.GetExecutingAssembly().GetType("SAIN.Patches.Generic.Fixes.CachedGrenadeRequestPatch") != null)
    throw new Exception("The cached request hook is specific to SPT 5.");
Console.WriteLine("SPT 4.1 excludes the cached grenade request patch.");
#endif
