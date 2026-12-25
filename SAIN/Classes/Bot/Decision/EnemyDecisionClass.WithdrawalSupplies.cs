using System;
using System.Collections.Generic;
using EFT;
using EFT.HealthSystem;
using EFT.InventoryLogic;
using SAIN.Components;

namespace SAIN.SAINComponent.Classes.Decision;

public partial class EnemyDecisionClass
{
    private static readonly EBodyPart[] _medicalParts =
    {
        EBodyPart.Head,
        EBodyPart.Chest,
        EBodyPart.Stomach,
        EBodyPart.LeftArm,
        EBodyPart.RightArm,
        EBodyPart.LeftLeg,
        EBodyPart.RightLeg,
    };

#if SPT5
    private static readonly Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<EquipmentSlot> _carried = new EquipmentSlot[]
#else
    private static readonly EquipmentSlot[] _carried =
#endif
    {
        EquipmentSlot.Pockets,
        EquipmentSlot.TacticalVest,
        EquipmentSlot.Backpack,
        EquipmentSlot.SecuredContainer,
        EquipmentSlot.ArmBand,
    };

    private static readonly EquipmentSlot[] _fightingSlots =
    {
        EquipmentSlot.FirstPrimaryWeapon,
        EquipmentSlot.SecondPrimaryWeapon,
        EquipmentSlot.Holster,
    };

    private readonly List<Meds> _withdrawalMeds = new();

    private readonly ReturnInventoryRead _withdrawalInventory = new();

    private bool _lowAmmo;
    private bool _untreated;

    private bool LowUsableAmmunition(BotComponent b, int threshold)
    {
        if (b.Player.InventoryController == null || b.Player.Inventory?.Equipment == null)
        {
            return false;
        }

        using var resources = _withdrawalInventory.Begin();
        foreach (var slot in _fightingSlots)
        {
            if (
#if SPT5
                b.Player.Inventory.Equipment.GetSlot(slot)?.ContainedItem?.TryCast<Weapon>() is { } gun
#else
                b.Player.Inventory.Equipment.GetSlot(slot)?.ContainedItem is Weapon gun
#endif
                && Enough(gun, b.Player.InventoryController, resources, threshold + 1, includePacking: true)
            )
            {
                return false;
            }
        }

        return true;
    }

    private bool LacksTreatment(BotComponent b)
    {
        if (b.Player.InventoryController == null || b.Player.HealthController == null)
        {
            return false;
        }

        var health = b.Player.HealthController;
        try
        {
#if SPT5
            NativeInventoryRead.Copy(b.Player.InventoryController, _carried, _withdrawalMeds);
#else
            b.Player.InventoryController.GetAcceptableItemsNonAlloc<Meds>(_carried, _withdrawalMeds);
#endif
            foreach (var part in _medicalParts)
            {
                bool destroyed = health.IsBodyPartDestroyed(part);
                var hp = health.GetBodyPartHealth(part, false);
                EDamageEffectType? need =
                    health.FindActiveEffect<IHeavyBleeding>(part) != null ? EDamageEffectType.HeavyBleeding
                    : health.FindActiveEffect<ILightBleeding>(part) != null ? EDamageEffectType.LightBleeding
                    : destroyed ? EDamageEffectType.DestroyedPart
                    : health.FindActiveEffect<IFracture>(part) != null ? EDamageEffectType.Fracture
                    : null;
                if (!need.HasValue && !NeedsHp(hp.Normalized, part, b.BotOwner.Settings.FileSettings.Mind.PART_PERCENT_TO_HEAL))
                {
                    continue;
                }

                bool treatable = false;
                foreach (var item in _withdrawalMeds)
                {
#if SPT5
                    if (item?.TryCast<Stimulator>() != null || !MedicalUsable(b, item, part))
#else
                    if (item is Stimulator || !MedicalUsable(b, item, part))
#endif
                    {
                        continue;
                    }

                    bool secureOnly =
                        need == EDamageEffectType.DestroyedPart
                            ? b.BotOwner.Settings.FileSettings.Mind.SURGE_KIT_ONLY_SAFE_CONTAINER
                            : b.BotOwner.Settings.FileSettings.Mind.MEDS_ONLY_SAFE_CONTAINER;
                    if (secureOnly && RootSlot(item, b.Player.Inventory.Equipment) != EquipmentSlot.SecuredContainer)
                    {
                        continue;
                    }

                    if (need.HasValue)
                    {
                        if (!Treats(item, need.Value))
                        {
                            continue;
                        }

                        if (
                            need is EDamageEffectType.HeavyBleeding or EDamageEffectType.LightBleeding
                            && !CoversBleedAfterHp(item, need.Value, Math.Max(0, hp.Maximum - hp.Current))
                        )
                        {
                            continue;
                        }
                    }
                    else if (!CanRestoreHp(item))
                    {
                        continue;
                    }

                    treatable = true;
                    break;
                }

                if (!treatable)
                {
                    return true;
                }
            }

            return false;
        }
        finally
        {
            _withdrawalMeds.Clear();
        }
    }

