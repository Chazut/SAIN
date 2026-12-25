using EFT;
using EFT.InventoryLogic;
using SAIN.Components;
#if SPT5
using Il2CppInterop.Runtime;
#endif

namespace SAIN.SAINComponent.Classes.WeaponFunction;

internal static class SingleShotRecovery
{
    // A consumed trigger must not be forwarded to a newly started reload or weapon switch.
    internal static bool Check(BotComponent bot, Player.FirearmController gun, bool triggerRequested)
    {
        if (
#if SPT5
            gun?.CurrentOperation?.TryCast<Player.FirearmController.FireOperation>() is not { } op
#else
            gun?.CurrentOperation is not Player.FirearmController.FireOperation op
#endif
            || op._singleFireCooldownTime > -1f
#if SPT5
            || IL2CPP.il2cpp_object_get_class(op.Pointer) != Il2CppClassPointerStore<Player.FirearmController.FireOperation>.NativeClassPtr
#else
            || op.GetType() != typeof(Player.FirearmController.FireOperation)
#endif
            || op._readyToExit
            || gun.Destroyed
#if SPT5
            || !GameIdentity.Same(gun, bot.Player.HandsController)
            || !GameIdentity.Same(op.Controller, gun)
            || !GameIdentity.Same(gun, bot.BotOwner.WeaponManager?.ShootController)
            || !GameIdentity.Same(op.Weapon, gun.Item)
            || gun.Item?.TryCast<RocketLauncher>() != null
#else
            || !ReferenceEquals(gun, bot.Player.HandsController)
            || !ReferenceEquals(op.Controller, gun)
            || !ReferenceEquals(gun, bot.BotOwner.WeaponManager?.ShootController)
            || !ReferenceEquals(op.Weapon, gun.Item)
            || gun.Item is RocketLauncher
#endif
            || gun.Item?.MalfState.State != Weapon.EMalfunctionState.None
            || gun.IsInLauncherMode()
            || !TacticalIntegration.HasNativeAuthority(bot)
        )
            return false;

        var action = SingleShotProgress.Decide(
            op._singleFireCooldownTime,
            op._readyToExit,
            op._isShotFired,
            triggerRequested && gun.SuitableForHandInput && gun.CheckVaulting() && gun.CanPressTrigger(),
            op._singleShotData.AmmoToFire != null,
            op._plannedAction != null || op._openInventory || gun.IsInventoryOpen()
        );
        if (action == SingleShotAction.Wait)
            return false;

        if (action == SingleShotAction.Release)
        {
            // FastForward would fire at the current muzzle direction, even if
            // the target disappeared. Let EFT run any queued switch instead.
            var pending = op._plannedAction;
            op.SetTriggerPressed(false);
            op._secondShotPlanned = false;
            op.ExitOperation();
            // A failed queued reload can call back without replacing the finished
            // operation. Leave it once rather than invoking the same callback again.
            if (
                pending != null
                && !gun.Destroyed
#if SPT5
                && GameIdentity.Same(bot.Player.HandsController, gun)
                && GameIdentity.Same(gun.CurrentOperation, op)
#else
                && ReferenceEquals(bot.Player.HandsController, gun)
                && ReferenceEquals(gun.CurrentOperation, op)
#endif
                && op.State == Player.EOperationState.Finished
#if SPT5
                && GameIdentity.Same(op._plannedAction, pending)
#else
                && ReferenceEquals(op._plannedAction, pending)
#endif
            )
                op.SwitchToIdling();
        }
        else
        {
            op.FastForward();
        }

        return action != SingleShotAction.Finish;
    }
}
