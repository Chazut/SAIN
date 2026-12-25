using System.Reflection;
using EFT.InventoryLogic;
using HarmonyLib;
using SAIN.SAINComponent.Classes;
using SAIN.SAINComponent.Classes.Decision;
#if SPT5
using SPTushonka.Reflection.Patching;
#else
using SPT.Reflection.Patching;
#endif

namespace SAIN.Patches;

internal sealed class TacticalFeedPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.PropertyGetter(typeof(BotWeaponManager), nameof(BotWeaponManager.HaveBullets));
    }

    [PatchPostfix]
    private static void CheckFeed(BotWeaponManager __instance, ref bool __result)
    {
        if (
            !__result
#if SPT5
            || GameIdentity.Cast<Weapon>(__instance.CurrentWeapon) is not { } weapon
#else
            || __instance.CurrentWeapon is not Weapon weapon
#endif
            || weapon.ChamberAmmoCount > __instance.CriticalBulletCount
            || SAINPlugin.LoadedPreset?.GlobalSettings.General.TacticalLoadout.CheckMagazineGain != true
            || __instance.Selector?._owner is not { } owner
#if SPT5
            || !SAINEnableClass.GetSAIN(owner, out var bot)
#else
            || !SAINEnableClass.GetSAIN(owner.ProfileId, out var bot)
#endif
            || !TacticalRoleScope.OwnsNativeCorrections(bot)
        )
        {
            return;
        }

        if (ReloadMagazineGain.NonfeedingMagazine(weapon))
        {
            __result = false;
        }
    }
}
