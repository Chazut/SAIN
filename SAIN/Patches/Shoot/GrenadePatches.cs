using System.Reflection;
using EFT.InventoryLogic;
using HarmonyLib;
using SAIN.Components;
using SAIN.Preset.Shared.GlobalSettings;
#if SPT5
using SPTushonka.Reflection.Patching;
using UnityEngine;
#else
using SPT.Reflection.Patching;
#endif

namespace SAIN.Patches.Shoot.Grenades;

public class SetGrenadePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotGrenadeController), nameof(BotGrenadeController.SetThrowParams));
    }

    [PatchPostfix]
    public static void Patch(ThrowWeap potentialGrenade, BotGrenadeController __instance)
    {
        if (potentialGrenade == null)
        {
            return;
        }
#if SPT5
        if (DisableGrenadesPatch.DropSecuredPick(__instance))
        {
            return;
        }
#endif
        if (!BotManagerComponent.Instance.GetSAIN(__instance._owner, out var botComponent))
        {
            return;
        }

        //__instance.Mass = potentialGrenade.Weight;
        botComponent.Grenade.MyGrenade = potentialGrenade;
    }
}

public class ResetGrenadePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotGrenadeController), nameof(BotGrenadeController.CheckGrenade));
    }

    [PatchPostfix]
    public static void Patch(BotGrenadeController __instance)
    {
#if SPT5
        DisableGrenadesPatch.DropSecuredPick(__instance);
#endif
        if (!BotManagerComponent.Instance.GetSAIN(__instance._owner, out var botComponent))
        {
            return;
        }

        botComponent.Grenade.MyGrenade = __instance.grenade;
    }
}

// SPT 5.0: 4.1 hooked the BotGrenadeController.HaveGrenade getter. On 1.3.5 that getter (grenade != null) shares its
// native code with 6 unrelated getters, so patching it would run this for them too. The same rules now gate the two
// places a throw actually starts: DoThrow (CallerCount 9) and CanThrowGrenade(from, target) (CallerCount 2).
public class DisableGrenadesPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
#if SPT5
        return AccessTools.Method(typeof(BotGrenadeController), nameof(BotGrenadeController.DoThrow));
    }

    [PatchPrefix]
    public static bool Patch(BotGrenadeController __instance, ref bool __result)
    {
        if (GrenadeAllowed(__instance))
        {
            return true;
        }
        __result = false;
        return false;
    }

    public static bool GrenadeAllowed(BotGrenadeController grenades)
    {
#else
        return AccessTools.PropertyGetter(typeof(BotGrenadeController), nameof(BotGrenadeController.HaveGrenade));
    }

    [PatchPostfix]
    public static void Patch(BotGrenadeController __instance, ref bool __result)
    {
        if (!__result)
        {
            return;
        }

#endif
        var settings = GlobalSettingsClass.Instance.General;
        if (!settings.BotsUseGrenades)
        {
#if SPT5
            return false;
        }

        if (InSecuredContainer(grenades))
        {
            return false;
        }

        if (SAINEnableClass.GetSAIN(grenades._owner, out BotComponent bot))
#else
            __result = false;
            return;
        }

        if (SAINEnableClass.GetSAIN(__instance._owner.ProfileId, out BotComponent bot))
#endif
        {
            if (!bot.Info.FileSettings.Core.CanGrenade)
            {
#if SPT5
                return false;
#else
                __result = false;
                return;
#endif
            }

            var goalEnemy = bot.EnemyController.GoalEnemy;
            if (goalEnemy == null)
            {
#if SPT5
                return false;
#else
                __result = false;
                return;
#endif
            }

            if (!settings.BotVsBotGrenade && goalEnemy.IsAI)
            {
#if SPT5
                return false;
            }
        }
        return true;
    }

    // SPT 5.0: the server's Partisan (bossPartisan) is the only bot that can carry a grenade in its secured container.
    // The game's bot picks that grenade, but the throw then fails with "Couldn't throw grenade: Can't find container
    // for item" (seen 2 in 157 raids, both Partisan). Don't start a throw with a grenade inside the secured container.
    private static bool _securedLogged;

    // 2026-12-06: blocking DoThrow/CanThrowGrenade wasn't enough: a Customs raid still logged two failed Partisan throws
    // before the first block. So the pick itself is dropped where the game makes it (CheckGrenade, SetThrowParams):
    // with no grenade picked, no throw path can start one.
    internal static bool DropSecuredPick(BotGrenadeController grenades)
    {
        if (!InSecuredContainer(grenades))
        {
            return false;
        }
        try
        {
            grenades.grenade = null;
        }
        catch { }
        return true;
    }

    private static bool InSecuredContainer(BotGrenadeController grenades)
    {
        try
        {
            var grenade = grenades.grenade;
            if (grenade == null)
            {
                return false;
            }
            var secured = grenades._owner?.GetPlayer?.Inventory?.Equipment?.GetSlot(EquipmentSlot.SecuredContainer)?.ContainedItem;
            if (secured == null || !grenade.IsChildOf(secured))
            {
                return false;
            }
            if (!_securedLogged)
            {
                _securedLogged = true;
                Logger.LogInfo($"Blocked a grenade throw from the secured container ({grenades._owner?.Profile?.Info?.Settings?.Role}); logged once per session");
            }
            return true;
        }
        catch
        {
            return false;
        }
    }
}

public class DisableGrenadesPatch2 : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(
            typeof(BotGrenadeController),
            nameof(BotGrenadeController.CanThrowGrenade),
            [typeof(Vector3), typeof(Vector3)]
        );
    }

    [PatchPrefix]
    public static bool Patch(BotGrenadeController __instance, ref bool __result)
    {
        if (DisableGrenadesPatch.GrenadeAllowed(__instance))
        {
            return true;
        }
        __result = false;
        return false;
    }
}
#else
                __result = false;
            }
        }
    }
}
#endif
