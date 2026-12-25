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
            if (!SingleShotRecovery.Check(bot, GameIdentity.Cast<Player.FirearmController>(bot.Player.HandsController), true))
#else
            if (!SingleShotRecovery.Check(bot, bot.Player.HandsController as Player.FirearmController, true))
#endif
            {
                __instance.ShootController.SetTriggerPressed(true);
            }
            botOwner.AimingManager.CurrentAiming.TriggerPressedDone();
            __result = true;
            return false;
        }

        return false;
    }
}