    private static bool MedicalUsable(BotComponent b, Meds item, EBodyPart part)
    {
        double resource = item.MedKitComponent?.HpResource ?? 1;
        return resource > 0
            && double.IsFinite(resource)
            && RootSlot(item, b.Player.Inventory.Equipment) != null
            && b.Player.HealthController.CanApplyItem(item, part);
    }

    private static bool Treats(Meds item, EDamageEffectType effect)
    {
        return item.HealthEffectsComponent.DamageEffects.TryGetValue(effect, out var spec)
            && (item.MedKitComponent == null || item.MedKitComponent.HpResource >= spec.Cost);
    }

    // Match treatment to the limb, not the bot's overall health. CanApplyItem also
    // accepts incidental HP loss or other item effects that did not prompt first aid.
    private static bool CanRestoreHp(Meds item)
    {
        return item.MedKitComponent?.HpResourceRate > 0;
    }

    // EFT spends the kit on HP during the animation, then pays the bleed cost at the end.
    // Prefer a kit that can do both. The only available kit can still be used.
    private static bool CoversBleedAfterHp(Meds item, EDamageEffectType effect, double missingHp)
    {
        var kit = item.MedKitComponent;
        return kit == null
            || kit.HpResource - Math.Min(missingHp, Math.Max(0, kit.HpResourceRate))
                >= item.HealthEffectsComponent.DamageEffects[effect].Cost;
    }

    private static bool NeedsHp(double fraction, EBodyPart part, double threshold)
    {
        return fraction < 1 && (fraction < threshold || (part == EBodyPart.Head || part == EBodyPart.Chest) && fraction <= .25);
    }

    private static EquipmentSlot? RootSlot(Item item, InventoryEquipment equipment)
    {
        Item current = item;
        for (int depth = 0; depth < 16; depth++)
        {
            foreach (var slot in _carried)
            {
#if SPT5
                if (GameIdentity.Same(current, equipment.GetSlot(slot)?.ContainedItem))
#else
                if (ReferenceEquals(current, equipment.GetSlot(slot)?.ContainedItem))
#endif
                {
                    return slot;
                }
            }

            // EFT's Parent getter throws for a detached/depleted treatment item.
            // CurrentAddress is the nullable ownership evidence during inventory transitions.
            var parent = current.CurrentAddress?.Container?.ParentItem;
            if (parent == null || ReferenceEquals(parent, current) || ReferenceEquals(parent, equipment))
            {
                return null;
            }

            current = parent;
        }

        return null;
    }

    private static bool FitsChamber(Weapon gun, Ammo round)
    {
        foreach (var chamber in gun.Chambers)
        {
            if (chamber.CanAccept(round))
            {
                return true;
            }
        }

        return false;
    }

