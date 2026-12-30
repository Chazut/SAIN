// Run with dotnet run --project Tests/Unit/AimTime -c Release -p:SPTVersion=4.1 and repeat with 5.0.
using EFT;
using SAIN.Patches.Shoot.Aim;

var first = new BotAimingData { _nextAimingDelay = 0.25f };
var second = new BotAimingData { _nextAimingDelay = 0.125f };
Check(first, 0.75f);
Check(first, 0.5f);
Check(second, 0.625f);
Check(second, 0.5f);

// A capped result still consumes the pending delay, and a later contact can add a new one.
first._nextAimingDelay = 0.25f;
first._owner.Cap = 0.5f;
Check(first, 0.5f);
first._owner.Cap = 1f;
Check(first, 0.5f);
first._nextAimingDelay = 0.125f;
Check(first, 0.625f);

var vanilla = new BotAimingData { _nextAimingDelay = 0.25f, LastAimTime = 0.875f };
vanilla._owner.Managed = false;
float sentinel = -1f;
if (!AimTimePatch.PatchPrefix(vanilla, 10f, 20f, ref sentinel)
    || sentinel != -1f || vanilla._nextAimingDelay != 0.25f || vanilla.LastAimTime != 0.875f || vanilla._owner.Aim.LastAimTime != 0f)
{
    throw new Exception("Leave both the pending delay and the result to EFT for unmanaged bots.");
}

// Only a bot that panics right now gets the penalty. _aimingOnWay is a roll at spawn and has nothing to do with it.
Panic(aimingOnWay: true, panic: false, expected: 0.5f);
Panic(aimingOnWay: false, panic: true, expected: 0.75f);
static void Panic(bool aimingOnWay, bool panic, float expected) => Check(new BotAimingData { _aimingOnWay = aimingOnWay, IsPanic = panic }, expected);

Console.WriteLine("Panic penalty, aim delay consumption, capped results, independent bots and vanilla pass-through passed.");

static void Check(BotAimingData data, float expected)
{
    float result = -1f;
    if (AimTimePatch.PatchPrefix(data, 10f, 20f, ref result)
        || result != expected || data.LastAimTime != expected || data._owner.Aim.LastAimTime != expected
        || data._nextAimingDelay != 0f)
    {
        throw new Exception($"Expected {expected}, got {result} with pending delay {data._nextAimingDelay}.");
    }
}

namespace EFT
{
    public sealed class BotAimingData
    {
        public readonly Owner _owner = new();
        public bool _lastFrameMove, _aimingOnWay;
        public bool IsPanic { get; set; }
        public float LastAimTime { get; set; }
#if SPT5
        public float _nextAimingDelay { get; set; }
#else
        public float _nextAimingDelay;
#endif
    }

    public sealed class Owner
    {
        public bool Managed = true;
        public float Cap = 1f;
        public readonly AimState Aim = new();
#if !SPT5
        public Owner ProfileId => this;
#endif
    }

    public sealed class AimState { public float LastAimTime { get; set; } }
}

namespace SAIN
{
    internal static class SAINEnableClass
    {
        public static bool GetSAIN(Owner owner, out Owner bot)
        {
            bot = owner;
            return owner.Managed;
        }
    }
}

namespace SAIN.Patches.Shoot.Aim
{
    public partial class AimTimePatch
    {
        // Keep the prefix under test independent of Unity animation curves and weapon systems.
        private static float CalculateAim(Owner bot, float distance, float angle, bool moving, bool panicking, float delay)
            => Math.Min(bot.Cap, 0.5f + delay + (panicking ? 0.25f : 0f));
    }
}

#if SPT5
namespace SPTushonka.Reflection.Patching
#else
namespace SPT.Reflection.Patching
#endif
{
    internal sealed class PatchPrefixAttribute : Attribute;
}
