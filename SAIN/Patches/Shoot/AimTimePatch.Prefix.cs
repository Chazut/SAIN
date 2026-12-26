using EFT;
#if SPT5
using SPTushonka.Reflection.Patching;
#else
using SPT.Reflection.Patching;
#endif

namespace SAIN.Patches.Shoot.Aim;

public partial class AimTimePatch
{
    [PatchPrefix]
    public static bool PatchPrefix(BotAimingData __instance, float dist, float ang, ref float __result)
    {
#if SPT5
        if (!SAINEnableClass.GetSAIN(__instance._owner, out var bot))
#else
        if (!SAINEnableClass.GetSAIN(__instance._owner.ProfileId, out var bot))
#endif
        {
            return true;
        }

        __result = CalculateAim(bot, dist, ang, __instance._lastFrameMove, __instance._aimingOnWay, __instance._nextAimingDelay);

        // We skip EFT's CalcTimeShoot, which consumes this delay once and records the final aim time.
        __instance._nextAimingDelay = 0f;
        __instance.LastAimTime = __result;
        bot.Aim.LastAimTime = __result;
        return false;
    }
}
