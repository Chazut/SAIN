using System.Reflection;
using EFT.InventoryLogic;
using HarmonyLib;
using SAIN.Components;
using SAIN.Preset.Shared.GlobalSettings;
using SPTushonka.Reflection.Patching;
using UnityEngine;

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
        var settings = GlobalSettingsClass.Instance.General;
        if (!settings.BotsUseGrenades)
        {
            return false;
        }

        if (SAINEnableClass.GetSAIN(grenades._owner, out BotComponent bot))
        {
            if (!bot.Info.FileSettings.Core.CanGrenade)
            {
                return false;
            }

            var goalEnemy = bot.EnemyController.GoalEnemy;
            if (goalEnemy == null)
            {
                return false;
            }

            if (!settings.BotVsBotGrenade && goalEnemy.IsAI)
            {
                return false;
            }
        }
        return true;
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
