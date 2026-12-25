using System.Collections.Generic;
using System.Reflection;
using EFT;
using HarmonyLib;
using SAIN.Components;
using SAIN.Helpers;
using SAIN.Preset.Shared.Enums;
using SAIN.SAINComponent.Classes.EnemyClasses;
using UnityEngine;
#if SPT5
using SPTushonka.Reflection.Patching;
#else
using SPT.Reflection.Patching;
#endif

namespace SAIN.Patches.Aim;

public class BodyPartToShootPatch : ModulePatch
{
#if SPT5
    // SPT 5.0: EnemyInfo._activeParts is an IL2CPP HashSet, so these are too.
    private static readonly Il2CppSystem.Collections.Generic.HashSet<BodyPartType> _nonHeadshotBodyPartTypes = MakeSet(
#else
    private static readonly HashSet<BodyPartType> _nonHeadshotBodyPartTypes =
    [
#endif
        BodyPartType.body,
        BodyPartType.leftLeg,
#if SPT5
        BodyPartType.rightLeg
    );

    private static readonly Il2CppSystem.Collections.Generic.HashSet<BodyPartType> _upperBodyPartTypes = MakeSet(
#else
        BodyPartType.rightLeg,
    ];

    private static readonly HashSet<BodyPartType> _upperBodyPartTypes =
    [
#endif
        BodyPartType.head,
        BodyPartType.rightArm,
        BodyPartType.leftArm,
#if SPT5
        BodyPartType.body
    );

    private static Il2CppSystem.Collections.Generic.HashSet<BodyPartType> MakeSet(params BodyPartType[] parts)
    {
        var set = new Il2CppSystem.Collections.Generic.HashSet<BodyPartType>();
        foreach (BodyPartType part in parts)
        {
            set.Add(part);
        }
        return set;
    }
#else
        BodyPartType.body,
    ];
#endif

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(EnemyInfo), nameof(EnemyInfo.GetVisiblePartToShoot));
    }

    [PatchPrefix]
    public static bool Patch(ref Vector3 __result, EnemyInfo __instance)
    {
#if SPT5
        if (SAINEnableClass.GetSAIN(__instance.Owner, out BotComponent bot))
#else
        if (SAINEnableClass.GetSAIN(__instance.Owner.ProfileId, out BotComponent bot))
#endif
        {
            if (__instance.Owner.WeaponManager.UnderbarrelLauncherController.IsActive)
            {
                __result = __instance.CurrPosition;
                return false;
            }

            if (TrySelectorPart(__instance, bot, ref __result))
            {
                return false;
            }

            __instance._activeParts = _nonHeadshotBodyPartTypes;

            var aim = bot.Info.FileSettings.Aiming;
            var canBeHead = EFTMath.RandomBool(aim.AimForHeadChance) && aim.AimForHead;

            if (canBeHead)
            {
                __instance._activeParts = _upperBodyPartTypes;
            }

            __instance.FindLastPartRnd(true, canBeHead);

            if (__instance.LastPartToShoot == null)
            {
                __result = Vector3.zero;
                return false;
            }

#if SPT5
            // SPT 5.0: the shoot-cast offset moved from EnemyPart to its EnemyPartVision and is passed in.
            EnemyPart part = __instance.LastPartToShoot;
            Vector3 offset = Vector3.zero;
                        if (__instance.TryGetEnemyPartVision(part.BodyPartType, out EnemyPartVision partVision) && partVision != null)
            {
                offset = partVision.LastShootCastOffsetLocal;
            }
            __result = part.GetPartPositionWithOffset(offset);
#else
            __result = __instance.LastPartToShoot.GetPartPositionWithOffset();
#endif
            return false;
        }

        return true;
    }

    private static bool TrySelectorPart(EnemyInfo enemyInfo, BotComponent bot, ref Vector3 result)
    {
        Enemy enemy = bot.EnemyController.GetEnemy(enemyInfo.Person.ProfileId, false);
        Vector3? point = enemy?.AimTarget.GetPointToShoot(allowRepick: false);
        if (point == null)
        {
            return false;
        }

        if (
            enemy.AimTarget.ChosenPart is EAimTargetPart chosen
            && enemyInfo._allParts.TryGetValue(chosen.ToBodyPartType(), out EnemyPart part)
        )
        {
            enemyInfo.LastPartToShoot = part;
        }

        result = point.Value;
        return true;
    }
}
