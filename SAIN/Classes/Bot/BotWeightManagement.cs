using System.Collections.Generic;
using EFT.InventoryLogic;
using HarmonyLib;
using SAIN.Components;
using SAIN.Preset.Shared.GlobalSettings;

namespace SAIN.SAINComponent.Classes;

public class BotWeightManagement : BotComponentClassBase
{
    public BotWeightManagement(BotComponent sain)
        : base(sain)
    {
        CanEverTick = false;
    }

    public override void Init()
    {
        if (GlobalSettingsClass.Instance.General.BOT_INERTIA_TOGGLE)
        {
#if SPT5
            // SPT 5.0: SAIN's own weight function is NOT installed. Giving the game a Deferred<float> built from a C# method
            // crashed the game in raid (2026-11-29): Inventory.UpdateTotalWeight (on an item add/remove) invoked the
            // converted Il2CppSystem.Func<float> and jumped to a null pointer. Inventory.UpdateTotalWeight is also inlined
            // on 1.3.5 (CallerCount 0), so it can't be patched. Instead a slow tick overwrites the game's cached value
            // (Deferred._value) with SAIN's weight whenever the game recomputed it, then marks Physical's weight stale.
            //GetSlots();
            //Player.InventoryController.Inventory.TotalWeight = new Deferred<float>(
            //    (Il2CppSystem.Func<float>)(System.Func<float>)GetBotTotalWeight
            //);
#else
            GetSlots();
            Traverse.Create(Player.InventoryController.Inventory).Field<Deferred<float>>("TotalWeight").Value = new Deferred<float>(
                GetBotTotalWeight
            );
#endif
            Player.Physical.EncumberDisabled = false;
#if SPT5
            _totalWeight = Player.InventoryController?.Inventory?.TotalWeight;
            CanEverTick = _totalWeight != null;
            TickRequirement = ESAINTickState.OnlyBotActive;
            TickInterval = 1f;
#endif
        }

        base.Init();
#if SPT5
    }

    public override void ManualUpdate()
    {
        // The bot tick runs every frame (TickClassGroup ignores TickInterval), so gate it here.
        float now = UnityEngine.Time.time;
        if (now < LastTickTime + TickInterval)
        {
            return;
        }
        LastTickTime = now;
        Deferred<float> weight = _totalWeight;
        if (weight == null)
        {
            return;
        }
        // The game recomputes on read after an inventory change (dirty), which replaces our value. Only then redo ours.
        if (!weight._isDirty && weight._value == _lastWritten)
        {
            return;
        }
        GetSlots();
        float result = GetBotTotalWeight();
        weight._value = result;
        weight._isDirty = false;
        _lastWritten = result;
        Player.Physical.MarkWeightAsDirty();
#endif
    }

    private void GetSlots()
    {
        _slots.Clear();
        foreach (var slot in _botEquipmentSlots)
        {
            _slots.Add(Player.Equipment.GetSlot(slot));
        }
    }

    private float GetBotTotalWeight()
    {
        float result = InventoryEquipment.GetTotalWeight(_slots);
        // Logger.LogWarning(result);
        return result;
    }

#if SPT5
    private Deferred<float> _totalWeight;
    private float _lastWritten = float.NaN;

    // SPT 5.0: an IL2CPP list, so it can go straight to InventoryEquipment.GetTotalWeight.
    private readonly Il2CppSystem.Collections.Generic.List<Slot> _slots = new();
#else
    private readonly List<Slot> _slots = [];
#endif

    public static readonly EquipmentSlot[] _botEquipmentSlots =
    [
        EquipmentSlot.Backpack,
        EquipmentSlot.TacticalVest,
        EquipmentSlot.ArmorVest,
        EquipmentSlot.Eyewear,
        EquipmentSlot.FaceCover,
        EquipmentSlot.Headwear,
        EquipmentSlot.Earpiece,
        EquipmentSlot.FirstPrimaryWeapon,
        EquipmentSlot.SecondPrimaryWeapon,
        EquipmentSlot.Holster,
        EquipmentSlot.Pockets,
    ];
}
