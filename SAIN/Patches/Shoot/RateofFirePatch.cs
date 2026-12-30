using System.Reflection;
using EFT;
using EFT.InventoryLogic;
using HarmonyLib;
using SAIN.Components;
using SAIN.SAINComponent.Classes.WeaponFunction;
using UnityEngine;
using static SAIN.Helpers.Shoot;
#if SPT5
using SPTushonka.Reflection.Patching;
#else
using SPT.Reflection.Patching;
#endif

namespace SAIN.Patches.Shoot.RateOfFire;

public class BotShootPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(ShootData), nameof(ShootData.Shoot));
    }

    [PatchPrefix]
    public static bool PatchPrefix(ShootData __instance, ref bool __result)
    {
        BotOwner botOwner = __instance._owner;
#if SPT5
        if (!SAINEnableClass.GetSAIN(botOwner, out BotComponent bot))
#else
        if (!SAINEnableClass.GetSAIN(botOwner.ProfileId, out BotComponent bot))
#endif
        {
            return true;
        }

        __result = false;
        if (__instance.ShootController == null)
        {
            return false;
        }

        BotUnderbarrelLauncherController underbarrelLauncherController = botOwner.WeaponManager.UnderbarrelLauncherController;
        if (underbarrelLauncherController.IsActive)
        {
            if (underbarrelLauncherController.NeedToReload() && !underbarrelLauncherController.TryReload(null))
            {
                underbarrelLauncherController.TryDisable(null);
                return false;
            }

            if (!underbarrelLauncherController.CheckShootAttemptAndDisableIfNeeded())
            {
                return false;
            }

            __instance.nextFingerDownCan = Time.time - 0.1f;
        }

        if (!__instance.Shooting && __instance.nextFingerDownCan < Time.time)
        {
            bool fullAuto = bot.Info.WeaponInfo.SelectedFireMode == Weapon.EFireMode.fullauto;
            if (fullAuto)
            {
                __instance.nextFingerUpTime = Time.time + FullAutoBurstLength(bot, bot.DistanceToAimTarget);
            }

            __instance.nextFingerDownCan = Time.time + bot.Info.WeaponInfo.Firerate.CalcFirerateInterval();
            __instance.Shooting = true;
            __instance.timeFingerDown = Time.time;
            __instance.LastTriggerPressd = Time.time;
            __instance.ShootController.IsInLauncherMode();
#if SPT5
            var gun = GameIdentity.Cast<Player.FirearmController>(bot.Player.HandsController);
#else
            var gun = bot.Player.HandsController as Player.FirearmController;
#endif
            if (!SingleShotRecovery.Check(bot, gun, true))
            {
                __instance.ShootController.SetTriggerPressed(true);
                if (!underbarrelLauncherController.IsActive && PressIgnored(gun))
                {
                    // Nothing was fired, so don't wait out the pause between bursts.
                    __instance.Shooting = false;
                    __instance.nextFingerDownCan = Time.time + IGNORED_PRESS_RETRY;
                    return false;
                }
            }
            botOwner.AimingManager.CurrentAiming.TriggerPressedDone();
            __result = true;
            return false;
        }

        return false;
    }

    private const float IGNORED_PRESS_RETRY = 0.1f;

    // The game drops a trigger press without a word while the bot gets up, leaves a sprint, climbs, or has its hands on a gun check.
    private static bool PressIgnored(Player.FirearmController gun)
    {
        if (gun == null || gun.IsTriggerPressed)
        {
            return false;
        }
#if SPT5
        return gun.CurrentOperation?.TryCast<Player.FirearmController.FireOperationBase>() == null;
#else
        return gun.CurrentOperation is not Player.FirearmController.FireOperationBase;
#endif
    }
}
