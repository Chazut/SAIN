using System.Reflection;
using EFT;
using HarmonyLib;
#if SPT5
using SPTushonka.Reflection.Patching;
#else
using SPT.Reflection.Patching;
#endif

namespace SAIN.Patches.Fixes;

/// <summary>
/// The game cancels some bots' shots at the player entirely: hits to the head, and hits right after a sprint or a map transition.
/// SAIN tunes the aim of its own bots, so their hits always count. Bots SAIN doesn't run keep the game's rule unless the preset turns it off.
/// </summary>
public class RemoveSkillIssueController : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
#if SPT5
        // SPT 5.0: BotOwner.ShouldApplyDamage (CallerCount 0) is inlined into Player.ApplyShot on 1.3.5. Its 4.1 body was
        // EnemiesController.MissController.ShouldApplyDamage(..), which is still called (CallerCount 2); patch that.
        return AccessTools.Method(typeof(BotEnemiesMissController), nameof(BotEnemiesMissController.ShouldApplyDamage));
    }

    [PatchPrefix]
    internal static bool Patch(BotEnemiesMissController __instance, ref bool __result)
    {
        return UseGameRule(__instance._owner, ref __result);
    }
#else
        return AccessTools.Method(typeof(BotOwner), nameof(BotOwner.ShouldApplyDamage));
    }

    [PatchPrefix]
    internal static bool Patch(BotOwner __instance, ref bool __result)
    {
        return UseGameRule(__instance, ref __result);
    }
#endif

    private static bool UseGameRule(BotOwner owner, ref bool result)
    {
        if (
            owner != null
            && SAINPlugin.LoadedPreset?.GlobalSettings?.General?.VanillaBots?.VanillaBotsKeepMissRule != false
            && SAINEnableClass.IsBotExcluded(owner.ProfileId)
        )
        {
            return true;
        }

        result = true;
        return false;
    }
}
