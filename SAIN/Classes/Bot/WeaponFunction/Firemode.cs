using EFT;
using EFT.InventoryLogic;
using SAIN.Components;
using SAIN.Preset.Shared.Enums;
using SAIN.Preset.Shared.GlobalSettings;
using SAIN.SAINComponent.Classes.EnemyClasses;
using SAIN.SAINComponent.Classes.Info;
using UnityEngine;
using static EFT.InventoryLogic.Weapon;
using Random = UnityEngine.Random;

namespace SAIN.SAINComponent.Classes.WeaponFunction;

public class Firemode
{
    public void CheckSwapFireMode(BotComponent bot, BotWeaponInfoClass weaponInfo)
    {
        if (_nextSwapTime < Time.time)
        {
            _nextSwapTime = Time.time + _swapFreq;
            Player player = bot.Player;
            if (
#if SPT5
                player.HandsController?.TryCast<Player.FirearmController>() is { } firearmController
#else
                player.HandsController is Player.FirearmController firearmController
#endif
                && (firearmController.IsInReloadOperation() || firearmController.IsInInteraction())
            )
            {
                return;
            }

            var manager = bot.BotOwner.WeaponManager;
            if (
                manager.Selector?.IsWeaponReady == true
                && manager.Reload?.Reloading == false
                && !bot.BotOwner.ShootData.Shooting
                && manager.Stationary?.Taken == false
            )
            {
                if (GetModeToSwap(bot.IsCheater, weaponInfo, out EFireMode mode) && CanSetMode(mode, weaponInfo))
                {
                    SetFireMode(mode, weaponInfo.CurrentWeapon, player);
                    return;
                }

#if SPT5
                TryCheckWeapon(bot, player, bot.GoalEnemy);
#else
                TryCheckWeapon(player, bot.GoalEnemy);
#endif
            }
        }
    }

    private static bool GetModeToSwap(bool isCheater, BotWeaponInfoClass weaponInfo, out EFireMode mode)
    {
        if (weaponInfo.EWeaponClass == EWeaponClass.machinegun && weaponInfo.HasFireMode(EFireMode.fullauto))
        {
            mode = EFireMode.fullauto;
            return true;
        }

        if (isCheater)
        {
            if (weaponInfo.HasFireMode(EFireMode.fullauto))
            {
                mode = EFireMode.fullauto;
                return true;
            }

            if (weaponInfo.HasFireMode(EFireMode.burst))
            {
                mode = EFireMode.burst;
                return true;
            }

            mode = EFireMode.doublet;
            return false;
        }

        float distanceToTarget = weaponInfo.Bot.DistanceToAimTarget;
        mode = EFireMode.doublet;
        if (distanceToTarget > weaponInfo.SwapToSemiDist || GlobalSettingsClass.Instance.Shoot.ONLY_SEMIAUTO_TOGGLE)
        {
            if (weaponInfo.HasFireMode(EFireMode.single))
            {
                mode = EFireMode.single;
            }
        }
        else if (distanceToTarget <= weaponInfo.SwapToAutoDist)
        {
            if (weaponInfo.HasFireMode(EFireMode.fullauto))
            {
                mode = EFireMode.fullauto;
            }
            else if (weaponInfo.HasFireMode(EFireMode.burst))
            {
                mode = EFireMode.burst;
            }
            else if (weaponInfo.HasFireMode(EFireMode.doubleaction))
            {
                mode = EFireMode.doubleaction;
            }
        }

        return mode != EFireMode.doublet;
    }

    private static void SetFireMode(EFireMode fireMode, Weapon weapon, Player player)
    {
        if (weapon?.FireMode == null || weapon.FireMode.FireMode == fireMode)
        {
            return;
        }

        weapon.FireMode.SetFireMode(fireMode);
        player.HandsController?.FirearmsAnimator?.SetFireMode(fireMode);
    }

    public static bool CanSetMode(EFireMode fireMode, BotWeaponInfoClass weaponInfo)
    {
        return weaponInfo?.CurrentWeapon != null && weaponInfo.HasFireMode(fireMode) && !weaponInfo.IsFireModeSet(fireMode);
    }

#if SPT5
    private void TryCheckWeapon(BotComponent bot, Player player, Enemy currentEnemy)
#else
    private void TryCheckWeapon(Player player, Enemy currentEnemy)
#endif
    {
        if (currentEnemy == null)
        {
            // The timers start at zero, so every bot used to check its gun the moment it spawned and couldn't shoot meanwhile.
            if (NextCheckTimer <= 0f)
            {
                NextCheckTimer = Time.time + Random.Range(30f, 180f);
            }

#if SPT5
            bool due = NextCheckTimer < Time.time && (CheckMagTimer < Time.time || CheckChamberTimer < Time.time);
            // SPT 5.0: a check started in patrol stance never completes (see SAINMoverClass.ReadyForWeaponCheck).
            if (!due || !bot.Mover.ReadyForWeaponCheck())
            {
                return;
            }
#endif
            if (CheckMagTimer < Time.time && NextCheckTimer < Time.time)
            {
                NextCheckTimer = Time.time + 30f;
                CheckMagTimer = Time.time + 360f * Random.Range(0.5f, 1.5f);
#if SPT5
                // SPT 5.0: start the real hands operation, as vanilla BotMagazineChecker does. A bare animator trigger
                // plays the animation with no UtilityOperation, and the next vanilla check on that weapon then waits for an
                // animation event that never comes ("UtilityOperationEvent not found", 2.5 s of busy hands) [game].
                (player.HandsController?.TryCast<Player.FirearmController>())?.CheckAmmo();
#else
                player.HandsController.FirearmsAnimator.CheckAmmo();
#endif
            }
            else if (CheckChamberTimer < Time.time && NextCheckTimer < Time.time)
            {
                NextCheckTimer = Time.time + 30f;
                CheckChamberTimer = Time.time + 360f * Random.Range(0.5f, 1.5f);
#if SPT5
                (player.HandsController?.TryCast<Player.FirearmController>())?.CheckChamber();
#else
                player.HandsController.FirearmsAnimator.CheckChamber();
#endif
            }
        }
    }

    private float CheckMagTimer;
    private float CheckChamberTimer;
    private float NextCheckTimer;
    private float _nextSwapTime;
    private float _swapFreq = 0.5f;
}
