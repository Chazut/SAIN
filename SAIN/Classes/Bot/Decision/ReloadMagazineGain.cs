using System.Collections.Generic;
using EFT;
using EFT.InventoryLogic;

namespace SAIN.SAINComponent.Classes.Decision;

internal static class ReloadMagazineGain
{
    // Called only on an accepted native proposal, after any native spare-magazine refill.
    internal static bool KeepCurrent(
        Weapon weapon,
        InventoryController inventory,
        ref Magazine candidate,
#if SPT5
        ref Il2CppSystem.Collections.Generic.List<Ammo> loose,
#else
        ref List<Ammo> loose,
#endif
        List<Magazine> spareBuffer,
        List<Ammo> ammoBuffer,
        out int loaded,
        out int replacement
    )
    {
        loaded = replacement = 0;
        if (
            candidate == null
            || loose?.Count > 0
            || weapon.MalfState.State != Weapon.EMalfunctionState.None
            || weapon.ReloadMode
                is not (Weapon.EReloadMode.ExternalMagazine or Weapon.EReloadMode.ExternalMagazineWithInternalReloadSupport)
            || weapon.GetCurrentMagazine() is not { } current
        )
        {
            return false;
        }

        loaded = Feedable(weapon, current);
        if (loaded == 0)
        {
            return false;
        }

        replacement = Feedable(weapon, candidate);
        if (replacement > loaded)
        {
            return false;
        }

        // EFT ranks spares by total rounds. A mixed mag can hide a shorter spare that actually feeds longer.
        if (replacement < candidate.Count && BetterMixedAlternative(weapon, inventory, current, loaded, spareBuffer) is { } better)
        {
            candidate = better;
            return false;
        }

        // EFT prefers a detachable mag on a hybrid. Keeping it still permits the
        // same loose-round path EFT uses when no spare mag was found.
        if (
            weapon.ReloadMode == Weapon.EReloadMode.ExternalMagazineWithInternalReloadSupport
            && current.Count < current.MaxCount
            && weapon.Chambers.Length > 0
        )
        {
            try
            {
#if SPT5
                NativeInventoryRead.Copy(
                    inventory,
#else
                inventory.GetAcceptableItemsNonAlloc(
#endif
                    BotReload._availableEquipmentSlots,
                    ammoBuffer,
                    a => a.StackObjectsCount > 0 && weapon.Chambers[0].CanAccept(a) && a.CheckAction(null).Succeeded
                );
                if (ammoBuffer.Count > 0)
                {
#if SPT5
                    // EFT owns this list until animation completion.
                    loose = new Il2CppSystem.Collections.Generic.List<Ammo>(ammoBuffer.Count);
                    foreach (var round in ammoBuffer) loose.Add(round);
#else
                    loose = new List<Ammo>(ammoBuffer); // EFT owns the list through animation completion.
#endif
                    candidate = null!;
                    return false;
                }
            }
            finally
            {
                ammoBuffer.Clear();
            }
        }

        candidate = null!;
        return true;
    }

    private static Magazine? BetterMixedAlternative(
        Weapon weapon,
        InventoryController inventory,
        Magazine current,
        int loaded,
        List<Magazine> buffer
    )
    {
        try
        {
            if (weapon.GetMagazineSlot() is not { } slot || !ReadMagazines(inventory, buffer))
            {
                return null;
            }

            Magazine? best = null;
            foreach (var mag in buffer)
            {
#if SPT5
                if (GameIdentity.Same(mag, current) || mag.Count <= loaded)
#else
                if (ReferenceEquals(mag, current) || mag.Count <= loaded)
#endif
                {
                    continue;
                }

                int feed = Feedable(weapon, mag);
                if (feed <= loaded || !ItemManipulator.CheckMoveIgnoringTargetItem(mag, slot, inventory).Succeeded)
                {
                    continue;
                }

                best = mag;
                loaded = feed;
            }

            return best;
        }
        finally
        {
            buffer.Clear();
        }
    }

    // EFT's loose ammo reload starts nothing and calls nothing back unless the chamber is empty or the loaded magazine has room
    internal static bool HasRoomForLooseAmmo(Weapon weapon)
    {
        return weapon != null && (weapon.ChamberAmmoCount == 0 || weapon.GetCurrentMagazine() is { } mag && mag.MaxCount > mag.Count);
    }

    internal static int Loaded(Weapon weapon)
    {
        int rounds = weapon.GetCurrentMagazine() is { } mag ? Feedable(weapon, mag) : 0;
        foreach (var chamber in weapon.Chambers)
        {
#if SPT5
            if (chamber.ContainedItem?.TryCast<Ammo>() is { IsUsed: false } round && chamber.CanAccept(round))
#else
            if (chamber.ContainedItem is Ammo { IsUsed: false } round && chamber.CanAccept(round))
#endif
            {
                rounds++;
            }
        }

        return rounds;
    }

    internal static bool NonfeedingMagazine(Weapon weapon)
    {
        return weapon?.GetCurrentMagazine() is { Count: > 0 } mag && !mag.IsAmmoCompatible(weapon.Chambers);
    }

    internal static int Feedable(Weapon weapon, Magazine magazine)
    {
        if (magazine.Count == 0 || !magazine.IsAmmoCompatible(weapon.Chambers))
        {
            return 0;
        }

        var stacks = magazine.Cartridges._items;
        if (stacks.Count <= 1 || weapon.Chambers.Length == 0)
        {
            return magazine.Count;
        }

        // EFT feeds from Last. Count only the consecutive compatible stacks before a bad cartridge.
        int count = stacks[stacks.Count - 1].StackObjectsCount;
        for (int i = stacks.Count - 2; i >= 0; i--)
        {
            bool accepted = false;
            foreach (var chamber in weapon.Chambers)
            {
                if (chamber.CanAccept(stacks[i]))
                {
                    accepted = true;
                    break;
                }
            }

            if (!accepted)
            {
                break;
            }

            count += stacks[i].StackObjectsCount;
        }

        return count;
    }

    internal const int Limit = 128;

    internal static bool ReadMagazines(InventoryController controller, IList<Magazine> items)
    {
#if SPT5
        NativeInventoryRead.Copy(controller, null, items);
#else
        controller.GetReachableItemsOfTypeNonAlloc(items);
#endif
        return AppendBeltMagazines(controller, items);
    }

    internal static ContainerCollection? WornBelt(InventoryController controller)
    {
#if SPT5
        return controller.Inventory.Equipment.GetSlot(EquipmentSlot.ArmBand)?.ContainedItem?.TryCast<ContainerCollection>();
#else
        return controller.Inventory.Equipment.GetSlot(EquipmentSlot.ArmBand)?.ContainedItem as ContainerCollection;
#endif
    }

    internal static bool AppendBeltMagazines(InventoryController controller, IList<Magazine> items)
    {
        if (items.Count > Limit)
        {
            return false;
        }

        var belt = WornBelt(controller);
        if (belt == null)
        {
            return true;
        }

        int visited = 0;
        // Direct contents only, just like the native pocket/vest query. No nested
        // container, backpack, secure container or loose weapon is made reachable.
#if SPT5
        foreach (var container in NativeInventoryRead.Enumerate(belt.Containers))
        {
            foreach (var item in NativeInventoryRead.Enumerate(container.Items))
#else
        foreach (var container in belt.Containers)
        {
            foreach (var item in container.Items)
#endif
            {
                if (++visited > Limit)
                {
                    return false;
                }

#if SPT5
                if (item?.TryCast<Magazine>() is not { } magazine || items.Contains(magazine))
#else
                if (item is not Magazine magazine || items.Contains(magazine))
#endif
                {
                    continue;
                }

                if (items.Count >= Limit)
                {
                    return false;
                }

                items.Add(magazine);
            }
        }

        return true;
    }
}