    private static bool Enough(
        Weapon rifle,
        InventoryController inventory,
        ReturnInventoryRead resources,
        int minimum,
        bool includePacking = false
    )
    {
        int rounds = 0;
        foreach (var chamber in rifle.Chambers)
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

        var current = rifle.GetCurrentMagazine();
        if (current != null)
        {
            rounds += Feedable(rifle, current);
        }

        if (rounds >= minimum)
        {
            return true;
        }

        if (
            includePacking
            && inventory != null
            && rifle.Chambers.Length > 0
            && rifle.ReloadMode is Weapon.EReloadMode.InternalMagazine or Weapon.EReloadMode.OnlyBarrel
        )
        {
            foreach (var stack in resources.AmmoStacks(inventory))
            {
                if (!stack.IsUsed && FitsChamber(rifle, stack) && (current == null || current.CheckCompatibility(stack)))
                {
                    rounds += stack.StackObjectsCount;
                    if (rounds >= minimum)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        if (inventory == null || rifle.GetMagazineSlot() is not { } slot || rifle.Chambers.Length == 0)
        {
            return false;
        }

        var spares = resources.Magazines(inventory);
        AppendBeltMagazines(inventory, spares);
        bool canPack = false;
        foreach (var mag in spares)
        {
#if SPT5
            if (GameIdentity.Same(mag, current) || !slot.CanAccept(mag))
#else
            if (ReferenceEquals(mag, current) || !slot.CanAccept(mag))
#endif
            {
                continue;
            }

            int feed = Feedable(rifle, mag);
            rounds += feed;
            if (rounds >= minimum)
            {
                return true;
            }

            canPack |= feed == mag.Count && mag.Count < mag.MaxCount;
        }

        bool topLoad =
            rifle.ReloadMode == Weapon.EReloadMode.ExternalMagazineWithInternalReloadSupport
            || includePacking && current != null && current.Count < current.MaxCount && Feedable(rifle, current) == current.Count;
        if (!canPack && !(topLoad && current != null))
        {
            return false;
        }

        foreach (var stack in resources.AmmoStacks(inventory))
        {
            if ((includePacking && stack.IsUsed) || stack.StackObjectsCount <= 0 || !rifle.Chambers[0].CanAccept(stack))
            {
                continue;
            }

            if (!(topLoad && current != null && current.CheckCompatibility(stack)))
            {
                bool fits = false;
                foreach (var mag in spares)
                {
                    if (
#if SPT5
                        !GameIdentity.Same(mag, current)
#else
                        !ReferenceEquals(mag, current)
#endif
                        && mag.Count < mag.MaxCount
                        && slot.CanAccept(mag)
                        && mag.CheckCompatibility(stack)
                        && Feedable(rifle, mag) == mag.Count
                    )
                    {
                        fits = true;
                        break;
                    }
                }

                if (!fits)
                {
                    continue;
                }
            }

            rounds += stack.StackObjectsCount;
            if (rounds >= minimum)
            {
                return true;
            }
        }

        return false;
    }

    private static int Feedable(Weapon weapon, Magazine magazine)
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

    private const int Limit = 128;

    private static bool AppendBeltMagazines(InventoryController controller, IList<Magazine> items)
    {
        if (items.Count > Limit)
        {
            return false;
        }

#if SPT5
        var belt = controller.Inventory.Equipment.GetSlot(EquipmentSlot.ArmBand)?.ContainedItem?.TryCast<ContainerCollection>();
#else
        var belt = controller.Inventory.Equipment.GetSlot(EquipmentSlot.ArmBand)?.ContainedItem as ContainerCollection;
#endif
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

    private sealed class ReturnInventoryRead : IDisposable
    {
        private readonly List<Magazine> _magazines = new();
        private readonly List<Ammo> _ammo = new();
        private bool _reading;
        private bool _readMagazines;
        private bool _readAmmo;

        internal ReturnInventoryRead Begin()
        {
            // A Harmony hook can re-enter weapon selection while EFT is enumerating.
            var scope = _reading ? new ReturnInventoryRead() : this;
            scope._reading = true;
            return scope;
        }

        internal List<Magazine> Magazines(InventoryController inventory)
        {
            if (!_readMagazines)
            {
#if SPT5
                NativeInventoryRead.Copy(inventory, null, _magazines);
#else
                inventory.GetReachableItemsOfTypeNonAlloc(_magazines);
#endif
                _readMagazines = true;
            }

            return _magazines;
        }

        internal List<Ammo> AmmoStacks(InventoryController inventory)
        {
            if (!_readAmmo)
            {
#if SPT5
                NativeInventoryRead.Copy(inventory, BotReload._availableEquipmentSlots, _ammo);
#else
                inventory.GetAcceptableItemsNonAlloc(BotReload._availableEquipmentSlots, _ammo);
#endif
                _readAmmo = true;
            }

            return _ammo;
        }

        public void Dispose()
        {
            _magazines.Clear();
            _ammo.Clear();
            _reading = _readMagazines = _readAmmo = false;
        }
    }
}
