using System;
using System.Reflection;
using Comfort.Common;
using EFT;
using EFT.Interactive;
using EFT.InventoryLogic;
using HarmonyLib;
using UnityEngine;
#if SPT5
using SPTushonka.Reflection.Patching;
#else
using System.Collections.Generic;
using System.Reflection.Emit;
using SPT.Reflection.Patching;
#endif

namespace SAIN.Patches;

public sealed class TacticalMagazineReloadPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotReload), nameof(BotReload.ReloadMagazine));
    }

#if SPT5
    // ReloadMagazine runs natively on IL2CPP. Only redirect the nested ReloadMag call,
    // leaving the game's bookkeeping, timers and original callback in place.
    [ThreadStatic]
    private static BotReload _caller;

    [PatchPrefix]
    private static void Begin(BotReload __instance, out BotReload __state)
    {
        __state = _caller;
        _caller = __instance;
    }

    [PatchFinalizer]
    private static void End(BotReload __state)
    {
        _caller = __state;
    }

    internal static MethodBase ReloadMethod(Type controller)
    {
        return AccessTools.DeclaredMethod(
            controller,
            nameof(Player.FirearmController.ReloadMag),
            new[] { typeof(Magazine), typeof(ItemAddress), typeof(Callback) }
#else
    // Redirect only the call inside BotReload. Preserve its original callback, timers, speech and bookkeeping.
    [PatchTranspiler]
    private static IEnumerable<CodeInstruction> RouteQuickReload(IEnumerable<CodeInstruction> instructions)
    {
        // BotReload.ShootController is an interface. Its callvirt operand is NOT the
        // concrete Player.FirearmController method, even when that is the runtime instance.
        var list = new List<CodeInstruction>(instructions);
        var original = AccessTools.Method(
            typeof(IFirearmHandsController),
            nameof(IFirearmHandsController.ReloadMag),
            new[] { typeof(Magazine), typeof(ItemAddress), typeof(Callback) }
        );
        int matches = 0;
        foreach (var i in list)
        {
            if (i.Calls(original))
            {
                matches++;
            }
        }

        if (matches != 1)
        {
            throw new InvalidOperationException(
                "W04 expected one IFirearmHandsController.ReloadMag call in BotReload.ReloadMagazine; found " + matches
#endif
        );
    }

#if SPT5
    internal static bool AllowReload(Player.FirearmController firearm, Magazine magazine, Callback callback)
    {
        var reload = _caller;
        if (reload == null)
        {
            return true;
        }

        // ClientFirearmController may also enter the base method. Decide only once.
        _caller = null;
#else
        foreach (var i in list)
        {
            if (!i.Calls(original))
            {
                yield return i;
                continue;
            }

            var owner = new CodeInstruction(i) { opcode = OpCodes.Ldarg_0, operand = null };
            yield return owner;
            yield return new CodeInstruction(
                OpCodes.Call,
                AccessTools.Method(typeof(TacticalMagazineReloadPatch), nameof(DispatchMagazineReload))
            );
        }
    }

    private static void DispatchMagazineReload(
        IFirearmHandsController controller,
        Magazine magazine,
        ItemAddress address,
        Callback callback,
        BotReload reload
    )
    {
#endif
        if (
#if SPT5
            reload._owner == null
            || firearm == null
#else
            controller is not Player.FirearmController firearm
            || reload?._owner == null
#endif
            || firearm.Blindfire
            || !firearm.CanStartReload()
            || firearm.IsHandsProcessing()
#if SPT5
            || !SAINEnableClass.GetSAIN(reload._owner, out var bot)
#else
            || !SAINEnableClass.GetSAIN(reload._owner.ProfileId, out var bot)
#endif
            || bot?.Info?.WeaponInfo == null
            || !bot.Info.WeaponInfo.GetMagazineRecovery().BeginEmergency(firearm.Item, magazine)
        )
        {
#if SPT5
            return true;
#else
            controller.ReloadMag(magazine, address, callback);
            return;
#endif
        }

        bool delivered = false;
#if SPT5
        Callback complete = (System.Action<IResult>)(result =>
#else
        Callback complete = result =>
#endif
        {
            if (delivered)
            {
                return;
            }

            delivered = true;
            callback?.Invoke(result);
#if SPT5
        });
#else
        };
#endif
        try
        {
            firearm.QuickReloadMag(magazine, complete);
        }
        catch (Exception ex)
        {
            if (!delivered)
            {
                complete.Fail(ex.Message);
            }

            Logger.LogWarning("Emergency magazine reload failed: " + ex.Message);
        }
#if SPT5

        return false;
    }
}

public sealed class TacticalFirearmReloadPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() => TacticalMagazineReloadPatch.ReloadMethod(typeof(Player.FirearmController));

    [PatchPrefix]
    private static bool Prefix(Player.FirearmController __instance, Magazine magazine, Callback callback) =>
        TacticalMagazineReloadPatch.AllowReload(__instance, magazine, callback);
}

public sealed class TacticalClientReloadPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() => TacticalMagazineReloadPatch.ReloadMethod(typeof(ClientFirearmController));

    [PatchPrefix]
    private static bool Prefix(ClientFirearmController __instance, Magazine magazine, Callback callback) =>
        TacticalMagazineReloadPatch.AllowReload(__instance, magazine, callback);
#else
    }
#endif
}

public sealed class TacticalMagazineDropPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(
            typeof(EFT.GameWorld),
            nameof(EFT.GameWorld.ThrowItem),
            new[]
            {
                typeof(Item),
                typeof(IPlayer),
                typeof(Vector3),
                typeof(Quaternion),
                typeof(Vector3),
                typeof(Vector3),
                typeof(bool),
                typeof(bool),
                typeof(float),
            }
        );
    }

    [PatchPostfix]
    private static void Observe(Item item, IPlayer player, LootItem __result)
    {
#if SPT5
        if (player != null && __result != null && GameIdentity.Cast<Magazine>(item) != null && SAINEnableClass.GetSAIN(player, out var bot))
#else
        if (item is Magazine && player != null && __result != null && SAINEnableClass.GetSAIN(player.ProfileId, out var bot))
#endif
        {
            bot?.Info?.WeaponInfo?.DiscardedMagazine?.ObserveDrop(item, __result);
        }
    }
}
