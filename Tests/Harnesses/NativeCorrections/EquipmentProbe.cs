internal partial class EquipmentProbe
{
#if SPT5
    internal class Item : Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase { }
#else
    internal class Item { }
#endif
    internal class Weapon:Item { }
    internal class Magazine:Item { }
    internal class Mod:Item { }
    private enum EquipmentSlot { Primary, Holster }
    private static readonly EquipmentSlot[] _weaponSlots=[EquipmentSlot.Primary,EquipmentSlot.Holster];
    private sealed class Equipment
    {
        internal readonly Dictionary<EquipmentSlot,Item> Slots=new();
        internal int Scans;
        internal Slot GetSlot(EquipmentSlot slot) { Scans++; return new(){ContainedItem=Slots.GetValueOrDefault(slot)}; }
    }
    private class Slot { public Item ContainedItem; }
    private sealed class Actor
    {
        public Actor BotComponent=>this; public Actor HandsController=>this; public Item Item;
        internal bool Allowed=true;
    }
    private sealed class WeaponInfo(Weapon w)
    {
        public Weapon Weapon=>w;
        internal int Changes, Disposals;
        internal bool Fail;
        public void Dispose()=>Disposals++;
        public void WeaponEquiped(Actor p) { }
        public void WeaponModified(Actor p)
        {
            if(Fail) throw new InvalidOperationException("inventory temporarily unavailable");
            Changes++;
        }
        public void RefreshIfContentsChanged(Actor p) { }
    }
    private readonly Dictionary<EquipmentSlot,WeaponInfo> WeaponInfos=new();
    private readonly Equipment EquipmentClass = new();
    private WeaponInfo CurrentWeaponInfo;
    private readonly Actor Player=new();
    private Actor PlayerComponent=>Player;
    private float _nextSlotCheck;
    private bool _inventoryDirty;
    private static class TacticalRoleScope { public static bool Supports(Actor a)=>a.Allowed; }
    private static class TacticalIntegration { public static bool Allows(Actor a)=>a.Allowed; }
    private static class UnityEngine { public static class Time {public static float time;} }
    private void ReCalcPowerOfEquipment() { }
    internal static void Verify(Action<bool,string> check)
    {
        var p=new EquipmentProbe();
#if SPT5
        var original=new Weapon { Pointer = 101 };
#else
        var original=new Weapon();
#endif
        p.EquipmentClass.Slots[EquipmentSlot.Primary]=original;p.Player.Item=original;
        p.Update(); var first=p.CurrentWeaponInfo;
        int scans=p.EquipmentClass.Scans;
#if SPT5
        // A rewrapped weapon is still the held item, even if the native slot and hands
        // supply separate managed projections on the next refresh.
        p.Player.Item = new Weapon { Pointer = 101 };
        p.EquipmentClass.Slots[EquipmentSlot.Primary] = new Weapon { Pointer = 101 };
        p.Update();
        check(p.EquipmentClass.Scans == scans && p.CurrentWeaponInfo == first, "A new wrapper does not cause an inventory scan");
        p.getAllWeapons();
        check(first.Disposals == 0 && p.CurrentWeaponInfo == first, "A refreshed slot retains the same native weapon");
        scans=p.EquipmentClass.Scans;
#endif
        p.OnInventoryChanged(new Item());p.Update();
        check(p.EquipmentClass.Scans==scans,"Unrelated inventory changes avoid scans");
        p.OnInventoryChanged(new Mod());first.Fail=true;
        try { p.Update(); throw new Exception("Test did not inject a failure"); } catch(InvalidOperationException) { }
        check(p._inventoryDirty,"Unfinished classification retry remains pending");
        first.Fail=false;p.Update();check(!p._inventoryDirty && first.Changes==1,"Pending classification retries");
        var replacement=new Weapon();p.EquipmentClass.Slots[EquipmentSlot.Primary]=replacement;p.Player.Item=replacement;
        p.Update();check(first.Disposals==1 && p.CurrentWeaponInfo.Weapon==replacement,"Held item resynchronizes same slot");
        p.Player.Allowed=false;p.OnInventoryChanged(new Magazine());UnityEngine.Time.time+=10;scans=p.EquipmentClass.Scans;
        p.Update();check(scans==p.EquipmentClass.Scans,"Excluded actor incurs no inventory scan");
    }
}
