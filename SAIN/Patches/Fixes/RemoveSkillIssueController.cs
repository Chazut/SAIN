using System.Reflection;
using EFT;
using HarmonyLib;
#if SPT5
using SPTushonka.Reflection.Patching;
#else
using System.Collections.Generic;
using System.Reflection.Emit;
using SPT.Reflection.Patching;
#endif

namespace SAIN.Patches.Fixes;

/// <summary>
/// This patch was added because BSG added a method that checks if people are headshot within a certain distance for certain bots
/// And if so, will stop that damage entirely.
/// SPT 5.0: the game is IL2CPP, so Harmony can't transpile the native body (and SPTushonka has no PatchTranspiler).
/// A prefix that always returns true does the same thing.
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
    public static bool PatchPrefix(ref bool __result)
    {
        __result = true;
        return false;
#else
        return AccessTools.Method(typeof(BotOwner), nameof(BotOwner.ShouldApplyDamage));
    }

    [PatchTranspiler]
    public static IEnumerable<CodeInstruction> Transpile()
    {
        return [new CodeInstruction(OpCodes.Ldc_I4_1), new CodeInstruction(OpCodes.Ret)];
#endif
    }
}
