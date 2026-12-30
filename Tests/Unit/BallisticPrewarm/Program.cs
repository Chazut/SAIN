using System.Reflection;

#if SPT5
using SAIN.Patches.Fixes;
using EFT.Ballistics;
using EFT.InventoryLogic;
using World = Comfort.Common.Singleton<EFT.GameWorld>;

var owner = new EFT.GameWorld();
var other = new EFT.GameWorld();
var warmup = new BallisticCalculatorPrewarmer(owner);

BallisticPrewarmPatch.Begin(warmup, out var first);
Assert(first == owner && World.Instance == owner);
BallisticPrewarmPatch.Begin(warmup, out var nested);
BallisticPrewarmPatch.End(nested);
Assert(nested == null && World.Instance == owner);
BallisticPrewarmPatch.End(first);
Assert(World.Instance == null);

World.Create(other);
BallisticPrewarmPatch.Begin(warmup, out var existing);
BallisticPrewarmPatch.End(existing);
Assert(existing == null && World.Instance == other);
World.TryRelease(other);

BallisticPrewarmPatch.Begin(new BallisticCalculatorPrewarmer(null), out var absent);
BallisticPrewarmPatch.End(absent);
Assert(absent == null && World.Instance == null);

BallisticPrewarmPatch.Begin(warmup, out var temporary);
World.TryRelease(owner);
World.Create(other);
BallisticPrewarmPatch.End(temporary);
Assert(World.Instance == other);

var dummy = new Shot { Ammo = new Ammo { Template = new AmmoTemplate() } };
BallisticPrewarmPatch.NameCaliber(dummy);
Assert(!string.IsNullOrEmpty(((AmmoTemplate)dummy.Ammo.Template).Caliber));
var real = new Shot { Ammo = new Ammo { Template = new AmmoTemplate { Caliber = "Caliber9x19PARA" } } };
BallisticPrewarmPatch.NameCaliber(real);
Assert(((AmmoTemplate)real.Ammo.Template).Caliber == "Caliber9x19PARA");
BallisticPrewarmPatch.NameCaliber(null);
Console.WriteLine("Ballistic prewarm registration and cleanup passed.");

static void Assert(bool condition)
{
    if (!condition) throw new Exception("Unexpected game world registration.");
}

namespace EFT
{
    internal sealed class GameWorld;
}

namespace EFT.InventoryLogic
{
    internal class ItemTemplate
    {
        public T TryCast<T>() where T : class => this as T;
    }
    internal sealed class AmmoTemplate : ItemTemplate { public string Caliber; }
    internal sealed class Ammo { public ItemTemplate Template; }
}

namespace EFT.Ballistics
{
    internal sealed class Shot { public Ammo Ammo; }
    internal sealed class BallisticCalculatorPrewarmer(GameWorld world)
    {
        public T GetComponent<T>() where T : class => world as T;
        public void SimulateShot() { }
    }
}

namespace Comfort.Common
{
    internal static class Singleton<T> where T : class
    {
        public static T Instance { get; private set; }
        public static bool Instantiated => Instance != null;
        public static void Create(T value) => Instance = !Instantiated ? value : throw new Exception("Duplicate world.");
        public static void TryRelease(T value)
        {
            if (value != Instance) throw new Exception("Tried to release a different world.");
            Instance = null;
        }
    }
}

namespace SPTushonka.Reflection.Patching
{
    internal abstract class ModulePatch { protected abstract MethodBase GetTargetMethod(); }
    internal sealed class PatchPrefixAttribute : Attribute;
    internal sealed class PatchPostfixAttribute : Attribute;
    internal sealed class PatchFinalizerAttribute : Attribute;
}

namespace HarmonyLib
{
    internal static class AccessTools
    {
        public static MethodBase Method(Type type, string name) => type.GetMethod(name);
    }
}
#else
if (Assembly.GetExecutingAssembly().GetType("SAIN.Patches.Fixes.BallisticPrewarmPatch") != null)
    throw new Exception("The SPT 5 prewarm patch leaked into the 4.1 build.");
Console.WriteLine("SPT 4.1 excludes the ballistic prewarm patch.");
#endif
