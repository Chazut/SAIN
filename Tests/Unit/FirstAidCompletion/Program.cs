using System.Reflection;

#if SPT5
using Comfort.Common;
using EFT;
using SAIN.Patches.Fixes;
using SPTushonka.Reflection.Patching;

var patch = new DisposedFirstAidCompletionPatch();
if (patch.Target != typeof(BotFirstAid.__c__DisplayClass42_0).GetMethod("_ApplyToSelf_b__1"))
    throw new Exception("Wrong first aid completion target.");
if (new DisposedSurgeryCompletionPatch().Target != typeof(BotSurgicalKit.__c__DisplayClass11_0).GetMethod("_ApplyToCurrentPart_b__1"))
    throw new Exception("Wrong surgery completion target.");

var game = new AbstractGame();
var weapons = new BotWeaponManager();
var owner = new BotOwner { WeaponManager = weapons };
var aid = new BotFirstAid { _owner = owner };
var callback = new BotFirstAid.__c__DisplayClass42_0 { __4__this = aid };
var surgery = new BotSurgicalKit { _owner = owner };
var surgeryCallback = new BotSurgicalKit.__c__DisplayClass11_0 { __4__this = surgery };

foreach (var status in Enum.GetValues<GameStatus>())
{
    Singleton<AbstractGame>.Instance = game;
    game.Status = status;
    foreach (bool disposed in new[] { false, true })
    foreach (bool selectorPresent in new[] { false, true })
    {
        weapons._disposed = disposed;
        weapons.Selector = selectorPresent ? new object() : null;
        bool run = DisposedFirstAidCompletionPatch.Prefix(callback);
        bool live = status is GameStatus.Starting or GameStatus.Started or GameStatus.Running or GameStatus.Runned;
        if (run != (live || !disposed || selectorPresent))
            throw new Exception($"Unexpected callback decision for {status}, disposed={disposed}, selector={selectorPresent}.");
        if (DisposedSurgeryCompletionPatch.Prefix(surgeryCallback) != run)
            throw new Exception($"Unexpected surgery decision for {status}, disposed={disposed}, selector={selectorPresent}.");
    }
}

game.Status = GameStatus.Stopping;
weapons._disposed = true;
weapons.Selector = null;
Singleton<AbstractGame>.Instance = null;
RequireOriginal(callback, surgeryCallback);
Singleton<AbstractGame>.Instance = game;
owner.WeaponManager = null;
RequireOriginal(callback, surgeryCallback);
aid._owner = null;
surgery._owner = null;
RequireOriginal(callback, surgeryCallback);
callback.__4__this = null;
surgeryCallback.__4__this = null;
RequireOriginal(callback, surgeryCallback);
RequireOriginal(null, null);
Console.WriteLine("First aid and surgery completion passed for live, disposed and unknown owners during play and shutdown.");

static void RequireOriginal(BotFirstAid.__c__DisplayClass42_0 callback, BotSurgicalKit.__c__DisplayClass11_0 surgery)
{
    if (!DisposedFirstAidCompletionPatch.Prefix(callback) || !DisposedSurgeryCompletionPatch.Prefix(surgery))
        throw new Exception("Missing state must leave the original callback in control.");
}

internal sealed class BotFirstAid
{
    public BotOwner _owner;
    internal sealed class __c__DisplayClass42_0
    {
        public BotFirstAid __4__this;
        public void _ApplyToSelf_b__1() { }
    }
}

internal sealed class BotSurgicalKit
{
    public BotOwner _owner;
    internal sealed class __c__DisplayClass11_0
    {
        public BotSurgicalKit __4__this;
        public void _ApplyToCurrentPart_b__1(object result) { }
    }
}

internal sealed class BotWeaponManager { public bool _disposed; public object Selector; }

namespace EFT
{
    internal sealed class BotOwner { public BotWeaponManager WeaponManager; }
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
    internal static class AccessTools
    {
        public static MethodBase Method(Type type, string name) => type.GetMethod(name);
    }
}
#else
if (Assembly.GetExecutingAssembly().GetType("SAIN.Patches.Fixes.DisposedFirstAidCompletionPatch") != null)
    throw new Exception("The SPT 5 first aid completion patch leaked into the 4.1 build.");
if (Assembly.GetExecutingAssembly().GetType("SAIN.Patches.Fixes.DisposedSurgeryCompletionPatch") != null)
    throw new Exception("The SPT 5 surgery completion patch leaked into the 4.1 build.");
Console.WriteLine("SPT 4.1 excludes the first aid and surgery completion patches.");
#endif
