namespace SAIN.SAINComponent.Classes.Tactics;

internal static class DoorClearNativePlan
{
    internal static bool CanPrepare(BotGrenadeController manager, bool handsBusy)
    {
        return manager != null && !handsBusy && !manager.ThrowindNow && manager.HaveGrenade;
    }

    // SPT 5.0: GrenadeType is an Il2CppSystem.Nullable<ThrowWeapType> field whose setter calls
    // IL2CPP.StoreValue and throws NullReferenceException on null; assign an empty Nullable instead.
    internal static void ClearGrenadeType(AIGreanageThrowData plan)
    {
#if SPT5
        plan.GrenadeType = new Il2CppSystem.Nullable<EFT.InventoryLogic.ThrowWeapType>();
#else
        plan.GrenadeType = null;
#endif
    }

    // EFT computes ReadyToThrow from the plan currently installed in this controller.
    // A previous plan's readiness cannot say whether the new one will be accepted.
    internal static bool Install(BotGrenadeController manager, AIGreanageThrowData requested)
    {
        return manager.SetThrowData(requested) && ReferenceEquals(manager.AIGreanageThrowData, requested) && manager.ReadyToThrow;
    }
}
