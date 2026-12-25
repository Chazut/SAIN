#if SPT5
using System;
using System.Collections.Generic;
using EFT.InventoryLogic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace SAIN.SAINComponent.Classes;

// EFT fills IL2CPP lists in place. Copy the results into the calling decision's
// managed buffer and keep any custom predicate on the managed side.
internal static class NativeInventoryRead
{
    private static class Scratch<T> where T : Item
    {
        [ThreadStatic] internal static Il2CppSystem.Collections.Generic.List<T> Items;
    }

    internal static void Copy<T>(
        InventoryController inventory,
        Il2CppStructArray<EquipmentSlot> slots,
        IList<T> destination,
        Predicate<T> filter = null
    ) where T : Item
    {
        // A reentrant inventory hook must not share the outer read's scratch list.
        var items = Scratch<T>.Items ?? new Il2CppSystem.Collections.Generic.List<T>();
        Scratch<T>.Items = null;
        try
        {
            var output = items.Cast<Il2CppSystem.Collections.Generic.IList<T>>();
            if (slots == null)
                inventory.GetReachableItemsOfTypeNonAlloc<T>(output, null);
            else
                inventory.GetAcceptableItemsNonAlloc<T>(slots, output, null, null);

            int count = items.Count;
            for (int i = 0; i < count; i++)
            {
                var item = items[i];
                if (filter == null || filter(item)) destination.Add(item);
            }
        }
        finally
        {
            items.Clear();
            Scratch<T>.Items = items;
        }
    }

    internal static IEnumerable<T> Enumerate<T>(Il2CppSystem.Collections.Generic.IEnumerable<T> source)
    {
        if (source == null) yield break;
        var iterator = source.GetEnumerator();
        var cursor = iterator.Cast<Il2CppSystem.Collections.IEnumerator>();
        try
        {
            while (cursor.MoveNext()) yield return iterator.Current;
        }
        finally
        {
            iterator.TryCast<Il2CppSystem.IDisposable>()?.Dispose();
        }
    }
}
#endif
