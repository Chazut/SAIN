using System.Reflection;

#if SPT5
using Comfort.Common;
using EFT;
using SAIN.Patches.Fixes;
using SPTushonka.Reflection.Patching;
using Draw = BotWeaponSelector.__c__DisplayClass58_0;

if (new DisposedWeaponDrawPatch().Target != typeof(Draw).GetMethod("_TryChangeToSlot_b__0"))
    throw new Exception("Wrong weapon draw completion target.");
if (new DisposedWeaponTakenPatch().Target != typeof(BotWeaponSelector).GetMethod("OnWeaponTaken"))
    throw new Exception("Wrong direct weapon completion target.");

var game = new AbstractGame();
Singleton<AbstractGame>.Instance = game;
var manager = new BotWeaponManager();
var owner = new BotOwner { WeaponManager = manager };
var selector = new BotWeaponSelector { _owner = owner };
var callback = new Draw { __4__this = selector };
int cases = 0, skipped = 0;
foreach (var status in Enum.GetValues<GameStatus>())
foreach (var state in Enum.GetValues<EBotState>())
foreach (bool disposed in new[] { false, true })
foreach (bool selectorGone in new[] { false, true })
foreach (bool meleeGone in new[] { false, true })
{
    game.Status = status;
    owner.BotState = state;
    manager._disposed = disposed;
    manager.Selector = selectorGone ? null : selector;
    manager.Melee = meleeGone ? null : new object();
    bool run = DisposedWeaponDrawPatch.Prefix(callback);
    bool direct = DisposedWeaponTakenPatch.Prefix(selector);
    bool live = status is GameStatus.Starting or GameStatus.Started or GameStatus.Running or GameStatus.Runned;
    if (direct != run || run != (live || state != EBotState.NonActive || !disposed || !selectorGone || !meleeGone))
        throw new Exception($"Unexpected draw decision for {status}, {state}, disposed={disposed}, selectorGone={selectorGone}, meleeGone={meleeGone}.");
    if (!run) skipped++;
    cases++;
}

game.Status = GameStatus.Stopping;
owner.BotState = EBotState.NonActive;
Singleton<AbstractGame>.Instance = null;
RequireOriginal(callback);
Singleton<AbstractGame>.Instance = game;
owner.WeaponManager = null;
RequireOriginal(callback);
selector._owner = null;
RequireOriginal(callback);
callback.__4__this = null;
RequireOriginal(callback);
RequireOriginal(null);
Console.WriteLine($"Passed {cases} states per draw path, skipped {skipped} stale completions per path and preserved all unknown states.");

static void RequireOriginal(Draw callback)
{
    if (!DisposedWeaponDrawPatch.Prefix(callback) || !DisposedWeaponTakenPatch.Prefix(callback?.__4__this))
        throw new Exception("Missing state must leave the original callback in control.");
}

internal sealed class BotWeaponSelector
{
    public BotOwner _owner;
    public void OnWeaponTaken(object result) { }
    internal sealed class __c__DisplayClass58_0
    {
        public BotWeaponSelector __4__this;
        public void _TryChangeToSlot_b__0(object result) { }
    }
}
internal sealed class BotWeaponManager { public bool _disposed; public BotWeaponSelector Selector; public object Melee; }
namespace EFT
{
    internal enum EBotState { NonActive, PreActive, Active, ActiveFail, Disposed }
    internal sealed class BotOwner { public EBotState BotState; public BotWeaponManager WeaponManager; }
    internal enum GameStatus { Stopped, Running, Runned, Starting, Started, Stopping, SoftStopping }
    internal sealed class AbstractGame { public GameStatus Status; }
}
namespace Comfort.Common { internal static class Singleton<T> { public static T Instance; } }
namespace SAIN { internal static class Logger { public static void LogDebug(string message) { } } }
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
if (Assembly.GetExecutingAssembly().GetType("SAIN.Patches.Fixes.DisposedWeaponDrawPatch") != null
    || Assembly.GetExecutingAssembly().GetType("SAIN.Patches.Fixes.DisposedWeaponTakenPatch") != null)
    throw new Exception("The SPT 5 weapon draw completion patch leaked into the 4.1 build.");
Console.WriteLine("SPT 4.1 excludes the weapon draw completion patch.");
#endif
