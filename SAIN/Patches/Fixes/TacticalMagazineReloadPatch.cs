using System;
using System.Reflection;
using Comfort.Common;
using EFT;
using EFT.Interactive;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace SAIN.Patches;

public sealed class TacticalMagazineReloadPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotReload), nameof(BotReload.ReloadMagazine));
    }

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
        );
    }

    internal static bool AllowReload(Player.FirearmController firearm, Magazine magazine, Callback callback)
    {
        var reload = _caller;
        if (reload == null)
        {
            return true;
        }

        // ClientFirearmController may also enter the base method. Decide only once.
        _caller = null;
        if (
            reload._owner == null
            || firearm == null
            || firearm.Blindfire
            || !firearm.CanStartReload()
            || firearm.IsHandsProcessing()
            || !SAINEnableClass.GetSAIN(reload._owner, out var bot)
            || bot?.Info?.WeaponInfo == null
            || !bot.Info.WeaponInfo.GetMagazineRecovery().BeginEmergency(firearm.Item, magazine)
        )
        {
            return true;
        }

        bool delivered = false;
        Callback complete = (System.Action<IResult>)(result =>
        {
            if (delivered)
            {
                return;
            }

            delivered = true;
            callback?.Invoke(result);
        });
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
        if (player != null && __result != null && GameIdentity.Cast<Magazine>(item) != null && SAINEnableClass.GetSAIN(player, out var bot))
        {
            bot?.Info?.WeaponInfo?.DiscardedMagazine?.ObserveDrop(item, __result);
        }
    }
}
